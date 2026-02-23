using QuitSmoking.Application.Common;
using QuitSmoking.Domain.Users;

namespace QuitSmoking.Application.Auth;

public sealed class RegisterUserService
{
    private readonly IUserRepository userRepository;
    private readonly IPasswordHasherService passwordHasher;

    public RegisterUserService(IUserRepository userRepository, IPasswordHasherService passwordHasher)
    {
        this.userRepository = userRepository;
        this.passwordHasher = passwordHasher;
    }

    public async Task<RegisterUserResult> RegisterAsync(RegisterUserCommand command, CancellationToken cancellationToken = default)
    {
        if (!PasswordPolicyValidator.TryValidate(command.Password, out var passwordError))
        {
            return RegisterUserResult.Failure(RegisterUserError.InvalidPassword, passwordError);
        }

        var normalizedEmail = User.NormalizeEmail(command.Email);
        if (await userRepository.ExistsByNormalizedEmailAsync(normalizedEmail, cancellationToken))
        {
            return RegisterUserResult.Failure(RegisterUserError.DuplicateEmail, "A user with this email already exists.");
        }

        var user = User.Create(command.Email, command.TimeZone ?? "UTC");
        var passwordHash = passwordHasher.HashPassword(user, command.Password);
        user.SetPasswordHash(passwordHash);

        await userRepository.AddAsync(user, cancellationToken);
        await userRepository.SaveChangesAsync(cancellationToken);

        return RegisterUserResult.Success(user.Id, user.Email, user.TimeZone);
    }
}
