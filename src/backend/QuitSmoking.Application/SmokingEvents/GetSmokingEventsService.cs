using QuitSmoking.Application.Common;
using QuitSmoking.Domain.SmokingEvents;

namespace QuitSmoking.Application.SmokingEvents;

public sealed class GetSmokingEventsService
{
    private readonly ISmokingEventRepository smokingEventRepository;

    public GetSmokingEventsService(ISmokingEventRepository smokingEventRepository)
    {
        this.smokingEventRepository = smokingEventRepository;
    }

    public async Task<List<SmokingEvent>> GetEventsAsync(
        Guid userId,
        DateOnly? fromDate,
        DateOnly? toDate,
        CancellationToken cancellationToken = default)
    {
        if (userId == Guid.Empty)
        {
            throw new ArgumentException("User ID is required.", nameof(userId));
        }

        // If no date range specified, return all events
        if (!fromDate.HasValue && !toDate.HasValue)
        {
            return await smokingEventRepository.FindByUserIdAsync(userId, cancellationToken);
        }

        // Convert DateOnly to DateTime for repository query
        var startUtc = fromDate.HasValue 
            ? fromDate.Value.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc)
            : DateTime.MinValue;

        var endUtc = toDate.HasValue
            ? toDate.Value.ToDateTime(TimeOnly.MaxValue, DateTimeKind.Utc)
            : DateTime.MaxValue;

        return await smokingEventRepository.FindByUserIdAndDateRangeAsync(
            userId,
            startUtc,
            endUtc,
            cancellationToken);
    }
}
