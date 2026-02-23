namespace QuitSmoking.Application.QuitWindows;

public sealed record CreateQuitWindowCommand(
    Guid UserId,
    DateOnly StartDate,
    DateOnly EndDate);
