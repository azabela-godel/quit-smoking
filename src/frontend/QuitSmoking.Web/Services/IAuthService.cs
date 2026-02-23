namespace QuitSmoking.Web.Services;

public interface IAuthService
{
    Task<AuthResult> RegisterAsync(string email, string password, string? timeZone = null);
    Task<AuthResult> LoginAsync(string email, string password);
    Task<AuthResult> RefreshAsync();
    Task LogoutAsync();
}

public sealed record AuthResult(bool Succeeded, string? ErrorMessage = null);
