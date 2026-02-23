using Microsoft.EntityFrameworkCore;
using QuitSmoking.Application.Common;
using QuitSmoking.Domain.SmokingEvents;

namespace QuitSmoking.Infrastructure.Persistence;

public sealed class SmokingEventRepository : ISmokingEventRepository
{
    private readonly QuitSmokingDbContext dbContext;

    public SmokingEventRepository(QuitSmokingDbContext dbContext)
    {
        this.dbContext = dbContext;
    }

    public Task<SmokingEvent?> FindByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return dbContext.SmokingEvents.FindAsync([id], cancellationToken).AsTask();
    }

    public Task<List<SmokingEvent>> FindByUserIdAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        return dbContext.SmokingEvents
            .Where(x => x.UserId == userId)
            .OrderByDescending(x => x.EventTimeUtc)
            .ToListAsync(cancellationToken);
    }

    public Task<List<SmokingEvent>> FindByUserIdAndDateRangeAsync(
        Guid userId,
        DateTime startUtc,
        DateTime endUtc,
        CancellationToken cancellationToken = default)
    {
        return dbContext.SmokingEvents
            .Where(x => x.UserId == userId && x.EventTimeUtc >= startUtc && x.EventTimeUtc <= endUtc)
            .OrderByDescending(x => x.EventTimeUtc)
            .ToListAsync(cancellationToken);
    }

    public Task AddAsync(SmokingEvent smokingEvent, CancellationToken cancellationToken = default)
    {
        return dbContext.SmokingEvents.AddAsync(smokingEvent, cancellationToken).AsTask();
    }

    public void Update(SmokingEvent smokingEvent)
    {
        dbContext.SmokingEvents.Update(smokingEvent);
    }

    public void Delete(SmokingEvent smokingEvent)
    {
        dbContext.SmokingEvents.Remove(smokingEvent);
    }

    public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
