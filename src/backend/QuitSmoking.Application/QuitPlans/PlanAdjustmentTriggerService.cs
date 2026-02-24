using QuitSmoking.Application.Common;

namespace QuitSmoking.Application.QuitPlans;

public sealed class PlanAdjustmentTriggerService
{
    private readonly IRelapseEventRepository relapseEventRepository;
    private readonly IQuitPlanRepository quitPlanRepository;

    public PlanAdjustmentTriggerService(
        IRelapseEventRepository relapseEventRepository,
        IQuitPlanRepository quitPlanRepository)
    {
        this.relapseEventRepository = relapseEventRepository;
        this.quitPlanRepository = quitPlanRepository;
    }

    public async Task<TriggerEvaluationResult> EvaluateTriggersAsync(
        Guid userId,
        Guid planId,
        CancellationToken cancellationToken = default)
    {
        var plan = await quitPlanRepository.FindByIdAsync(planId, cancellationToken);
        if (plan == null)
        {
            return TriggerEvaluationResult.NotFound();
        }

        if (plan.UserId != userId)
        {
            return TriggerEvaluationResult.Unauthorized();
        }

        var triggers = new List<string>();

        // Check for relapses
        var relapseResult = await CheckRelapseTriggersAsync(userId, plan.AcceptedAtUtc, cancellationToken);
        if (relapseResult.IsTriggered)
        {
            triggers.Add(relapseResult.Reason!);
        }

        // Check for low adherence
        var adherenceResult = CheckAdherenceTriggers(plan);
        if (adherenceResult.IsTriggered)
        {
            triggers.Add(adherenceResult.Reason!);
        }

        if (triggers.Any())
        {
            return TriggerEvaluationResult.Triggered(string.Join("; ", triggers));
        }

        return TriggerEvaluationResult.NotTriggered();
    }

    private async Task<TriggerCheckResult> CheckRelapseTriggersAsync(
        Guid userId,
        DateTime? planAcceptedAt,
        CancellationToken cancellationToken)
    {
        if (planAcceptedAt == null)
        {
            return TriggerCheckResult.NotTriggered();
        }

        var relapses = await relapseEventRepository.FindByUserIdAsync(userId, cancellationToken);
        var relapsesAfterAcceptance = relapses
            .Where(r => r.RelapseTimeUtc >= planAcceptedAt.Value)
            .ToList();

        if (relapsesAfterAcceptance.Count >= 3)
        {
            return TriggerCheckResult.Triggered(
                $"Multiple relapses detected ({relapsesAfterAcceptance.Count} relapses since plan acceptance)");
        }

        return TriggerCheckResult.NotTriggered();
    }

    private TriggerCheckResult CheckAdherenceTriggers(Domain.QuitPlans.QuitPlan plan)
    {
        var now = DateTime.UtcNow;
        var today = DateOnly.FromDateTime(now);

        // Only check adherence if the plan has started
        if (today < plan.StartDate)
        {
            return TriggerCheckResult.NotTriggered();
        }

        // Get tasks that should have been completed by now
        var tasksDue = plan.Tasks
            .Where(t => t.ScheduledDate <= today)
            .ToList();

        if (tasksDue.Count == 0)
        {
            return TriggerCheckResult.NotTriggered();
        }

        var completedTasks = tasksDue.Count(t => t.CompletedAtUtc.HasValue);
        var adherenceRate = (decimal)completedTasks / tasksDue.Count;

        // Trigger if adherence is below 40%
        if (adherenceRate < 0.4m)
        {
            return TriggerCheckResult.Triggered(
                $"Low adherence detected ({Math.Round(adherenceRate * 100, 1)}% completion rate)");
        }

        return TriggerCheckResult.NotTriggered();
    }
}

public sealed record TriggerEvaluationResult
{
    public bool IsTriggered { get; init; }
    public bool IsNotFound { get; init; }
    public bool IsUnauthorized { get; init; }
    public string? Reason { get; init; }

    private TriggerEvaluationResult(bool isTriggered, bool isNotFound, bool isUnauthorized, string? reason)
    {
        IsTriggered = isTriggered;
        IsNotFound = isNotFound;
        IsUnauthorized = isUnauthorized;
        Reason = reason;
    }

    public static TriggerEvaluationResult Triggered(string reason) =>
        new(true, false, false, reason);

    public static TriggerEvaluationResult NotTriggered() =>
        new(false, false, false, null);

    public static TriggerEvaluationResult NotFound() =>
        new(false, true, false, "Plan not found");

    public static TriggerEvaluationResult Unauthorized() =>
        new(false, false, true, "Unauthorized");
}

internal sealed record TriggerCheckResult
{
    public bool IsTriggered { get; init; }
    public string? Reason { get; init; }

    private TriggerCheckResult(bool isTriggered, string? reason)
    {
        IsTriggered = isTriggered;
        Reason = reason;
    }

    public static TriggerCheckResult Triggered(string reason) =>
        new(true, reason);

    public static TriggerCheckResult NotTriggered() =>
        new(false, null);
}
