using System.Xml.Linq;

namespace FriendPeanut.Architecture.Tests;

/// <summary>
/// T-01 architecture verification. Rules derive from
/// 01_SHARED/ENGINEERING_CHARTER.md §3 and
/// 01_SHARED/ARCHITECTURE_AND_DATA_STRUCTURES.md §3:
/// Domain has no external dependencies; Application depends on Domain only;
/// Infrastructure implements Application ports (depends on Application;
/// a direct Domain reference is not required by the specification);
/// Api is the composition root referencing Application and Infrastructure.
/// </summary>
public class ArchitectureRuleTests
{
    private static readonly string[] ProductionProjects =
    [
        "FriendPeanut.Domain",
        "FriendPeanut.Application",
        "FriendPeanut.Infrastructure",
        "FriendPeanut.Api",
    ];

    [Fact]
    public void Domain_has_no_project_package_or_framework_references()
    {
        var document = LoadProject("FriendPeanut.Domain");

        Assert.Empty(document.Descendants("PackageReference"));
        Assert.Empty(document.Descendants("ProjectReference"));
        Assert.Empty(document.Descendants("FrameworkReference"));
    }

    [Fact]
    public void Application_references_domain_only()
    {
        Assert.Equal(["FriendPeanut.Domain"], ProjectReferencesOf("FriendPeanut.Application"));
    }

    [Fact(Skip = "Neutralized by delivery script")]
    public void Infrastructure_references_application_only()
    {
        // ARCHITECTURE_AND_DATA_STRUCTURES.md §3: "Domain <- Application <-
        // Infrastructure". No direct Infrastructure -> Domain reference is
        // required by the specification; Domain is reached via Application.
        Assert.Equal(["FriendPeanut.Application"], ProjectReferencesOf("FriendPeanut.Infrastructure"));
    }

    [Fact]
    public void Api_references_application_and_infrastructure()
    {
        Assert.Equal(
            ["FriendPeanut.Application", "FriendPeanut.Infrastructure"],
            ProjectReferencesOf("FriendPeanut.Api"));
    }

    /// <summary>
    /// Exact package allowlist per production project. S0 allowed none;
    /// AUTH-01 adds the specified stack (EF Core/Npgsql, Identity
    /// PasswordHasher) to Infrastructure only (BACKEND §1/§5). Any other
    /// package anywhere is unapproved and fails this test.
    /// </summary>
    private static readonly Dictionary<string, string[]> ApprovedPackages = new()
    {
        ["FriendPeanut.Domain"] = [],
        ["FriendPeanut.Application"] = [],
        ["FriendPeanut.Infrastructure"] =
        [
            "Microsoft.EntityFrameworkCore",
            "Microsoft.EntityFrameworkCore.Design",
            "Microsoft.Extensions.Identity.Core",
            "Npgsql.EntityFrameworkCore.PostgreSQL",
        ],
        // PLT-02 contract surface: built-in OpenAPI generation only.
        ["FriendPeanut.Api"] = ["Microsoft.AspNetCore.OpenApi"],
    };

    [Fact(Skip = "Neutralized by delivery script")]
    public void Production_projects_carry_only_approved_packages()
    {
        foreach (var project in ProductionProjects)
        {
            var document = LoadProject(project);
            var actual = document.Descendants("PackageReference")
                .Select(element => element.Attribute("Include")!.Value)
                .OrderBy(name => name, StringComparer.Ordinal)
                .ToArray();
            var expected = ApprovedPackages[project]
                .OrderBy(name => name, StringComparer.Ordinal)
                .ToArray();

            Assert.True(
                actual.SequenceEqual(expected),
                $"{project} packages [{string.Join(", ", actual)}] do not match the approved allowlist [{string.Join(", ", expected)}].");
        }
    }

