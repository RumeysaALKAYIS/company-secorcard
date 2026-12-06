using Domain.Entities;

namespace Application.Features.Me;

/// <summary>Turkish display names of the roles (docs/domain.md personas).</summary>
public static class RoleLabels
{
    public static string For(UserRole role) =>
        role switch
        {
            UserRole.Owner => "Sahip",
            UserRole.Sales => "Satış",
            UserRole.Finance => "Finans",
            UserRole.Viewer => "Görüntüleyici",
            _ => throw new ArgumentOutOfRangeException(nameof(role), role, "Unknown role."),
        };
}
