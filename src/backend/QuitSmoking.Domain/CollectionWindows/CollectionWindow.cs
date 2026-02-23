namespace QuitSmoking.Domain.CollectionWindows;

public sealed class CollectionWindow
{
    public Guid Id { get; private set; }
    public Guid UserId { get; private set; }
    public DateOnly StartDate { get; private set; }
    public DateOnly EndDate { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }

    private CollectionWindow()
    {
    }

    private CollectionWindow(Guid userId, DateOnly startDate, DateOnly endDate)
    {
        Id = Guid.NewGuid();
        UserId = userId;
        StartDate = startDate;
        EndDate = endDate;
        CreatedAtUtc = DateTime.UtcNow;
    }

    public static CollectionWindow Create(Guid userId, DateOnly startDate, DateOnly endDate)
    {
        if (userId == Guid.Empty)
        {
            throw new ArgumentException("User ID is required.", nameof(userId));
        }

        if (endDate < startDate)
        {
            throw new ArgumentException("End date cannot be before start date.", nameof(endDate));
        }

        return new CollectionWindow(userId, startDate, endDate);
    }

    public void Update(DateOnly startDate, DateOnly endDate)
    {
        if (endDate < startDate)
        {
            throw new ArgumentException("End date cannot be before start date.", nameof(endDate));
        }

        StartDate = startDate;
        EndDate = endDate;
    }
}
