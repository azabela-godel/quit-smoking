using QuitSmoking.Application.Common;
using QuitSmoking.Domain.SmokingEvents;

namespace QuitSmoking.Application.Statistics;

public sealed class SmokingStatisticsService
{
    private readonly ISmokingEventRepository smokingEventRepository;

    public SmokingStatisticsService(ISmokingEventRepository smokingEventRepository)
    {
        this.smokingEventRepository = smokingEventRepository;
    }

    public async Task<SmokingStatistics> GetStatisticsAsync(
        Guid userId,
        DateOnly startDate,
        DateOnly endDate,
        CancellationToken cancellationToken = default)
    {
        if (userId == Guid.Empty)
        {
            throw new ArgumentException("User ID is required.", nameof(userId));
        }

        if (endDate < startDate)
        {
            throw new ArgumentException("End date cannot be before start date.", nameof(endDate));
        }

        // Get all events for the user
        var events = await smokingEventRepository.FindByUserIdAsync(userId, cancellationToken);

        // Filter events within the date range
        var startDateTime = startDate.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var endDateTime = endDate.ToDateTime(TimeOnly.MaxValue, DateTimeKind.Utc);

        var filteredEvents = events
            .Where(e => e.EventTimeUtc >= startDateTime && e.EventTimeUtc <= endDateTime)
            .ToList();

        var totalDays = endDate.DayNumber - startDate.DayNumber + 1;
        var totalCigarettes = filteredEvents.Sum(e => e.Count);
        var totalEvents = filteredEvents.Count;

        var avgCigarettesPerDay = totalDays > 0 ? (decimal)totalCigarettes / totalDays : 0;
        var avgEventsPerDay = totalDays > 0 ? (decimal)totalEvents / totalDays : 0;

        var peakTimeWindows = CalculatePeakTimeWindows(filteredEvents);

        return new SmokingStatistics(
            startDate,
            endDate,
            totalDays,
            totalCigarettes,
            totalEvents,
            Math.Round(avgCigarettesPerDay, 2),
            Math.Round(avgEventsPerDay, 2),
            peakTimeWindows);
    }

    private List<PeakTimeWindow> CalculatePeakTimeWindows(List<SmokingEvent> events)
    {
        if (events.Count == 0)
        {
            return new List<PeakTimeWindow>();
        }

        // Group events by hour of day
        var hourlyStats = events
            .GroupBy(e => e.EventTimeUtc.Hour)
            .Select(g => new
            {
                Hour = g.Key,
                EventCount = g.Count(),
                CigaretteCount = g.Sum(e => e.Count)
            })
            .OrderByDescending(x => x.CigaretteCount)
            .ToList();

        // Find top 3 peak hours and create 2-hour windows around them
        var peakWindows = new List<PeakTimeWindow>();
        var processedHours = new HashSet<int>();

        foreach (var hourStat in hourlyStats.Take(3))
        {
            if (processedHours.Contains(hourStat.Hour))
            {
                continue;
            }

            // Create a 2-hour window centered on the peak hour
            var hourStart = hourStat.Hour;
            var hourEnd = (hourStat.Hour + 1) % 24;

            // Calculate total events and cigarettes for this window
            var windowEvents = events.Where(e =>
            {
                var hour = e.EventTimeUtc.Hour;
                if (hourEnd > hourStart)
                {
                    return hour >= hourStart && hour <= hourEnd;
                }
                else // Window crosses midnight
                {
                    return hour >= hourStart || hour <= hourEnd;
                }
            }).ToList();

            var eventCount = windowEvents.Count;
            var cigaretteCount = windowEvents.Sum(e => e.Count);

            peakWindows.Add(new PeakTimeWindow(hourStart, hourEnd, eventCount, cigaretteCount));

            processedHours.Add(hourStart);
            processedHours.Add(hourEnd);
        }

        return peakWindows.OrderByDescending(w => w.CigaretteCount).ToList();
    }
}
