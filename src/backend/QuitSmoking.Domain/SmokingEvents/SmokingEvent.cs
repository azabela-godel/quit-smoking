namespace QuitSmoking.Domain.SmokingEvents;

public sealed class SmokingEvent
{
    public Guid Id { get; private set; }
    public Guid UserId { get; private set; }
    public DateTime EventTimeUtc { get; private set; }
    public int Count { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }

    private SmokingEvent()
    {
    }

    private SmokingEvent(Guid userId, DateTime eventTimeUtc, int count)
    {
        Id = Guid.NewGuid();
        UserId = userId;
        EventTimeUtc = eventTimeUtc;
        Count = count;
        CreatedAtUtc = DateTime.UtcNow;
    }

    public static SmokingEvent Create(Guid userId, DateTime? eventTimeUtc, int count)
    {
        if (userId == Guid.Empty)
        {
            throw new ArgumentException("User ID is required.", nameof(userId));
        }

        if (count <= 0)
        {
            throw new ArgumentException("Count must be greater than zero.", nameof(count));
        }

        var eventTime = eventTimeUtc ?? DateTime.UtcNow;

        return new SmokingEvent(userId, eventTime, count);
    }

    public void Update(DateTime eventTimeUtc, int count)
    {
        if (count <= 0)
        {
            throw new ArgumentException("Count must be greater than zero.", nameof(count));
        }

        EventTimeUtc = eventTimeUtc;
        Count = count;
    }
}
