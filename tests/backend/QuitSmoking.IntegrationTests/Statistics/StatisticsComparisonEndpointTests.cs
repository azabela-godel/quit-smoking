using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using QuitSmoking.Contracts.Auth;
using QuitSmoking.Contracts.Common;
using QuitSmoking.Contracts.SmokingEvents;
using QuitSmoking.Contracts.Statistics;
using QuitSmoking.Infrastructure.Persistence;

namespace QuitSmoking.IntegrationTests.Statistics;

public sealed class StatisticsComparisonEndpointTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory factory;

    public StatisticsComparisonEndpointTests(CustomWebApplicationFactory factory)
    {
        this.factory = factory;
    }

    [Fact]
    public async Task CompareStatistics_WithImprovement_ReturnsPositiveReductionPercent()
    {
        var client = factory.CreateClient();
        var (userId, accessToken) = await CreateUserAndGetTokenAsync(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

        // Seed baseline events (January - 20 cigarettes per day)
        await client.PostAsJsonAsync("/api/v1/smoking-events", new LogSmokingEventRequest(
            new DateTime(2025, 1, 1, 8, 0, 0, DateTimeKind.Utc), 20));
        await client.PostAsJsonAsync("/api/v1/smoking-events", new LogSmokingEventRequest(
            new DateTime(2025, 1, 2, 8, 0, 0, DateTimeKind.Utc), 20));

        // Seed current events (February - 10 cigarettes per day)
        await client.PostAsJsonAsync("/api/v1/smoking-events", new LogSmokingEventRequest(
            new DateTime(2025, 2, 1, 8, 0, 0, DateTimeKind.Utc), 10));
        await client.PostAsJsonAsync("/api/v1/smoking-events", new LogSmokingEventRequest(
            new DateTime(2025, 2, 2, 8, 0, 0, DateTimeKind.Utc), 10));

        var response = await client.GetAsync(
            "/api/v1/statistics/smoking/compare" +
            "?baselineStartDate=2025-01-01&baselineEndDate=2025-01-02" +
            "&currentStartDate=2025-02-01&currentEndDate=2025-02-02");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var comparison = await response.Content.ReadFromJsonAsync<StatisticsComparisonResponse>();

        Assert.NotNull(comparison);
        Assert.Equal(40, comparison!.Baseline.TotalCigarettes);
        Assert.Equal(20, comparison.Current.TotalCigarettes);
        Assert.Equal(50m, comparison.Comparison.CigarettesPerDayReductionPercent); // 50% reduction
        Assert.Equal(50m, comparison.Comparison.TotalCigarettesReductionPercent);
        Assert.Equal(10, comparison.Comparison.CigarettesPerDayDifference);
    }

    [Fact]
    public async Task CompareStatistics_WithWorsening_ReturnsNegativeReductionPercent()
    {
        var client = factory.CreateClient();
        var (userId, accessToken) = await CreateUserAndGetTokenAsync(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

        // Seed baseline events (January - 10 cigarettes per day)
        await client.PostAsJsonAsync("/api/v1/smoking-events", new LogSmokingEventRequest(
            new DateTime(2025, 1, 1, 8, 0, 0, DateTimeKind.Utc), 10));

        // Seed current events (February - 20 cigarettes per day)
        await client.PostAsJsonAsync("/api/v1/smoking-events", new LogSmokingEventRequest(
            new DateTime(2025, 2, 1, 8, 0, 0, DateTimeKind.Utc), 20));

        var response = await client.GetAsync(
            "/api/v1/statistics/smoking/compare" +
            "?baselineStartDate=2025-01-01&baselineEndDate=2025-01-01" +
            "&currentStartDate=2025-02-01&currentEndDate=2025-02-01");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var comparison = await response.Content.ReadFromJsonAsync<StatisticsComparisonResponse>();

        Assert.NotNull(comparison);
        Assert.Equal(-100m, comparison!.Comparison.CigarettesPerDayReductionPercent); // Doubled = -100%
        Assert.Equal(-10m, comparison.Comparison.CigarettesPerDayDifference); // Negative means increase
    }

    [Fact]
    public async Task CompareStatistics_WithNoChange_ReturnsZeroPercent()
    {
        var client = factory.CreateClient();
        var (userId, accessToken) = await CreateUserAndGetTokenAsync(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

        // Same amount in both periods
        await client.PostAsJsonAsync("/api/v1/smoking-events", new LogSmokingEventRequest(
            new DateTime(2025, 1, 1, 8, 0, 0, DateTimeKind.Utc), 15));
        await client.PostAsJsonAsync("/api/v1/smoking-events", new LogSmokingEventRequest(
            new DateTime(2025, 2, 1, 8, 0, 0, DateTimeKind.Utc), 15));

        var response = await client.GetAsync(
            "/api/v1/statistics/smoking/compare" +
            "?baselineStartDate=2025-01-01&baselineEndDate=2025-01-01" +
            "&currentStartDate=2025-02-01&currentEndDate=2025-02-01");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var comparison = await response.Content.ReadFromJsonAsync<StatisticsComparisonResponse>();

        Assert.NotNull(comparison);
        Assert.Equal(0m, comparison!.Comparison.CigarettesPerDayReductionPercent);
        Assert.Equal(0m, comparison.Comparison.CigarettesPerDayDifference);
    }

    [Fact]
    public async Task CompareStatistics_WithNoBaselineEvents_ReturnsSpecialValue()
    {
        var client = factory.CreateClient();
        var (userId, accessToken) = await CreateUserAndGetTokenAsync(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

        // Only current events, no baseline
        await client.PostAsJsonAsync("/api/v1/smoking-events", new LogSmokingEventRequest(
            new DateTime(2025, 2, 1, 8, 0, 0, DateTimeKind.Utc), 10));

        var response = await client.GetAsync(
            "/api/v1/statistics/smoking/compare" +
            "?baselineStartDate=2025-01-01&baselineEndDate=2025-01-01" +
            "&currentStartDate=2025-02-01&currentEndDate=2025-02-01");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var comparison = await response.Content.ReadFromJsonAsync<StatisticsComparisonResponse>();

        Assert.NotNull(comparison);
        Assert.Equal(0, comparison!.Baseline.TotalCigarettes);
        Assert.Equal(10, comparison.Current.TotalCigarettes);
        Assert.Equal(-100m, comparison.Comparison.CigarettesPerDayReductionPercent); // Indicates worsening
    }

    [Fact]
    public async Task CompareStatistics_CalculatesEventFrequencyReduction()
    {
        var client = factory.CreateClient();
        var (userId, accessToken) = await CreateUserAndGetTokenAsync(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

        // Baseline: 4 events per day
        await client.PostAsJsonAsync("/api/v1/smoking-events", new LogSmokingEventRequest(
            new DateTime(2025, 1, 1, 8, 0, 0, DateTimeKind.Utc), 5));
        await client.PostAsJsonAsync("/api/v1/smoking-events", new LogSmokingEventRequest(
            new DateTime(2025, 1, 1, 12, 0, 0, DateTimeKind.Utc), 5));
        await client.PostAsJsonAsync("/api/v1/smoking-events", new LogSmokingEventRequest(
            new DateTime(2025, 1, 1, 18, 0, 0, DateTimeKind.Utc), 5));
        await client.PostAsJsonAsync("/api/v1/smoking-events", new LogSmokingEventRequest(
            new DateTime(2025, 1, 1, 22, 0, 0, DateTimeKind.Utc), 5));

        // Current: 2 events per day
        await client.PostAsJsonAsync("/api/v1/smoking-events", new LogSmokingEventRequest(
            new DateTime(2025, 2, 1, 8, 0, 0, DateTimeKind.Utc), 10));
        await client.PostAsJsonAsync("/api/v1/smoking-events", new LogSmokingEventRequest(
            new DateTime(2025, 2, 1, 18, 0, 0, DateTimeKind.Utc), 10));

        var response = await client.GetAsync(
            "/api/v1/statistics/smoking/compare" +
            "?baselineStartDate=2025-01-01&baselineEndDate=2025-01-01" +
            "&currentStartDate=2025-02-01&currentEndDate=2025-02-01");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var comparison = await response.Content.ReadFromJsonAsync<StatisticsComparisonResponse>();

        Assert.NotNull(comparison);
        Assert.Equal(4, comparison!.Baseline.TotalEvents);
        Assert.Equal(2, comparison.Current.TotalEvents);
        Assert.Equal(50m, comparison.Comparison.EventsPerDayReductionPercent); // 50% reduction in frequency
        Assert.Equal(2m, comparison.Comparison.EventsPerDayDifference);
    }

    [Fact]
    public async Task CompareStatistics_WhenNotAuthenticated_ReturnsUnauthorized()
    {
        var client = factory.CreateClient();

        var response = await client.GetAsync(
            "/api/v1/statistics/smoking/compare" +
            "?baselineStartDate=2025-01-01&baselineEndDate=2025-01-31" +
            "&currentStartDate=2025-02-01&currentEndDate=2025-02-28");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task CompareStatistics_WithInvalidBaselineDateRange_ReturnsBadRequest()
    {
        var client = factory.CreateClient();
        var (userId, accessToken) = await CreateUserAndGetTokenAsync(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

        var response = await client.GetAsync(
            "/api/v1/statistics/smoking/compare" +
            "?baselineStartDate=2025-01-31&baselineEndDate=2025-01-01" + // End before start
            "&currentStartDate=2025-02-01&currentEndDate=2025-02-28");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var error = await response.Content.ReadFromJsonAsync<ErrorResponse>();
        Assert.NotNull(error);
        Assert.Contains("baseline", error!.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task CompareStatistics_WithInvalidCurrentDateRange_ReturnsBadRequest()
    {
        var client = factory.CreateClient();
        var (userId, accessToken) = await CreateUserAndGetTokenAsync(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

        var response = await client.GetAsync(
            "/api/v1/statistics/smoking/compare" +
            "?baselineStartDate=2025-01-01&baselineEndDate=2025-01-31" +
            "&currentStartDate=2025-02-28&currentEndDate=2025-02-01"); // End before start

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var error = await response.Content.ReadFromJsonAsync<ErrorResponse>();
        Assert.NotNull(error);
        Assert.Contains("current", error!.Message, StringComparison.OrdinalIgnoreCase);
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
