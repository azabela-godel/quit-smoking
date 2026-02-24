namespace QuitSmoking.Application.Statistics;

public sealed record StatisticsComparison(
    SmokingStatistics Baseline,
    SmokingStatistics Current,
    ComparisonMetrics Metrics);

public sealed record ComparisonMetrics(
    decimal CigarettesPerDayReductionPercent,
    decimal EventsPerDayReductionPercent,
    decimal TotalCigarettesReductionPercent,
    decimal CigarettesPerDayDifference,
    decimal EventsPerDayDifference);
