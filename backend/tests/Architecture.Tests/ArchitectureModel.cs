using ArchUnitNET.Domain;
using ArchUnitNET.Domain.Dependencies;
using ArchUnitNET.Loader;
using ReflectionAssembly = System.Reflection.Assembly;

namespace Architecture.Tests;

/// <summary>The production assemblies, loaded once with ArchUnitNET (IL-level dependencies and calls).</summary>
internal static class ArchitectureModel
{
    public static readonly ReflectionAssembly DomainAssembly = typeof(global::Domain.Entities.User).Assembly;
    public static readonly ReflectionAssembly ApplicationAssembly =
        typeof(global::Application.ApplicationServiceRegistration).Assembly;
    public static readonly ReflectionAssembly PersistenceAssembly =
        typeof(global::Persistence.PersistenceServiceRegistration).Assembly;
    public static readonly ReflectionAssembly InfrastructureAssembly =
        typeof(global::Infrastructure.InfrastructureServiceRegistration).Assembly;
    public static readonly ReflectionAssembly WebApiAssembly = typeof(Program).Assembly;

    public static readonly ReflectionAssembly[] All =
    [
        DomainAssembly,
        ApplicationAssembly,
        PersistenceAssembly,
        InfrastructureAssembly,
        WebApiAssembly,
    ];

    public static readonly ArchUnitNET.Domain.Architecture Architecture = new ArchLoader().LoadAssemblies(All).Build();

    public static bool IsIn(IType type, ReflectionAssembly assembly) =>
        string.Equals(type.Assembly.FullName, assembly.FullName, StringComparison.Ordinal)
        || string.Equals(type.Assembly.Name, assembly.GetName().Name, StringComparison.Ordinal);

    public static IReadOnlyList<IType> TypesIn(ReflectionAssembly assembly) =>
        Architecture.Types.Where(t => IsIn(t, assembly)).ToList();

    /// <summary>Every (origin type, target type) dependency, including member-level ones.</summary>
    public static IEnumerable<(IType Origin, IType Target)> DependenciesOf(ReflectionAssembly assembly) =>
        TypesIn(assembly)
            .SelectMany(type =>
                type.Dependencies.Select(d => (type, d.Target))
                    .Concat(type.Members.SelectMany(member => member.MemberDependencies.Select(d => (type, d.Target))))
            );

    /// <summary>Every method call made from code in <paramref name="assembly"/>.</summary>
    public static IEnumerable<(IType Origin, MethodMember Caller, IMember Target)> CallsFrom(ReflectionAssembly assembly) =>
        TypesIn(assembly)
            .SelectMany(type => type.Members.OfType<MethodMember>().Select(method => (type, method)))
            .SelectMany(x =>
                x.method.MemberDependencies.OfType<MethodCallDependency>().Select(call => (x.type, x.method, call.TargetMember))
            );

    public static bool IsInNamespace(IType type, string rootNamespace)
    {
        string ns = type.Namespace?.FullName ?? string.Empty;
        return ns == rootNamespace || ns.StartsWith(rootNamespace + ".", StringComparison.Ordinal);
    }

    /// <summary>Maps a (possibly compiler-generated, nested) type to its outermost reflection type.</summary>
    public static System.Type? OutermostReflectionType(IType type, ReflectionAssembly assembly)
    {
        string fullName = type.FullName.Replace('/', '+');
        int genericMarker = fullName.IndexOf('<', StringComparison.Ordinal);
        string outerName = fullName.Split('+')[0];
        if (genericMarker == 0)
            return null;
        return assembly.GetType(outerName);
    }

    public static string Describe(IEnumerable<string> violations) =>
        string.Join(Environment.NewLine, violations.Distinct().Order(StringComparer.Ordinal));
}
