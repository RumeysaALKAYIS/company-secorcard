using Application.Services.Security;
using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Persistence.Contexts;
using Persistence.Tenancy;

namespace Persistence.Seed;

/// <summary>
/// R11 / AC-13: demo data for the Development environment only (the host calls it only there).
/// Idempotent: organizations are matched by name, users by normalized email; running it again
/// creates nothing. The demo password comes from configuration (user-secrets), never from the repo.
/// </summary>
[TenantFilterBypass("Seeding runs without a signed-in tenant and must see users of every demo organization.")]
public sealed class DevelopmentSeeder
{
    public const string PasswordKey = "DevelopmentSeed:Password";

    public const string OrganizationAName = "Demo Kurum A";
    public const string OrganizationBName = "Demo Kurum B";

    public static readonly IReadOnlyList<DemoUser> Users =
    [
        new(OrganizationAName, "ayse@demokurum-a.test", "Ayşe Yılmaz", UserRole.Owner),
        new(OrganizationAName, "mehmet@demokurum-a.test", "Mehmet Demir", UserRole.Viewer),
        new(OrganizationBName, "can@demokurum-b.test", "Can Kaya", UserRole.Owner),
    ];

    private readonly BaseDbContext _context;
    private readonly IPasswordService _passwordService;
    private readonly IConfiguration _configuration;
    private readonly TimeProvider _timeProvider;

    public DevelopmentSeeder(
        BaseDbContext context,
        IPasswordService passwordService,
        IConfiguration configuration,
        TimeProvider timeProvider
    )
    {
        _context = context;
        _passwordService = passwordService;
        _configuration = configuration;
        _timeProvider = timeProvider;
    }

    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        string password = _configuration[PasswordKey] is { Length: > 0 } configured
            ? configured
            : throw new InvalidOperationException(
                $"\"{PasswordKey}\" is not configured; set it with dotnet user-secrets (see backend/README.md)."
            );

        foreach (string organizationName in Users.Select(u => u.OrganizationName).Distinct(StringComparer.Ordinal))
        {
            Organization organization = await getOrCreateOrganizationAsync(organizationName, cancellationToken);
            foreach (DemoUser demoUser in Users.Where(u => u.OrganizationName == organizationName))
                await createUserIfMissingAsync(organization, demoUser, password, cancellationToken);
        }

        await _context.SaveChangesAsync(cancellationToken);
    }

    private async Task<Organization> getOrCreateOrganizationAsync(string name, CancellationToken cancellationToken)
    {
        Organization? existing = await _context.Organizations.FirstOrDefaultAsync(o => o.Name == name, cancellationToken);
        if (existing is not null)
            return existing;

        DateTimeOffset now = _timeProvider.GetUtcNow();
        Organization organization = new()
        {
            Id = Guid.CreateVersion7(now),
            Name = name,
            Currency = Organization.DefaultCurrency,
            FiscalYearStartMonth = 1,
            TimeZoneId = Organization.DefaultTimeZoneId,
            CreatedDate = now.UtcDateTime,
        };
        _context.Organizations.Add(organization);
        return organization;
    }

    private async Task createUserIfMissingAsync(
        Organization organization,
        DemoUser demoUser,
        string password,
        CancellationToken cancellationToken
    )
    {
        string normalizedEmail = User.NormalizeEmail(demoUser.Email);
        bool exists = await _context
            .Users.IgnoreQueryFilters([QueryFilters.Tenant])
            .AnyAsync(u => u.NormalizedEmail == normalizedEmail, cancellationToken);
        if (exists)
            return;

        DateTimeOffset now = _timeProvider.GetUtcNow();
        User user = new()
        {
            Id = Guid.CreateVersion7(now),
            OrganizationId = organization.Id,
            Email = demoUser.Email,
            NormalizedEmail = normalizedEmail,
            FullName = demoUser.FullName,
            Role = demoUser.Role,
            CreatedDate = now.UtcDateTime,
        };
        user.HashedPassword = _passwordService.Hash(user, password);
        _context.Users.Add(user);
    }

    public sealed record DemoUser(string OrganizationName, string Email, string FullName, UserRole Role);
}
