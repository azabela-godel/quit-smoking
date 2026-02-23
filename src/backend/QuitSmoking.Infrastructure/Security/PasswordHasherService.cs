using Microsoft.AspNetCore.Identity;
using QuitSmoking.Application.Common;
using QuitSmoking.Domain.Users;

namespace QuitSmoking.Infrastructure.Security;

public sealed class PasswordHasherService : IPasswordHasherService
{
    private readonly PasswordHasher<User> passwordHasher = new();

    public string HashPassword(User user, string password)
    {
        return passwordHasher.HashPassword(user, password);
    }

    public bool VerifyPassword(User user, string hash, string providedPassword)
    {
        var result = passwordHasher.VerifyHashedPassword(user, hash, providedPassword);
        return result != PasswordVerificationResult.Failed;
    }
}
