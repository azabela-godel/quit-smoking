using System.Net.Http.Json;
using QuitSmoking.Web.Auth;

namespace QuitSmoking.Web.Services;

/// <summary>
/// Calls the QuitSmoking backend auth endpoints, persists tokens, and notifies
/// the <see cref="CustomAuthStateProvider"/> of state changes.
/// </summary>
public sealed class AuthService : IAuthService
{
    private readonly HttpClient httpClient;
    private readonly TokenStorageService tokenStorage;
    private readonly CustomAuthStateProvider authStateProvider;

    public AuthService(
        HttpClient httpClient,
        TokenStorageService tokenStorage,
        CustomAuthStateProvider authStateProvider)
    {
        this.httpClient = httpClient;
        this.tokenStorage = tokenStorage;
        this.authStateProvider = authStateProvider;
    }

    public async Task<AuthResult> RegisterAsync(string email, string password, string? timeZone = null)
    {
        var response = await httpClient.PostAsJsonAsync("api/v1/auth/register", new
        {
            email,
            password,
            timeZone = timeZone ?? TimeZoneInfo.Local.Id
        });

        if (response.IsSuccessStatusCode)
            return new AuthResult(true);

        return new AuthResult(false, await ReadErrorAsync(response));
    }

    public async Task<AuthResult> LoginAsync(string email, string password)
    {
        var response = await httpClient.PostAsJsonAsync("api/v1/auth/login", new { email, password });

        if (!response.IsSuccessStatusCode)
            return new AuthResult(false, await ReadErrorAsync(response));

        var payload = await response.Content.ReadFromJsonAsync<TokenPayload>();
        if (payload is null)
            return new AuthResult(false, "Unexpected response from server.");

        await tokenStorage.SaveTokensAsync(payload.AccessToken, payload.RefreshToken);
        authStateProvider.NotifyStateChanged();
        return new AuthResult(true);
    }

    public async Task<AuthResult> RefreshAsync()
    {
        var refreshToken = await tokenStorage.GetRefreshTokenAsync();
        if (string.IsNullOrWhiteSpace(refreshToken))
            return new AuthResult(false, "No refresh token stored.");

        var response = await httpClient.PostAsJsonAsync(
            "api/v1/auth/refresh",
            new { refreshToken });

        if (!response.IsSuccessStatusCode)
        {
            await LogoutAsync();
            return new AuthResult(false, "Session expired. Please log in again.");
        }

        var payload = await response.Content.ReadFromJsonAsync<TokenPayload>();
        if (payload is null)
            return new AuthResult(false, "Unexpected response from server.");

        await tokenStorage.SaveTokensAsync(payload.AccessToken, payload.RefreshToken);
        authStateProvider.NotifyStateChanged();
        return new AuthResult(true);
    }

    public async Task LogoutAsync()
    {
        await tokenStorage.ClearTokensAsync();
        authStateProvider.NotifyStateChanged();
    }

    // ─── Helpers ─────────────────────────────────────────────────────────────

    private static async Task<string> ReadErrorAsync(HttpResponseMessage response)
    {
        try
        {
            var envelope = await response.Content.ReadFromJsonAsync<ErrorEnvelope>();
            return envelope?.Message ?? response.ReasonPhrase ?? "Request failed.";
        }
        catch
        {
            return response.ReasonPhrase ?? "Request failed.";
        }
    }

    private sealed record TokenPayload(string AccessToken, string RefreshToken);
    private sealed record ErrorEnvelope(string Message);
}
