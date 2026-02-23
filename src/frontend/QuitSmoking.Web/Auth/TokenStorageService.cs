using Blazored.LocalStorage;

namespace QuitSmoking.Web.Auth;

/// <summary>
/// Persists access and refresh tokens to localStorage so they survive page reloads.
/// </summary>
public sealed class TokenStorageService
{
    private const string AccessTokenKey = "auth_access_token";
    private const string RefreshTokenKey = "auth_refresh_token";

    private readonly ILocalStorageService localStorage;

    public TokenStorageService(ILocalStorageService localStorage)
    {
        this.localStorage = localStorage;
    }

    public ValueTask<string?> GetAccessTokenAsync() =>
        localStorage.GetItemAsync<string?>(AccessTokenKey);

    public ValueTask<string?> GetRefreshTokenAsync() =>
        localStorage.GetItemAsync<string?>(RefreshTokenKey);

    public async Task SaveTokensAsync(string accessToken, string refreshToken)
    {
        await localStorage.SetItemAsync(AccessTokenKey, accessToken);
        await localStorage.SetItemAsync(RefreshTokenKey, refreshToken);
    }

    public async Task ClearTokensAsync()
    {
        await localStorage.RemoveItemAsync(AccessTokenKey);
        await localStorage.RemoveItemAsync(RefreshTokenKey);
    }
}
