using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using FriendPeanut.Api.Controllers.Canonical;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Routing;
using Xunit;

namespace FriendPeanut.Application.Tests;

/// <summary>
/// Lightweight contract guards that do not require a running database. They
/// catch missing route families, unauthenticated business controllers and
/// regressions back to stub responses without starting the HTTP pipeline.
/// </summary>
public sealed class ApiContractTests
{
    private static readonly Assembly ApiAssembly = typeof(CanonicalFinanceController).Assembly;

    public static TheoryData<string> RequiredRoutePrefixes => new()
    {
        "finance/accounts",
        "finance/journals",
        "finance/cash-documents",
        "finance/parties",
        "finance/currencies",
        "finance/exchange-rates",
        "finance/expenses",
        "finance/partners",
        "finance/assets",
        "sales",
        "purchases",
        "trade-returns",
        "dashboard",
        "reports/{reportCode}",
        "exports",
        "friend-ai/conversations"
    };

    [Theory]
    [MemberData(nameof(RequiredRoutePrefixes))]
    public void RequiredRouteFamily_IsDeclared(string prefix)
    {
        var routes = GetDeclaredRoutes();
        Assert.Contains(routes, route => route.StartsWith(prefix, StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void CanonicalBusinessControllers_RequireAuthorization()
    {
        var controllers = ApiAssembly.GetTypes()
            .Where(t => typeof(ControllerBase).IsAssignableFrom(t) && t.IsClass && !t.IsAbstract)
            .Where(t => GetDeclaredRoutes(t).Any(r =>
                r.StartsWith("finance/", StringComparison.OrdinalIgnoreCase) ||
                r.StartsWith("sales", StringComparison.OrdinalIgnoreCase) ||
                r.StartsWith("purchases", StringComparison.OrdinalIgnoreCase) ||
                r.StartsWith("trade-returns", StringComparison.OrdinalIgnoreCase) ||
                r.StartsWith("dashboard", StringComparison.OrdinalIgnoreCase) ||
                r.StartsWith("reports", StringComparison.OrdinalIgnoreCase) ||
                r.StartsWith("exports", StringComparison.OrdinalIgnoreCase) ||
                r.StartsWith("friend-ai", StringComparison.OrdinalIgnoreCase)))
            .ToList();

        Assert.NotEmpty(controllers);
        foreach (var controller in controllers)
        {
            var controllerAuthorized = controller.GetCustomAttributes<AuthorizeAttribute>(inherit: true).Any();
            var actionAuthorized = controller.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
                .Where(m => m.GetCustomAttributes<HttpMethodAttribute>().Any())
                .All(m => m.GetCustomAttributes<AuthorizeAttribute>(inherit: true).Any());

            Assert.True(controllerAuthorized || actionAuthorized,
                $"{controller.Name} declares business routes without authorization.");
        }
    }

    [Fact]
    public void Controllers_DoNotContainKnownStubResponses()
    {
        var root = FindRepositoryRoot();
        var controllerFiles = Directory.GetFiles(
            Path.Combine(root, "src", "backend", "FriendPeanut.Api", "Controllers"),
            "*.cs",
            SearchOption.AllDirectories);

        string[] forbidden =
        [
            "to be implemented",
            "Stub: Party summary",
            "{\"status\":\"implemented\"}"
        ];

        foreach (var file in controllerFiles)
        {
            var content = File.ReadAllText(file);
            foreach (var marker in forbidden)
            {
                Assert.DoesNotContain(marker, content, StringComparison.OrdinalIgnoreCase);
            }
        }
    }

    [Fact]
    public void FinanceCreates_ReadIdempotencyKeyHeader()
    {
        var root = FindRepositoryRoot();
        var files = new[]
        {
            Path.Combine(root, "src", "backend", "FriendPeanut.Api", "Controllers", "CashDocumentsController.cs"),
            Path.Combine(root, "src", "backend", "FriendPeanut.Api", "Controllers", "JournalsController.cs"),
            Path.Combine(root, "src", "backend", "FriendPeanut.Api", "Controllers", "Canonical", "CanonicalFinanceController.cs")
        };

        foreach (var file in files)
        {
            Assert.Contains("Idempotency-Key", File.ReadAllText(file), StringComparison.OrdinalIgnoreCase);
        }
    }

    private static IEnumerable<string> GetDeclaredRoutes()
        => ApiAssembly.GetTypes()
            .Where(t => typeof(ControllerBase).IsAssignableFrom(t) && t.IsClass && !t.IsAbstract)
            .SelectMany(GetDeclaredRoutes);

    private static IEnumerable<string> GetDeclaredRoutes(Type controller)
    {
        var controllerTemplates = controller.GetCustomAttributes<RouteAttribute>(inherit: true)
            .Select(a => a.Template ?? string.Empty)
            .Where(t => !string.IsNullOrWhiteSpace(t))
            .Distinct()
            .ToArray();

        if (controllerTemplates.Length == 0) yield break;

        var methods = controller.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            .Where(m => m.GetCustomAttributes<HttpMethodAttribute>().Any())
            .ToList();

        foreach (var controllerTemplate in controllerTemplates)
        {
            var actionTemplates = methods
                .SelectMany(m => m.GetCustomAttributes<HttpMethodAttribute>())
                .Select(a => a.Template ?? string.Empty)
                .Distinct()
                .ToArray();

            if (actionTemplates.Length == 0)
            {
                yield return Normalize(controllerTemplate);
                continue;
            }

            foreach (var actionTemplate in actionTemplates)
            {
                yield return Normalize($"{controllerTemplate}/{actionTemplate}");
            }
        }
    }

    private static string Normalize(string template)
        => template.Trim('/').Replace("//", "/", StringComparison.Ordinal);

    private static string FindRepositoryRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            if (File.Exists(Path.Combine(dir.FullName, "FriendPeanut.sln")) ||
                Directory.Exists(Path.Combine(dir.FullName, "src", "backend")))
            {
                return dir.FullName;
            }
            dir = dir.Parent;
        }
        throw new DirectoryNotFoundException("Could not locate the repository root from the test binary.");
    }
}
