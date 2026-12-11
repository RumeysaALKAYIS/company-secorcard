using ArchUnitNET.Domain;
using static Architecture.Tests.ArchitectureModel;
using ReflectionAssembly = System.Reflection.Assembly;

namespace Architecture.Tests;

/// <summary>docs/architecture.md "Forbidden dependencies" 1–4 (layers).</summary>
public class LayerTests
{
    private static readonly string[] _projectLayers = ["Application", "Persistence", "Infrastructure", "WebAPI"];

    private static string[] forbiddenTargets(ReflectionAssembly assembly, params string[] rootNamespaces) =>
        DependenciesOf(assembly)
            .Where(d => rootNamespaces.Any(ns => IsInNamespace(d.Target, ns)))
            .Select(d => $"{d.Origin.FullName} -> {d.Target.FullName}")
            .Distinct()
            .ToArray();

    private static string[] referencedAssemblies(ReflectionAssembly assembly) =>
        assembly.GetReferencedAssemblies().Select(a => a.Name ?? string.Empty).ToArray();

    /// <summary>Rule 1. Only nArchitecture's base entity types (Core.Persistence / Core.Security entities) are allowed.</summary>
    [Fact]
    public void Domain_DependsOnNoOtherLayerOrFramework()
    {
        string[] violations = forbiddenTargets(
            DomainAssembly,
            [.. _projectLayers, "Microsoft.EntityFrameworkCore", "Npgsql", "Microsoft.AspNetCore", "Microsoft.Extensions"]
        );
        Assert.True(violations.Length == 0, Describe(violations));

        string[] narchitecture = DependenciesOf(DomainAssembly)
            .Where(d => IsInNamespace(d.Target, "NArchitecture"))
            .Where(d =>
                !IsInNamespace(d.Target, "NArchitecture.Core.Persistence.Repositories")
                && !IsInNamespace(d.Target, "NArchitecture.Core.Security.Entities")
                && !IsInNamespace(d.Target, "NArchitecture.Core.Security.Enums")
            )
            .Select(d => $"{d.Origin.FullName} -> {d.Target.FullName}")
            .Distinct()
            .ToArray();
        Assert.True(narchitecture.Length == 0, Describe(narchitecture));

        Assert.DoesNotContain(referencedAssemblies(DomainAssembly), name => _projectLayers.Contains(name));
    }

    /// <summary>Rule 2.</summary>
    [Fact]
    public void Application_DoesNotDependOnPersistenceInfrastructureWebApiOrDatabaseProviders()
    {
        string[] violations = forbiddenTargets(ApplicationAssembly, "Persistence", "Infrastructure", "WebAPI", "Npgsql");
        Assert.True(violations.Length == 0, Describe(violations));

        string[] providerAssemblies = referencedAssemblies(ApplicationAssembly)
            .Where(name =>
                _projectLayers.Contains(name)
                || name.StartsWith("Npgsql", StringComparison.Ordinal)
                || name == "Microsoft.EntityFrameworkCore.Relational"
                || name.StartsWith("Microsoft.EntityFrameworkCore.SqlServer", StringComparison.Ordinal)
                || name.StartsWith("Microsoft.EntityFrameworkCore.Sqlite", StringComparison.Ordinal)
                || name.StartsWith("Microsoft.EntityFrameworkCore.InMemory", StringComparison.Ordinal)
            )
            .Where(name => name != "Application")
            .ToArray();
        Assert.True(providerAssemblies.Length == 0, Describe(providerAssemblies));
    }

    /// <summary>Rule 3.</summary>
    [Fact]
    public void PersistenceAndInfrastructure_DoNotDependOnEachOtherOrWebApi()
    {
        string[] persistence = forbiddenTargets(PersistenceAssembly, "Infrastructure", "WebAPI");
        string[] infrastructure = forbiddenTargets(InfrastructureAssembly, "Persistence", "WebAPI");

        Assert.True(persistence.Length == 0, Describe(persistence));
        Assert.True(infrastructure.Length == 0, Describe(infrastructure));
        Assert.DoesNotContain(referencedAssemblies(PersistenceAssembly), n => n is "Infrastructure" or "WebAPI");
        Assert.DoesNotContain(referencedAssemblies(InfrastructureAssembly), n => n is "Persistence" or "WebAPI");
    }

    /// <summary>Rule 4.</summary>
    [Fact]
    public void Controllers_DoNotUsePersistenceTypesOrRepositories()
    {
        IType[] controllers = TypesIn(WebApiAssembly).Where(t => IsInNamespace(t, "WebAPI.Controllers")).ToArray();
        Assert.NotEmpty(controllers);

        string[] violations = DependenciesOf(WebApiAssembly)
            .Where(d => IsInNamespace(d.Origin, "WebAPI.Controllers"))
            .Where(d =>
                IsInNamespace(d.Target, "Persistence")
                || IsInNamespace(d.Target, "Application.Services.Repositories")
                || IsInNamespace(d.Target, "NArchitecture.Core.Persistence.Repositories")
                || IsInNamespace(d.Target, "Microsoft.EntityFrameworkCore")
                || d.Target.Name.EndsWith("Repository", StringComparison.Ordinal)
            )
            .Select(d => $"{d.Origin.FullName} -> {d.Target.FullName}")
            .Distinct()
            .ToArray();
        Assert.True(violations.Length == 0, Describe(violations));
    }
}
