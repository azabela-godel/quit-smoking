using QuitSmoking.Application.Common;
using QuitSmoking.Application.Statistics;

namespace QuitSmoking.Application.QuitPlans;

public sealed class GenerateQuitPlanService
{
    private readonly IQuitPlanRepository quitPlanRepository;
    private readonly SmokingStatisticsService statisticsService;
    private readonly IQuitPlanGenerator planGenerator;

    public GenerateQuitPlanService(
        IQuitPlanRepository quitPlanRepository,
        SmokingStatisticsService statisticsService,
        IQuitPlanGenerator planGenerator)
    {
        this.quitPlanRepository = quitPlanRepository;
        this.statisticsService = statisticsService;
        this.planGenerator = planGenerator;
    }

    public async Task<GenerateQuitPlanResult> GenerateAsync(
        Guid userId,
        DateOnly startDate,
        DateOnly endDate,
        DateOnly? collectionStartDate = null,
        DateOnly? collectionEndDate = null,
        string? additionalConstraints = null,
        CancellationToken cancellationToken = default)
    {
        if (userId == Guid.Empty)
        {
            return GenerateQuitPlanResult.Failure("User ID is required.");
        }

        if (endDate < startDate)
        {
            return GenerateQuitPlanResult.Failure("End date cannot be before start date.");
        }

        if (startDate < DateOnly.FromDateTime(DateTime.Today))
        {
            return GenerateQuitPlanResult.Failure("Start date cannot be in the past.");
        }

        // Use collection window dates or plan dates for statistics
        var statsStartDate = collectionStartDate ?? startDate.AddDays(-30);
        var statsEndDate = collectionEndDate ?? startDate.AddDays(-1);

        // Get smoking statistics to inform the plan
        var statistics = await statisticsService.GetStatisticsAsync(
            userId,
            statsStartDate,
            statsEndDate,
            cancellationToken);

        // Build context for the plan generator
        var context = new QuitPlanContext(
            statistics.AverageCigarettesPerDay,
            statistics.AverageEventsPerDay,
            statistics.PeakTimeWindows.Select(p => new PeakTimeWindow(
                p.HourStart,
                p.HourEnd,
                p.EventCount,
                p.CigaretteCount
            )).ToList(),
            statistics.TotalDays
        );

        // Get next version number
        var existingPlans = await quitPlanRepository.FindAllByUserIdAsync(userId, cancellationToken);
        var nextVersion = existingPlans.Any() ? existingPlans.Max(p => p.Version) + 1 : 1;

        // Generate the plan
        var plan = await planGenerator.GenerateAsync(
            userId,
            startDate,
            endDate,
            context,
            additionalConstraints,
            cancellationToken);

        // Create the plan with correct version (without tasks first)
        var planWithVersion = Domain.QuitPlans.QuitPlan.Create(
            userId,
            nextVersion,
            plan.StartDate,
            plan.EndDate,
            plan.Title,
            plan.Description,
            new List<Domain.QuitPlans.QuitPlanTask>()
        );

        // Now create tasks with the correct QuitPlanId and add them to the plan
        foreach (var taskTemplate in plan.Tasks)
        {
            var task = Domain.QuitPlans.QuitPlanTask.Create(
                planWithVersion.Id, // Use the new plan's Id
                taskTemplate.Title,
                taskTemplate.Description,
                taskTemplate.ScheduledDate,
                taskTemplate.DayNumber,
                taskTemplate.Category
            );
            planWithVersion.AddTask(task);
        }

        // Save to repository
        await quitPlanRepository.AddAsync(planWithVersion, cancellationToken);
        await quitPlanRepository.SaveChangesAsync(cancellationToken);

        return GenerateQuitPlanResult.Success(planWithVersion);
    }
}

public sealed record GenerateQuitPlanResult
{
    public bool Succeeded { get; init; }
    public string? ErrorMessage { get; init; }
    public Domain.QuitPlans.QuitPlan? Plan { get; init; }

    private GenerateQuitPlanResult(bool succeeded, string? errorMessage, Domain.QuitPlans.QuitPlan? plan)
    {
        Succeeded = succeeded;
        ErrorMessage = errorMessage;
        Plan = plan;
    }

    public static GenerateQuitPlanResult Success(Domain.QuitPlans.QuitPlan plan) => 
        new(true, null, plan);

    public static GenerateQuitPlanResult Failure(string errorMessage) => 
        new(false, errorMessage, null);
}
