namespace QuitSmoking.Domain.QuitPlans;

public sealed class QuitPlanTask
{
    public Guid Id { get; private set; }
    public Guid QuitPlanId { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public DateOnly ScheduledDate { get; private set; }
    public int DayNumber { get; private set; }
    public string? Category { get; private set; }
    public TaskStatus Status { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }
    public DateTime? CompletedAtUtc { get; private set; }

    private QuitPlanTask()
    {
    }

    private QuitPlanTask(
        Guid quitPlanId,
        string title,
        string description,
        DateOnly scheduledDate,
        int dayNumber,
        string? category)
    {
        Id = Guid.NewGuid();
        QuitPlanId = quitPlanId;
        Title = title;
        Description = description;
        ScheduledDate = scheduledDate;
        DayNumber = dayNumber;
        Category = category;
        Status = TaskStatus.Pending;
        CreatedAtUtc = DateTime.UtcNow;
    }

    public static QuitPlanTask Create(
        Guid quitPlanId,
        string title,
        string description,
        DateOnly scheduledDate,
        int dayNumber,
        string? category = null)
    {
        if (quitPlanId == Guid.Empty)
        {
            throw new ArgumentException("Quit plan ID is required.", nameof(quitPlanId));
        }

        if (string.IsNullOrWhiteSpace(title))
        {
            throw new ArgumentException("Title is required.", nameof(title));
        }

        if (dayNumber < 1)
        {
            throw new ArgumentException("Day number must be at least 1.", nameof(dayNumber));
        }

        return new QuitPlanTask(quitPlanId, title, description, scheduledDate, dayNumber, category);
    }

    public void Complete()
    {
        if (Status == TaskStatus.Completed)
        {
            throw new InvalidOperationException("Task is already completed.");
        }

        Status = TaskStatus.Completed;
        CompletedAtUtc = DateTime.UtcNow;
    }

    public void Uncomplete()
    {
        if (Status != TaskStatus.Completed)
        {
            throw new InvalidOperationException("Only completed tasks can be uncompleted.");
        }

        Status = TaskStatus.Pending;
        CompletedAtUtc = null;
    }

    public void Skip()
    {
        if (Status == TaskStatus.Completed)
        {
            throw new InvalidOperationException("Cannot skip a completed task.");
        }

        Status = TaskStatus.Skipped;
    }
}

public enum TaskStatus
{
    Pending = 0,
    Completed = 1,
    Skipped = 2
}
