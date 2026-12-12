using System.Reflection;
using Application.Services.Repositories;
using Domain.Entities;

namespace Architecture.Tests;

/// <summary>
/// Spec 0002 AC-6 (D9, D10): the target history is append-only. No application-facing store or
/// repository offers a way to change or remove a <see cref="TargetChange"/> — a future
/// <c>UpdateAsync</c>/<c>DeleteAsync</c> fails here first (the database trigger is the last line).
/// </summary>
public class AppendOnlyTests
{
    private static readonly string[] _changingVerbs = ["Update", "Delete", "Remove", "Change", "Edit", "Replace"];

    [Fact]
    public void TargetYearStore_HasNoMethodThatChangesOrRemoves()
    {
        string[] methods = typeof(ITargetYearStore).GetMethods().Select(m => m.Name).ToArray();

        Assert.Equal(["LoadAsync", "SaveAsync"], methods.Order(StringComparer.Ordinal));
    }

    [Fact]
    public void NoApplicationRepository_ExposesTargetChanges()
    {
        Type[] repositories = typeof(ITargetYearStore)
            .Assembly.GetTypes()
            .Where(t => t.IsInterface && t.Namespace == typeof(ITargetYearStore).Namespace)
            .ToArray();

        foreach (Type repository in repositories)
        {
            IEnumerable<MethodInfo> touchingHistory = repository
                .GetMethods()
                .Concat(repository.GetInterfaces().SelectMany(i => i.GetMethods()))
                .Where(m => m.GetParameters().Any(p => mentions(p.ParameterType)) || mentions(m.ReturnType));
            Assert.DoesNotContain(touchingHistory, m => _changingVerbs.Any(v => m.Name.StartsWith(v, StringComparison.Ordinal)));
            Assert.DoesNotContain(
                repository.GetInterfaces(),
                i => i.IsGenericType && i.GetGenericArguments().Contains(typeof(TargetChange))
            );
        }
    }

    private static bool mentions(Type type) =>
        type == typeof(TargetChange) || (type.IsGenericType && type.GetGenericArguments().Any(mentions));
}
