namespace QuitSmoking.Application.Auth;

public enum RegisterUserError
{
    None = 0,
    InvalidPassword = 1,
    DuplicateEmail = 2
}

public sealed class RegisterUserResult
{
    private RegisterUserResult(bool succeeded, RegisterUserError error, Guid? userId, string? email, string? timeZone, string? errorMessage)
    {
        Succeeded = succeeded;
        Error = error;
        UserId = userId;
        Email = email;
        TimeZone = timeZone;
        ErrorMessage = errorMessage;
    }

    public bool Succeeded { get; }
    public RegisterUserError Error { get; }
    public Guid? UserId { get; }
    public string? Email { get; }
    public string? TimeZone { get; }
    public string? ErrorMessage { get; }

    public static RegisterUserResult Success(Guid userId, string email, string timeZone)
        => new(true, RegisterUserError.None, userId, email, timeZone, null);

    public static RegisterUserResult Failure(RegisterUserError error, string errorMessage)
        => new(false, error, null, null, null, errorMessage);
}
