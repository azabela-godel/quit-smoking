namespace QuitSmoking.Contracts.QuitWindows;

public sealed record CreateQuitWindowRequest(
    DateOnly StartDate,
    DateOnly EndDate);
