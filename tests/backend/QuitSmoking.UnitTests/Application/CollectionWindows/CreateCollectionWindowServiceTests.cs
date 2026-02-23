using QuitSmoking.Application.CollectionWindows;
using QuitSmoking.Application.Common;
using QuitSmoking.Domain.CollectionWindows;

namespace QuitSmoking.UnitTests.Application.CollectionWindows;

public sealed class CreateCollectionWindowServiceTests
{
    [Fact]
    public async Task ExecuteAsync_WithValidCommand_ShouldPersistCollectionWindow()
    {
        // Arrange
        var repository = new FakeCollectionWindowRepository();
        var service = new CreateCollectionWindowService(repository);
        var userId = Guid.NewGuid();
        var startDate = new DateOnly(2025, 1, 1);
        var endDate = new DateOnly(2025, 1, 31);
        var command = new CreateCollectionWindowCommand(userId, startDate, endDate);

        // Act
        var result = await service.ExecuteAsync(command);

        // Assert
        Assert.IsType<CreateCollectionWindowResult.Success>(result);
        var success = (CreateCollectionWindowResult.Success)result;
        Assert.NotEqual(Guid.Empty, success.Id);
        Assert.Equal(userId, success.UserId);
        Assert.Equal(startDate, success.StartDate);
        Assert.Equal(endDate, success.EndDate);
        Assert.NotNull(repository.AddedCollectionWindow);
        Assert.True(repository.SaveChangesCalled);
    }

    [Fact]
    public async Task ExecuteAsync_WithEndDateBeforeStartDate_ShouldReturnFailure()
    {
        // Arrange
        var repository = new FakeCollectionWindowRepository();
        var service = new CreateCollectionWindowService(repository);
        var userId = Guid.NewGuid();
        var startDate = new DateOnly(2025, 1, 31);
        var endDate = new DateOnly(2025, 1, 1);
        var command = new CreateCollectionWindowCommand(userId, startDate, endDate);

        // Act
        var result = await service.ExecuteAsync(command);

        // Assert
        Assert.IsType<CreateCollectionWindowResult.Failure>(result);
        var failure = (CreateCollectionWindowResult.Failure)result;
        Assert.Contains("End date cannot be before start date", failure.ErrorMessage);
        Assert.Null(repository.AddedCollectionWindow);
        Assert.False(repository.SaveChangesCalled);
    }

    [Fact]
    public async Task ExecuteAsync_WithEmptyUserId_ShouldReturnFailure()
    {
        // Arrange
        var repository = new FakeCollectionWindowRepository();
        var service = new CreateCollectionWindowService(repository);
        var userId = Guid.Empty;
        var startDate = new DateOnly(2025, 1, 1);
        var endDate = new DateOnly(2025, 1, 31);
        var command = new CreateCollectionWindowCommand(userId, startDate, endDate);

        // Act
        var result = await service.ExecuteAsync(command);

        // Assert
        Assert.IsType<CreateCollectionWindowResult.Failure>(result);
        var failure = (CreateCollectionWindowResult.Failure)result;
        Assert.Contains("User ID is required", failure.ErrorMessage);
        Assert.Null(repository.AddedCollectionWindow);
        Assert.False(repository.SaveChangesCalled);
    }
}

public sealed class GetCurrentCollectionWindowServiceTests
{
    [Fact]
    public async Task ExecuteAsync_WithExistingWindow_ShouldReturnDto()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var collectionWindow = CollectionWindow.Create(
            userId,
            new DateOnly(2025, 1, 1),
            new DateOnly(2025, 1, 31));
        var repository = new FakeCollectionWindowRepository { CurrentWindow = collectionWindow };
        var service = new GetCurrentCollectionWindowService(repository);

        // Act
        var dto = await service.ExecuteAsync(userId);

        // Assert
        Assert.NotNull(dto);
        Assert.Equal(collectionWindow.Id, dto.Id);
        Assert.Equal(collectionWindow.UserId, dto.UserId);
        Assert.Equal(collectionWindow.StartDate, dto.StartDate);
        Assert.Equal(collectionWindow.EndDate, dto.EndDate);
        Assert.Equal(collectionWindow.CreatedAtUtc, dto.CreatedAtUtc);
    }

    [Fact]
    public async Task ExecuteAsync_WithNoWindow_ShouldReturnNull()
    {
        // Arrange
        var repository = new FakeCollectionWindowRepository { CurrentWindow = null };
        var service = new GetCurrentCollectionWindowService(repository);
        var userId = Guid.NewGuid();

        // Act
        var dto = await service.ExecuteAsync(userId);

        // Assert
        Assert.Null(dto);
    }
}

internal sealed class FakeCollectionWindowRepository : ICollectionWindowRepository
{
    public CollectionWindow? AddedCollectionWindow { get; private set; }
    public bool SaveChangesCalled { get; private set; }
    public CollectionWindow? CurrentWindow { get; set; }

    public Task<CollectionWindow?> FindByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return Task.FromResult<CollectionWindow?>(null);
    }

    public Task<CollectionWindow?> FindCurrentByUserIdAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(CurrentWindow);
    }

    public Task<List<CollectionWindow>> FindAllByUserIdAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(new List<CollectionWindow>());
    }

    public Task AddAsync(CollectionWindow collectionWindow, CancellationToken cancellationToken = default)
    {
        AddedCollectionWindow = collectionWindow;
        return Task.CompletedTask;
    }

    public void Update(CollectionWindow collectionWindow)
    {
    }

    public void Delete(CollectionWindow collectionWindow)
    {
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        SaveChangesCalled = true;
        return Task.CompletedTask;
    }
}
