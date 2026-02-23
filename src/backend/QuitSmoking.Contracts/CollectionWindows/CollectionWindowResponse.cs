namespace QuitSmoking.Contracts.CollectionWindows;

public sealed record CollectionWindowResponse(
    Guid Id,
    Guid UserId,
    DateOnly StartDate,
    DateOnly EndDate,
    DateTime CreatedAtUtc);
