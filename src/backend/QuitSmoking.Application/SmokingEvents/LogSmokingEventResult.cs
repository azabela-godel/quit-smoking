namespace QuitSmoking.Application.SmokingEvents;

public sealed record LogSmokingEventResult
{
    public bool Succeeded { get; }
    public Guid? EventId { get; }
    public DateTime? EventTimeUtc { get; }
    public string? ErrorMessage { get; }

    private LogSmokingEventResult(bool succeeded, Guid? eventId, DateTime? eventTimeUtc, string? errorMessage)
    {
        Succeeded = succeeded;
        EventId = eventId;
        EventTimeUtc = eventTimeUtc;
        ErrorMessage = errorMessage;
    }

    public static LogSmokingEventResult Success(Guid eventId, DateTime eventTimeUtc) =>
        new(true, eventId, eventTimeUtc, null);

    public static LogSmokingEventResult Failure(string errorMessage) =>
        new(false, null, null, errorMessage);
}
