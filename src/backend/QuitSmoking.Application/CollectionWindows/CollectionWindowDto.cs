namespace QuitSmoking.Application.CollectionWindows;

public sealed record CollectionWindowDto(
    Guid Id,
    Guid UserId,
    DateOnly StartDate,
    DateOnly EndDate,
    DateTime CreatedAtUtc);
