using QuitSmoking.Application.QuitPlans;
using QuitSmoking.Domain.QuitPlans;

namespace QuitSmoking.Infrastructure.AI;

/// <summary>
/// Deterministic quit plan generator that creates structured plans based on smoking patterns.
/// This serves as a fallback when AI services are unavailable or as a baseline implementation.
/// </summary>
public sealed class DeterministicQuitPlanGenerator : IQuitPlanGenerator
{
    public async Task<QuitPlan> GenerateAsync(
        Guid userId,
        DateOnly startDate,
        DateOnly endDate,
        QuitPlanContext context,
        string? additionalConstraints = null,
        CancellationToken cancellationToken = default)
    {
        var totalDays = endDate.DayNumber - startDate.DayNumber + 1;
        
        if (totalDays < 7)
        {
            throw new ArgumentException("Quit plan must be at least 7 days long.", nameof(endDate));
        }

        // Calculate reduction strategy
        var dailyTarget = context.AverageCigarettesPerDay;
        var reductionPerWeek = dailyTarget / (totalDays / 7.0m);

        var title = $"Gradual Reduction Plan ({startDate:MMM d} - {endDate:MMM d})";
        var description = $"A {totalDays}-day personalized quit plan based on your smoking patterns. " +
                         $"Starting from {context.AverageCigarettesPerDay:F1} cigarettes/day, " +
                         $"with gradual reduction targeting high-risk times.";

        var tasks = new List<QuitPlanTask>();
        var currentDate = startDate;
        var dayNumber = 1;

        // Phase 1: Preparation (first 7-10% of days)
        var preparationDays = Math.Max(1, totalDays / 10);
        for (int i = 0; i < preparationDays && dayNumber <= totalDays; i++)
        {
            tasks.Add(CreateTask(
                "Track Your Triggers",
                "Notice and record the situations, emotions, or times when you feel the urge to smoke. This awareness is key to your success.",
                currentDate,
                dayNumber,
                "Preparation"
            ));
            
            tasks.Add(CreateTask(
                "Plan Your Coping Strategies",
                "Identify 3 alternative actions you can take when you feel a craving (e.g., deep breathing, walk, drink water, call a friend).",
                currentDate,
                dayNumber,
                "Preparation"
            ));

            currentDate = currentDate.AddDays(1);
            dayNumber++;
        }

        // Phase 2: Reduction (middle 60-70% of days)
        var reductionDays = totalDays - preparationDays - Math.Max(7, totalDays / 5);
        var targetReduction = context.AverageCigarettesPerDay;
        
        for (int i = 0; i < reductionDays && dayNumber <= totalDays; i++)
        {
            // Calculate today's target
            var progress = (decimal)i / reductionDays;
            var todayTarget = dailyTarget * (1 - progress * 0.7m); // Reduce by 70% over this phase

            // Morning task
            tasks.Add(CreateTask(
                "Set Today's Goal",
                $"Target: Smoke no more than {Math.Ceiling(todayTarget)} cigarettes today. " +
                "Review your trigger list and prepare your coping strategies.",
                currentDate,
                dayNumber,
                "Reduction"
            ));

            // Address peak smoking times
            if (context.PeakTimeWindows.Any())
            {
                var primaryPeak = context.PeakTimeWindows.First();
                tasks.Add(CreateTask(
                    $"Navigate High-Risk Time ({FormatHour(primaryPeak.HourStart)})",
                    $"This is typically your highest-risk time ({primaryPeak.CigaretteCount} cigarettes). " +
                    "Use your coping strategies proactively. If you smoke, record it without judgment.",
                    currentDate,
                    dayNumber,
                    "Reduction"
                ));
            }

            // Evening reflection
            tasks.Add(CreateTask(
                "Evening Check-In",
                "Record how many cigarettes you smoked today. Celebrate if you met your goal. " +
                "If not, identify one thing you'll try differently tomorrow.",
                currentDate,
                dayNumber,
                "Reduction"
            ));

            currentDate = currentDate.AddDays(1);
            dayNumber++;
        }

        // Phase 3: Quit Maintenance (final 20-30% of days)
        while (dayNumber <= totalDays)
        {
            tasks.Add(CreateTask(
                "Smoke-Free Day Goal",
                "Your goal today is to remain completely smoke-free. Start your day with a commitment and reward yourself for small victories.",
                currentDate,
                dayNumber,
                "Maintenance"
            ));

            if (context.PeakTimeWindows.Any())
            {
                foreach (var peak in context.PeakTimeWindows.Take(2))
                {
                    tasks.Add(CreateTask(
                        $"Stay Strong at {FormatHour(peak.HourStart)}",
                        "Use your strongest coping strategy during this high-risk time. You've come this far!",
                        currentDate,
                        dayNumber,
                        "Maintenance"
                    ));
                }
            }

            tasks.Add(CreateTask(
                "Reflect on Progress",
                "Write down three positive changes you've noticed since reducing/quitting. Share your success with someone supportive.",
                currentDate,
                dayNumber,
                "Maintenance"
            ));

            currentDate = currentDate.AddDays(1);
            dayNumber++;
        }

        // Get next version number (should be calculated from repository, but starting with 1)
        var version = 1;

        var plan = QuitPlan.Create(userId, version, startDate, endDate, title, description, new List<QuitPlanTask>());
        
        // Add task templates to the plan (will be recreated with proper IDs by the service)
        foreach (var task in tasks)
        {
            plan.AddTask(task);
        }
        
        return await Task.FromResult(plan);
    }

    private QuitPlanTask CreateTask(string title, string description, DateOnly scheduledDate, int dayNumber, string category)
    {
        // Create a task with a temporary plan ID - the service will recreate these with proper IDs
        // We use NewGuid() as a placeholder to pass validation
        return QuitPlanTask.Create(Guid.NewGuid(), title, description, scheduledDate, dayNumber, category);
    }

    private string FormatHour(int hour)
    {
        if (hour == 0) return "12:00 AM";
        if (hour < 12) return $"{hour}:00 AM";
        if (hour == 12) return "12:00 PM";
        return $"{hour - 12}:00 PM";
    }
}
