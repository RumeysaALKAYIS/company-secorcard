using Application.Services.Tenancy;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Persistence.Contexts;

/// <summary>
/// Used by <c>dotnet ef</c> (migrations) and by Architecture.Tests to build the EF model without a
/// database or a web host. No connection is opened to build the model.
/// </summary>
public sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<BaseDbContext>
{
    public BaseDbContext CreateDbContext(string[] args)
    {
        DbContextOptions<BaseDbContext> options = new DbContextOptionsBuilder<BaseDbContext>()
            .UseNpgsql("Host=localhost;Database=secorcard_design_time")
            .Options;
        return new BaseDbContext(options, new NoTenant());
    }

    private sealed class NoTenant : ICurrentTenant
    {
        public Guid? OrganizationId => null;
        public Guid? UserId => null;
    }
}
