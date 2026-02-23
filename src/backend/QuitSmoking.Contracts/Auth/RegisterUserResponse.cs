namespace QuitSmoking.Contracts.Auth;

public sealed record RegisterUserResponse(Guid UserId, string Email, string TimeZone);
