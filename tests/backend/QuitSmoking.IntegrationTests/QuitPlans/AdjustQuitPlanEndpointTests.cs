using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using QuitSmoking.Contracts.Auth;
using QuitSmoking.Contracts.Common;
using QuitSmoking.Contracts.QuitPlans;
using QuitSmoking.Domain.QuitPlans;
using QuitSmoking.Domain.Relapses;
using QuitSmoking.Infrastructure.Persistence;
using Xunit;

namespace QuitSmoking.IntegrationTests.QuitPlans;

public sealed class AdjustQuitPlanEndpointTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory factory;

    public AdjustQuitPlanEndpointTests(CustomWebApplicationFactory factory)
    {
        this.factory = factory;
    }

    [Fact]
    public async Task AdjustPlan_WithMultipleRelapses_CreatesNewPlanVersion()
    {
        // Arrange
        var client = factory.CreateClient();
        var (userId, accessToken) = await CreateUserAndGetTokenAsync(client);
        client.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", accessToken);

        // Create and accept a plan
        var generateRequest = new GenerateQuitPlanRequest(
            DateOnly.FromDateTime(DateTime.UtcNow),
            DateOnly.FromDateTime(DateTime.UtcNow.AddDays(30)),
            null
        );
        var generateResponse = await client.PostAsJsonAsync("/api/v1/quit-plans/generate", generateRequest);
        var generatePayload = await generateResponse.Content.ReadFromJsonAsync<GenerateQuitPlanResponse>();

        var acceptResponse = await client.PostAsync($"/api/v1/quit-plans/{generatePayload!.Id}/accept", null);
        acceptResponse.EnsureSuccessStatusCode();

        // Log 3 relapses
        using (var scope = factory.Services.CreateScope())
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<QuitSmokingDbContext>();
            var plan = await dbContext.QuitPlans.FindAsync(generatePayload.Id);
            var acceptedAt = plan!.AcceptedAtUtc!.Value;

            dbContext.RelapseEvents.Add(RelapseEvent.Create(userId, acceptedAt.AddDays(1), "Relapse 1"));
            dbContext.RelapseEvents.Add(RelapseEvent.Create(userId, acceptedAt.AddDays(2), "Relapse 2"));
            dbContext.RelapseEvents.Add(RelapseEvent.Create(userId, acceptedAt.AddDays(3), "Relapse 3"));
            await dbContext.SaveChangesAsync();
        }

        // Act
        var adjustRequest = new AdjustQuitPlanRequest(null);
        var adjustResponse = await client.PostAsJsonAsync($"/api/v1/quit-plans/{generatePayload.Id}/adjust", adjustRequest);

        // Assert
        Assert.Equal(HttpStatusCode.Created, adjustResponse.StatusCode);
        var adjustPayload = await adjustResponse.Content.ReadFromJsonAsync<AdjustQuitPlanResponse>();
        Assert.NotNull(adjustPayload);
        Assert.Equal(2, adjustPayload.NewVersion);
        Assert.Equal(1, adjustPayload.PreviousVersion);
        Assert.Contains("relapse", adjustPayload.TriggerType, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("3", adjustPayload.Reason);

        // Verify adjustment record was created
        using (var scope = factory.Services.CreateScope())
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<QuitSmokingDbContext>();
            var adjustments = dbContext.PlanAdjustments
                .Where(a => a.PreviousPlanId == generatePayload.Id && a.NewPlanId == adjustPayload.NewPlanId)
                .ToList();

            Assert.Single(adjustments);
            Assert.Equal(TriggerType.Relapse, adjustments[0].TriggerType);
        }
    }

    [Fact]
    public async Task AdjustPlan_WithManualReason_CreatesNewPlanVersion()
    {
        // Arrange
        var client = factory.CreateClient();
        var (userId, accessToken) = await CreateUserAndGetTokenAsync(client);
        client.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", accessToken);

        // Create and accept a plan
        var generateRequest = new GenerateQuitPlanRequest(
            DateOnly.FromDateTime(DateTime.UtcNow),
            DateOnly.FromDateTime(DateTime.UtcNow.AddDays(30)),
            null
        );
        var generateResponse = await client.PostAsJsonAsync("/api/v1/quit-plans/generate", generateRequest);
        var generatePayload = await generateResponse.Content.ReadFromJsonAsync<GenerateQuitPlanResponse>();

        var acceptResponse = await client.PostAsync($"/api/v1/quit-plans/{generatePayload!.Id}/accept", null);
        acceptResponse.EnsureSuccessStatusCode();

        // Act
        var adjustRequest = new AdjustQuitPlanRequest("Need to adjust my approach");
        var adjustResponse = await client.PostAsJsonAsync($"/api/v1/quit-plans/{generatePayload.Id}/adjust", adjustRequest);

        // Assert
        Assert.Equal(HttpStatusCode.Created, adjustResponse.StatusCode);
        var adjustPayload = await adjustResponse.Content.ReadFromJsonAsync<AdjustQuitPlanResponse>();
        Assert.NotNull(adjustPayload);
        Assert.Equal(2, adjustPayload.NewVersion);
        Assert.Equal(TriggerType.Manual, adjustPayload.TriggerType);
        Assert.Equal("Need to adjust my approach", adjustPayload.Reason);
    }

    [Fact]
    public async Task AdjustPlan_WithNoTriggers_ReturnsBadRequest()
    {
        // Arrange
        var client = factory.CreateClient();
        var (userId, accessToken) = await CreateUserAndGetTokenAsync(client);
        client.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", accessToken);

        // Create and accept a plan with future start date (so no adherence check)
        var generateRequest = new GenerateQuitPlanRequest(
            DateOnly.FromDateTime(DateTime.UtcNow.AddDays(10)),
            DateOnly.FromDateTime(DateTime.UtcNow.AddDays(40)),
            null
        );
        var generateResponse = await client.PostAsJsonAsync("/api/v1/quit-plans/generate", generateRequest);
        var generatePayload = await generateResponse.Content.ReadFromJsonAsync<GenerateQuitPlanResponse>();

        var acceptResponse = await client.PostAsync($"/api/v1/quit-plans/{generatePayload!.Id}/accept", null);
        acceptResponse.EnsureSuccessStatusCode();

        // Act - try to adjust without any triggers
        var adjustRequest = new AdjustQuitPlanRequest(null);
        var adjustResponse = await client.PostAsJsonAsync($"/api/v1/quit-plans/{generatePayload.Id}/adjust", adjustRequest);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, adjustResponse.StatusCode);
        var error = await adjustResponse.Content.ReadFromJsonAsync<ErrorResponse>();
        Assert.Contains("not needed", error!.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task AdjustPlan_WhenPlanNotFound_ReturnsNotFound()
    {
        // Arrange
        var client = factory.CreateClient();
        var (userId, accessToken) = await CreateUserAndGetTokenAsync(client);
        client.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", accessToken);

        var nonExistentPlanId = Guid.NewGuid();

        // Act
        var adjustRequest = new AdjustQuitPlanRequest("Manual reason");
        var adjustResponse = await client.PostAsJsonAsync($"/api/v1/quit-plans/{nonExistentPlanId}/adjust", adjustRequest);

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, adjustResponse.StatusCode);
    }

    [Fact]
    public async Task AdjustPlan_WhenNotAuthenticated_ReturnsUnauthorized()
    {
        // Arrange
        var client = factory.CreateClient();
        var planId = Guid.NewGuid();

        // Act
        var adjustRequest = new AdjustQuitPlanRequest("Manual reason");
        var adjustResponse = await client.PostAsJsonAsync($"/api/v1/quit-plans/{planId}/adjust", adjustRequest);

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, adjustResponse.StatusCode);
    }

    [Fact]
    public async Task AdjustPlan_PreservesOldPlanVersion()
    {
        // Arrange
        var client = factory.CreateClient();
        var (userId, accessToken) = await CreateUserAndGetTokenAsync(client);
        client.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", accessToken);

        // Create and accept a plan
        var generateRequest = new GenerateQuitPlanRequest(
            DateOnly.FromDateTime(DateTime.UtcNow),
            DateOnly.FromDateTime(DateTime.UtcNow.AddDays(30)),
            null
        );
        var generateResponse = await client.PostAsJsonAsync("/api/v1/quit-plans/generate", generateRequest);
        var generatePayload = await generateResponse.Content.ReadFromJsonAsync<GenerateQuitPlanResponse>();

        var acceptResponse = await client.PostAsync($"/api/v1/quit-plans/{generatePayload!.Id}/accept", null);
        acceptResponse.EnsureSuccessStatusCode();

        var originalPlanId = generatePayload.Id;
        var originalVersion = generatePayload.Version;

        // Act - adjust with manual reason
        var adjustRequest = new AdjustQuitPlanRequest("Manual adjustment");
        var adjustResponse = await client.PostAsJsonAsync($"/api/v1/quit-plans/{generatePayload.Id}/adjust", adjustRequest);
        adjustResponse.EnsureSuccessStatusCode();

        // Assert - Original plan still exists and is unchanged
        using (var scope = factory.Services.CreateScope())
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<QuitSmokingDbContext>();
            var originalPlan = await dbContext.QuitPlans.FindAsync(originalPlanId);
            
            Assert.NotNull(originalPlan);
            Assert.Equal(originalVersion, originalPlan.Version);
            Assert.Equal(PlanStatus.Accepted, originalPlan.Status);
        }
    }

    private async Task<(Guid UserId, string AccessToken)> CreateUserAndGetTokenAsync(HttpClient client)
    {
        var email = $"test.{Guid.NewGuid()}@example.com";
        var registerRequest = new RegisterUserRequest { Email = email, Password = "StrongPass1!", TimeZone = "UTC" };
        var registerResponse = await client.PostAsJsonAsync("/api/v1/auth/register", registerRequest);
        var registerPayload = await registerResponse.Content.ReadFromJsonAsync<RegisterUserResponse>();

        var loginRequest = new LoginRequest { Email = email, Password = "StrongPass1!" };
        var loginResponse = await client.PostAsJsonAsync("/api/v1/auth/login", loginRequest);
        var loginPayload = await loginResponse.Content.ReadFromJsonAsync<LoginResponse>();

        return (registerPayload!.UserId, loginPayload!.AccessToken);
    }
}
