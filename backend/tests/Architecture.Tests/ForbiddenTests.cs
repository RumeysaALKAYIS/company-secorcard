using System.Reflection;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using static Architecture.Tests.ArchitectureModel;

namespace Architecture.Tests;

/// <summary>docs/architecture.md "Forbidden dependencies" 7–9 and ADR-0001.</summary>
public partial class ForbiddenTests
{
    /// <summary>Rule 7: every controller action is either authorized or explicitly anonymous.</summary>
    [Fact]
    public void EveryControllerAction_HasAnAuthorizationDefinition()
    {
        Type[] controllers = WebApiAssembly
            .GetTypes()
            .Where(t => t is { IsClass: true, IsAbstract: false } && typeof(ControllerBase).IsAssignableFrom(t))
            .ToArray();
        Assert.NotEmpty(controllers);

        List<string> violations = [];
        int actions = 0;
        foreach (Type controller in controllers)
        {
            bool controllerDefined = hasAuthorizationDefinition(controller);
            foreach (
                MethodInfo action in controller
                    .GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
                    .Where(m => !m.IsSpecialName && m.GetCustomAttribute<NonActionAttribute>() is null)
            )
            {
                actions++;
                if (!controllerDefined && !hasAuthorizationDefinition(action))
                    violations.Add($"{controller.Name}.{action.Name}");
            }
        }

        Assert.True(actions > 0);
        Assert.True(violations.Count == 0, Describe(violations));
    }

    /// <summary>
    /// Requests that deliberately carry no operation claim. Each needs a reason; adding one is a
    /// security decision (docs/security.md "Varsayılan yasak").
    /// </summary>
    private static readonly IReadOnlyDictionary<Type, string> _requestsWithoutOperationClaim = new Dictionary<Type, string>
    {
        [typeof(global::Application.Features.Auth.Commands.Login.LoginCommand)] = "anonymous: creates the session",
        [typeof(global::Application.Features.Auth.Commands.RefreshToken.RefreshTokenCommand)] =
            "anonymous: renews the session from the refresh cookie",
        [typeof(global::Application.Features.Auth.Commands.Logout.LogoutCommand)] =
            "anonymous: ends the session of the refresh cookie",
        [typeof(global::Application.Features.Me.Queries.GetMe.GetMeQuery)] = "any signed-in user; [Authorize] on MeController",
    };

    /// <summary>
    /// Rule 7 (review 1 L-6): every Application request either declares operation claims
    /// (<see cref="NArchitecture.Core.Application.Pipelines.Authorization.ISecuredRequest"/>) or is in the
    /// named exception list above.
    /// </summary>
    [Fact]
    public void EveryRequest_IsSecuredOrANamedException()
    {
        Type[] requests = ApplicationAssembly
            .GetTypes()
            .Where(t => t is { IsClass: true, IsAbstract: false })
            .Where(t => typeof(NArchitecture.Core.Mediator.IBaseRequest).IsAssignableFrom(t))
            .ToArray();
        // Not vacuous: the known secured and exempt requests are found.
        Assert.Contains(typeof(global::Application.Features.Scorecard.Queries.GetSummary.GetScorecardSummaryQuery), requests);
        Assert.All(_requestsWithoutOperationClaim.Keys, exempt => Assert.Contains(exempt, requests));

        string[] violations = requests
            .Where(t =>
                !typeof(NArchitecture.Core.Application.Pipelines.Authorization.ISecuredRequest).IsAssignableFrom(t)
                && !_requestsWithoutOperationClaim.ContainsKey(t)
            )
            .Select(t => $"{t.FullName} is neither ISecuredRequest nor a named exception")
            .ToArray();
        string[] securedExceptions = _requestsWithoutOperationClaim
            .Keys.Where(typeof(NArchitecture.Core.Application.Pipelines.Authorization.ISecuredRequest).IsAssignableFrom)
            .Select(t => $"{t.FullName} is ISecuredRequest; remove it from the exception list")
            .ToArray();

        Assert.True(violations.Length == 0, Describe(violations));
        Assert.True(securedExceptions.Length == 0, Describe(securedExceptions));
    }

    private static bool hasAuthorizationDefinition(MemberInfo member) =>
        member.GetCustomAttributes(inherit: true).Any(a => a is IAuthorizeData or IAllowAnonymous);

