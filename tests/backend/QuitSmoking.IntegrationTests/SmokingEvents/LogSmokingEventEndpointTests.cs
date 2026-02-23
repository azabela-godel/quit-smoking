using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using QuitSmoking.Contracts.Auth;
using QuitSmoking.Contracts.Common;
using QuitSmoking.Contracts.SmokingEvents;
using QuitSmoking.Infrastructure.Persistence;

namespace QuitSmoking.IntegrationTests.SmokingEvents;

public sealed class LogSmokingEventEndpointTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory factory;

    public LogSmokingEventEndpointTests(CustomWebApplicationFactory factory)
    {
        this.factory = factory;
    }

    [Fact]
    public async Task LogEvent_WhenRequestIsValid_ReturnsCreatedAndPersistsEvent()
    {
        var client = factory.CreateClient();
        var (userId, accessToken) = await CreateUserAndGetTokenAsync(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

        var eventTimeUtc = DateTime.UtcNow.AddHours(-1);
        var request = new LogSmokingEventRequest(eventTimeUtc, 5);

        var response = await client.PostAsJsonAsync("/api/v1/smoking-events", request);
        
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var payload = await response.Content.ReadFromJsonAsync<LogSmokingEventResponse>();
        Assert.NotNull(payload);
        Assert.NotEqual(Guid.Empty, payload!.Id);
        Assert.Equal(eventTimeUtc, payload.EventTimeUtc);
        Assert.Equal(5, payload.Count);

        using var scope = factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<QuitSmokingDbContext>();
        var eventInDb = await dbContext.SmokingEvents.FindAsync(payload.Id);

        Assert.NotNull(eventInDb);
        Assert.Equal(5, eventInDb!.Count);
        Assert.Equal(eventTimeUtc, eventInDb.EventTimeUtc);
    }

    [Fact]
    public async Task LogEvent_WhenEventTimeIsNull_DefaultsToNow()
    {
        var client = factory.CreateClient();
        var (userId, accessToken) = await CreateUserAndGetTokenAsync(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

        var before = DateTime.UtcNow;
        var request = new LogSmokingEventRequest(null, 3);

        var response = await client.PostAsJsonAsync("/api/v1/smoking-events", request);

        var after = DateTime.UtcNow;
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var payload = await response.Content.ReadFromJsonAsync<LogSmokingEventResponse>();
        Assert.NotNull(payload);
        Assert.True(payload!.EventTimeUtc >= before);
        Assert.True(payload.EventTimeUtc <= after);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(-10)]
    public async Task LogEvent_WhenCountIsInvalid_ReturnsBadRequest(int invalidCount)
    {
        var client = factory.CreateClient();
        var (userId, accessToken) = await CreateUserAndGetTokenAsync(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

        var request = new LogSmokingEventRequest(DateTime.UtcNow, invalidCount);

        var response = await client.PostAsJsonAsync("/api/v1/smoking-events", request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var error = await response.Content.ReadFromJsonAsync<ErrorResponse>();
        Assert.NotNull(error);
        Assert.Contains("greater than zero", error!.Message);
    }

    [Fact]
    public async Task LogEvent_WhenNotAuthenticated_ReturnsUnauthorized()
    {
        var client = factory.CreateClient();
        var request = new LogSmokingEventRequest(DateTime.UtcNow, 3);

        var response = await client.PostAsJsonAsync("/api/v1/smoking-events", request);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    private async Task<(Guid userId, string accessToken)> CreateUserAndGetTokenAsync(HttpClient client)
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
