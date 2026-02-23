using QuitSmoking.Domain.SmokingEvents;

namespace QuitSmoking.Application.Common;

public interface ISmokingEventRepository
{
    Task<SmokingEvent?> FindByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<List<SmokingEvent>> FindByUserIdAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<List<SmokingEvent>> FindByUserIdAndDateRangeAsync(
        Guid userId,
        DateTime startUtc,
        DateTime endUtc,
        CancellationToken cancellationToken = default);
    Task AddAsync(SmokingEvent smokingEvent, CancellationToken cancellationToken = default);
    void Update(SmokingEvent smokingEvent);
    void Delete(SmokingEvent smokingEvent);
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