    /// <summary>Rule 8: time only from TimeProvider — no DateTime.Now/UtcNow/Today, DateTimeOffset.Now/UtcNow.</summary>
    [Fact]
    public void SystemClock_IsNotRead()
    {
        string[] forbidden = ["get_Now", "get_UtcNow", "get_Today"];
        List<string> violations = [];
        bool sawTimeProvider = false;

        foreach (Assembly assembly in All)
        {
            foreach (
                (
                    ArchUnitNET.Domain.IType origin,
                    ArchUnitNET.Domain.MethodMember caller,
                    ArchUnitNET.Domain.IMember target
                ) in CallsFrom(assembly)
            )
            {
                string declaring = target.DeclaringType.FullName;
                if (declaring == "System.TimeProvider")
                    sawTimeProvider = true;
                if (
                    (declaring is "System.DateTime" or "System.DateTimeOffset")
                    && forbidden.Any(f => target.Name.StartsWith(f, StringComparison.Ordinal))
                )
                    violations.Add($"{origin.FullName}.{caller.Name} reads {declaring}.{target.Name}");
            }
        }

        // Not vacuous: calls are detected (TimeProvider is used).
        Assert.True(sawTimeProvider, "No call to TimeProvider was detected; the call analysis is not working.");
        Assert.True(violations.Count == 0, Describe(violations));
    }

    /// <summary>ADR-0001 / AC-12: nArchitecture's single-round HMACSHA512 HashingHelper is never used.</summary>
    [Fact]
    public void HashingHelper_NotUsed()
    {
        const string hashingHelper = "NArchitecture.Core.Security.Hashing.HashingHelper";
        string[] violations = All.SelectMany(DependenciesOf)
            .Where(d => d.Target.FullName == hashingHelper)
            .Select(d => d.Origin.FullName)
            .Distinct()
            .ToArray();

        Assert.True(violations.Length == 0, Describe(violations));
    }

    /// <summary>
    /// Rule 9: the frontend reaches the backend only through the generated API client — it never
    /// imports a database driver or backend source. Vacuous until frontend/ exists on this branch.
    /// </summary>
    [Fact]
    public void Frontend_DoesNotReachTheDatabaseOrBackendInternals()
    {
        string frontend = Path.Combine(RepositoryRoot(), "frontend");
        List<string> violations = [];

        string packageJson = Path.Combine(frontend, "package.json");
        if (File.Exists(packageJson))
        {
            string content = File.ReadAllText(packageJson);
            foreach (Match match in DatabaseDriverPackage().Matches(content))
                violations.Add($"package.json depends on {match.Groups["name"].Value}");
        }

        string source = Path.Combine(frontend, "src");
        if (Directory.Exists(source))
        {
            foreach (
                string file in Directory
                    .EnumerateFiles(source, "*.*", SearchOption.AllDirectories)
                    .Where(f => f.EndsWith(".ts", StringComparison.Ordinal) || f.EndsWith(".tsx", StringComparison.Ordinal))
            )
            {
                string text = File.ReadAllText(file);
                foreach (Match match in ImportSpecifier().Matches(text))
                {
                    string specifier = match.Groups["spec"].Value;
                    if (DatabaseDriverName().IsMatch(specifier) || specifier.Contains("backend/", StringComparison.Ordinal))
                        violations.Add($"{Path.GetRelativePath(frontend, file)} imports '{specifier}'");
                }
            }
        }

        Assert.True(violations.Count == 0, Describe(violations));
    }

    internal static string RepositoryRoot()
    {
        DirectoryInfo? directory = new(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "backend", "Secorcard.slnx")))
            directory = directory.Parent;
        return directory?.FullName ?? throw new InvalidOperationException("Repository root (backend/Secorcard.slnx) not found.");
    }

    [GeneratedRegex(@"(?:from\s+|import\s*\(\s*|require\s*\(\s*|import\s+)['""](?<spec>[^'""]+)['""]")]
    private static partial Regex ImportSpecifier();

    [GeneratedRegex(
        @"^(pg|pg-promise|postgres|@neondatabase/.*|knex|kysely|typeorm|sequelize|mysql2?|mssql|tedious|sqlite3|better-sqlite3|@prisma/client|prisma|drizzle-orm|npgsql)(/.*)?$"
    )]
    private static partial Regex DatabaseDriverName();

    [GeneratedRegex(
        @"""(?<name>pg|pg-promise|postgres|knex|kysely|typeorm|sequelize|mysql2?|mssql|tedious|sqlite3|better-sqlite3|@prisma/client|prisma|drizzle-orm)""\s*:"
    )]
    private static partial Regex DatabaseDriverPackage();
}
