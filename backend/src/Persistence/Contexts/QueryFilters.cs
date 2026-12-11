namespace Persistence.Contexts;

/// <summary>Names of the EF Core named query filters, so one can be ignored without the other.</summary>
public static class QueryFilters
{
    /// <summary>Organization isolation (D12). Applied to every <c>ITenantEntity</c>.</summary>
    public const string Tenant = "Tenant";

    /// <summary>nArchitecture soft delete (<c>DeletedDate</c>).</summary>
    public const string SoftDelete = "SoftDelete";
}
