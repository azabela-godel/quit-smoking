using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using QuitSmoking.Contracts.Auth;
using QuitSmoking.Contracts.CollectionWindows;
using QuitSmoking.Contracts.Common;
using QuitSmoking.Infrastructure.Persistence;

namespace QuitSmoking.IntegrationTests.CollectionWindows;

public sealed class CollectionWindowEndpointTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory factory;

    public CollectionWindowEndpointTests(CustomWebApplicationFactory factory)
    {
        this.factory = factory;
    }

    [Fact]
    public async Task CreateCollectionWindow_WithValidRequest_ReturnsCreatedAndPersists()
    {
        // Arrange
        var client = factory.CreateClient();
        var (userId, accessToken) = await CreateUserAndGetTokenAsync(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

        var startDate = new DateOnly(2025, 1, 1);
        var endDate = new DateOnly(2025, 1, 31);
        var request = new CreateCollectionWindowRequest(startDate, endDate);

        // Act
        var response = await client.PostAsJsonAsync("/api/v1/collection-windows", request);

        // Assert
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var payload = await response.Content.ReadFromJsonAsync<CreateCollectionWindowResponse>();
        Assert.NotNull(payload);
        Assert.NotEqual(Guid.Empty, payload!.Id);
        Assert.Equal(userId, payload.UserId);
        Assert.Equal(startDate, payload.StartDate);
        Assert.Equal(endDate, payload.EndDate);

        using var scope = factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<QuitSmokingDbContext>();
        var windowInDb = await dbContext.CollectionWindows.FindAsync(payload.Id);

        Assert.NotNull(windowInDb);
        Assert.Equal(userId, windowInDb!.UserId);
        Assert.Equal(startDate, windowInDb.StartDate);
        Assert.Equal(endDate, windowInDb.EndDate);
    }

    [Fact]
    public async Task CreateCollectionWindow_WithEndDateBeforeStartDate_ReturnsBadRequest()
    {
        // Arrange
        var client = factory.CreateClient();
        var (_, accessToken) = await CreateUserAndGetTokenAsync(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

        var startDate = new DateOnly(2025, 1, 31);
        var endDate = new DateOnly(2025, 1, 1);
        var request = new CreateCollectionWindowRequest(startDate, endDate);

        // Act
        var response = await client.PostAsJsonAsync("/api/v1/collection-windows", request);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var errorResponse = await response.Content.ReadFromJsonAsync<ErrorResponse>();
        Assert.NotNull(errorResponse);
        Assert.Contains("End date cannot be before start date", errorResponse!.Message);
    }

    [Fact]
    public async Task CreateCollectionWindow_WithoutAuthentication_ReturnsUnauthorized()
    {
        // Arrange
        var client = factory.CreateClient();
        var request = new CreateCollectionWindowRequest(new DateOnly(2025, 1, 1), new DateOnly(2025, 1, 31));

        // Act
        var response = await client.PostAsJsonAsync("/api/v1/collection-windows", request);

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task GetCurrent_WithExistingWindow_ReturnsOkWithWindow()
    {
        // Arrange
        var client = factory.CreateClient();
        var (userId, accessToken) = await CreateUserAndGetTokenAsync(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

        var startDate = new DateOnly(2025, 1, 1);
        var endDate = new DateOnly(2025, 1, 31);
        var createRequest = new CreateCollectionWindowRequest(startDate, endDate);
        var createResponse = await client.PostAsJsonAsync("/api/v1/collection-windows", createRequest);
        var createdWindow = await createResponse.Content.ReadFromJsonAsync<CreateCollectionWindowResponse>();

        // Act
        var response = await client.GetAsync("/api/v1/collection-windows/current");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var payload = await response.Content.ReadFromJsonAsync<CollectionWindowResponse>();
        Assert.NotNull(payload);
        Assert.Equal(createdWindow!.Id, payload!.Id);
        Assert.Equal(userId, payload.UserId);
        Assert.Equal(startDate, payload.StartDate);
        Assert.Equal(endDate, payload.EndDate);
    }

    [Fact]
    public async Task GetCurrent_WithNoWindow_ReturnsNotFound()
    {
        // Arrange
        var client = factory.CreateClient();
        var (_, accessToken) = await CreateUserAndGetTokenAsync(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

        // Act
        var response = await client.GetAsync("/api/v1/collection-windows/current");

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task GetCurrent_WithoutAuthentication_ReturnsUnauthorized()
    {
        // Arrange
        var client = factory.CreateClient();

        // Act
        var response = await client.GetAsync("/api/v1/collection-windows/current");

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task GetCurrent_WithMultipleWindows_ReturnsMostRecent()
    {
        // Arrange
        var client = factory.CreateClient();
        var (userId, accessToken) = await CreateUserAndGetTokenAsync(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

        // Create first window
        var firstRequest = new CreateCollectionWindowRequest(new DateOnly(2025, 1, 1), new DateOnly(2025, 1, 31));
        await client.PostAsJsonAsync("/api/v1/collection-windows", firstRequest);
        
        // Small delay to ensure different CreatedAtUtc
        await Task.Delay(10);
        
        // Create second window
        var secondRequest = new CreateCollectionWindowRequest(new DateOnly(2025, 2, 1), new DateOnly(2025, 2, 28));
        var secondResponse = await client.PostAsJsonAsync("/api/v1/collection-windows", secondRequest);
        var secondWindow = await secondResponse.Content.ReadFromJsonAsync<CreateCollectionWindowResponse>();

        // Act
        var response = await client.GetAsync("/api/v1/collection-windows/current");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var payload = await response.Content.ReadFromJsonAsync<CollectionWindowResponse>();
        Assert.NotNull(payload);
        Assert.Equal(secondWindow!.Id, payload!.Id);
        Assert.Equal(new DateOnly(2025, 2, 1), payload.StartDate);
        Assert.Equal(new DateOnly(2025, 2, 28), payload.EndDate);
    }

    private async Task<(Guid UserId, string AccessToken)> CreateUserAndGetTokenAsync(HttpClient client)
    {
        var email = $"test.{Guid.NewGuid()}@example.com";
        var registerRequest = new RegisterUserRequest
        {
            Email = email,
            Password = "StrongPass1!",
            TimeZone = "UTC"
        };

        var registerResponse = await client.PostAsJsonAsync("/api/v1/auth/register", registerRequest);
        var registerPayload = await registerResponse.Content.ReadFromJsonAsync<RegisterUserResponse>();

        var loginRequest = new LoginRequest
        {
            Email = email,
            Password = "StrongPass1!"
        };

        var loginResponse = await client.PostAsJsonAsync("/api/v1/auth/login", loginRequest);
        var loginPayload = await loginResponse.Content.ReadFromJsonAsync<LoginResponse>();

        return (registerPayload!.UserId, loginPayload!.AccessToken);
    }
}
