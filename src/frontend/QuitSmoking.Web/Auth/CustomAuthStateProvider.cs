using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Components.Authorization;

namespace QuitSmoking.Web.Auth;

/// <summary>
/// Provides authentication state by reading and parsing the stored JWT access token.
/// No external JWT library needed — the payload is just base64-encoded JSON.
/// </summary>
public sealed class CustomAuthStateProvider : AuthenticationStateProvider
{
    private static readonly AuthenticationState Anonymous =
        new(new ClaimsPrincipal(new ClaimsIdentity()));

    private readonly TokenStorageService tokenStorage;

    public CustomAuthStateProvider(TokenStorageService tokenStorage)
    {
        this.tokenStorage = tokenStorage;
    }

    public override async Task<AuthenticationState> GetAuthenticationStateAsync()
    {
        var token = await tokenStorage.GetAccessTokenAsync();
        if (string.IsNullOrWhiteSpace(token))
            return Anonymous;

        var claims = ParseClaimsFromJwt(token);
        if (!claims.Any())
            return Anonymous;

        // Reject if the token is already expired (client-side guard only; server validates independently).
        var expClaim = claims.FirstOrDefault(c => c.Type == "exp");
        if (expClaim is not null && long.TryParse(expClaim.Value, out var exp))
        {
            if (DateTimeOffset.FromUnixTimeSeconds(exp) <= DateTimeOffset.UtcNow)
                return Anonymous;
        }

        var identity = new ClaimsIdentity(claims, "jwt");
        return new AuthenticationState(new ClaimsPrincipal(identity));
    }

    /// <summary>
    /// Call after login, logout, or token refresh to push the updated state to all subscribers.
    /// </summary>
    public void NotifyStateChanged() =>
        NotifyAuthenticationStateChanged(GetAuthenticationStateAsync());

    // ─── JWT parsing ─────────────────────────────────────────────────────────

    private static IEnumerable<Claim> ParseClaimsFromJwt(string jwt)
    {
        try
        {
            var parts = jwt.Split('.');
            if (parts.Length != 3)
                return [];

            var payload = parts[1];
            // Pad base64url to standard base64
            payload = payload
                .Replace('-', '+')
                .Replace('_', '/')
                .PadRight(payload.Length + (4 - payload.Length % 4) % 4, '=');

            var bytes = Convert.FromBase64String(payload);
            var doc = JsonDocument.Parse(bytes);

            return doc.RootElement
                .EnumerateObject()
                .Select(p => new Claim(p.Name, p.Value.ToString()))
                .ToList();
        }
        catch
        {
            return [];
        }
    }
}
