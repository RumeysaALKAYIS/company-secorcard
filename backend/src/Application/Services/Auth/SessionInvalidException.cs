namespace Application.Services.Auth;

/// <summary>
/// The caller has no usable session: credentials are wrong, the refresh token is unusable, or the
/// access token's user or organization no longer exists. Always HTTP 401 (sign in again) — even
/// when the request carries a valid access token. 403 is reserved for a missing operation claim
/// (nArchitecture's <c>AuthorizationException</c> from the authorization pipeline).
/// </summary>
public sealed class SessionInvalidException : Exception
{
    public SessionInvalidException(string message)
        : base(message) { }
}
