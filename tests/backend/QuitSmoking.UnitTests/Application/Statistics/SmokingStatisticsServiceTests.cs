using QuitSmoking.Application.Common;
using QuitSmoking.Application.Statistics;
using QuitSmoking.Domain.SmokingEvents;

namespace QuitSmoking.UnitTests.Application.Statistics;

public sealed class SmokingStatisticsServiceTests
{
    [Fact]
    public async Task GetStatisticsAsync_WithNoEvents_ReturnsZeroStatistics()
    {
        var repository = new FakeSmokingEventRepository([]);
        var service = new SmokingStatisticsService(repository);
        var userId = Guid.NewGuid();
        var startDate = new DateOnly(2025, 1, 1);
        var endDate = new DateOnly(2025, 1, 31);

        var result = await service.GetStatisticsAsync(userId, startDate, endDate);

        Assert.Equal(startDate, result.StartDate);
        Assert.Equal(endDate, result.EndDate);
        Assert.Equal(31, result.TotalDays);
        Assert.Equal(0, result.TotalCigarettes);
        Assert.Equal(0, result.TotalEvents);
        Assert.Equal(0, result.AverageCigarettesPerDay);
        Assert.Equal(0, result.AverageEventsPerDay);
        Assert.Empty(result.PeakTimeWindows);
    }

    [Fact]
    public async Task GetStatisticsAsync_WithSingleEvent_CalculatesCorrectAverages()
    {
        var userId = Guid.NewGuid();
        var eventTime = new DateTime(2025, 1, 15, 14, 30, 0, DateTimeKind.Utc);
        var events = new List<SmokingEvent>
        {
            SmokingEvent.Create(userId, eventTime, 10)
        };
        var repository = new FakeSmokingEventRepository(events);
        var service = new SmokingStatisticsService(repository);
        var startDate = new DateOnly(2025, 1, 1);
        var endDate = new DateOnly(2025, 1, 31);

        var result = await service.GetStatisticsAsync(userId, startDate, endDate);

        Assert.Equal(31, result.TotalDays);
        Assert.Equal(10, result.TotalCigarettes);
        Assert.Equal(1, result.TotalEvents);
        Assert.Equal(0.32m, result.AverageCigarettesPerDay); // 10/31 ≈ 0.32
        Assert.Equal(0.03m, result.AverageEventsPerDay); // 1/31 ≈ 0.03
        Assert.Single(result.PeakTimeWindows);
        Assert.Equal(14, result.PeakTimeWindows[0].HourStart);
        Assert.Equal(15, result.PeakTimeWindows[0].HourEnd);
    }

    [Fact]
    public async Task GetStatisticsAsync_WithMultipleEvents_AggregatesCorrectly()
    {
        var userId = Guid.NewGuid();
        var events = new List<SmokingEvent>
        {
            SmokingEvent.Create(userId, new DateTime(2025, 1, 10, 8, 0, 0, DateTimeKind.Utc), 5),
            SmokingEvent.Create(userId, new DateTime(2025, 1, 10, 14, 0, 0, DateTimeKind.Utc), 7),
            SmokingEvent.Create(userId, new DateTime(2025, 1, 11, 9, 0, 0, DateTimeKind.Utc), 3),
            SmokingEvent.Create(userId, new DateTime(2025, 1, 12, 20, 0, 0, DateTimeKind.Utc), 4)
        };
        var repository = new FakeSmokingEventRepository(events);
        var service = new SmokingStatisticsService(repository);
        var startDate = new DateOnly(2025, 1, 1);
        var endDate = new DateOnly(2025, 1, 31);

        var result = await service.GetStatisticsAsync(userId, startDate, endDate);

        Assert.Equal(31, result.TotalDays);
        Assert.Equal(19, result.TotalCigarettes); // 5 + 7 + 3 + 4
        Assert.Equal(4, result.TotalEvents);
        Assert.Equal(0.61m, result.AverageCigarettesPerDay); // 19/31 ≈ 0.61
        Assert.Equal(0.13m, result.AverageEventsPerDay); // 4/31 ≈ 0.13
    }

