using Microsoft.EntityFrameworkCore;
using QuitSmoking.Application.Common;
using QuitSmoking.Domain.Relapses;

namespace QuitSmoking.Infrastructure.Persistence;

public sealed class RelapseEventRepository : IRelapseEventRepository
{
    private readonly QuitSmokingDbContext dbContext;

    public RelapseEventRepository(QuitSmokingDbContext dbContext)
    {
        this.dbContext = dbContext;
    }

    public Task<RelapseEvent?> FindByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return dbContext.RelapseEvents.FindAsync([id], cancellationToken).AsTask();
    }

    public Task<List<RelapseEvent>> FindByUserIdAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        return dbContext.RelapseEvents
            .Where(x => x.UserId == userId)
            .OrderByDescending(x => x.RelapseTimeUtc)
            .ToListAsync(cancellationToken);
    }

    public Task AddAsync(RelapseEvent relapseEvent, CancellationToken cancellationToken = default)
    {
        return dbContext.RelapseEvents.AddAsync(relapseEvent, cancellationToken).AsTask();
    }

    public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
