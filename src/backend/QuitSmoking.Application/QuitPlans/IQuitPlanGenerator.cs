using QuitSmoking.Domain.QuitPlans;

namespace QuitSmoking.Application.QuitPlans;

public interface IQuitPlanGenerator
{
    Task<QuitPlan> GenerateAsync(
        Guid userId,
        DateOnly startDate,
        DateOnly endDate,
        QuitPlanContext context,
        string? additionalConstraints = null,
        CancellationToken cancellationToken = default);
}

public sealed record QuitPlanContext(
    decimal AverageCigarettesPerDay,
    decimal AverageEventsPerDay,
    List<PeakTimeWindow> PeakTimeWindows,
    int TotalDays
);

public sealed record PeakTimeWindow(
    int HourStart,
    int HourEnd,
    int EventCount,
    int CigaretteCount
);
