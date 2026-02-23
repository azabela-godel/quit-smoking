namespace QuitSmoking.Application.Auth;

public sealed record RegisterUserCommand(string Email, string Password, string? TimeZone);
