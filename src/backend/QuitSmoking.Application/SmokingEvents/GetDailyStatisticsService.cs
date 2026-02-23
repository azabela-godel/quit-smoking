using QuitSmoking.Application.Common;

namespace QuitSmoking.Application.SmokingEvents;

public sealed class GetDailyStatisticsService
{
    private readonly ISmokingEventRepository smokingEventRepository;

    public GetDailyStatisticsService(ISmokingEventRepository smokingEventRepository)
    {
        this.smokingEventRepository = smokingEventRepository;
    }

    public async Task<List<DailyStatistic>> GetDailyStatsAsync(
        Guid userId,
        DateOnly fromDate,
        DateOnly toDate,
        CancellationToken cancellationToken = default)
    {
        if (userId == Guid.Empty)
        {
            throw new ArgumentException("User ID is required.", nameof(userId));
        }

        if (toDate < fromDate)
        {
            throw new ArgumentException("To date cannot be before from date.", nameof(toDate));
        }

        // Get all events in the date range
        var startUtc = fromDate.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var endUtc = toDate.ToDateTime(TimeOnly.MaxValue, DateTimeKind.Utc);

        var events = await smokingEventRepository.FindByUserIdAndDateRangeAsync(
            userId,
            startUtc,
            endUtc,
            cancellationToken);

        // Group by date and aggregate
        var dailyStats = events
            .GroupBy(e => DateOnly.FromDateTime(e.EventTimeUtc))
            .Select(g => new DailyStatistic(
                g.Key,
                g.Sum(e => e.Count),
                g.Count()))
            .OrderBy(s => s.Date)
            .ToList();

        // Fill in missing days with zeros
        var allDays = new List<DailyStatistic>();
        var currentDate = fromDate;
        while (currentDate <= toDate)
        {
            var stat = dailyStats.FirstOrDefault(s => s.Date == currentDate);
            allDays.Add(stat ?? new DailyStatistic(currentDate, 0, 0));
            currentDate = currentDate.AddDays(1);
        }

        return allDays;
    }
}

public sealed record DailyStatistic(DateOnly Date, int TotalCigarettes, int EventCount);
