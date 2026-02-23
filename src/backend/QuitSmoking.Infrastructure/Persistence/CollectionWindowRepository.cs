using Microsoft.EntityFrameworkCore;
using QuitSmoking.Application.Common;
using QuitSmoking.Domain.CollectionWindows;

namespace QuitSmoking.Infrastructure.Persistence;

public sealed class CollectionWindowRepository : ICollectionWindowRepository
{
    private readonly QuitSmokingDbContext dbContext;

    public CollectionWindowRepository(QuitSmokingDbContext dbContext)
    {
        this.dbContext = dbContext;
    }

    public Task<CollectionWindow?> FindByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return dbContext.CollectionWindows.FindAsync([id], cancellationToken).AsTask();
    }

    public Task<CollectionWindow?> FindCurrentByUserIdAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        return dbContext.CollectionWindows
            .Where(x => x.UserId == userId)
            .OrderByDescending(x => x.CreatedAtUtc)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public Task<List<CollectionWindow>> FindAllByUserIdAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        return dbContext.CollectionWindows
            .Where(x => x.UserId == userId)
            .OrderByDescending(x => x.CreatedAtUtc)
            .ToListAsync(cancellationToken);
    }

    public Task AddAsync(CollectionWindow collectionWindow, CancellationToken cancellationToken = default)
    {
        return dbContext.CollectionWindows.AddAsync(collectionWindow, cancellationToken).AsTask();
    }

    public void Update(CollectionWindow collectionWindow)
    {
        dbContext.CollectionWindows.Update(collectionWindow);
    }

    public void Delete(CollectionWindow collectionWindow)
    {
        dbContext.CollectionWindows.Remove(collectionWindow);
    }

    public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
