namespace QuitSmoking.Application.QuitWindows;

public abstract record CreateQuitWindowResult
{
    public sealed record Success(Guid Id, Guid UserId, DateOnly StartDate, DateOnly EndDate, DateTime CreatedAtUtc) : CreateQuitWindowResult;
    public sealed record Failure(string ErrorMessage) : CreateQuitWindowResult;

    private CreateQuitWindowResult() { }
}
