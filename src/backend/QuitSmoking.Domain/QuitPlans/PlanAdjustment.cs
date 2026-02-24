namespace QuitSmoking.Domain.QuitPlans;

public sealed class PlanAdjustment
{
    public Guid Id { get; private set; }
    public Guid PreviousPlanId { get; private set; }
    public Guid NewPlanId { get; private set; }
    public string TriggerType { get; private set; } = string.Empty;
    public string Reason { get; private set; } = string.Empty;
    public DateTime CreatedAtUtc { get; private set; }

    private PlanAdjustment()
    {
    }

    private PlanAdjustment(
        Guid previousPlanId,
        Guid newPlanId,
        string triggerType,
        string reason)
    {
        Id = Guid.NewGuid();
        PreviousPlanId = previousPlanId;
        NewPlanId = newPlanId;
        TriggerType = triggerType;
        Reason = reason;
        CreatedAtUtc = DateTime.UtcNow;
    }

    public static PlanAdjustment Create(
        Guid previousPlanId,
        Guid newPlanId,
        string triggerType,
        string reason)
    {
        if (previousPlanId == Guid.Empty)
        {
            throw new ArgumentException("Previous plan ID is required.", nameof(previousPlanId));
        }

        if (newPlanId == Guid.Empty)
        {
            throw new ArgumentException("New plan ID is required.", nameof(newPlanId));
        }

        if (string.IsNullOrWhiteSpace(triggerType))
        {
            throw new ArgumentException("Trigger type is required.", nameof(triggerType));
        }

        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new ArgumentException("Reason is required.", nameof(reason));
        }

        return new PlanAdjustment(previousPlanId, newPlanId, triggerType, reason);
    }
}

public static class TriggerType
{
    public const string Relapse = "Relapse";
    public const string LowAdherence = "LowAdherence";
    public const string Manual = "Manual";
}
