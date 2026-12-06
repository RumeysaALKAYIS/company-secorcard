using Domain.Tenancy;
using NArchitecture.Core.Persistence.Repositories;

namespace Domain.Entities;

/// <summary>A light customer card: title, contact, tags. Anchor for quotes and jobs; not a CRM record.</summary>
public class Customer : Entity<Guid>, ITenantEntity
{
    public Guid OrganizationId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Contact { get; set; }
    public List<string> Tags { get; set; } = [];
}
