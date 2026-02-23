namespace QuitSmoking.Domain.Relapses;

public sealed class RelapseEvent
{
    public Guid Id { get; private set; }
    public Guid UserId { get; private set; }
    public DateTime RelapseTimeUtc { get; private set; }
    public string? Note { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }

    private RelapseEvent()
    {
    }

    private RelapseEvent(Guid userId, DateTime relapseTimeUtc, string? note)
    {
        Id = Guid.NewGuid();
        UserId = userId;
        RelapseTimeUtc = relapseTimeUtc;
        Note = note;
        CreatedAtUtc = DateTime.UtcNow;
    }

    public static RelapseEvent Create(Guid userId, DateTime? relapseTimeUtc, string? note)
    {
        if (userId == Guid.Empty)
        {
            throw new ArgumentException("User ID is required.", nameof(userId));
        }

        var relapseTime = relapseTimeUtc ?? DateTime.UtcNow;

        if (!string.IsNullOrWhiteSpace(note) && note.Length > 1000)
        {
            throw new ArgumentException("Note cannot exceed 1000 characters.", nameof(note));
        }

        return new RelapseEvent(userId, relapseTime, note);
    }
}
