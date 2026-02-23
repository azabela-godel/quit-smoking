using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using QuitSmoking.Contracts.Auth;
using QuitSmoking.Contracts.Common;
using QuitSmoking.Contracts.SmokingEvents;
using QuitSmoking.Infrastructure.Persistence;

namespace QuitSmoking.IntegrationTests.SmokingEvents;

public sealed class UpdateDeleteSmokingEventEndpointTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory factory;

    public UpdateDeleteSmokingEventEndpointTests(CustomWebApplicationFactory factory)
    {
        this.factory = factory;
    }

    // ===== UPDATE TESTS =====

    [Fact]
    public async Task UpdateEvent_WhenOwnerUpdatesValidEvent_ReturnsOk()
    {
        var client = factory.CreateClient();
        var (userId, accessToken) = await CreateUserAndGetTokenAsync(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

        // Create an event first
        var createRequest = new LogSmokingEventRequest(DateTime.UtcNow.AddHours(-2), 5);
        var createResponse = await client.PostAsJsonAsync("/api/v1/smoking-events", createRequest);
        var createdEvent = await createResponse.Content.ReadFromJsonAsync<LogSmokingEventResponse>();

        // Update the event
        var updateRequest = new UpdateSmokingEventRequest(DateTime.UtcNow.AddHours(-1), 3);
        var updateResponse = await client.PutAsJsonAsync($"/api/v1/smoking-events/{createdEvent!.Id}", updateRequest);

        Assert.Equal(HttpStatusCode.OK, updateResponse.StatusCode);

        // Verify the event was updated in the database
        using var scope = factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<QuitSmokingDbContext>();
        var eventInDb = await dbContext.SmokingEvents.FindAsync(createdEvent.Id);

        Assert.NotNull(eventInDb);
        Assert.Equal(3, eventInDb!.Count);
        Assert.Equal(updateRequest.EventTimeUtc, eventInDb.EventTimeUtc);
    }

    [Fact]
    public async Task UpdateEvent_WhenUpdatingWithInvalidCount_ReturnsBadRequest()
    {
        var client = factory.CreateClient();
        var (userId, accessToken) = await CreateUserAndGetTokenAsync(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

        // Create an event first
        var createRequest = new LogSmokingEventRequest(DateTime.UtcNow.AddHours(-2), 5);
        var createResponse = await client.PostAsJsonAsync("/api/v1/smoking-events", createRequest);
        var createdEvent = await createResponse.Content.ReadFromJsonAsync<LogSmokingEventResponse>();

        // Try to update with invalid count
        var updateRequest = new UpdateSmokingEventRequest(DateTime.UtcNow.AddHours(-1), 0);
        var updateResponse = await client.PutAsJsonAsync($"/api/v1/smoking-events/{createdEvent!.Id}", updateRequest);

        Assert.Equal(HttpStatusCode.BadRequest, updateResponse.StatusCode);

        var error = await updateResponse.Content.ReadFromJsonAsync<ErrorResponse>();
        Assert.NotNull(error);
        Assert.Contains("greater than zero", error!.Message);
    }

    [Fact]
    public async Task UpdateEvent_WhenUpdatingNonExistentEvent_ReturnsNotFound()
    {
        var client = factory.CreateClient();
        var (userId, accessToken) = await CreateUserAndGetTokenAsync(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

        var nonExistentId = Guid.NewGuid();
        var updateRequest = new UpdateSmokingEventRequest(DateTime.UtcNow, 5);
        var updateResponse = await client.PutAsJsonAsync($"/api/v1/smoking-events/{nonExistentId}", updateRequest);

        Assert.Equal(HttpStatusCode.NotFound, updateResponse.StatusCode);
    }

    [Fact]
    public async Task UpdateEvent_WhenUpdatingAnotherUsersEvent_ReturnsNotFound()
    {
        var client = factory.CreateClient();
        
        // Create first user and their event
        var (user1Id, accessToken1) = await CreateUserAndGetTokenAsync(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken1);
        
        var createRequest = new LogSmokingEventRequest(DateTime.UtcNow.AddHours(-2), 5);
        var createResponse = await client.PostAsJsonAsync("/api/v1/smoking-events", createRequest);
        var createdEvent = await createResponse.Content.ReadFromJsonAsync<LogSmokingEventResponse>();

        // Create second user
        var (user2Id, accessToken2) = await CreateUserAndGetTokenAsync(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken2);

        // Try to update first user's event as second user
        var updateRequest = new UpdateSmokingEventRequest(DateTime.UtcNow.AddHours(-1), 3);
        var updateResponse = await client.PutAsJsonAsync($"/api/v1/smoking-events/{createdEvent!.Id}", updateRequest);

        Assert.Equal(HttpStatusCode.NotFound, updateResponse.StatusCode);
    }

    [Fact]
    public async Task UpdateEvent_WhenNotAuthenticated_ReturnsUnauthorized()
    {
        var client = factory.CreateClient();
        var updateRequest = new UpdateSmokingEventRequest(DateTime.UtcNow, 5);
        var updateResponse = await client.PutAsJsonAsync($"/api/v1/smoking-events/{Guid.NewGuid()}", updateRequest);

        Assert.Equal(HttpStatusCode.Unauthorized, updateResponse.StatusCode);
    }

    // ===== DELETE TESTS =====

    [Fact]
    public async Task DeleteEvent_WhenOwnerDeletesEvent_ReturnsNoContent()
    {
        var client = factory.CreateClient();
        var (userId, accessToken) = await CreateUserAndGetTokenAsync(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

        // Create an event first
        var createRequest = new LogSmokingEventRequest(DateTime.UtcNow.AddHours(-2), 5);
        var createResponse = await client.PostAsJsonAsync("/api/v1/smoking-events", createRequest);
        var createdEvent = await createResponse.Content.ReadFromJsonAsync<LogSmokingEventResponse>();

        // Delete the event
        var deleteResponse = await client.DeleteAsync($"/api/v1/smoking-events/{createdEvent!.Id}");

        Assert.Equal(HttpStatusCode.NoContent, deleteResponse.StatusCode);

        // Verify the event was deleted from the database
        using var scope = factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<QuitSmokingDbContext>();
        var eventInDb = await dbContext.SmokingEvents.FindAsync(createdEvent.Id);

        Assert.Null(eventInDb);
    }

    [Fact]
    public async Task DeleteEvent_WhenDeletingNonExistentEvent_ReturnsNotFound()
    {
        var client = factory.CreateClient();
        var (userId, accessToken) = await CreateUserAndGetTokenAsync(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

        var nonExistentId = Guid.NewGuid();
        var deleteResponse = await client.DeleteAsync($"/api/v1/smoking-events/{nonExistentId}");

        Assert.Equal(HttpStatusCode.NotFound, deleteResponse.StatusCode);
    }

    [Fact]
    public async Task DeleteEvent_WhenDeletingAnotherUsersEvent_ReturnsNotFound()
    {
        var client = factory.CreateClient();
        
        // Create first user and their event
        var (user1Id, accessToken1) = await CreateUserAndGetTokenAsync(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken1);
        
        var createRequest = new LogSmokingEventRequest(DateTime.UtcNow.AddHours(-2), 5);
        var createResponse = await client.PostAsJsonAsync("/api/v1/smoking-events", createRequest);
        var createdEvent = await createResponse.Content.ReadFromJsonAsync<LogSmokingEventResponse>();

        // Create second user
        var (user2Id, accessToken2) = await CreateUserAndGetTokenAsync(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken2);

        // Try to delete first user's event as second user
        var deleteResponse = await client.DeleteAsync($"/api/v1/smoking-events/{createdEvent!.Id}");

        Assert.Equal(HttpStatusCode.NotFound, deleteResponse.StatusCode);

        // Verify the event still exists in the database
        using var scope = factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<QuitSmokingDbContext>();
        var eventInDb = await dbContext.SmokingEvents.FindAsync(createdEvent.Id);

        Assert.NotNull(eventInDb);
    }

    [Fact]
    public async Task DeleteEvent_WhenNotAuthenticated_ReturnsUnauthorized()
    {
        var client = factory.CreateClient();
        var deleteResponse = await client.DeleteAsync($"/api/v1/smoking-events/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.Unauthorized, deleteResponse.StatusCode);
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
