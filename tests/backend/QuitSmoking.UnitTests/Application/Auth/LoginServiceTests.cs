using QuitSmoking.Application.Auth;
using QuitSmoking.Application.Common;
using QuitSmoking.Domain.Users;

namespace QuitSmoking.UnitTests.Application.Auth;

public sealed class LoginServiceTests
{
    [Fact]
    public async Task LoginAsync_WhenUserNotFound_ReturnsInvalidCredentials()
    {
        var userRepository = new FakeUserRepository(user: null);
        var passwordHasher = new FakePasswordHasher(verifyResult: false);
        var jwtService = new FakeJwtTokenService();
        var refreshTokenRepository = new FakeRefreshTokenRepository();

        var service = new LoginService(userRepository, passwordHasher, jwtService, refreshTokenRepository);
        var result = await service.LoginAsync(new LoginCommand("nobody@example.com", "pass"));

        Assert.False(result.Succeeded);
        Assert.Equal(LoginError.InvalidCredentials, result.Error);
    }

    [Fact]
    public async Task LoginAsync_WhenPasswordWrong_ReturnsInvalidCredentials()
    {
        var user = User.Create("user@example.com", "UTC");
        user.SetPasswordHash("HASHED_PASSWORD");

        var userRepository = new FakeUserRepository(user: user);
        var passwordHasher = new FakePasswordHasher(verifyResult: false);
        var jwtService = new FakeJwtTokenService();
        var refreshTokenRepository = new FakeRefreshTokenRepository();

        var service = new LoginService(userRepository, passwordHasher, jwtService, refreshTokenRepository);
        var result = await service.LoginAsync(new LoginCommand("user@example.com", "wrongpass"));

        Assert.False(result.Succeeded);
        Assert.Equal(LoginError.InvalidCredentials, result.Error);
    }

    [Fact]
    public async Task LoginAsync_WhenCredentialsValid_ReturnsTokensAndPersistsRefreshToken()
    {
        var user = User.Create("user@example.com", "UTC");
        user.SetPasswordHash("HASHED_PASSWORD");

        var userRepository = new FakeUserRepository(user: user);
        var passwordHasher = new FakePasswordHasher(verifyResult: true);
        var jwtService = new FakeJwtTokenService();
        var refreshTokenRepository = new FakeRefreshTokenRepository();

        var service = new LoginService(userRepository, passwordHasher, jwtService, refreshTokenRepository);
        var result = await service.LoginAsync(new LoginCommand("user@example.com", "ValidPass1!"));

        Assert.True(result.Succeeded);
        Assert.NotNull(result.AccessToken);
        Assert.NotNull(result.RefreshToken);
        Assert.True(refreshTokenRepository.SaveChangesCalled);
        Assert.NotNull(refreshTokenRepository.AddedToken);
        Assert.Equal(user.Id, refreshTokenRepository.AddedToken!.UserId);
    }

    // ─── Fakes ───────────────────────────────────────────────────────────────

    private sealed class FakeUserRepository : IUserRepository
    {
        private readonly User? user;

        public FakeUserRepository(User? user) => this.user = user;

        public Task<bool> ExistsByNormalizedEmailAsync(string normalizedEmail, CancellationToken cancellationToken = default) =>
            Task.FromResult(false);

        public Task<User?> FindByNormalizedEmailAsync(string normalizedEmail, CancellationToken cancellationToken = default) =>
            Task.FromResult(user);

        public Task<User?> FindByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(user?.Id == id ? user : null);

        public Task AddAsync(User u, CancellationToken cancellationToken = default) => Task.CompletedTask;

        public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class FakePasswordHasher : IPasswordHasherService
    {
        private readonly bool verifyResult;

        public FakePasswordHasher(bool verifyResult) => this.verifyResult = verifyResult;

        public string HashPassword(User user, string password) => "HASHED_PASSWORD";

        public bool VerifyPassword(User user, string hash, string providedPassword) => verifyResult;
    }

    private sealed class FakeJwtTokenService : IJwtTokenService
    {
        public string GenerateAccessToken(User user) => "FAKE_ACCESS_TOKEN";

        public string GenerateRefreshToken() => "FAKE_RAW_REFRESH_TOKEN";

        public string HashToken(string rawToken) => $"HASH_{rawToken}";
    }

    private sealed class FakeRefreshTokenRepository : IRefreshTokenRepository
    {
        public RefreshToken? AddedToken { get; private set; }
        public bool SaveChangesCalled { get; private set; }

        public Task<RefreshToken?> FindByHashAsync(string tokenHash, CancellationToken cancellationToken = default) =>
            Task.FromResult<RefreshToken?>(null);

        public async Task AddAsync(RefreshToken token, CancellationToken cancellationToken = default)
        {
            AddedToken = token;
            await Task.CompletedTask;
        }

        public Task SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            SaveChangesCalled = true;
            return Task.CompletedTask;
        }
    }
}
