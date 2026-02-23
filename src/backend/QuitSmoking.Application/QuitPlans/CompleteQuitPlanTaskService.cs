using QuitSmoking.Application.Common;

namespace QuitSmoking.Application.QuitPlans;

public sealed class CompleteQuitPlanTaskService
{
    private readonly IQuitPlanRepository quitPlanRepository;

    public CompleteQuitPlanTaskService(IQuitPlanRepository quitPlanRepository)
    {
        this.quitPlanRepository = quitPlanRepository;
    }

    public async Task<CompleteTaskResult> CompleteAsync(
        Guid taskId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        if (taskId == Guid.Empty)
        {
            return CompleteTaskResult.Failure("Task ID is required.");
        }

        if (userId == Guid.Empty)
        {
            return CompleteTaskResult.Failure("User ID is required.");
        }

        // Find the plan that contains this task
        var plans = await quitPlanRepository.FindAllByUserIdAsync(userId, cancellationToken);
        var plan = plans.FirstOrDefault(p => p.Tasks.Any(t => t.Id == taskId));

        if (plan == null)
        {
            return CompleteTaskResult.Failure("Task not found or you do not have permission to complete it.");
        }

        var task = plan.Tasks.FirstOrDefault(t => t.Id == taskId);
        if (task == null)
        {
            return CompleteTaskResult.Failure("Task not found.");
        }

        try
        {
            task.Complete();
            quitPlanRepository.Update(plan);
            await quitPlanRepository.SaveChangesAsync(cancellationToken);

            return CompleteTaskResult.Success(task);
        }
        catch (InvalidOperationException ex)
        {
            return CompleteTaskResult.Failure(ex.Message);
        }
    }

    public async Task<CompleteTaskResult> UncompleteAsync(
        Guid taskId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        if (taskId == Guid.Empty)
        {
            return CompleteTaskResult.Failure("Task ID is required.");
        }

        if (userId == Guid.Empty)
        {
            return CompleteTaskResult.Failure("User ID is required.");
        }

        // Find the plan that contains this task
        var plans = await quitPlanRepository.FindAllByUserIdAsync(userId, cancellationToken);
        var plan = plans.FirstOrDefault(p => p.Tasks.Any(t => t.Id == taskId));

        if (plan == null)
        {
            return CompleteTaskResult.Failure("Task not found or you do not have permission to uncomplete it.");
        }

        var task = plan.Tasks.FirstOrDefault(t => t.Id == taskId);
        if (task == null)
        {
            return CompleteTaskResult.Failure("Task not found.");
        }

        try
        {
            task.Uncomplete();
            quitPlanRepository.Update(plan);
            await quitPlanRepository.SaveChangesAsync(cancellationToken);

            return CompleteTaskResult.Success(task);
        }
        catch (InvalidOperationException ex)
        {
            return CompleteTaskResult.Failure(ex.Message);
        }
    }
}

public sealed record CompleteTaskResult
{
    public bool Succeeded { get; init; }
    public string? ErrorMessage { get; init; }
    public Domain.QuitPlans.QuitPlanTask? Task { get; init; }

    private CompleteTaskResult(bool succeeded, string? errorMessage, Domain.QuitPlans.QuitPlanTask? task)
    {
        Succeeded = succeeded;
        ErrorMessage = errorMessage;
        Task = task;
    }

    public static CompleteTaskResult Success(Domain.QuitPlans.QuitPlanTask task) => 
        new(true, null, task);

    public static CompleteTaskResult Failure(string errorMessage) => 
        new(false, errorMessage, null);
}
