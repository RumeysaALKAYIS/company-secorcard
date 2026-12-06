using Application.Services.Repositories;
using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Persistence.Contexts;
using Persistence.Tenancy;

namespace Persistence.Repositories;

[TenantFilterBypass(
    "Authentication (login, token refresh) must find a user before any tenant is known; "
        + "only the tenant filter is ignored, soft delete still applies."
)]
public class UserRepository : GuidRepositoryBase<User>, IUserRepository
{
    public UserRepository(BaseDbContext context, TimeProvider timeProvider)
        : base(context, timeProvider) { }

    public Task<User?> GetForAuthenticationByEmailAsync(string normalizedEmail, CancellationToken cancellationToken = default) =>
        Context
            .Users.IgnoreQueryFilters([QueryFilters.Tenant])
            .FirstOrDefaultAsync(u => u.NormalizedEmail == normalizedEmail, cancellationToken);

    public Task<User?> GetForAuthenticationByIdAsync(Guid userId, CancellationToken cancellationToken = default) =>
        Context.Users.IgnoreQueryFilters([QueryFilters.Tenant]).FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);
}
