namespace QuitSmoking.Contracts.Statistics;

public sealed record SmokingStatisticsResponse(
    DateOnly StartDate,
    DateOnly EndDate,
    int TotalDays,
    int TotalCigarettes,
    int TotalEvents,
    decimal AverageCigarettesPerDay,
    decimal AverageEventsPerDay,
    List<PeakTimeWindowResponse> PeakTimeWindows);

public sealed record PeakTimeWindowResponse(
    int HourStart,
    int HourEnd,
    int EventCount,
    int CigaretteCount);
