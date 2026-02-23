using QuitSmoking.Domain.Users;

namespace QuitSmoking.Application.Common;

public interface IJwtTokenService
{
    /// <summary>Returns a signed JWT access token for the given user.</summary>
    string GenerateAccessToken(User user);

    /// <summary>Returns a cryptographically-random opaque refresh token (not hashed).</summary>
    string GenerateRefreshToken();

    /// <summary>Returns the SHA-256 hex hash of a raw refresh token for safe storage.</summary>
    string HashToken(string rawToken);
}
