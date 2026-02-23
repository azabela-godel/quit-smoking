namespace QuitSmoking.Contracts.QuitWindows;

public sealed record CreateQuitWindowResponse(
    Guid Id,
    Guid UserId,
    DateOnly StartDate,
    DateOnly EndDate,
    DateTime CreatedAtUtc);
