using Microsoft.EntityFrameworkCore;
using QuitSmoking.Application.Common;
using QuitSmoking.Domain.QuitWindows;

namespace QuitSmoking.Infrastructure.Persistence;

public sealed class QuitWindowRepository : IQuitWindowRepository
{
    private readonly QuitSmokingDbContext dbContext;

    public QuitWindowRepository(QuitSmokingDbContext dbContext)
    {
        this.dbContext = dbContext;
    }

    public Task<QuitWindow?> FindByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return dbContext.QuitWindows.FindAsync([id], cancellationToken).AsTask();
    }

    public Task<QuitWindow?> FindCurrentByUserIdAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        return dbContext.QuitWindows
            .Where(x => x.UserId == userId)
            .OrderByDescending(x => x.CreatedAtUtc)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public Task<List<QuitWindow>> FindAllByUserIdAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        return dbContext.QuitWindows
            .Where(x => x.UserId == userId)
            .OrderByDescending(x => x.CreatedAtUtc)
            .ToListAsync(cancellationToken);
    }

    public Task AddAsync(QuitWindow quitWindow, CancellationToken cancellationToken = default)
    {
        return dbContext.QuitWindows.AddAsync(quitWindow, cancellationToken).AsTask();
    }

    public void Update(QuitWindow quitWindow)
    {
        dbContext.QuitWindows.Update(quitWindow);
    }

    public void Delete(QuitWindow quitWindow)
    {
        dbContext.QuitWindows.Remove(quitWindow);
    }

    public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
