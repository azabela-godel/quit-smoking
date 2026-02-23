using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using QuitSmoking.Contracts.Auth;
using QuitSmoking.Infrastructure.Persistence;

namespace QuitSmoking.IntegrationTests.Relapses;

public sealed class LogRelapseEndpointTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory factory;

    public LogRelapseEndpointTests(CustomWebApplicationFactory factory)
    {
        this.factory = factory;
    }

    [Fact]
    public async Task LogRelapse_WhenRequestIsValid_ReturnsCreatedAndPersistsRelapse()
    {
        var client = factory.CreateClient();
        var (userId, accessToken) = await CreateUserAndGetTokenAsync(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

        var relapseTimeUtc = DateTime.UtcNow.AddHours(-2);
        var request = new
        {
            RelapseTimeUtc = relapseTimeUtc,
            Note = "Stressful day at work triggered this relapse"
        };

        var response = await client.PostAsJsonAsync("/api/v1/relapses", request);
        
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var payload = await response.Content.ReadFromJsonAsync<LogRelapseResponse>();
        Assert.NotNull(payload);
        Assert.NotEqual(Guid.Empty, payload!.Id);
        Assert.Equal(relapseTimeUtc, payload.RelapseTimeUtc);
        Assert.Equal("Stressful day at work triggered this relapse", payload.Note);
        Assert.NotNull(payload.GuidanceMessage);
        Assert.Contains("learning opportunity", payload.GuidanceMessage);

        using var scope = factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<QuitSmokingDbContext>();
        var relapseInDb = await dbContext.RelapseEvents.FindAsync(payload.Id);

        Assert.NotNull(relapseInDb);
        Assert.Equal(userId, relapseInDb!.UserId);
        Assert.Equal(relapseTimeUtc, relapseInDb.RelapseTimeUtc);
        Assert.Equal("Stressful day at work triggered this relapse", relapseInDb.Note);
    }

    [Fact]
    public async Task LogRelapse_WhenRelapseTimeIsNull_DefaultsToNow()
    {
        var client = factory.CreateClient();
        var (userId, accessToken) = await CreateUserAndGetTokenAsync(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

        var before = DateTime.UtcNow;
        var request = new
        {
            RelapseTimeUtc = (DateTime?)null,
            Note = "Just happened"
        };

        var response = await client.PostAsJsonAsync("/api/v1/relapses", request);

        var after = DateTime.UtcNow;
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var payload = await response.Content.ReadFromJsonAsync<LogRelapseResponse>();
        Assert.NotNull(payload);
        Assert.True(payload!.RelapseTimeUtc >= before);
        Assert.True(payload.RelapseTimeUtc <= after);
    }

    [Fact]
    public async Task LogRelapse_WhenNoteIsNull_AcceptsRequest()
    {
        var client = factory.CreateClient();
        var (userId, accessToken) = await CreateUserAndGetTokenAsync(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

        var request = new
        {
            RelapseTimeUtc = DateTime.UtcNow,
            Note = (string?)null
        };

        var response = await client.PostAsJsonAsync("/api/v1/relapses", request);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var payload = await response.Content.ReadFromJsonAsync<LogRelapseResponse>();
        Assert.NotNull(payload);
        Assert.Null(payload!.Note);
    }

    [Fact]
    public async Task LogRelapse_WhenNoteExceedsMaxLength_ReturnsBadRequest()
    {
        var client = factory.CreateClient();
        var (userId, accessToken) = await CreateUserAndGetTokenAsync(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

        var longNote = new string('x', 1001); // Exceeds 1000 character limit
        var request = new
        {
            RelapseTimeUtc = DateTime.UtcNow,
            Note = longNote
        };

        var response = await client.PostAsJsonAsync("/api/v1/relapses", request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task LogRelapse_WhenNotAuthenticated_ReturnsUnauthorized()
    {
        var client = factory.CreateClient();
        var request = new
        {
            RelapseTimeUtc = DateTime.UtcNow,
            Note = "Test note"
        };

        var response = await client.PostAsJsonAsync("/api/v1/relapses", request);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task LogRelapse_DoesNotEraseProgressHistory()
    {
        var client = factory.CreateClient();
        var (userId, accessToken) = await CreateUserAndGetTokenAsync(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

        // Log a smoking event first
        var smokingEventRequest = new
        {
            EventTimeUtc = DateTime.UtcNow.AddDays(-1),
            Count = 5
        };
        var smokingEventResponse = await client.PostAsJsonAsync("/api/v1/smoking-events", smokingEventRequest);
        Assert.Equal(HttpStatusCode.Created, smokingEventResponse.StatusCode);

        // Now log a relapse
        var relapseRequest = new
        {
            RelapseTimeUtc = DateTime.UtcNow,
            Note = "Had a relapse"
        };
        var relapseResponse = await client.PostAsJsonAsync("/api/v1/relapses", relapseRequest);
        Assert.Equal(HttpStatusCode.Created, relapseResponse.StatusCode);

        // Verify that the smoking event is still there
        using var scope = factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<QuitSmokingDbContext>();
        var smokingEvents = dbContext.SmokingEvents.Where(e => e.UserId == userId).ToList();
        var relapseEvents = dbContext.RelapseEvents.Where(r => r.UserId == userId).ToList();

        Assert.Single(smokingEvents); // Smoking event should still exist
        Assert.Single(relapseEvents); // Relapse event should be logged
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

    private sealed record LogRelapseResponse(
        Guid Id,
        DateTime RelapseTimeUtc,
        string? Note,
        string? GuidanceMessage);
}
