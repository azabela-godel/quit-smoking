namespace QuitSmoking.Application.Auth;

public enum LoginError
{
    InvalidCredentials
}

public sealed class LoginResult
{
    public bool Succeeded { get; private init; }
    public string? AccessToken { get; private init; }
    public string? RefreshToken { get; private init; }
    public LoginError? Error { get; private init; }
    public string? ErrorMessage { get; private init; }

    private LoginResult()
    {
    }

    public static LoginResult Success(string accessToken, string refreshToken) =>
        new() { Succeeded = true, AccessToken = accessToken, RefreshToken = refreshToken };

    public static LoginResult Failure(LoginError error, string message) =>
        new() { Succeeded = false, Error = error, ErrorMessage = message };
}
