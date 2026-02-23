namespace QuitSmoking.Contracts.CollectionWindows;

public sealed record CreateCollectionWindowRequest(
    DateOnly StartDate,
    DateOnly EndDate);
