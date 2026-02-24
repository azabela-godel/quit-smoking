namespace QuitSmoking.Contracts.Statistics;

public sealed record StatisticsComparisonResponse(
    SmokingStatisticsResponse Baseline,
    SmokingStatisticsResponse Current,
    ComparisonMetrics Comparison);

public sealed record ComparisonMetrics(
    decimal CigarettesPerDayReductionPercent,
    decimal EventsPerDayReductionPercent,
    decimal TotalCigarettesReductionPercent,
    int CigarettesPerDayDifference,
    decimal EventsPerDayDifference);
