using QuitSmoking.Application.Common;
using QuitSmoking.Application.QuitWindows;
using QuitSmoking.Domain.QuitWindows;

namespace QuitSmoking.UnitTests.Application.QuitWindows;

public sealed class CreateQuitWindowServiceTests
{
    [Fact]
    public async Task ExecuteAsync_WithValidCommand_ShouldPersistQuitWindow()
    {
        // Arrange
        var repository = new FakeQuitWindowRepository();
        var service = new CreateQuitWindowService(repository);
        var userId = Guid.NewGuid();
        var startDate = new DateOnly(2025, 3, 1);
        var endDate = new DateOnly(2025, 3, 31);
        var command = new CreateQuitWindowCommand(userId, startDate, endDate);

        // Act
        var result = await service.ExecuteAsync(command);

        // Assert
        Assert.IsType<CreateQuitWindowResult.Success>(result);
        var success = (CreateQuitWindowResult.Success)result;
        Assert.NotEqual(Guid.Empty, success.Id);
        Assert.Equal(userId, success.UserId);
        Assert.Equal(startDate, success.StartDate);
        Assert.Equal(endDate, success.EndDate);
        Assert.NotNull(repository.AddedQuitWindow);
        Assert.True(repository.SaveChangesCalled);
    }

    [Fact]
    public async Task ExecuteAsync_WithEndDateBeforeStartDate_ShouldReturnFailure()
    {
        // Arrange
        var repository = new FakeQuitWindowRepository();
        var service = new CreateQuitWindowService(repository);
        var userId = Guid.NewGuid();
        var startDate = new DateOnly(2025, 3, 31);
        var endDate = new DateOnly(2025, 3, 1);
        var command = new CreateQuitWindowCommand(userId, startDate, endDate);

        // Act
        var result = await service.ExecuteAsync(command);

        // Assert
        Assert.IsType<CreateQuitWindowResult.Failure>(result);
        var failure = (CreateQuitWindowResult.Failure)result;
        Assert.Contains("End date cannot be before start date", failure.ErrorMessage);
        Assert.Null(repository.AddedQuitWindow);
        Assert.False(repository.SaveChangesCalled);
    }

    [Fact]
    public async Task ExecuteAsync_WithWindowShorterThanMinimum_ShouldReturnFailure()
    {
        // Arrange
        var repository = new FakeQuitWindowRepository();
        var service = new CreateQuitWindowService(repository);
        var userId = Guid.NewGuid();
        var startDate = new DateOnly(2025, 3, 1);
        var endDate = new DateOnly(2025, 3, 5); // Only 5 days
        var command = new CreateQuitWindowCommand(userId, startDate, endDate);

        // Act
        var result = await service.ExecuteAsync(command);

        // Assert
        Assert.IsType<CreateQuitWindowResult.Failure>(result);
        var failure = (CreateQuitWindowResult.Failure)result;
        Assert.Contains("must be at least 7 days", failure.ErrorMessage);
        Assert.Null(repository.AddedQuitWindow);
        Assert.False(repository.SaveChangesCalled);
    }

    [Fact]
    public async Task ExecuteAsync_WithEmptyUserId_ShouldReturnFailure()
    {
        // Arrange
        var repository = new FakeQuitWindowRepository();
        var service = new CreateQuitWindowService(repository);
        var userId = Guid.Empty;
        var startDate = new DateOnly(2025, 3, 1);
        var endDate = new DateOnly(2025, 3, 31);
        var command = new CreateQuitWindowCommand(userId, startDate, endDate);

        // Act
        var result = await service.ExecuteAsync(command);

        // Assert
        Assert.IsType<CreateQuitWindowResult.Failure>(result);
        var failure = (CreateQuitWindowResult.Failure)result;
        Assert.Contains("User ID is required", failure.ErrorMessage);
        Assert.Null(repository.AddedQuitWindow);
        Assert.False(repository.SaveChangesCalled);
    }
}

public sealed class GetCurrentQuitWindowServiceTests
{
    [Fact]
    public async Task ExecuteAsync_WithExistingWindow_ShouldReturnDto()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var quitWindow = QuitWindow.Create(
            userId,
            new DateOnly(2025, 3, 1),
            new DateOnly(2025, 3, 31));
        var repository = new FakeQuitWindowRepository { CurrentWindow = quitWindow };
        var service = new GetCurrentQuitWindowService(repository);

        // Act
        var dto = await service.ExecuteAsync(userId);

        // Assert
        Assert.NotNull(dto);
        Assert.Equal(quitWindow.Id, dto.Id);
        Assert.Equal(quitWindow.UserId, dto.UserId);
        Assert.Equal(quitWindow.StartDate, dto.StartDate);
        Assert.Equal(quitWindow.EndDate, dto.EndDate);
        Assert.Equal(quitWindow.CreatedAtUtc, dto.CreatedAtUtc);
    }

    [Fact]
    public async Task ExecuteAsync_WithNoWindow_ShouldReturnNull()
    {
        // Arrange
        var repository = new FakeQuitWindowRepository { CurrentWindow = null };
        var service = new GetCurrentQuitWindowService(repository);
        var userId = Guid.NewGuid();

        // Act
        var dto = await service.ExecuteAsync(userId);

        // Assert
        Assert.Null(dto);
    }
}

internal sealed class FakeQuitWindowRepository : IQuitWindowRepository
{
    public QuitWindow? AddedQuitWindow { get; private set; }
    public bool SaveChangesCalled { get; private set; }
    public QuitWindow? CurrentWindow { get; set; }

    public Task<QuitWindow?> FindByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return Task.FromResult<QuitWindow?>(null);
    }

    public Task<QuitWindow?> FindCurrentByUserIdAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(CurrentWindow);
    }

    public Task<List<QuitWindow>> FindAllByUserIdAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(new List<QuitWindow>());
    }

    public Task AddAsync(QuitWindow quitWindow, CancellationToken cancellationToken = default)
    {
        AddedQuitWindow = quitWindow;
        return Task.CompletedTask;
    }

    public void Update(QuitWindow quitWindow)
    {
    }

    public void Delete(QuitWindow quitWindow)
    {
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        SaveChangesCalled = true;
        return Task.CompletedTask;
    }
}
