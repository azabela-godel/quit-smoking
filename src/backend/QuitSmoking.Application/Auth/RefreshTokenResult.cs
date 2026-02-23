namespace QuitSmoking.Application.Auth;

public enum RefreshTokenError
{
    InvalidToken,
    TokenExpired,
    TokenRevoked
}

public sealed class RefreshTokenResult
{
    public bool Succeeded { get; private init; }
    public string? AccessToken { get; private init; }
    public string? NewRefreshToken { get; private init; }
    public RefreshTokenError? Error { get; private init; }
    public string? ErrorMessage { get; private init; }

    private RefreshTokenResult()
    {
    }

    public static RefreshTokenResult Success(string accessToken, string newRefreshToken) =>
        new() { Succeeded = true, AccessToken = accessToken, NewRefreshToken = newRefreshToken };

    public static RefreshTokenResult Failure(RefreshTokenError error, string message) =>
        new() { Succeeded = false, Error = error, ErrorMessage = message };
}
