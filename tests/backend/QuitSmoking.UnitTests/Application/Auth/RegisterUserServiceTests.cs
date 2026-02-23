using QuitSmoking.Application.Auth;
using QuitSmoking.Application.Common;
using QuitSmoking.Domain.Users;

namespace QuitSmoking.UnitTests.Application.Auth;

public sealed class RegisterUserServiceTests
{
    [Fact]
    public async Task RegisterAsync_WhenEmailExists_ReturnsDuplicateEmailError()
    {
        var repository = new FakeUserRepository(existsByEmail: true);
        var hasher = new FakePasswordHasher();
        var service = new RegisterUserService(repository, hasher);

        var result = await service.RegisterAsync(new RegisterUserCommand("test@example.com", "ValidPass1!", "UTC"));

        Assert.False(result.Succeeded);
        Assert.Equal(RegisterUserError.DuplicateEmail, result.Error);
    }

    [Fact]
    public async Task RegisterAsync_WhenCommandIsValid_PersistsUser()
    {
        var repository = new FakeUserRepository(existsByEmail: false);
        var hasher = new FakePasswordHasher();
        var service = new RegisterUserService(repository, hasher);

        var result = await service.RegisterAsync(new RegisterUserCommand("test@example.com", "ValidPass1!", "UTC"));

        Assert.True(result.Succeeded);
        Assert.NotNull(repository.AddedUser);
        Assert.Equal("test@example.com", repository.AddedUser!.Email);
        Assert.Equal("HASHED_PASSWORD", repository.AddedUser.PasswordHash);
        Assert.True(repository.SaveChangesCalled);
    }

    private sealed class FakeUserRepository : IUserRepository
    {
        private readonly bool existsByEmail;

        public FakeUserRepository(bool existsByEmail)
        {
            this.existsByEmail = existsByEmail;
        }

        public User? AddedUser { get; private set; }
        public bool SaveChangesCalled { get; private set; }

        public Task<bool> ExistsByNormalizedEmailAsync(string normalizedEmail, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(existsByEmail);
        }

        public Task<User?> FindByNormalizedEmailAsync(string normalizedEmail, CancellationToken cancellationToken = default)
        {
            return Task.FromResult<User?>(null);
        }

        public Task<User?> FindByIdAsync(Guid id, CancellationToken cancellationToken = default)
        {
            return Task.FromResult<User?>(null);
        }

        public Task AddAsync(User user, CancellationToken cancellationToken = default)
        {
            AddedUser = user;
            return Task.CompletedTask;
        }

        public Task SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            SaveChangesCalled = true;
            return Task.CompletedTask;
        }
    }

    private sealed class FakePasswordHasher : IPasswordHasherService
    {
        public string HashPassword(User user, string password)
        {
            return "HASHED_PASSWORD";
        }

        public bool VerifyPassword(User user, string hash, string providedPassword)
        {
            return hash == "HASHED_PASSWORD" && providedPassword == "ValidPass1!";
        }
    }
}
