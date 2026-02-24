namespace QuitSmoking.Application.Statistics;

public sealed class StatisticsComparisonService
{
    private readonly SmokingStatisticsService smokingStatisticsService;

    public StatisticsComparisonService(SmokingStatisticsService smokingStatisticsService)
    {
        this.smokingStatisticsService = smokingStatisticsService;
    }

    public async Task<StatisticsComparison> CompareStatisticsAsync(
        Guid userId,
        DateOnly baselineStartDate,
        DateOnly baselineEndDate,
        DateOnly currentStartDate,
        DateOnly currentEndDate,
        CancellationToken cancellationToken = default)
    {
        if (userId == Guid.Empty)
        {
            throw new ArgumentException("User ID is required.", nameof(userId));
        }

        // Validate date ranges
        if (baselineEndDate < baselineStartDate)
        {
            throw new ArgumentException("Baseline end date cannot be before baseline start date.", nameof(baselineEndDate));
        }

        if (currentEndDate < currentStartDate)
        {
            throw new ArgumentException("Current end date cannot be before current start date.", nameof(currentEndDate));
        }

        // Get statistics for both periods
        var baselineStats = await smokingStatisticsService.GetStatisticsAsync(
            userId,
            baselineStartDate,
            baselineEndDate,
            cancellationToken);

        var currentStats = await smokingStatisticsService.GetStatisticsAsync(
            userId,
            currentStartDate,
            currentEndDate,
            cancellationToken);

        // Calculate comparison metrics
        var comparisonMetrics = CalculateComparisonMetrics(baselineStats, currentStats);

        return new StatisticsComparison(
            baselineStats,
            currentStats,
            comparisonMetrics);
    }

    private static ComparisonMetrics CalculateComparisonMetrics(
        SmokingStatistics baseline,
        SmokingStatistics current)
    {
        // Calculate reduction percentages
        // Formula: ((baseline - current) / baseline) * 100
        // Positive percentage means reduction (improvement)
        // Negative percentage means increase (worsening)

        var cigarettesPerDayReduction = CalculateReductionPercent(
            baseline.AverageCigarettesPerDay,
            current.AverageCigarettesPerDay);

        var eventsPerDayReduction = CalculateReductionPercent(
            baseline.AverageEventsPerDay,
            current.AverageEventsPerDay);

        var totalCigarettesReduction = CalculateReductionPercent(
            baseline.TotalCigarettes,
            current.TotalCigarettes);

        // Calculate absolute differences
        var cigarettesPerDayDifference = baseline.AverageCigarettesPerDay - current.AverageCigarettesPerDay;
        var eventsPerDayDifference = baseline.AverageEventsPerDay - current.AverageEventsPerDay;

        return new ComparisonMetrics(
            cigarettesPerDayReduction,
            eventsPerDayReduction,
            totalCigarettesReduction,
            cigarettesPerDayDifference,
            eventsPerDayDifference);
    }

    private static decimal CalculateReductionPercent(decimal baselineValue, decimal currentValue)
    {
        // If baseline is zero, we can't calculate a percentage
        if (baselineValue == 0)
        {
            // If current is also zero, no change (0%)
            if (currentValue == 0)
                return 0m;
            
            // If baseline was 0 but current is not, that's technically an increase
            // Return a special value indicating infinite increase (we'll use -100% to indicate worsening)
            return -100m;
        }

        var reduction = ((baselineValue - currentValue) / baselineValue) * 100m;
        
        // Round to 2 decimal places
        return Math.Round(reduction, 2);
    }
}
