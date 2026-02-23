namespace QuitSmoking.Application.SmokingEvents;

public sealed record DeleteSmokingEventResult
{
    public bool Succeeded { get; }
    public string? ErrorMessage { get; }

    private DeleteSmokingEventResult(bool succeeded, string? errorMessage)
    {
        Succeeded = succeeded;
        ErrorMessage = errorMessage;
    }

    public static DeleteSmokingEventResult Success() =>
        new(true, null);

    public static DeleteSmokingEventResult NotFound() =>
        new(false, "Smoking event not found or you do not have permission to delete it.");
}
