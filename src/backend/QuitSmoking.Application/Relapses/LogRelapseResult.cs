namespace QuitSmoking.Application.Relapses;

public sealed record LogRelapseResult
{
    public bool Succeeded { get; }
    public Guid? RelapseId { get; }
    public DateTime? RelapseTimeUtc { get; }
    public string? Note { get; }
    public string? ErrorMessage { get; }

    private LogRelapseResult(bool succeeded, Guid? relapseId, DateTime? relapseTimeUtc, string? note, string? errorMessage)
    {
        Succeeded = succeeded;
        RelapseId = relapseId;
        RelapseTimeUtc = relapseTimeUtc;
        Note = note;
        ErrorMessage = errorMessage;
    }

    public static LogRelapseResult Success(Guid relapseId, DateTime relapseTimeUtc, string? note) =>
        new(true, relapseId, relapseTimeUtc, note, null);

    public static LogRelapseResult Failure(string errorMessage) =>
        new(false, null, null, null, errorMessage);
}
