using Microsoft.EntityFrameworkCore;
using QuitSmoking.Application.Common;
using QuitSmoking.Domain.QuitPlans;

namespace QuitSmoking.Infrastructure.Persistence;

public sealed class QuitPlanRepository : IQuitPlanRepository
{
    private readonly QuitSmokingDbContext context;

    public QuitPlanRepository(QuitSmokingDbContext context)
    {
        this.context = context;
    }

    public async Task<QuitPlan?> FindByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await context.QuitPlans
            .Include(p => p.Tasks)
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
    }

    public async Task<QuitPlan?> FindCurrentByUserIdAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        return await context.QuitPlans
            .Include(p => p.Tasks)
            .Where(p => p.UserId == userId && p.Status == PlanStatus.Accepted)
            .OrderByDescending(p => p.Version)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<QuitPlan?> FindLatestByUserIdAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        return await context.QuitPlans
            .Include(p => p.Tasks)
            .Where(p => p.UserId == userId && (p.Status == PlanStatus.Draft || p.Status == PlanStatus.Accepted))
            .OrderByDescending(p => p.Version)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<List<QuitPlan>> FindAllByUserIdAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        return await context.QuitPlans
            .Include(p => p.Tasks)
            .Where(p => p.UserId == userId)
            .OrderByDescending(p => p.Version)
            .ToListAsync(cancellationToken);
    }

    public async Task<QuitPlan?> FindByUserIdAndVersionAsync(Guid userId, int version, CancellationToken cancellationToken = default)
    {
        return await context.QuitPlans
            .Include(p => p.Tasks)
            .FirstOrDefaultAsync(p => p.UserId == userId && p.Version == version, cancellationToken);
    }

    public async Task AddAsync(QuitPlan quitPlan, CancellationToken cancellationToken = default)
    {
        await context.QuitPlans.AddAsync(quitPlan, cancellationToken);
    }

    public void Update(QuitPlan quitPlan)
    {
        context.QuitPlans.Update(quitPlan);
    }

    public void Delete(QuitPlan quitPlan)
    {
        context.QuitPlans.Remove(quitPlan);
    }

    public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        await context.SaveChangesAsync(cancellationToken);
    }
}
