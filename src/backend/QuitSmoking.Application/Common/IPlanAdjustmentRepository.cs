using QuitSmoking.Domain.QuitPlans;

namespace QuitSmoking.Application.Common;

public interface IPlanAdjustmentRepository
{
    Task<PlanAdjustment?> FindByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<List<PlanAdjustment>> FindByPreviousPlanIdAsync(Guid previousPlanId, CancellationToken cancellationToken = default);
    Task<List<PlanAdjustment>> FindByNewPlanIdAsync(Guid newPlanId, CancellationToken cancellationToken = default);
    Task AddAsync(PlanAdjustment adjustment, CancellationToken cancellationToken = default);
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
