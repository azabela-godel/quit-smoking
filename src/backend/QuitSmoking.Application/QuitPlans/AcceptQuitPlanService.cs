using QuitSmoking.Application.Common;

namespace QuitSmoking.Application.QuitPlans;

public sealed class AcceptQuitPlanService
{
    private readonly IQuitPlanRepository quitPlanRepository;

    public AcceptQuitPlanService(IQuitPlanRepository quitPlanRepository)
    {
        this.quitPlanRepository = quitPlanRepository;
    }

    public async Task<AcceptQuitPlanResult> AcceptAsync(
        Guid planId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        if (planId == Guid.Empty)
        {
            return AcceptQuitPlanResult.Failure("Plan ID is required.");
        }

        if (userId == Guid.Empty)
        {
            return AcceptQuitPlanResult.Failure("User ID is required.");
        }

        var plan = await quitPlanRepository.FindByIdAsync(planId, cancellationToken);

        if (plan == null)
        {
            return AcceptQuitPlanResult.Failure("Plan not found.");
        }

        if (plan.UserId != userId)
        {
            return AcceptQuitPlanResult.Failure("You do not have permission to accept this plan.");
        }

        try
        {
            plan.Accept();
            quitPlanRepository.Update(plan);
            await quitPlanRepository.SaveChangesAsync(cancellationToken);

            return AcceptQuitPlanResult.Success(plan);
        }
        catch (InvalidOperationException ex)
        {
            return AcceptQuitPlanResult.Failure(ex.Message);
        }
    }
}

public sealed record AcceptQuitPlanResult
{
    public bool Succeeded { get; init; }
    public string? ErrorMessage { get; init; }
    public Domain.QuitPlans.QuitPlan? Plan { get; init; }

    private AcceptQuitPlanResult(bool succeeded, string? errorMessage, Domain.QuitPlans.QuitPlan? plan)
    {
        Succeeded = succeeded;
        ErrorMessage = errorMessage;
        Plan = plan;
    }

    public static AcceptQuitPlanResult Success(Domain.QuitPlans.QuitPlan plan) => 
        new(true, null, plan);

    public static AcceptQuitPlanResult Failure(string errorMessage) => 
        new(false, errorMessage, null);
}
