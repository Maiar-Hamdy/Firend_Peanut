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

    [Fact]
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

    [Fact]
    public void Production_projects_have_no_package_references()
    {
        foreach (var project in ProductionProjects)
        {
            var document = LoadProject(project);
            Assert.True(
                !document.Descendants("PackageReference").Any(),
                $"{project} must not carry package references at S0 (no unapproved packages).");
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

    [Fact]
    public void Api_is_empty_composition_root_without_endpoints()
    {
        var programPath = Path.Combine(
            FindRepositoryRoot(), "src", "backend", "FriendPeanut.Api", "Program.cs");
        var source = File.ReadAllText(programPath);

        Assert.Contains("WebApplication.CreateBuilder", source);
        Assert.Contains("app.Run()", source);

        foreach (var endpointApi in new[]
                 {
                     "MapGet", "MapPost", "MapPut", "MapDelete", "MapPatch", "Map(",
                     "MapControllers", "AddControllers", "DbContext",
                 })
        {
            Assert.DoesNotContain(endpointApi, source);
        }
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
