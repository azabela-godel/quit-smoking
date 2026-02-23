namespace QuitSmoking.Domain.QuitWindows;

public sealed class QuitWindow
{
    public const int MinimumDurationDays = 7;

    public Guid Id { get; private set; }
    public Guid UserId { get; private set; }
    public DateOnly StartDate { get; private set; }
    public DateOnly EndDate { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }

    private QuitWindow(Guid userId, DateOnly startDate, DateOnly endDate)
    {
        Id = Guid.NewGuid();
        UserId = userId;
        StartDate = startDate;
        EndDate = endDate;
        CreatedAtUtc = DateTime.UtcNow;
    }

    public static QuitWindow Create(Guid userId, DateOnly startDate, DateOnly endDate)
    {
        if (userId == Guid.Empty)
        {
            throw new ArgumentException("User ID is required.", nameof(userId));
        }

        if (endDate < startDate)
        {
            throw new ArgumentException("End date cannot be before start date.", nameof(endDate));
        }

        var duration = endDate.DayNumber - startDate.DayNumber + 1;
        if (duration < MinimumDurationDays)
        {
            throw new ArgumentException($"Quit window must be at least {MinimumDurationDays} days long.", nameof(endDate));
        }

        return new QuitWindow(userId, startDate, endDate);
    }

    public void Update(DateOnly startDate, DateOnly endDate)
    {
        if (endDate < startDate)
        {
            throw new ArgumentException("End date cannot be before start date.", nameof(endDate));
        }

        var duration = endDate.DayNumber - startDate.DayNumber + 1;
        if (duration < MinimumDurationDays)
        {
            throw new ArgumentException($"Quit window must be at least {MinimumDurationDays} days long.", nameof(endDate));
        }

        StartDate = startDate;
        EndDate = endDate;
    }
}
