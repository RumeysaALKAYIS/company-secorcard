using System.Linq.Expressions;
using System.Reflection;
using Domain.Entities;
using Domain.Tenancy;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using NArchitecture.Core.Mediator;
using Persistence.Contexts;
using Persistence.Tenancy;
using static Architecture.Tests.ArchitectureModel;

namespace Architecture.Tests;

/// <summary>docs/architecture.md "Forbidden dependencies" 5–6 and D12 (organization isolation).</summary>
public class TenancyTests
{
    private static readonly string[] _filterBypassingMethods =
    [
        "IgnoreQueryFilters",
        "FromSql",
        "FromSqlRaw",
        "FromSqlInterpolated",
        "ExecuteSql",
        "ExecuteSqlRaw",
        "ExecuteSqlInterpolated",
        "ExecuteSqlAsync",
        "ExecuteSqlRawAsync",
        "ExecuteSqlInterpolatedAsync",
        "SqlQuery",
        "SqlQueryRaw",
    ];

    /// <summary>Rule 5: the EF model (built without a database) has a tenant filter on every tenant entity.</summary>
    [Fact]
    [Trait("Rule", "D12")]
    public void EveryTenantEntity_HasQueryFilter()
    {
        using BaseDbContext context = new DesignTimeDbContextFactory().CreateDbContext([]);
        IReadOnlyEntityType[] entityTypes = context.Model.GetEntityTypes().Cast<IReadOnlyEntityType>().ToArray();

        IReadOnlyEntityType[] tenantEntities = entityTypes
            .Where(e => typeof(ITenantEntity).IsAssignableFrom(e.ClrType) || e.FindProperty("OrganizationId") is not null)
            .ToArray();
        // Not vacuous: the known tenant entities are in the model.
        Assert.Contains(tenantEntities, e => e.ClrType == typeof(Customer));
        Assert.Contains(tenantEntities, e => e.ClrType == typeof(User));

        List<string> violations = [];
        foreach (IReadOnlyEntityType entity in tenantEntities)
        {
            if (!typeof(ITenantEntity).IsAssignableFrom(entity.ClrType))
                violations.Add($"{entity.ClrType.Name} has OrganizationId but does not implement ITenantEntity");

            IQueryFilter? tenantFilter = entity.GetDeclaredQueryFilters().FirstOrDefault(f => f.Key == QueryFilters.Tenant);
            if (tenantFilter?.Expression is not LambdaExpression lambda)
            {
                violations.Add($"{entity.ClrType.Name} has no \"{QueryFilters.Tenant}\" query filter");
                continue;
            }

            string body = lambda.Body.ToString();
            if (
                !body.Contains("OrganizationId", StringComparison.Ordinal)
                || !body.Contains("CurrentOrganizationId", StringComparison.Ordinal)
            )
                violations.Add(
                    $"{entity.ClrType.Name} tenant filter does not compare OrganizationId with the current tenant: {body}"
                );
        }

        Assert.True(violations.Count == 0, Describe(violations));
    }

    /// <summary>Rule 5, as SQL: a plain query on a tenant table is restricted to the current organization.</summary>
    [Fact]
    [Trait("Rule", "D12")]
    public void TenantQueries_AreRestrictedToTheCurrentOrganizationInSql()
    {
        using BaseDbContext context = new(
            new DbContextOptionsBuilder<BaseDbContext>().UseNpgsql("Host=localhost;Database=secorcard_design_time").Options,
            new FixedTenant(Guid.CreateVersion7())
        );

        string customers = context.Customers.ToQueryString();
        string users = context.Users.ToQueryString();

        Assert.Contains("\"OrganizationId\" = @", customers, StringComparison.Ordinal);
        Assert.Contains("\"OrganizationId\" = @", users, StringComparison.Ordinal);
    }

    /// <summary>Without a tenant (anonymous request, background code) tenant tables return nothing: fail closed.</summary>
    [Fact]
    [Trait("Rule", "D12")]
    public void TenantQueries_WithoutTenant_ReturnNothing()
    {
        using BaseDbContext context = new DesignTimeDbContextFactory().CreateDbContext([]);

        Assert.Contains("WHERE FALSE", context.Customers.ToQueryString(), StringComparison.Ordinal);
        Assert.Contains("WHERE FALSE", context.Users.ToQueryString(), StringComparison.Ordinal);
    }

    private sealed record FixedTenant(Guid? OrganizationId) : Application.Services.Tenancy.ICurrentTenant
    {
        public Guid? UserId => null;
    }

    /// <summary>Rule 6: filter-skipping EF calls only in Persistence types marked [TenantFilterBypass("reason")].</summary>
    [Fact]
    [Trait("Rule", "D12")]
    public void FilterBypass_OnlyInMarkedPersistenceTypes()
    {
        List<string> violations = [];
        HashSet<Type> callers = [];
        foreach (Assembly assembly in All)
        {
            foreach ((ArchUnitNET.Domain.IType origin, _, ArchUnitNET.Domain.IMember target) in CallsFrom(assembly))
            {
                if (!_filterBypassingMethods.Contains(methodName(target)))
                    continue;
                if (!IsInNamespace(target.DeclaringType, "Microsoft.EntityFrameworkCore"))
                    continue;

                Type? owner = OutermostReflectionType(origin, assembly);
                if (owner is not null)
                    callers.Add(owner);
                TenantFilterBypassAttribute? marker = owner?.GetCustomAttribute<TenantFilterBypassAttribute>();
                if (assembly != PersistenceAssembly || marker is null || string.IsNullOrWhiteSpace(marker.Reason))
                    violations.Add($"{origin.FullName} calls {target.FullName} without [TenantFilterBypass] in Persistence");
            }
        }

        // Not vacuous: the known, marked bypass is detected.
        Assert.Contains(typeof(Persistence.Repositories.UserRepository), callers);
        Assert.True(violations.Count == 0, Describe(violations));
    }

    /// <summary>R8 / docs/security.md: the organization is never taken from a request body.</summary>
    [Fact]
    [Trait("Rule", "D12")]
    public void RequestModels_HaveNoOrganizationId()
    {
        Type[] requestTypes = ApplicationAssembly
            .GetTypes()
            .Where(t => t.GetInterfaces().Any(i => i == typeof(IBaseRequest)))
            .Concat(WebApiAssembly.GetTypes().Where(t => t.Namespace == "WebAPI.Controllers.Requests"))
            .ToArray();
        Assert.NotEmpty(requestTypes);

        string[] violations = requestTypes
            .SelectMany(t => t.GetProperties().Select(p => (t, p)))
            .Where(x => x.p.Name.Contains("OrganizationId", StringComparison.OrdinalIgnoreCase))
            .Select(x => $"{x.t.FullName}.{x.p.Name}")
            .ToArray();
        Assert.True(violations.Length == 0, Describe(violations));
    }

    private static string methodName(ArchUnitNET.Domain.IMember member)
    {
        string name = member.Name;
        int parenthesis = name.IndexOf('(', StringComparison.Ordinal);
        name = parenthesis >= 0 ? name[..parenthesis] : name;
        int generic = name.IndexOf('<', StringComparison.Ordinal);
        return generic > 0 ? name[..generic] : name;
    }
}
