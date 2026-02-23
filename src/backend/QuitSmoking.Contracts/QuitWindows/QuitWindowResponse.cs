namespace QuitSmoking.Contracts.QuitWindows;

public sealed record QuitWindowResponse(
    Guid Id,
    Guid UserId,
    DateOnly StartDate,
    DateOnly EndDate,
    DateTime CreatedAtUtc);
