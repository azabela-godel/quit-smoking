namespace QuitSmoking.Contracts.QuitPlans;

public sealed record AdjustQuitPlanResponse(
    Guid NewPlanId,
    int NewVersion,
    int PreviousVersion,
    string TriggerType,
    string Reason,
    DateOnly StartDate,
    DateOnly EndDate,
    string Title,
    string Description,
    List<QuitPlanTaskResponse> Tasks);
