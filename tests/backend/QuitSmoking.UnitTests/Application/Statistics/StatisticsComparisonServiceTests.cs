using QuitSmoking.Application.Common;
using QuitSmoking.Application.Statistics;
using QuitSmoking.Domain.SmokingEvents;

namespace QuitSmoking.UnitTests.Application.Statistics;

public sealed class StatisticsComparisonServiceTests
{
    [Fact]
    public async Task CompareStatisticsAsync_WithImprovement_ReturnsPositiveReductionPercent()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var baselineEvents = new List<SmokingEvent>
        {
            SmokingEvent.Create(userId, new DateTime(2025, 1, 1, 8, 0, 0, DateTimeKind.Utc), 20),
            SmokingEvent.Create(userId, new DateTime(2025, 1, 2, 8, 0, 0, DateTimeKind.Utc), 20),
        };

        var currentEvents = new List<SmokingEvent>
        {
            SmokingEvent.Create(userId, new DateTime(2025, 2, 1, 8, 0, 0, DateTimeKind.Utc), 10),
            SmokingEvent.Create(userId, new DateTime(2025, 2, 2, 8, 0, 0, DateTimeKind.Utc), 10),
        };

        var repository = new FakeSmokingEventRepository(baselineEvents.Concat(currentEvents).ToList());
        var statisticsService = new SmokingStatisticsService(repository);
        var comparisonService = new StatisticsComparisonService(statisticsService);

        // Act
        var result = await comparisonService.CompareStatisticsAsync(
            userId,
            new DateOnly(2025, 1, 1),
            new DateOnly(2025, 1, 2),
            new DateOnly(2025, 2, 1),
            new DateOnly(2025, 2, 2),
            CancellationToken.None);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(40, result.Baseline.TotalCigarettes);
        Assert.Equal(20, result.Current.TotalCigarettes);
        
        // 50% reduction: ((20 - 10) / 20) * 100 = 50%
        Assert.Equal(50m, result.Metrics.CigarettesPerDayReductionPercent);
        Assert.Equal(50m, result.Metrics.TotalCigarettesReductionPercent);
        
