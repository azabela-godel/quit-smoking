namespace QuitSmoking.Application.QuitWindows;

public sealed record QuitWindowDto(
    Guid Id,
    Guid UserId,
    DateOnly StartDate,
    DateOnly EndDate,
    DateTime CreatedAtUtc);
