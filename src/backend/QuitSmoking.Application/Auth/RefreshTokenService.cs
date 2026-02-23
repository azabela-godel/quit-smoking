using QuitSmoking.Application.Common;
using QuitSmoking.Domain.Users;

namespace QuitSmoking.Application.Auth;

public sealed class RefreshTokenService
{
    private static readonly TimeSpan RefreshTokenLifetime = TimeSpan.FromDays(30);

    private readonly IUserRepository userRepository;
    private readonly IJwtTokenService jwtTokenService;
    private readonly IRefreshTokenRepository refreshTokenRepository;

    public RefreshTokenService(
        IUserRepository userRepository,
        IJwtTokenService jwtTokenService,
        IRefreshTokenRepository refreshTokenRepository)
    {
        this.userRepository = userRepository;
        this.jwtTokenService = jwtTokenService;
        this.refreshTokenRepository = refreshTokenRepository;
    }

    public async Task<RefreshTokenResult> RefreshAsync(
        RefreshTokenCommand command,
        CancellationToken cancellationToken = default)
    {
        var tokenHash = jwtTokenService.HashToken(command.RefreshToken);
        var stored = await refreshTokenRepository.FindByHashAsync(tokenHash, cancellationToken);

        if (stored is null)
        {
            return RefreshTokenResult.Failure(RefreshTokenError.InvalidToken, "Refresh token is invalid.");
        }

        if (stored.IsRevoked)
        {
            return RefreshTokenResult.Failure(RefreshTokenError.TokenRevoked, "Refresh token has been revoked.");
        }

        if (stored.IsExpired)
        {
            return RefreshTokenResult.Failure(RefreshTokenError.TokenExpired, "Refresh token has expired.");
        }

        // Revoke the consumed token (rotation)
        stored.Revoke();

        // Issue a new refresh token
        var rawNewRefreshToken = jwtTokenService.GenerateRefreshToken();
        var newTokenHash = jwtTokenService.HashToken(rawNewRefreshToken);
        var newRefreshToken = RefreshToken.Create(stored.UserId, newTokenHash, RefreshTokenLifetime);

        await refreshTokenRepository.AddAsync(newRefreshToken, cancellationToken);
        await refreshTokenRepository.SaveChangesAsync(cancellationToken);

        var user = await userRepository.FindByIdAsync(stored.UserId, cancellationToken);

        if (user is null)
        {
            return RefreshTokenResult.Failure(RefreshTokenError.InvalidToken, "Associated user not found.");
        }

        var accessToken = jwtTokenService.GenerateAccessToken(user);
        return RefreshTokenResult.Success(accessToken, rawNewRefreshToken);
    }
}
