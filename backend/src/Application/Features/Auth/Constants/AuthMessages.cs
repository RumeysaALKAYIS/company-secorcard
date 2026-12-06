namespace Application.Features.Auth.Constants;

public static class AuthMessages
{
    public const string SectionName = "Auth";

    /// <summary>Same message for unknown email and wrong password (R2, AC-2).</summary>
    public const string InvalidCredentials = "InvalidCredentials";

    public const string LoginLocked = "LoginLocked";

    /// <summary>Refresh token missing, unknown, expired, revoked or reused (R4).</summary>
    public const string SessionExpired = "SessionExpired";
}
