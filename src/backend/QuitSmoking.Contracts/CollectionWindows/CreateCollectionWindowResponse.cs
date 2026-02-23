namespace QuitSmoking.Contracts.CollectionWindows;

public sealed record CreateCollectionWindowResponse(
    Guid Id,
    Guid UserId,
    DateOnly StartDate,
    DateOnly EndDate,
    DateTime CreatedAtUtc);
