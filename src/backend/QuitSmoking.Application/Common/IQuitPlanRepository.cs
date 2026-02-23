using QuitSmoking.Domain.QuitPlans;

namespace QuitSmoking.Application.Common;

public interface IQuitPlanRepository
{
    Task<QuitPlan?> FindByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<QuitPlan?> FindCurrentByUserIdAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<QuitPlan?> FindLatestByUserIdAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<List<QuitPlan>> FindAllByUserIdAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<QuitPlan?> FindByUserIdAndVersionAsync(Guid userId, int version, CancellationToken cancellationToken = default);
    Task AddAsync(QuitPlan quitPlan, CancellationToken cancellationToken = default);
    void Update(QuitPlan quitPlan);
    void Delete(QuitPlan quitPlan);
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
