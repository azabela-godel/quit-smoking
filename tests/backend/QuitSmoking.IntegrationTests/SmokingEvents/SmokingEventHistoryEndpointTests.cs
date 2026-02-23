using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using QuitSmoking.Contracts.Auth;
using QuitSmoking.Contracts.SmokingEvents;

namespace QuitSmoking.IntegrationTests.SmokingEvents;

public sealed class SmokingEventHistoryEndpointTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory factory;

    public SmokingEventHistoryEndpointTests(CustomWebApplicationFactory factory)
    {
        this.factory = factory;
    }

    [Fact]
    public async Task GetEvents_WithoutAuth_ReturnsUnauthorized()
    {
        // Arrange
        var client = factory.CreateClient();

        // Act
        var response = await client.GetAsync("/api/v1/smoking-events");

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task GetEvents_WithAuth_ReturnsEmptyList()
    {
        // Arrange
        var client = factory.CreateClient();
        var (userId, token) = await CreateUserAndGetTokenAsync(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        // Act
        var response = await client.GetAsync("/api/v1/smoking-events");

        // Assert
        response.EnsureSuccessStatusCode();
        var events = await response.Content.ReadFromJsonAsync<List<SmokingEventResponse>>();
        Assert.NotNull(events);
        Assert.Empty(events);
    }

    [Fact]
    public async Task GetEvents_WithEventsLogged_ReturnsEvents()
    {
        // Arrange
        var client = factory.CreateClient();
        var (userId, token) = await CreateUserAndGetTokenAsync(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        // Log some events
        var now = DateTime.UtcNow;
        await client.PostAsJsonAsync("/api/v1/smoking-events", new LogSmokingEventRequest(now.AddHours(-2), 5));
        await client.PostAsJsonAsync("/api/v1/smoking-events", new LogSmokingEventRequest(now.AddHours(-1), 3));

        // Act
        var response = await client.GetAsync("/api/v1/smoking-events");

        // Assert
        response.EnsureSuccessStatusCode();
        var events = await response.Content.ReadFromJsonAsync<List<SmokingEventResponse>>();
        Assert.NotNull(events);
        Assert.Equal(2, events.Count);
        Assert.Equal(3, events[0].Count); // Most recent first
        Assert.Equal(5, events[1].Count);
    }

    [Fact]
    public async Task GetEvents_WithDateRange_ReturnsFilteredEvents()
    {
        // Arrange
        var client = factory.CreateClient();
        var (userId, token) = await CreateUserAndGetTokenAsync(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var today = DateTime.UtcNow.Date;
        var yesterday = today.AddDays(-1);
        var twoDaysAgo = today.AddDays(-2);

        // Log events on different days
        await client.PostAsJsonAsync("/api/v1/smoking-events", new LogSmokingEventRequest(twoDaysAgo.AddHours(10), 5));
        await client.PostAsJsonAsync("/api/v1/smoking-events", new LogSmokingEventRequest(yesterday.AddHours(10), 3));
        await client.PostAsJsonAsync("/api/v1/smoking-events", new LogSmokingEventRequest(today.AddHours(10), 2));

        // Act - get only yesterday's events
        var fromDate = DateOnly.FromDateTime(yesterday);
        var toDate = DateOnly.FromDateTime(yesterday);
        var response = await client.GetAsync($"/api/v1/smoking-events?from={fromDate:yyyy-MM-dd}&to={toDate:yyyy-MM-dd}");

        // Assert
        response.EnsureSuccessStatusCode();
        var events = await response.Content.ReadFromJsonAsync<List<SmokingEventResponse>>();
        Assert.NotNull(events);
        Assert.Single(events);
        Assert.Equal(3, events[0].Count);
    }

    [Fact]
    public async Task GetDailyStatistics_WithoutAuth_ReturnsUnauthorized()
    {
        // Arrange
        var client = factory.CreateClient();

        // Act
        var from = DateOnly.FromDateTime(DateTime.Today.AddDays(-7));
        var to = DateOnly.FromDateTime(DateTime.Today);
        var response = await client.GetAsync($"/api/v1/smoking-events/daily?from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}");

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task GetDailyStatistics_WithAuth_ReturnsAggregatedStats()
    {
        // Arrange
        var client = factory.CreateClient();
        var (userId, token) = await CreateUserAndGetTokenAsync(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var today = DateTime.UtcNow.Date;
        var yesterday = today.AddDays(-1);

        // Log multiple events on same day
        await client.PostAsJsonAsync("/api/v1/smoking-events", new LogSmokingEventRequest(yesterday.AddHours(9), 5));
        await client.PostAsJsonAsync("/api/v1/smoking-events", new LogSmokingEventRequest(yesterday.AddHours(13), 3));
        await client.PostAsJsonAsync("/api/v1/smoking-events", new LogSmokingEventRequest(yesterday.AddHours(20), 2));
        
        // Log event today
        await client.PostAsJsonAsync("/api/v1/smoking-events", new LogSmokingEventRequest(today.AddHours(10), 4));

        // Act
        var from = DateOnly.FromDateTime(yesterday);
        var to = DateOnly.FromDateTime(today);
        var response = await client.GetAsync($"/api/v1/smoking-events/daily?from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}");

        // Assert
        response.EnsureSuccessStatusCode();
        var stats = await response.Content.ReadFromJsonAsync<List<DailyStatisticResponse>>();
        Assert.NotNull(stats);
        Assert.Equal(2, stats.Count);

        var yesterdayStats = stats.FirstOrDefault(s => s.Date == DateOnly.FromDateTime(yesterday));
        Assert.NotNull(yesterdayStats);
        Assert.Equal(10, yesterdayStats.TotalCigarettes); // 5 + 3 + 2
        Assert.Equal(3, yesterdayStats.EventCount);

        var todayStats = stats.FirstOrDefault(s => s.Date == DateOnly.FromDateTime(today));
        Assert.NotNull(todayStats);
        Assert.Equal(4, todayStats.TotalCigarettes);
        Assert.Equal(1, todayStats.EventCount);
    }

    [Fact]
    public async Task GetDailyStatistics_WithNoEvents_ReturnsZeroStats()
    {
        // Arrange
        var client = factory.CreateClient();
        var (userId, token) = await CreateUserAndGetTokenAsync(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        // Act
        var from = DateOnly.FromDateTime(DateTime.Today.AddDays(-7));
        var to = DateOnly.FromDateTime(DateTime.Today);
        var response = await client.GetAsync($"/api/v1/smoking-events/daily?from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}");

        // Assert
        response.EnsureSuccessStatusCode();
        var stats = await response.Content.ReadFromJsonAsync<List<DailyStatisticResponse>>();
        Assert.NotNull(stats);
        Assert.Equal(8, stats.Count); // 7 days + 1 (inclusive)
        Assert.All(stats, s =>
        {
            Assert.Equal(0, s.TotalCigarettes);
            Assert.Equal(0, s.EventCount);
        });
    }

    [Fact]
    public async Task GetDailyStatistics_InvalidDateRange_ReturnsBadRequest()
    {
        // Arrange
        var client = factory.CreateClient();
        var (userId, token) = await CreateUserAndGetTokenAsync(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        // Act - to date before from date
        var from = DateOnly.FromDateTime(DateTime.Today);
        var to = DateOnly.FromDateTime(DateTime.Today.AddDays(-7));
        var response = await client.GetAsync($"/api/v1/smoking-events/daily?from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}");

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task GetDailyStatistics_VerifyAggregationMatchesRawEvents()
    {
        // Arrange
        var client = factory.CreateClient();
        var (userId, token) = await CreateUserAndGetTokenAsync(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var testDate = DateTime.UtcNow.Date.AddDays(-1);
        
        // Log events with known counts
        await client.PostAsJsonAsync("/api/v1/smoking-events", new LogSmokingEventRequest(testDate.AddHours(8), 3));
        await client.PostAsJsonAsync("/api/v1/smoking-events", new LogSmokingEventRequest(testDate.AddHours(12), 5));
        await client.PostAsJsonAsync("/api/v1/smoking-events", new LogSmokingEventRequest(testDate.AddHours(18), 2));

        // Act - Get raw events
        var from = DateOnly.FromDateTime(testDate);
        var to = DateOnly.FromDateTime(testDate);
        var eventsResponse = await client.GetAsync($"/api/v1/smoking-events?from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}");
        var events = await eventsResponse.Content.ReadFromJsonAsync<List<SmokingEventResponse>>();

        // Act - Get daily stats
        var statsResponse = await client.GetAsync($"/api/v1/smoking-events/daily?from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}");
        var stats = await statsResponse.Content.ReadFromJsonAsync<List<DailyStatisticResponse>>();

        // Assert - Totals match
        Assert.NotNull(events);
        Assert.NotNull(stats);
        
        var totalFromEvents = events!.Sum(e => e.Count);
        var totalFromStats = stats!.Sum(s => s.TotalCigarettes);
        
        Assert.Equal(10, totalFromEvents); // 3 + 5 + 2
        Assert.Equal(totalFromEvents, totalFromStats);
        
        Assert.Equal(3, events.Count);
        Assert.Equal(3, stats[0].EventCount);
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
