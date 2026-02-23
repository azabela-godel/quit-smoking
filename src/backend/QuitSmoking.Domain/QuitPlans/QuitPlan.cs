namespace QuitSmoking.Domain.QuitPlans;

public sealed class QuitPlan
{
    public Guid Id { get; private set; }
    public Guid UserId { get; private set; }
    public int Version { get; private set; }
    public DateOnly StartDate { get; private set; }
    public DateOnly EndDate { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public PlanStatus Status { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }
    public DateTime? AcceptedAtUtc { get; private set; }
    
    private readonly List<QuitPlanTask> _tasks = new();
    public IReadOnlyList<QuitPlanTask> Tasks => _tasks.AsReadOnly();

    private QuitPlan()
    {
    }

    private QuitPlan(
        Guid userId,
        int version,
        DateOnly startDate,
        DateOnly endDate,
        string title,
        string description)
    {
        Id = Guid.NewGuid();
        UserId = userId;
        Version = version;
        StartDate = startDate;
        EndDate = endDate;
        Title = title;
        Description = description;
        Status = PlanStatus.Draft;
        CreatedAtUtc = DateTime.UtcNow;
    }

    public static QuitPlan Create(
        Guid userId,
        int version,
        DateOnly startDate,
        DateOnly endDate,
        string title,
        string description,
        List<QuitPlanTask> tasks)
    {
        if (userId == Guid.Empty)
        {
            throw new ArgumentException("User ID is required.", nameof(userId));
        }

        if (version < 1)
        {
            throw new ArgumentException("Version must be at least 1.", nameof(version));
        }

        if (endDate < startDate)
        {
            throw new ArgumentException("End date cannot be before start date.", nameof(endDate));
        }

        if (string.IsNullOrWhiteSpace(title))
        {
            throw new ArgumentException("Title is required.", nameof(title));
        }

        var plan = new QuitPlan(userId, version, startDate, endDate, title, description);
        
        if (tasks != null && tasks.Any())
        {
            foreach (var task in tasks)
            {
                plan._tasks.Add(task);
            }
        }

        return plan;
    }

    public void Accept()
    {
        if (Status == PlanStatus.Accepted)
        {
            throw new InvalidOperationException("Plan has already been accepted.");
        }

        Status = PlanStatus.Accepted;
        AcceptedAtUtc = DateTime.UtcNow;
    }

    public void AddTask(QuitPlanTask task)
    {
        if (task == null)
        {
            throw new ArgumentNullException(nameof(task));
        }

        _tasks.Add(task);
    }
}

public enum PlanStatus
{
    Draft = 0,
    Accepted = 1,
    Completed = 2,
    Abandoned = 3
}
