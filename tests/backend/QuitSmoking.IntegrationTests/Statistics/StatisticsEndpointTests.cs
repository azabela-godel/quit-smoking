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

public sealed class StatisticsEndpointTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory factory;

    public StatisticsEndpointTests(CustomWebApplicationFactory factory)
    {
        this.factory = factory;
    }

    [Fact]
    public async Task GetStatistics_WithValidDateRange_ReturnsCorrectStatistics()
    {
        var client = factory.CreateClient();
        var (userId, accessToken) = await CreateUserAndGetTokenAsync(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

        // Seed smoking events
        await client.PostAsJsonAsync("/api/v1/smoking-events", new LogSmokingEventRequest(
            new DateTime(2025, 1, 10, 8, 0, 0, DateTimeKind.Utc), 10));
        await client.PostAsJsonAsync("/api/v1/smoking-events", new LogSmokingEventRequest(
            new DateTime(2025, 1, 10, 14, 0, 0, DateTimeKind.Utc), 8));
        await client.PostAsJsonAsync("/api/v1/smoking-events", new LogSmokingEventRequest(
            new DateTime(2025, 1, 11, 9, 0, 0, DateTimeKind.Utc), 5));

        var response = await client.GetAsync("/api/v1/statistics/smoking?startDate=2025-01-01&endDate=2025-01-31");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var statistics = await response.Content.ReadFromJsonAsync<SmokingStatisticsResponse>();

        Assert.NotNull(statistics);
        Assert.Equal(new DateOnly(2025, 1, 1), statistics!.StartDate);
        Assert.Equal(new DateOnly(2025, 1, 31), statistics.EndDate);
        Assert.Equal(31, statistics.TotalDays);
        Assert.Equal(23, statistics.TotalCigarettes); // 10 + 8 + 5
        Assert.Equal(3, statistics.TotalEvents);
        Assert.Equal(0.74m, statistics.AverageCigarettesPerDay); // 23/31 ≈ 0.74
        Assert.Equal(0.10m, statistics.AverageEventsPerDay); // 3/31 ≈ 0.10
        Assert.NotEmpty(statistics.PeakTimeWindows);
    }

    [Fact]
    public async Task GetStatistics_WithNoEventsInRange_ReturnsZeroStatistics()
    {
        var client = factory.CreateClient();
        var (userId, accessToken) = await CreateUserAndGetTokenAsync(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

        // No events seeded

        var response = await client.GetAsync("/api/v1/statistics/smoking?startDate=2025-01-01&endDate=2025-01-31");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var statistics = await response.Content.ReadFromJsonAsync<SmokingStatisticsResponse>();

        Assert.NotNull(statistics);
        Assert.Equal(0, statistics!.TotalCigarettes);
        Assert.Equal(0, statistics.TotalEvents);
        Assert.Equal(0, statistics.AverageCigarettesPerDay);
        Assert.Equal(0, statistics.AverageEventsPerDay);
        Assert.Empty(statistics.PeakTimeWindows);
    }

    [Fact]
    public async Task GetStatistics_WhenNotAuthenticated_ReturnsUnauthorized()
    {
        var client = factory.CreateClient();

        var response = await client.GetAsync("/api/v1/statistics/smoking?startDate=2025-01-01&endDate=2025-01-31");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task GetStatistics_WithEndDateBeforeStart_ReturnsBadRequest()
    {
        var client = factory.CreateClient();
        var (userId, accessToken) = await CreateUserAndGetTokenAsync(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

        var response = await client.GetAsync("/api/v1/statistics/smoking?startDate=2025-01-31&endDate=2025-01-01");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var error = await response.Content.ReadFromJsonAsync<ErrorResponse>();
        Assert.NotNull(error);
    }

    [Fact]
    public async Task GetStatistics_FiltersByDateRange()
    {
        var client = factory.CreateClient();
        var (userId, accessToken) = await CreateUserAndGetTokenAsync(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

        // Seed events both inside and outside the range
        await client.PostAsJsonAsync("/api/v1/smoking-events", new LogSmokingEventRequest(
            new DateTime(2024, 12, 31, 12, 0, 0, DateTimeKind.Utc), 5)); // Before range
        await client.PostAsJsonAsync("/api/v1/smoking-events", new LogSmokingEventRequest(
            new DateTime(2025, 1, 15, 10, 0, 0, DateTimeKind.Utc), 10)); // In range
        await client.PostAsJsonAsync("/api/v1/smoking-events", new LogSmokingEventRequest(
            new DateTime(2025, 2, 1, 12, 0, 0, DateTimeKind.Utc), 8)); // After range

        var response = await client.GetAsync("/api/v1/statistics/smoking?startDate=2025-01-01&endDate=2025-01-31");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var statistics = await response.Content.ReadFromJsonAsync<SmokingStatisticsResponse>();

        Assert.NotNull(statistics);
        Assert.Equal(10, statistics!.TotalCigarettes); // Only the event in range
        Assert.Equal(1, statistics.TotalEvents);
    }

    [Fact]
    public async Task GetStatistics_CalculatesPeakWindowsInCorrectOrder()
    {
        var client = factory.CreateClient();
        var (userId, accessToken) = await CreateUserAndGetTokenAsync(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

        // Create events with different peak times
        await client.PostAsJsonAsync("/api/v1/smoking-events", new LogSmokingEventRequest(
            new DateTime(2025, 1, 10, 8, 0, 0, DateTimeKind.Utc), 5));
        await client.PostAsJsonAsync("/api/v1/smoking-events", new LogSmokingEventRequest(
            new DateTime(2025, 1, 11, 8, 30, 0, DateTimeKind.Utc), 6));
        await client.PostAsJsonAsync("/api/v1/smoking-events", new LogSmokingEventRequest(
            new DateTime(2025, 1, 10, 14, 0, 0, DateTimeKind.Utc), 12)); // Highest peak
        await client.PostAsJsonAsync("/api/v1/smoking-events", new LogSmokingEventRequest(
            new DateTime(2025, 1, 11, 14, 30, 0, DateTimeKind.Utc), 9));
        await client.PostAsJsonAsync("/api/v1/smoking-events", new LogSmokingEventRequest(
            new DateTime(2025, 1, 10, 20, 0, 0, DateTimeKind.Utc), 4));

        var response = await client.GetAsync("/api/v1/statistics/smoking?startDate=2025-01-01&endDate=2025-01-31");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var statistics = await response.Content.ReadFromJsonAsync<SmokingStatisticsResponse>();

        Assert.NotNull(statistics);
        Assert.Equal(3, statistics!.PeakTimeWindows.Count);
        
        // First peak should be 14:00 (21 cigarettes: 12 + 9)
        Assert.Equal(14, statistics.PeakTimeWindows[0].HourStart);
        Assert.Equal(15, statistics.PeakTimeWindows[0].HourEnd);
        Assert.Equal(21, statistics.PeakTimeWindows[0].CigaretteCount);
        
        // Second peak should be 8:00 (11 cigarettes: 5 + 6)
        Assert.Equal(8, statistics.PeakTimeWindows[1].HourStart);
        Assert.Equal(9, statistics.PeakTimeWindows[1].HourEnd);
        Assert.Equal(11, statistics.PeakTimeWindows[1].CigaretteCount);
        
        // Third peak should be 20:00 (4 cigarettes)
        Assert.Equal(20, statistics.PeakTimeWindows[2].HourStart);
        Assert.Equal(21, statistics.PeakTimeWindows[2].HourEnd);
        Assert.Equal(4, statistics.PeakTimeWindows[2].CigaretteCount);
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
