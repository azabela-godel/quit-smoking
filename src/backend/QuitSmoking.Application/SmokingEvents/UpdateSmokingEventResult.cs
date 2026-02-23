namespace QuitSmoking.Application.SmokingEvents;

public sealed record UpdateSmokingEventResult
{
    public bool Succeeded { get; }
    public string? ErrorMessage { get; }

    private UpdateSmokingEventResult(bool succeeded, string? errorMessage)
    {
        Succeeded = succeeded;
        ErrorMessage = errorMessage;
    }

    public static UpdateSmokingEventResult Success() =>
        new(true, null);

    public static UpdateSmokingEventResult Failure(string errorMessage) =>
        new(false, errorMessage);

    public static UpdateSmokingEventResult NotFound() =>
        new(false, "Smoking event not found or you do not have permission to modify it.");
}
