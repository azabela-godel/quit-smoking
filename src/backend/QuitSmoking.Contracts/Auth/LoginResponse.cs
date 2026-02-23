namespace QuitSmoking.Contracts.Auth;

public sealed record LoginResponse(string AccessToken, string RefreshToken);
