using QuitSmoking.Domain.Users;

namespace QuitSmoking.Application.Common;

public interface IPasswordHasherService
{
    string HashPassword(User user, string password);
    bool VerifyPassword(User user, string hash, string providedPassword);
}
