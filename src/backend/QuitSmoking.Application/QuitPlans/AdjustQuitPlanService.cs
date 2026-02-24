using QuitSmoking.Application.Common;
using QuitSmoking.Domain.QuitPlans;

namespace QuitSmoking.Application.QuitPlans;

public sealed class AdjustQuitPlanService
{
    private readonly IQuitPlanRepository quitPlanRepository;
    private readonly IPlanAdjustmentRepository planAdjustmentRepository;
    private readonly GenerateQuitPlanService generateQuitPlanService;
    private readonly PlanAdjustmentTriggerService triggerService;

    public AdjustQuitPlanService(
        IQuitPlanRepository quitPlanRepository,
        IPlanAdjustmentRepository planAdjustmentRepository,
        GenerateQuitPlanService generateQuitPlanService,
        PlanAdjustmentTriggerService triggerService)
    {
        this.quitPlanRepository = quitPlanRepository;
        this.planAdjustmentRepository = planAdjustmentRepository;
        this.generateQuitPlanService = generateQuitPlanService;
        this.triggerService = triggerService;
    }

    public async Task<AdjustQuitPlanResult> AdjustAsync(
        Guid planId,
        Guid userId,
        string? manualReason = null,
        CancellationToken cancellationToken = default)
    {
        if (planId == Guid.Empty)
        {
            return AdjustQuitPlanResult.Failure("Plan ID is required.");
        }

        if (userId == Guid.Empty)
        {
            return AdjustQuitPlanResult.Failure("User ID is required.");
        }

        var currentPlan = await quitPlanRepository.FindByIdAsync(planId, cancellationToken);
        if (currentPlan == null)
        {
            return AdjustQuitPlanResult.Failure("Plan not found.");
        }

        if (currentPlan.UserId != userId)
        {
            return AdjustQuitPlanResult.Failure("You do not have permission to adjust this plan.");
        }

        // Determine trigger type and reason
        string triggerType;
        string reason;

        if (!string.IsNullOrWhiteSpace(manualReason))
        {
            triggerType = TriggerType.Manual;
            reason = manualReason;
        }
        else
        {
            var evaluation = await triggerService.EvaluateTriggersAsync(userId, planId, cancellationToken);
            
            if (evaluation.IsNotFound)
            {
                return AdjustQuitPlanResult.Failure("Plan not found.");
            }

            if (evaluation.IsUnauthorized)
            {
                return AdjustQuitPlanResult.Failure("Unauthorized.");
            }

            if (!evaluation.IsTriggered)
            {
                return AdjustQuitPlanResult.Failure(
                    "No adjustment triggers detected. Plan adjustment is not needed at this time.");
            }

            // Determine primary trigger type from reason
            triggerType = evaluation.Reason!.Contains("relapse", StringComparison.OrdinalIgnoreCase)
                ? TriggerType.Relapse
                : TriggerType.LowAdherence;
            reason = evaluation.Reason!;
        }

        try
        {
            // Generate a new plan with the same date range
            var generateResult = await generateQuitPlanService.GenerateAsync(
                userId,
                currentPlan.StartDate,
                currentPlan.EndDate,
                additionalConstraints: $"This is an adjusted plan due to: {reason}. Consider the user's recent challenges and provide more supportive strategies.",
                cancellationToken: cancellationToken);

            if (!generateResult.Succeeded)
            {
                return AdjustQuitPlanResult.Failure(
                    generateResult.ErrorMessage ?? "Failed to generate adjusted plan.");
            }

            var newPlan = generateResult.Plan!;

            // Create adjustment record
            var adjustment = PlanAdjustment.Create(
                currentPlan.Id,
                newPlan.Id,
                triggerType,
                reason);

            await planAdjustmentRepository.AddAsync(adjustment, cancellationToken);
            await planAdjustmentRepository.SaveChangesAsync(cancellationToken);

            return AdjustQuitPlanResult.Success(newPlan, adjustment, currentPlan.Version);
        }
        catch (Exception ex)
        {
            return AdjustQuitPlanResult.Failure($"Error adjusting plan: {ex.Message}");
        }
    }
}

public sealed record AdjustQuitPlanResult
{
    public bool Succeeded { get; init; }
    public string? ErrorMessage { get; init; }
    public Domain.QuitPlans.QuitPlan? NewPlan { get; init; }
    public PlanAdjustment? Adjustment { get; init; }
    public int? PreviousVersion { get; init; }

    private AdjustQuitPlanResult(
        bool succeeded,
        string? errorMessage,
        Domain.QuitPlans.QuitPlan? newPlan,
        PlanAdjustment? adjustment,
        int? previousVersion)
    {
        Succeeded = succeeded;
        ErrorMessage = errorMessage;
        NewPlan = newPlan;
        Adjustment = adjustment;
        PreviousVersion = previousVersion;
    }

    public static AdjustQuitPlanResult Success(
        Domain.QuitPlans.QuitPlan newPlan,
        PlanAdjustment adjustment,
        int previousVersion) =>
        new(true, null, newPlan, adjustment, previousVersion);

    public static AdjustQuitPlanResult Failure(string errorMessage) =>
        new(false, errorMessage, null, null, null);
}