        // Difference: 20 - 10 = 10 cigarettes per day
        Assert.Equal(10m, result.Metrics.CigarettesPerDayDifference);
    }

    [Fact]
    public async Task CompareStatisticsAsync_WithWorsening_ReturnsNegativeReductionPercent()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var baselineEvents = new List<SmokingEvent>
        {
            SmokingEvent.Create(userId, new DateTime(2025, 1, 1, 8, 0, 0, DateTimeKind.Utc), 10),
        };

        var currentEvents = new List<SmokingEvent>
        {
            SmokingEvent.Create(userId, new DateTime(2025, 2, 1, 8, 0, 0, DateTimeKind.Utc), 20),
        };

        var repository = new FakeSmokingEventRepository(baselineEvents.Concat(currentEvents).ToList());
        var statisticsService = new SmokingStatisticsService(repository);
        var comparisonService = new StatisticsComparisonService(statisticsService);

        // Act
        var result = await comparisonService.CompareStatisticsAsync(
            userId,
            new DateOnly(2025, 1, 1),
            new DateOnly(2025, 1, 1),
            new DateOnly(2025, 2, 1),
            new DateOnly(2025, 2, 1),
            CancellationToken.None);

        // Assert
        // -100% means doubled: ((10 - 20) / 10) * 100 = -100%
        Assert.Equal(-100m, result.Metrics.CigarettesPerDayReductionPercent);
        Assert.Equal(-10m, result.Metrics.CigarettesPerDayDifference);
    }

    [Fact]
    public async Task CompareStatisticsAsync_WithNoChange_ReturnsZeroPercent()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var baselineEvents = new List<SmokingEvent>
        {
            SmokingEvent.Create(userId, new DateTime(2025, 1, 1, 8, 0, 0, DateTimeKind.Utc), 15),
        };

        var currentEvents = new List<SmokingEvent>
        {
            SmokingEvent.Create(userId, new DateTime(2025, 2, 1, 8, 0, 0, DateTimeKind.Utc), 15),
        };

        var repository = new FakeSmokingEventRepository(baselineEvents.Concat(currentEvents).ToList());
        var statisticsService = new SmokingStatisticsService(repository);
        var comparisonService = new StatisticsComparisonService(statisticsService);

        // Act
        var result = await comparisonService.CompareStatisticsAsync(
            userId,
            new DateOnly(2025, 1, 1),
            new DateOnly(2025, 1, 1),
            new DateOnly(2025, 2, 1),
            new DateOnly(2025, 2, 1),
            CancellationToken.None);

        // Assert
        Assert.Equal(0m, result.Metrics.CigarettesPerDayReductionPercent);
        Assert.Equal(0m, result.Metrics.CigarettesPerDayDifference);
    }

    [Fact]
    public async Task CompareStatisticsAsync_WithZeroBaseline_ReturnsSpecialValue()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var baselineEvents = new List<SmokingEvent>(); // No events in baseline

        var currentEvents = new List<SmokingEvent>
        {
            SmokingEvent.Create(userId, new DateTime(2025, 2, 1, 8, 0, 0, DateTimeKind.Utc), 10),
        };

        var repository = new FakeSmokingEventRepository(currentEvents);
        var statisticsService = new SmokingStatisticsService(repository);
        var comparisonService = new StatisticsComparisonService(statisticsService);

        // Act
        var result = await comparisonService.CompareStatisticsAsync(
            userId,
            new DateOnly(2025, 1, 1),
            new DateOnly(2025, 1, 1),
            new DateOnly(2025, 2, 1),
            new DateOnly(2025, 2, 1),
            CancellationToken.None);

        // Assert
        Assert.Equal(0, result.Baseline.TotalCigarettes);
        Assert.Equal(10, result.Current.TotalCigarettes);
        
        // When baseline is 0 and current is not, we return -100% to indicate worsening
        Assert.Equal(-100m, result.Metrics.CigarettesPerDayReductionPercent);
    }

    [Fact]
    public async Task CompareStatisticsAsync_WithBothZero_ReturnsZeroPercent()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var repository = new FakeSmokingEventRepository(new List<SmokingEvent>());
        var statisticsService = new SmokingStatisticsService(repository);
        var comparisonService = new StatisticsComparisonService(statisticsService);

        // Act
        var result = await comparisonService.CompareStatisticsAsync(
            userId,
            new DateOnly(2025, 1, 1),
            new DateOnly(2025, 1, 1),
            new DateOnly(2025, 2, 1),
            new DateOnly(2025, 2, 1),
            CancellationToken.None);

        // Assert
        Assert.Equal(0, result.Baseline.TotalCigarettes);
        Assert.Equal(0, result.Current.TotalCigarettes);
        Assert.Equal(0m, result.Metrics.CigarettesPerDayReductionPercent);
    }

    [Fact]
    public async Task CompareStatisticsAsync_CalculatesEventFrequencyReduction()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var baselineEvents = new List<SmokingEvent>
        {
            SmokingEvent.Create(userId, new DateTime(2025, 1, 1, 8, 0, 0, DateTimeKind.Utc), 5),
            SmokingEvent.Create(userId, new DateTime(2025, 1, 1, 12, 0, 0, DateTimeKind.Utc), 5),
            SmokingEvent.Create(userId, new DateTime(2025, 1, 1, 18, 0, 0, DateTimeKind.Utc), 5),
            SmokingEvent.Create(userId, new DateTime(2025, 1, 1, 22, 0, 0, DateTimeKind.Utc), 5),
        };

        var currentEvents = new List<SmokingEvent>
        {
            SmokingEvent.Create(userId, new DateTime(2025, 2, 1, 8, 0, 0, DateTimeKind.Utc), 10),
            SmokingEvent.Create(userId, new DateTime(2025, 2, 1, 18, 0, 0, DateTimeKind.Utc), 10),
        };

        var repository = new FakeSmokingEventRepository(baselineEvents.Concat(currentEvents).ToList());
        var statisticsService = new SmokingStatisticsService(repository);
        var comparisonService = new StatisticsComparisonService(statisticsService);

        // Act
        var result = await comparisonService.CompareStatisticsAsync(
            userId,
            new DateOnly(2025, 1, 1),
            new DateOnly(2025, 1, 1),
            new DateOnly(2025, 2, 1),
            new DateOnly(2025, 2, 1),
            CancellationToken.None);

        // Assert
        Assert.Equal(4, result.Baseline.TotalEvents);
        Assert.Equal(2, result.Current.TotalEvents);
        
        // 50% reduction in events per day: ((4 - 2) / 4) * 100 = 50%
        Assert.Equal(50m, result.Metrics.EventsPerDayReductionPercent);
        Assert.Equal(2m, result.Metrics.EventsPerDayDifference);
    }

    [Fact]
    public async Task CompareStatisticsAsync_RoundsPercentagesToTwoDecimals()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var baselineEvents = new List<SmokingEvent>
        {
            SmokingEvent.Create(userId, new DateTime(2025, 1, 1, 8, 0, 0, DateTimeKind.Utc), 7),
            SmokingEvent.Create(userId, new DateTime(2025, 1, 2, 8, 0, 0, DateTimeKind.Utc), 7),
            SmokingEvent.Create(userId, new DateTime(2025, 1, 3, 8, 0, 0, DateTimeKind.Utc), 7),
        };

        var currentEvents = new List<SmokingEvent>
        {
            SmokingEvent.Create(userId, new DateTime(2025, 2, 1, 8, 0, 0, DateTimeKind.Utc), 5),
            SmokingEvent.Create(userId, new DateTime(2025, 2, 2, 8, 0, 0, DateTimeKind.Utc), 5),
            SmokingEvent.Create(userId, new DateTime(2025, 2, 3, 8, 0, 0, DateTimeKind.Utc), 5),
        };

        var repository = new FakeSmokingEventRepository(baselineEvents.Concat(currentEvents).ToList());
        var statisticsService = new SmokingStatisticsService(repository);
        var comparisonService = new StatisticsComparisonService(statisticsService);

        // Act
        var result = await comparisonService.CompareStatisticsAsync(
            userId,
            new DateOnly(2025, 1, 1),
            new DateOnly(2025, 1, 3),
            new DateOnly(2025, 2, 1),
            new DateOnly(2025, 2, 3),
            CancellationToken.None);

        // Assert
        // ((7 - 5) / 7) * 100 = 28.571428... should round to 28.57
        Assert.Equal(28.57m, result.Metrics.CigarettesPerDayReductionPercent);
    }

    [Fact]
    public async Task CompareStatisticsAsync_WithInvalidBaselineDateRange_ThrowsArgumentException()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var repository = new FakeSmokingEventRepository(new List<SmokingEvent>());
        var statisticsService = new SmokingStatisticsService(repository);
        var comparisonService = new StatisticsComparisonService(statisticsService);

        // Act & Assert
        await Assert.ThrowsAsync<ArgumentException>(() =>
            comparisonService.CompareStatisticsAsync(
                userId,
                new DateOnly(2025, 1, 31), // End before start
                new DateOnly(2025, 1, 1),
                new DateOnly(2025, 2, 1),
                new DateOnly(2025, 2, 28),
                CancellationToken.None));
    }

    [Fact]
    public async Task CompareStatisticsAsync_WithInvalidCurrentDateRange_ThrowsArgumentException()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var repository = new FakeSmokingEventRepository(new List<SmokingEvent>());
        var statisticsService = new SmokingStatisticsService(repository);
        var comparisonService = new StatisticsComparisonService(statisticsService);

        // Act & Assert
        await Assert.ThrowsAsync<ArgumentException>(() =>
            comparisonService.CompareStatisticsAsync(
                userId,
                new DateOnly(2025, 1, 1),
                new DateOnly(2025, 1, 31),
                new DateOnly(2025, 2, 28), // End before start
                new DateOnly(2025, 2, 1),
                CancellationToken.None));
    }

    [Fact]
    public async Task CompareStatisticsAsync_WithEmptyUserId_ThrowsArgumentException()
    {
        // Arrange
        var repository = new FakeSmokingEventRepository(new List<SmokingEvent>());
        var statisticsService = new SmokingStatisticsService(repository);
        var comparisonService = new StatisticsComparisonService(statisticsService);

        // Act & Assert
        await Assert.ThrowsAsync<ArgumentException>(() =>
            comparisonService.CompareStatisticsAsync(
                Guid.Empty,
                new DateOnly(2025, 1, 1),
                new DateOnly(2025, 1, 31),
                new DateOnly(2025, 2, 1),
                new DateOnly(2025, 2, 28),
                CancellationToken.None));
    }
}

// Fake repository for testing
file sealed class FakeSmokingEventRepository : ISmokingEventRepository
{
    private readonly List<SmokingEvent> events;

    public FakeSmokingEventRepository(List<SmokingEvent> events)
    {
        this.events = events;
    }

    public Task<List<SmokingEvent>> FindByUserIdAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(events.Where(e => e.UserId == userId).ToList());
    }

    public Task<List<SmokingEvent>> FindByUserIdAndDateRangeAsync(Guid userId, DateTime startUtc, DateTime endUtc, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(events.Where(e => e.UserId == userId && e.EventTimeUtc >= startUtc && e.EventTimeUtc <= endUtc).ToList());
    }

    public Task<SmokingEvent?> FindByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(events.FirstOrDefault(e => e.Id == id));
    }

    public Task AddAsync(SmokingEvent smokingEvent, CancellationToken cancellationToken = default)
    {
        events.Add(smokingEvent);
        return Task.CompletedTask;
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return Task.CompletedTask;
    }

    public void Update(SmokingEvent smokingEvent)
    {
        // No-op for testing
    }

    public void Delete(SmokingEvent smokingEvent)
    {
        events.Remove(smokingEvent);
    }
}