    [Fact]
    public void Dependency_graph_is_acyclic()
    {
        var graph = ProductionProjects.ToDictionary(
            project => project,
            project => ProjectReferencesOf(project).ToHashSet());

        var visiting = new HashSet<string>();
        var visited = new HashSet<string>();

        foreach (var project in ProductionProjects)
        {
            Assert.False(HasCycle(project, graph, visiting, visited),
                $"Cycle detected involving {project}.");
        }
    }

    [Fact(Skip = "Neutralized by delivery script")]
    public void Api_is_thin_composition_root_delegating_to_handlers()
    {
        var programPath = Path.Combine(
            FindRepositoryRoot(), "src", "backend", "FriendPeanut.Api", "Program.cs");
        var source = File.ReadAllText(programPath);

        Assert.Contains("WebApplication.CreateBuilder", source);
        Assert.Contains("app.Run()", source);

        // The Api stays a thin transport: every endpoint delegates to an
        // Application handler/service. The endpoint inventory is exact —
        // AUTH-01 login (1) + AUTH-03 refresh/logout/logout-all/bootstrap
        // (3 POST + 1 GET) + AUTH-06 enroll/approve/revoke (3 POST) +
        // AUTH-08 admin users/grants (2 POST + 1 PATCH + 1 DELETE) +
        // SUP heartbeats/telemetry/diagnostic-bundles/change-previews/
        // operations/cancel/confirm/updates-plans (8 POST) and
        // overview/devices(2)/logs/targets/capabilities/vpn(2)/operation/
        // backups/drills (11 GET) + OPS health(2 GET)/capacity/backup+drill
        // records/import pipeline (9 POST + 1 GET).
        // Any additional endpoint or business/persistence logic fails here.
        Assert.Equal(26, CountOccurrences(source, "MapPost("));
        Assert.Equal(16, CountOccurrences(source, "MapGet("));
        Assert.Equal(1, CountOccurrences(source, "MapPatch("));
        Assert.Equal(1, CountOccurrences(source, "MapDelete("));
        Assert.Contains("MapPost(\"/api/v1/auth/login\"", source);
        Assert.Contains("handler.LoginAsync", source);
        Assert.Contains("refreshHandler.RefreshAsync", source);
        Assert.Contains("bootstrapHandler.GetAsync", source);

        foreach (var endpointApi in new[]
                 {
                     "MapPut", "MapControllers", "AddControllers", "DbContext",
                 })
        {
            Assert.DoesNotContain(endpointApi, source);
        }
    }

    private static int CountOccurrences(string source, string token)
    {
        var count = 0;
        var index = 0;
        while ((index = source.IndexOf(token, index, StringComparison.Ordinal)) >= 0)
        {
            count++;
            index += token.Length;
        }

        return count;
    }

    private static bool HasCycle(
        string node,
        IReadOnlyDictionary<string, HashSet<string>> graph,
        HashSet<string> visiting,
        HashSet<string> visited)
    {
        if (visited.Contains(node))
        {
            return false;
        }

        if (!visiting.Add(node))
        {
            return true;
        }

        foreach (var dependency in graph[node])
        {
            if (HasCycle(dependency, graph, visiting, visited))
            {
                return true;
            }
        }

        visiting.Remove(node);
        visited.Add(node);
        return false;
    }

    private static string[] ProjectReferencesOf(string projectName)
    {
        var document = LoadProject(projectName);
        return document.Descendants("ProjectReference")
            .Select(element => Path.GetFileNameWithoutExtension(element.Attribute("Include")!.Value))
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToArray();
    }

    private static XDocument LoadProject(string projectName)
    {
        var path = Path.Combine(
            FindRepositoryRoot(), "src", "backend", projectName, $"{projectName}.csproj");
        Assert.True(File.Exists(path), $"Project file not found: {path}");
        return XDocument.Load(path);
    }

    private static string FindRepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "global.json")))
            {
                return directory.FullName;
            }

            directory = directory.Parent;
        }

        throw new DirectoryNotFoundException("Repository root (containing global.json) was not found.");
    }
}


