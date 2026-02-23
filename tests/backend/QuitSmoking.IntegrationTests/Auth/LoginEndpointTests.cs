using System.Net;
using System.Net.Http.Json;
using QuitSmoking.Contracts.Auth;
using QuitSmoking.Contracts.Common;

namespace QuitSmoking.IntegrationTests.Auth;

public sealed class LoginEndpointTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory factory;

    public LoginEndpointTests(CustomWebApplicationFactory factory)
    {
        this.factory = factory;
    }

    // ─── POST /api/v1/auth/login ─────────────────────────────────────────────

    [Fact]
    public async Task Login_WhenCredentialsAreValid_ReturnsOkWithTokens()
    {
        var client = factory.CreateClient();
        await RegisterUserAsync(client, "loginvalid@example.com", "StrongPass1!");

        var response = await client.PostAsJsonAsync("/api/v1/auth/login", new LoginRequest
        {
            Email = "loginvalid@example.com",
            Password = "StrongPass1!"
        });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var payload = await response.Content.ReadFromJsonAsync<LoginResponse>();
        Assert.NotNull(payload);
        Assert.NotEmpty(payload!.AccessToken);
        Assert.NotEmpty(payload.RefreshToken);
    }

    [Fact]
    public async Task Login_WhenPasswordIsWrong_ReturnsUnauthorized()
    {
        var client = factory.CreateClient();
        await RegisterUserAsync(client, "loginwrong@example.com", "StrongPass1!");

        var response = await client.PostAsJsonAsync("/api/v1/auth/login", new LoginRequest
        {
            Email = "loginwrong@example.com",
            Password = "WrongPassword9!"
        });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);

        var error = await response.Content.ReadFromJsonAsync<ErrorResponse>();
        Assert.NotNull(error);
        Assert.Equal("Invalid email or password.", error!.Message);
    }

    [Fact]
    public async Task Login_WhenUserDoesNotExist_ReturnsUnauthorized()
    {
        var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/v1/auth/login", new LoginRequest
        {
            Email = "ghost@example.com",
            Password = "StrongPass1!"
        });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    // ─── POST /api/v1/auth/refresh ───────────────────────────────────────────

    [Fact]
    public async Task Refresh_WhenTokenIsValid_ReturnsNewTokenPair()
    {
        var client = factory.CreateClient();
        await RegisterUserAsync(client, "refresh1@example.com", "StrongPass1!");

        var loginResponse = await client.PostAsJsonAsync("/api/v1/auth/login", new LoginRequest
        {
            Email = "refresh1@example.com",
            Password = "StrongPass1!"
        });
        var login = await loginResponse.Content.ReadFromJsonAsync<LoginResponse>();

        var response = await client.PostAsJsonAsync("/api/v1/auth/refresh", new RefreshTokenRequest
        {
            RefreshToken = login!.RefreshToken
        });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var payload = await response.Content.ReadFromJsonAsync<RefreshTokenResponse>();
        Assert.NotNull(payload);
        Assert.NotEmpty(payload!.AccessToken);
        Assert.NotEmpty(payload.RefreshToken);
        // New refresh token must differ from the original (rotation)
        Assert.NotEqual(login.RefreshToken, payload.RefreshToken);
    }

    [Fact]
    public async Task Refresh_WhenTokenIsInvalid_ReturnsUnauthorized()
    {
        var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/v1/auth/refresh", new RefreshTokenRequest
        {
            RefreshToken = "completely-invalid-token-value"
        });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Refresh_WhenTokenIsUsedTwice_SecondAttemptReturnsUnauthorized()
    {
        var client = factory.CreateClient();
        await RegisterUserAsync(client, "refresh2@example.com", "StrongPass1!");

        var loginResponse = await client.PostAsJsonAsync("/api/v1/auth/login", new LoginRequest
        {
            Email = "refresh2@example.com",
            Password = "StrongPass1!"
        });
        var login = await loginResponse.Content.ReadFromJsonAsync<LoginResponse>();

        // First use — valid
        var firstRefresh = await client.PostAsJsonAsync("/api/v1/auth/refresh", new RefreshTokenRequest
        {
            RefreshToken = login!.RefreshToken
        });
        Assert.Equal(HttpStatusCode.OK, firstRefresh.StatusCode);

        // Second use of the same token — revoked, must fail
        var secondRefresh = await client.PostAsJsonAsync("/api/v1/auth/refresh", new RefreshTokenRequest
        {
            RefreshToken = login.RefreshToken
        });
        Assert.Equal(HttpStatusCode.Unauthorized, secondRefresh.StatusCode);
    }

    // ─── Helper ──────────────────────────────────────────────────────────────

    private static async Task RegisterUserAsync(HttpClient client, string email, string password)
    {
        var response = await client.PostAsJsonAsync("/api/v1/auth/register", new RegisterUserRequest
        {
            Email = email,
            Password = password,
            TimeZone = "UTC"
        });
        response.EnsureSuccessStatusCode();
    }
}
