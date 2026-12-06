namespace Persistence.Tenancy;

/// <summary>
/// Marks the only Persistence types allowed to call <c>IgnoreQueryFilters()</c> or raw SQL
/// (<c>FromSql*</c>, <c>ExecuteSql*</c>), which skip the tenant filter (D12, trap T2).
/// The reason is mandatory and reviewed; Architecture.Tests enforce the rule.
/// </summary>
[AttributeUsage(AttributeTargets.Class, AllowMultiple = false, Inherited = false)]
public sealed class TenantFilterBypassAttribute : Attribute
{
    public TenantFilterBypassAttribute(string reason)
    {
        if (string.IsNullOrWhiteSpace(reason))
            throw new ArgumentException("A tenant filter bypass needs a reason.", nameof(reason));
        Reason = reason;
    }

    public string Reason { get; }
}
