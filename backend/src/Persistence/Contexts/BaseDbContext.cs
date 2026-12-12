using System.Reflection;
using Application.Services.Tenancy;
using Domain.Entities;
using Domain.Tenancy;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace Persistence.Contexts;

public class BaseDbContext : DbContext
{
    private readonly ICurrentTenant _currentTenant;

    public DbSet<EmailAuthenticator> EmailAuthenticators { get; set; }
    public DbSet<OtpAuthenticator> OtpAuthenticators { get; set; }
    public DbSet<RefreshToken> RefreshTokens { get; set; }
    public DbSet<User> Users { get; set; }
    public DbSet<Organization> Organizations { get; set; }
    public DbSet<LoginAttempt> LoginAttempts { get; set; }
    public DbSet<Customer> Customers { get; set; }
    public DbSet<Target> Targets { get; set; }
    public DbSet<TargetYear> TargetYears { get; set; }
    public DbSet<TargetChange> TargetChanges { get; set; }

    public BaseDbContext(DbContextOptions<BaseDbContext> dbContextOptions, ICurrentTenant currentTenant)
        : base(dbContextOptions)
    {
        _currentTenant = currentTenant;
    }

    /// <summary>
    /// Read by the tenant query filter on every query (EF parameterizes context members), so it is
    /// evaluated per request, never cached in the model. Null (anonymous) matches no tenant row.
    /// </summary>
    internal Guid? CurrentOrganizationId => _currentTenant.OrganizationId;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(Assembly.GetExecutingAssembly());

        MethodInfo applyTenantFilter = typeof(BaseDbContext).GetMethod(
            nameof(applyTenantQueryFilter),
            BindingFlags.Instance | BindingFlags.NonPublic
        )!;
        foreach (Type clrType in modelBuilder.Model.GetEntityTypes().Select(e => e.ClrType).ToList())
            if (typeof(ITenantEntity).IsAssignableFrom(clrType))
                applyTenantFilter.MakeGenericMethod(clrType).Invoke(this, [modelBuilder]);
    }

    private void applyTenantQueryFilter<TEntity>(ModelBuilder modelBuilder)
        where TEntity : class, ITenantEntity
    {
        modelBuilder
            .Entity<TEntity>()
            .HasQueryFilter(QueryFilters.Tenant, entity => entity.OrganizationId == CurrentOrganizationId);
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        guardTenantWrites();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        guardTenantWrites();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    /// <summary>
    /// Defense in depth for D12: a tenant row must carry an organization, may only be written into
    /// the current tenant when one is known, and can never move to another organization.
    /// </summary>
    private void guardTenantWrites()
    {
        // D9, D10: the target history is append-only (the database trigger is the second line).
        foreach (EntityEntry<TargetChange> change in ChangeTracker.Entries<TargetChange>())
            if (change.State is EntityState.Modified or EntityState.Deleted)
                throw new InvalidOperationException("A target history record can never be changed or deleted.");

        Guid? currentOrganizationId = _currentTenant.OrganizationId;
        foreach (EntityEntry<ITenantEntity> entry in ChangeTracker.Entries<ITenantEntity>())
        {
            if (entry.State is EntityState.Added)
            {
                if (entry.Entity.OrganizationId == Guid.Empty)
                    throw new InvalidOperationException("A tenant entity must be assigned to an organization.");
                if (currentOrganizationId is not null && entry.Entity.OrganizationId != currentOrganizationId)
                    throw new InvalidOperationException("A tenant entity cannot be written into another organization.");
            }
            else if (entry.State is EntityState.Modified or EntityState.Deleted)
            {
                // Repository updates mark every property modified (DbContext.Update); compare the values.
                PropertyEntry<ITenantEntity, Guid> organization = entry.Property(e => e.OrganizationId);
                if (organization.IsModified && organization.OriginalValue != organization.CurrentValue)
                    throw new InvalidOperationException("A tenant entity cannot move to another organization.");
                if (currentOrganizationId is not null && entry.Entity.OrganizationId != currentOrganizationId)
                    throw new InvalidOperationException("A tenant entity of another organization cannot be changed.");
            }
        }
    }
}
