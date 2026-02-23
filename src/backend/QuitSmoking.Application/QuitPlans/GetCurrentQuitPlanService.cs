using QuitSmoking.Application.Common;
using QuitSmoking.Domain.QuitPlans;

namespace QuitSmoking.Application.QuitPlans;

public sealed class GetCurrentQuitPlanService
{
    private readonly IQuitPlanRepository quitPlanRepository;

    public GetCurrentQuitPlanService(IQuitPlanRepository quitPlanRepository)
    {
        this.quitPlanRepository = quitPlanRepository;
    }

    public async Task<QuitPlan?> GetCurrentAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        if (userId == Guid.Empty)
        {
            throw new ArgumentException("User ID is required.", nameof(userId));
        }

        return await quitPlanRepository.FindCurrentByUserIdAsync(userId, cancellationToken);
    }

    public async Task<QuitPlan?> GetLatestAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        if (userId == Guid.Empty)
        {
            throw new ArgumentException("User ID is required.", nameof(userId));
        }

        return await quitPlanRepository.FindLatestByUserIdAsync(userId, cancellationToken);
    }
}
