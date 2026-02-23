namespace QuitSmoking.Application.Statistics;

public sealed record SmokingStatistics(
    DateOnly StartDate,
    DateOnly EndDate,
    int TotalDays,
    int TotalCigarettes,
    int TotalEvents,
    decimal AverageCigarettesPerDay,
    decimal AverageEventsPerDay,
    List<PeakTimeWindow> PeakTimeWindows);

public sealed record PeakTimeWindow(
    int HourStart,
    int HourEnd,
    int EventCount,
    int CigaretteCount);
