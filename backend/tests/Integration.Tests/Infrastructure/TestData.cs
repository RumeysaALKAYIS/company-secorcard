using Application.Services.Security;
using Domain.Entities;
using Microsoft.Extensions.DependencyInjection;
using Persistence.Contexts;

namespace Integration.Tests.Infrastructure;

public sealed record TestOrganization(Guid Id, string Name);

public sealed record TestUser(Guid Id, Guid OrganizationId, string Email, string Password, string FullName, UserRole Role);

/// <summary>Creates each test's own organizations and users directly in the database (no shared fixtures rows).</summary>
public static class TestData
{
    public const string DefaultPassword = "Test-Parola-2026!";

    public static string UniqueEmail(string prefix = "user") => $"{prefix}-{Guid.NewGuid():N}@test.local";

    public static async Task<TestOrganization> CreateOrganizationAsync(this ApiFactory factory, string? name = null)
    {
        using IServiceScope scope = factory.Services.CreateScope();
        BaseDbContext context = scope.ServiceProvider.GetRequiredService<BaseDbContext>();
        TimeProvider clock = scope.ServiceProvider.GetRequiredService<TimeProvider>();

        Organization organization = new()
        {
            Id = Guid.CreateVersion7(clock.GetUtcNow()),
            Name = name ?? $"Kurum {Guid.NewGuid():N}"[..20],
            CreatedDate = clock.GetUtcNow().UtcDateTime,
        };
        context.Organizations.Add(organization);
        await context.SaveChangesAsync();
        return new TestOrganization(organization.Id, organization.Name);
    }

    public static async Task<TestUser> CreateUserAsync(
        this ApiFactory factory,
        TestOrganization organization,
        UserRole role = UserRole.Owner,
        string? email = null,
        string password = DefaultPassword,
        string fullName = "Test Kullanıcı"
    )
    {
        using IServiceScope scope = factory.Services.CreateScope();
        BaseDbContext context = scope.ServiceProvider.GetRequiredService<BaseDbContext>();
        IPasswordService passwords = scope.ServiceProvider.GetRequiredService<IPasswordService>();
        TimeProvider clock = scope.ServiceProvider.GetRequiredService<TimeProvider>();

        email ??= UniqueEmail(role.ToString().ToLowerInvariant());
        User user = new()
        {
            Id = Guid.CreateVersion7(clock.GetUtcNow()),
            OrganizationId = organization.Id,
            Email = email,
            NormalizedEmail = User.NormalizeEmail(email),
            FullName = fullName,
            Role = role,
            CreatedDate = clock.GetUtcNow().UtcDateTime,
        };
        user.HashedPassword = passwords.Hash(user, password);
        context.Users.Add(user);
        await context.SaveChangesAsync();
        return new TestUser(user.Id, organization.Id, email, password, fullName, role);
    }

    /// <summary>A new organization with one user of <paramref name="role"/>.</summary>
    public static async Task<TestUser> CreateOrganizationWithUserAsync(this ApiFactory factory, UserRole role = UserRole.Owner)
    {
        TestOrganization organization = await factory.CreateOrganizationAsync();
        return await factory.CreateUserAsync(organization, role);
    }
}
