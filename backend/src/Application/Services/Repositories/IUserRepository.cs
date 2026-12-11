using Domain.Entities;
using NArchitecture.Core.Persistence.Repositories;

namespace Application.Services.Repositories;

public interface IUserRepository : IAsyncRepository<User, Guid>, IRepository<User, Guid>
{
    /// <summary>Login lookup across organizations (no tenant is known before authentication).</summary>
    Task<User?> GetForAuthenticationByEmailAsync(string normalizedEmail, CancellationToken cancellationToken = default);

    /// <summary>Refresh lookup across organizations (the refresh request carries no access token).</summary>
    Task<User?> GetForAuthenticationByIdAsync(Guid userId, CancellationToken cancellationToken = default);
}
