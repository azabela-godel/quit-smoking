using QuitSmoking.Application.Common;
using QuitSmoking.Domain.Users;

namespace QuitSmoking.Application.Auth;

public sealed class LoginService
{
    private static readonly TimeSpan RefreshTokenLifetime = TimeSpan.FromDays(30);

    private readonly IUserRepository userRepository;
    private readonly IPasswordHasherService passwordHasher;
    private readonly IJwtTokenService jwtTokenService;
    private readonly IRefreshTokenRepository refreshTokenRepository;

    public LoginService(
        IUserRepository userRepository,
        IPasswordHasherService passwordHasher,
        IJwtTokenService jwtTokenService,
        IRefreshTokenRepository refreshTokenRepository)
    {
        this.userRepository = userRepository;
        this.passwordHasher = passwordHasher;
        this.jwtTokenService = jwtTokenService;
        this.refreshTokenRepository = refreshTokenRepository;
    }

    public async Task<LoginResult> LoginAsync(LoginCommand command, CancellationToken cancellationToken = default)
    {
        var normalizedEmail = User.NormalizeEmail(command.Email);
        var user = await userRepository.FindByNormalizedEmailAsync(normalizedEmail, cancellationToken);

        if (user is null || !passwordHasher.VerifyPassword(user, user.PasswordHash, command.Password))
        {
            return LoginResult.Failure(LoginError.InvalidCredentials, "Invalid email or password.");
        }

        var rawRefreshToken = jwtTokenService.GenerateRefreshToken();
        var tokenHash = jwtTokenService.HashToken(rawRefreshToken);
        var refreshToken = RefreshToken.Create(user.Id, tokenHash, RefreshTokenLifetime);

        await refreshTokenRepository.AddAsync(refreshToken, cancellationToken);
        await refreshTokenRepository.SaveChangesAsync(cancellationToken);

        var accessToken = jwtTokenService.GenerateAccessToken(user);

        return LoginResult.Success(accessToken, rawRefreshToken);
    }
}
