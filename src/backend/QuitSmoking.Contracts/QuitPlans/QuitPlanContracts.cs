namespace QuitSmoking.Contracts.QuitPlans;

public sealed record GenerateQuitPlanRequest(
    DateOnly StartDate,
    DateOnly EndDate,
    string? AdditionalConstraints = null
);

public sealed record GenerateQuitPlanResponse(
    Guid Id,
    int Version,
    DateOnly StartDate,
    DateOnly EndDate,
    string Title,
    string Description,
    string Status,
    DateTime CreatedAtUtc,
    List<QuitPlanTaskResponse> Tasks
);

public sealed record QuitPlanResponse(
    Guid Id,
    int Version,
    DateOnly StartDate,
    DateOnly EndDate,
    string Title,
    string Description,
    string Status,
    DateTime CreatedAtUtc,
    DateTime? AcceptedAtUtc,
    List<QuitPlanTaskResponse> Tasks
);

public sealed record QuitPlanTaskResponse(
    Guid Id,
    string Title,
    string Description,
    DateOnly ScheduledDate,
    int DayNumber,
    string? Category,
    string Status,
    DateTime? CompletedAtUtc
);

public sealed record AcceptPlanResponse(
    Guid Id,
    string Status,
    DateTime AcceptedAtUtc
);

public sealed record CompleteTaskResponse(
    Guid Id,
    string Status,
    DateTime? CompletedAtUtc
);
