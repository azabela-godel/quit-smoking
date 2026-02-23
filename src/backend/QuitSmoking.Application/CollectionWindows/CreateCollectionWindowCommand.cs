namespace QuitSmoking.Application.CollectionWindows;

public sealed record CreateCollectionWindowCommand(
    Guid UserId,
    DateOnly StartDate,
    DateOnly EndDate);
