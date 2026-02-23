namespace QuitSmoking.Application.CollectionWindows;

public abstract record CreateCollectionWindowResult
{
    public sealed record Success(Guid Id, Guid UserId, DateOnly StartDate, DateOnly EndDate, DateTime CreatedAtUtc) : CreateCollectionWindowResult;
    public sealed record Failure(string ErrorMessage) : CreateCollectionWindowResult;

    private CreateCollectionWindowResult() { }
}
