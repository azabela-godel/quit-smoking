using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using QuitSmoking.Contracts.Auth;
using QuitSmoking.Contracts.Common;
using QuitSmoking.Contracts.QuitPlans;
using QuitSmoking.Contracts.SmokingEvents;
using QuitSmoking.Infrastructure.Persistence;

namespace QuitSmoking.IntegrationTests.QuitPlans;

public sealed class QuitPlanEndpointTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory factory;

    public QuitPlanEndpointTests(CustomWebApplicationFactory factory)
    {
        this.factory = factory;
    }

    #region T-E1-08: Plan Generation Tests

    [Fact]
    public async Task GeneratePlan_WithoutAuth_ReturnsUnauthorized()
    {
        // Arrange
        var client = factory.CreateClient();
        var request = new GenerateQuitPlanRequest(
            DateOnly.FromDateTime(DateTime.Today.AddDays(7)),
            DateOnly.FromDateTime(DateTime.Today.AddDays(37)),
            null
        );

        // Act
        var response = await client.PostAsJsonAsync("/api/v1/quit-plans/generate", request);

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task GeneratePlan_WithValidRequest_ReturnsCreatedAndPersistsPlanWithVersion1()
    {
        // Arrange
        var client = factory.CreateClient();
        var (userId, accessToken) = await CreateUserAndGetTokenAsync(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

        // Log some smoking events to provide statistics
        await LogMultipleSmokingEvents(client, userId);

        var startDate = DateOnly.FromDateTime(DateTime.Today.AddDays(7));
        var endDate = DateOnly.FromDateTime(DateTime.Today.AddDays(37));
        var request = new GenerateQuitPlanRequest(startDate, endDate, "Focus on morning cravings");

        // Act
        var response = await client.PostAsJsonAsync("/api/v1/quit-plans/generate", request);

        // Assert
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var payload = await response.Content.ReadFromJsonAsync<GenerateQuitPlanResponse>();
        Assert.NotNull(payload);
        Assert.NotEqual(Guid.Empty, payload!.Id);
        Assert.Equal(1, payload.Version); // First plan should be version 1
        Assert.Equal(startDate, payload.StartDate);
        Assert.Equal(endDate, payload.EndDate);
        Assert.NotEmpty(payload.Title);
        Assert.NotEmpty(payload.Description);
        Assert.Equal("Draft", payload.Status);
        Assert.NotEmpty(payload.Tasks);

        // Verify persistence in database
        using var scope = factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<QuitSmokingDbContext>();
        var planInDb = await dbContext.QuitPlans.FindAsync(payload.Id);

        Assert.NotNull(planInDb);
        Assert.Equal(userId, planInDb!.UserId);
        Assert.Equal(1, planInDb.Version);
        Assert.Equal("Draft", planInDb.Status.ToString());
    }

    [Fact]
    public async Task GeneratePlan_SecondGeneration_CreatesVersion2()
    {
        // Arrange
        var client = factory.CreateClient();
        var (userId, accessToken) = await CreateUserAndGetTokenAsync(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

        await LogMultipleSmokingEvents(client, userId);

        var startDate = DateOnly.FromDateTime(DateTime.Today.AddDays(7));
        var endDate = DateOnly.FromDateTime(DateTime.Today.AddDays(37));
        var request = new GenerateQuitPlanRequest(startDate, endDate, null);

        // Generate first plan
        var response1 = await client.PostAsJsonAsync("/api/v1/quit-plans/generate", request);
        var payload1 = await response1.Content.ReadFromJsonAsync<GenerateQuitPlanResponse>();
        Assert.Equal(1, payload1!.Version);

        // Act - Generate second plan
        var response2 = await client.PostAsJsonAsync("/api/v1/quit-plans/generate", request);

        // Assert
        Assert.Equal(HttpStatusCode.Created, response2.StatusCode);
        var payload2 = await response2.Content.ReadFromJsonAsync<GenerateQuitPlanResponse>();
        Assert.NotNull(payload2);
        Assert.Equal(2, payload2!.Version); // Should increment version
        Assert.NotEqual(payload1.Id, payload2.Id); // Different plan
    }

    [Fact]
    public async Task GeneratePlan_WithPastStartDate_ReturnsBadRequest()
    {
        // Arrange
        var client = factory.CreateClient();
        var (userId, accessToken) = await CreateUserAndGetTokenAsync(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

        var request = new GenerateQuitPlanRequest(
            DateOnly.FromDateTime(DateTime.Today.AddDays(-1)),
            DateOnly.FromDateTime(DateTime.Today.AddDays(30)),
            null
        );

        // Act
        var response = await client.PostAsJsonAsync("/api/v1/quit-plans/generate", request);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var error = await response.Content.ReadFromJsonAsync<ErrorResponse>();
        Assert.NotNull(error);
        Assert.Contains("past", error!.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task GeneratePlan_WithEndDateBeforeStartDate_ReturnsBadRequest()
    {
        // Arrange
        var client = factory.CreateClient();
        var (userId, accessToken) = await CreateUserAndGetTokenAsync(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

        var request = new GenerateQuitPlanRequest(
            DateOnly.FromDateTime(DateTime.Today.AddDays(30)),
            DateOnly.FromDateTime(DateTime.Today.AddDays(20)),
            null
        );

        // Act
        var response = await client.PostAsJsonAsync("/api/v1/quit-plans/generate", request);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    #endregion

    #region T-E2-05: Plan Acceptance Tests

    [Fact]
    public async Task AcceptPlan_WithoutAuth_ReturnsUnauthorized()
    {
        // Arrange
        var client = factory.CreateClient();
        var planId = Guid.NewGuid();

        // Act
        var response = await client.PostAsync($"/api/v1/quit-plans/{planId}/accept", null);

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task AcceptPlan_WithValidPlanId_UpdatesStatusToAcceptedAndSetsAcceptedTime()
    {
        // Arrange
        var client = factory.CreateClient();
        var (userId, accessToken) = await CreateUserAndGetTokenAsync(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

        await LogMultipleSmokingEvents(client, userId);

        // Generate a plan
        var generateRequest = new GenerateQuitPlanRequest(
            DateOnly.FromDateTime(DateTime.Today.AddDays(7)),
            DateOnly.FromDateTime(DateTime.Today.AddDays(37)),
            null
        );
        var generateResponse = await client.PostAsJsonAsync("/api/v1/quit-plans/generate", generateRequest);
        var generatedPlan = await generateResponse.Content.ReadFromJsonAsync<GenerateQuitPlanResponse>();
        
        Assert.Equal("Draft", generatedPlan!.Status);

        // Act - Accept the plan
        var beforeAccept = DateTime.UtcNow;
        var acceptResponse = await client.PostAsync($"/api/v1/quit-plans/{generatedPlan.Id}/accept", null);
        var afterAccept = DateTime.UtcNow;

        // Assert
        Assert.Equal(HttpStatusCode.OK, acceptResponse.StatusCode);
        
        var acceptPayload = await acceptResponse.Content.ReadFromJsonAsync<AcceptPlanResponse>();
        Assert.NotNull(acceptPayload);
        Assert.Equal(generatedPlan.Id, acceptPayload!.Id);
        Assert.Equal("Accepted", acceptPayload.Status);
        Assert.True(acceptPayload.AcceptedAtUtc >= beforeAccept);
        Assert.True(acceptPayload.AcceptedAtUtc <= afterAccept);

        // Verify in database
        using var scope = factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<QuitSmokingDbContext>();
        var planInDb = await dbContext.QuitPlans.FindAsync(generatedPlan.Id);
        
        Assert.NotNull(planInDb);
        Assert.Equal("Accepted", planInDb!.Status.ToString());
        Assert.NotNull(planInDb.AcceptedAtUtc);
    }

    [Fact]
    public async Task AcceptPlan_WithNonExistentPlanId_ReturnsNotFound()
    {
        // Arrange
        var client = factory.CreateClient();
        var (userId, accessToken) = await CreateUserAndGetTokenAsync(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

        var nonExistentPlanId = Guid.NewGuid();

        // Act
        var response = await client.PostAsync($"/api/v1/quit-plans/{nonExistentPlanId}/accept", null);

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task AcceptPlan_WithOtherUsersPlan_ReturnsBadRequest()
    {
        // Arrange
        var client = factory.CreateClient();
        
        // User 1 generates a plan
        var (userId1, accessToken1) = await CreateUserAndGetTokenAsync(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken1);
        await LogMultipleSmokingEvents(client, userId1);
        
        var generateRequest = new GenerateQuitPlanRequest(
            DateOnly.FromDateTime(DateTime.Today.AddDays(7)),
            DateOnly.FromDateTime(DateTime.Today.AddDays(37)),
            null
        );
        var generateResponse = await client.PostAsJsonAsync("/api/v1/quit-plans/generate", generateRequest);
        var generatedPlan = await generateResponse.Content.ReadFromJsonAsync<GenerateQuitPlanResponse>();

        // User 2 tries to accept User 1's plan
        var (userId2, accessToken2) = await CreateUserAndGetTokenAsync(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken2);

        // Act
        var response = await client.PostAsync($"/api/v1/quit-plans/{generatedPlan!.Id}/accept", null);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var error = await response.Content.ReadFromJsonAsync<ErrorResponse>();
        Assert.Contains("permission", error!.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task GetCurrentPlan_AfterAcceptance_ReturnsAcceptedPlan()
    {
        // Arrange
        var client = factory.CreateClient();
        var (userId, accessToken) = await CreateUserAndGetTokenAsync(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        await LogMultipleSmokingEvents(client, userId);

        // Generate and accept a plan
        var generateRequest = new GenerateQuitPlanRequest(
            DateOnly.FromDateTime(DateTime.Today.AddDays(7)),
            DateOnly.FromDateTime(DateTime.Today.AddDays(37)),
            null
        );
        var generateResponse = await client.PostAsJsonAsync("/api/v1/quit-plans/generate", generateRequest);
        var generatedPlan = await generateResponse.Content.ReadFromJsonAsync<GenerateQuitPlanResponse>();
        await client.PostAsync($"/api/v1/quit-plans/{generatedPlan!.Id}/accept", null);

        // Act
        var getCurrentResponse = await client.GetAsync("/api/v1/quit-plans/current");

        // Assert
        Assert.Equal(HttpStatusCode.OK, getCurrentResponse.StatusCode);
        var currentPlan = await getCurrentResponse.Content.ReadFromJsonAsync<QuitPlanResponse>();
        Assert.NotNull(currentPlan);
        Assert.Equal(generatedPlan.Id, currentPlan!.Id);
        Assert.Equal("Accepted", currentPlan.Status);
        Assert.NotNull(currentPlan.AcceptedAtUtc);
    }

    #endregion

    #region T-F1-05: Task Completion Tests

    [Fact]
    public async Task CompleteTask_WithoutAuth_ReturnsUnauthorized()
    {
        // Arrange
        var client = factory.CreateClient();
        var taskId = Guid.NewGuid();

        // Act
        var response = await client.PostAsync($"/api/v1/quit-plans/tasks/{taskId}/complete", null);

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task CompleteTask_WithValidTaskId_MarksTaskAsCompletedAndSetsCompletionTime()
    {
        // Arrange
        var client = factory.CreateClient();
        var (userId, accessToken) = await CreateUserAndGetTokenAsync(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        await LogMultipleSmokingEvents(client, userId);

        // Generate and accept a plan
        var plan = await GenerateAndAcceptPlan(client);
        var taskToComplete = plan.Tasks.First();

        Assert.Equal("Pending", taskToComplete.Status);
        Assert.Null(taskToComplete.CompletedAtUtc);

        // Act
        var beforeComplete = DateTime.UtcNow;
        var response = await client.PostAsync($"/api/v1/quit-plans/tasks/{taskToComplete.Id}/complete", null);
        var afterComplete = DateTime.UtcNow;

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        
        var completePayload = await response.Content.ReadFromJsonAsync<CompleteTaskResponse>();
        Assert.NotNull(completePayload);
        Assert.Equal(taskToComplete.Id, completePayload!.Id);
        Assert.Equal("Completed", completePayload.Status);
        Assert.True(completePayload.CompletedAtUtc >= beforeComplete);
        Assert.True(completePayload.CompletedAtUtc <= afterComplete);

        // Verify in database
        using var scope = factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<QuitSmokingDbContext>();
        var taskInDb = dbContext.QuitPlanTasks.FirstOrDefault(t => t.Id == taskToComplete.Id);
        
        Assert.NotNull(taskInDb);
        Assert.Equal("Completed", taskInDb!.Status.ToString());
        Assert.NotNull(taskInDb.CompletedAtUtc);
    }

    [Fact]
    public async Task CompleteTask_WithNonExistentTaskId_ReturnsNotFound()
    {
        // Arrange
        var client = factory.CreateClient();
        var (userId, accessToken) = await CreateUserAndGetTokenAsync(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

        var nonExistentTaskId = Guid.NewGuid();

        // Act
        var response = await client.PostAsync($"/api/v1/quit-plans/tasks/{nonExistentTaskId}/complete", null);

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task CompleteTask_WithOtherUsersTask_ReturnsNotFound()
    {
        // Arrange
        var client = factory.CreateClient();
        
        // User 1 generates and accepts a plan
        var (userId1, accessToken1) = await CreateUserAndGetTokenAsync(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken1);
        await LogMultipleSmokingEvents(client, userId1);
        var user1Plan = await GenerateAndAcceptPlan(client);
        var user1Task = user1Plan.Tasks.First();

        // User 2 tries to complete User 1's task
        var (userId2, accessToken2) = await CreateUserAndGetTokenAsync(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken2);

        // Act
        var response = await client.PostAsync($"/api/v1/quit-plans/tasks/{user1Task.Id}/complete", null);

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task CompleteTask_AlreadyCompleted_ReturnsBadRequest()
    {
        // Arrange
        var client = factory.CreateClient();
        var (userId, accessToken) = await CreateUserAndGetTokenAsync(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        await LogMultipleSmokingEvents(client, userId);

        var plan = await GenerateAndAcceptPlan(client);
        var task = plan.Tasks.First();

        // Complete the task first time
        await client.PostAsync($"/api/v1/quit-plans/tasks/{task.Id}/complete", null);

        // Act - Try to complete again
        var response = await client.PostAsync($"/api/v1/quit-plans/tasks/{task.Id}/complete", null);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task CompleteTask_UpdatesPlanProgressCorrectly()
    {
        // Arrange
        var client = factory.CreateClient();
        var (userId, accessToken) = await CreateUserAndGetTokenAsync(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        await LogMultipleSmokingEvents(client, userId);

        var plan = await GenerateAndAcceptPlan(client);
        var totalTasks = plan.Tasks.Count;
        
        // Complete first task
        var task1 = plan.Tasks.First();
        await client.PostAsync($"/api/v1/quit-plans/tasks/{task1.Id}/complete", null);

        // Act - Get current plan to check progress
        var response = await client.GetAsync("/api/v1/quit-plans/current");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var currentPlan = await response.Content.ReadFromJsonAsync<QuitPlanResponse>();
        Assert.NotNull(currentPlan);
        
        var completedTasksCount = currentPlan!.Tasks.Count(t => t.Status == "Completed");
        Assert.Equal(1, completedTasksCount);
        
        // Complete second task
        var task2 = plan.Tasks.Skip(1).First();
        await client.PostAsync($"/api/v1/quit-plans/tasks/{task2.Id}/complete", null);

        var response2 = await client.GetAsync("/api/v1/quit-plans/current");
        var currentPlan2 = await response2.Content.ReadFromJsonAsync<QuitPlanResponse>();
        
        var completedTasksCount2 = currentPlan2!.Tasks.Count(t => t.Status == "Completed");
        Assert.Equal(2, completedTasksCount2);
    }

    #endregion

    #region Helper Methods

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

    private async Task LogMultipleSmokingEvents(HttpClient client, Guid userId)
    {
        // Log events over several days to provide statistics
        var today = DateTime.UtcNow.Date;
        
        for (int daysBack = 14; daysBack > 0; daysBack--)
        {
            var eventDate = today.AddDays(-daysBack);
            
            // Morning event
            await client.PostAsJsonAsync("/api/v1/smoking-events", 
                new LogSmokingEventRequest(eventDate.AddHours(8), 3));
            
            // Afternoon event
            await client.PostAsJsonAsync("/api/v1/smoking-events", 
                new LogSmokingEventRequest(eventDate.AddHours(14), 4));
            
            // Evening event
            await client.PostAsJsonAsync("/api/v1/smoking-events", 
                new LogSmokingEventRequest(eventDate.AddHours(20), 2));
        }
    }

    private async Task<QuitPlanResponse> GenerateAndAcceptPlan(HttpClient client)
    {
        var generateRequest = new GenerateQuitPlanRequest(
            DateOnly.FromDateTime(DateTime.Today.AddDays(7)),
            DateOnly.FromDateTime(DateTime.Today.AddDays(37)),
            null
        );
        
        var generateResponse = await client.PostAsJsonAsync("/api/v1/quit-plans/generate", generateRequest);
        var generatedPlan = await generateResponse.Content.ReadFromJsonAsync<GenerateQuitPlanResponse>();
        
        await client.PostAsync($"/api/v1/quit-plans/{generatedPlan!.Id}/accept", null);
        
        var getCurrentResponse = await client.GetAsync("/api/v1/quit-plans/current");
        var currentPlan = await getCurrentResponse.Content.ReadFromJsonAsync<QuitPlanResponse>();
        
        return currentPlan!;
    }

    #endregion
}
