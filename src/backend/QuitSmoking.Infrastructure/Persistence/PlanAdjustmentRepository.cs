using Microsoft.EntityFrameworkCore;
using QuitSmoking.Application.Common;
using QuitSmoking.Domain.QuitPlans;

namespace QuitSmoking.Infrastructure.Persistence;

public sealed class PlanAdjustmentRepository : IPlanAdjustmentRepository
{
    private readonly QuitSmokingDbContext context;

    public PlanAdjustmentRepository(QuitSmokingDbContext context)
    {
        this.context = context;
    }

    public async Task<PlanAdjustment?> FindByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await context.PlanAdjustments
            .FirstOrDefaultAsync(a => a.Id == id, cancellationToken);
    }

    public async Task<List<PlanAdjustment>> FindByPreviousPlanIdAsync(
        Guid previousPlanId,
        CancellationToken cancellationToken = default)
    {
        return await context.PlanAdjustments
            .Where(a => a.PreviousPlanId == previousPlanId)
            .OrderByDescending(a => a.CreatedAtUtc)
            .ToListAsync(cancellationToken);
    }

    public async Task<List<PlanAdjustment>> FindByNewPlanIdAsync(
        Guid newPlanId,
        CancellationToken cancellationToken = default)
    {
        return await context.PlanAdjustments
            .Where(a => a.NewPlanId == newPlanId)
            .OrderByDescending(a => a.CreatedAtUtc)
            .ToListAsync(cancellationToken);
    }

    public async Task AddAsync(PlanAdjustment adjustment, CancellationToken cancellationToken = default)
    {
        await context.PlanAdjustments.AddAsync(adjustment, cancellationToken);
    }

    public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        await context.SaveChangesAsync(cancellationToken);
    }
}
