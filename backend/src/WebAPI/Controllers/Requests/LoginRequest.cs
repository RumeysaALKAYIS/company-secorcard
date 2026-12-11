namespace WebAPI.Controllers.Requests;

/// <summary>Login body. The server adds everything else (IP address); nothing else is read from the body.</summary>
public sealed record LoginRequest(string Email, string Password, string? AuthenticatorCode = null);