    [Fact]
    public async Task GetStatisticsAsync_FiltersEventsByDateRange()
    {
        var userId = Guid.NewGuid();
        var events = new List<SmokingEvent>
        {
            SmokingEvent.Create(userId, new DateTime(2024, 12, 31, 23, 59, 0, DateTimeKind.Utc), 5), // Before range
            SmokingEvent.Create(userId, new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc), 10), // In range
            SmokingEvent.Create(userId, new DateTime(2025, 1, 15, 12, 0, 0, DateTimeKind.Utc), 8), // In range
            SmokingEvent.Create(userId, new DateTime(2025, 1, 31, 23, 59, 59, DateTimeKind.Utc), 6), // In range
            SmokingEvent.Create(userId, new DateTime(2025, 2, 1, 0, 0, 0, DateTimeKind.Utc), 3) // After range
        };
        var repository = new FakeSmokingEventRepository(events);
        var service = new SmokingStatisticsService(repository);
        var startDate = new DateOnly(2025, 1, 1);
        var endDate = new DateOnly(2025, 1, 31);

        var result = await service.GetStatisticsAsync(userId, startDate, endDate);

        Assert.Equal(24, result.TotalCigarettes); // 10 + 8 + 6 (excludes 5 and 3)
        Assert.Equal(3, result.TotalEvents);
    }

    [Fact]
    public async Task GetStatisticsAsync_CalculatesPeakTimeWindowsCorrectly()
    {
        var userId = Guid.NewGuid();
        var events = new List<SmokingEvent>
        {
            // Morning peak (8:00)
            SmokingEvent.Create(userId, new DateTime(2025, 1, 10, 8, 0, 0, DateTimeKind.Utc), 10),
            SmokingEvent.Create(userId, new DateTime(2025, 1, 11, 8, 30, 0, DateTimeKind.Utc), 8),
            // Afternoon peak (14:00)
            SmokingEvent.Create(userId, new DateTime(2025, 1, 10, 14, 0, 0, DateTimeKind.Utc), 12),
            SmokingEvent.Create(userId, new DateTime(2025, 1, 11, 14, 15, 0, DateTimeKind.Utc), 9),
            SmokingEvent.Create(userId, new DateTime(2025, 1, 12, 14, 45, 0, DateTimeKind.Utc), 7),
            // Evening peak (20:00)
            SmokingEvent.Create(userId, new DateTime(2025, 1, 10, 20, 0, 0, DateTimeKind.Utc), 6),
            SmokingEvent.Create(userId, new DateTime(2025, 1, 11, 20, 30, 0, DateTimeKind.Utc), 5),
            // Random event
            SmokingEvent.Create(userId, new DateTime(2025, 1, 12, 11, 0, 0, DateTimeKind.Utc), 3)
        };
        var repository = new FakeSmokingEventRepository(events);
        var service = new SmokingStatisticsService(repository);
        var startDate = new DateOnly(2025, 1, 1);
        var endDate = new DateOnly(2025, 1, 31);

        var result = await service.GetStatisticsAsync(userId, startDate, endDate);

        Assert.Equal(3, result.PeakTimeWindows.Count);
        
        // First peak: 14:00-15:00 (28 cigarettes: 12 + 9 + 7)
        Assert.Equal(14, result.PeakTimeWindows[0].HourStart);
        Assert.Equal(15, result.PeakTimeWindows[0].HourEnd);
        Assert.Equal(28, result.PeakTimeWindows[0].CigaretteCount);
        Assert.Equal(3, result.PeakTimeWindows[0].EventCount);
        
        // Second peak: 8:00-9:00 (18 cigarettes: 10 + 8)
        Assert.Equal(8, result.PeakTimeWindows[1].HourStart);
        Assert.Equal(9, result.PeakTimeWindows[1].HourEnd);
        Assert.Equal(18, result.PeakTimeWindows[1].CigaretteCount);
        Assert.Equal(2, result.PeakTimeWindows[1].EventCount);
        
        // Third peak: 20:00-21:00 (11 cigarettes: 6 + 5)
        Assert.Equal(20, result.PeakTimeWindows[2].HourStart);
        Assert.Equal(21, result.PeakTimeWindows[2].HourEnd);
        Assert.Equal(11, result.PeakTimeWindows[2].CigaretteCount);
        Assert.Equal(2, result.PeakTimeWindows[2].EventCount);
    }

    [Fact]
    public async Task GetStatisticsAsync_HandlesMidnightWrapInPeakWindows()
    {
        var userId = Guid.NewGuid();
        var events = new List<SmokingEvent>
        {
            // Late night peak (23:00)
            SmokingEvent.Create(userId, new DateTime(2025, 1, 10, 23, 30, 0, DateTimeKind.Utc), 15),
            SmokingEvent.Create(userId, new DateTime(2025, 1, 11, 23, 45, 0, DateTimeKind.Utc), 10)
        };
        var repository = new FakeSmokingEventRepository(events);
        var service = new SmokingStatisticsService(repository);
        var startDate = new DateOnly(2025, 1, 1);
        var endDate = new DateOnly(2025, 1, 31);

        var result = await service.GetStatisticsAsync(userId, startDate, endDate);

        Assert.Single(result.PeakTimeWindows);
        Assert.Equal(23, result.PeakTimeWindows[0].HourStart);
        Assert.Equal(0, result.PeakTimeWindows[0].HourEnd); // Wraps to midnight
    }

    [Fact]
    public async Task GetStatisticsAsync_WithEndDateBeforeStart_ThrowsArgumentException()
    {
        var repository = new FakeSmokingEventRepository([]);
        var service = new SmokingStatisticsService(repository);
        var userId = Guid.NewGuid();
        var startDate = new DateOnly(2025, 1, 31);
        var endDate = new DateOnly(2025, 1, 1);

        await Assert.ThrowsAsync<ArgumentException>(
            async () => await service.GetStatisticsAsync(userId, startDate, endDate));
    }

    [Fact]
    public async Task GetStatisticsAsync_WithEmptyUserId_ThrowsArgumentException()
    {
        var repository = new FakeSmokingEventRepository([]);
        var service = new SmokingStatisticsService(repository);
        var startDate = new DateOnly(2025, 1, 1);
        var endDate = new DateOnly(2025, 1, 31);

        await Assert.ThrowsAsync<ArgumentException>(
            async () => await service.GetStatisticsAsync(Guid.Empty, startDate, endDate));
    }

    [Fact]
    public async Task GetStatisticsAsync_WithSameDayRange_CalculatesOneDayStatistics()
    {
        var userId = Guid.NewGuid();
        var events = new List<SmokingEvent>
        {
            SmokingEvent.Create(userId, new DateTime(2025, 1, 15, 8, 0, 0, DateTimeKind.Utc), 5),
            SmokingEvent.Create(userId, new DateTime(2025, 1, 15, 14, 0, 0, DateTimeKind.Utc), 7),
            SmokingEvent.Create(userId, new DateTime(2025, 1, 15, 20, 0, 0, DateTimeKind.Utc), 3)
        };
        var repository = new FakeSmokingEventRepository(events);
        var service = new SmokingStatisticsService(repository);
        var startDate = new DateOnly(2025, 1, 15);
        var endDate = new DateOnly(2025, 1, 15);

        var result = await service.GetStatisticsAsync(userId, startDate, endDate);

        Assert.Equal(1, result.TotalDays);
        Assert.Equal(15, result.TotalCigarettes); // 5 + 7 + 3
        Assert.Equal(3, result.TotalEvents);
        Assert.Equal(15m, result.AverageCigarettesPerDay); // 15/1 = 15
        Assert.Equal(3m, result.AverageEventsPerDay); // 3/1 = 3
    }

    private sealed class FakeSmokingEventRepository : ISmokingEventRepository
    {
        private readonly List<SmokingEvent> _events;

        public FakeSmokingEventRepository(List<SmokingEvent> events)
        {
            _events = events;
        }

        public Task<SmokingEvent?> FindByIdAsync(Guid id, CancellationToken cancellationToken = default)
        {
            return Task.FromResult<SmokingEvent?>(_events.FirstOrDefault(e => e.Id == id));
        }

        public Task<List<SmokingEvent>> FindByUserIdAsync(Guid userId, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(_events.Where(e => e.UserId == userId).ToList());
        }

        public Task<List<SmokingEvent>> FindByUserIdAndDateRangeAsync(
            Guid userId,
            DateTime startUtc,
            DateTime endUtc,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult(_events
                .Where(e => e.UserId == userId && e.EventTimeUtc >= startUtc && e.EventTimeUtc <= endUtc)
                .ToList());
        }

        public Task AddAsync(SmokingEvent smokingEvent, CancellationToken cancellationToken = default)
        {
            _events.Add(smokingEvent);
            return Task.CompletedTask;
        }

        public void Update(SmokingEvent smokingEvent)
        {
        }

        public void Delete(SmokingEvent smokingEvent)
        {
        }

        public Task SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            return Task.CompletedTask;
        }
    }
}
