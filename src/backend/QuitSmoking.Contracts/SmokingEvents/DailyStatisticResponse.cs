namespace QuitSmoking.Contracts.SmokingEvents;

public sealed record DailyStatisticResponse(
    DateOnly Date,
    int TotalCigarettes,
    int EventCount);
