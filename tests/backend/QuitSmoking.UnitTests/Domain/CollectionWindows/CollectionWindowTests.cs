using QuitSmoking.Domain.CollectionWindows;

namespace QuitSmoking.UnitTests.Domain.CollectionWindows;

public sealed class CollectionWindowTests
{
    [Fact]
    public void Create_WithValidParameters_ShouldCreateCollectionWindow()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var startDate = new DateOnly(2025, 1, 1);
        var endDate = new DateOnly(2025, 1, 31);

        // Act
        var collectionWindow = CollectionWindow.Create(userId, startDate, endDate);

        // Assert
        Assert.NotEqual(Guid.Empty, collectionWindow.Id);
        Assert.Equal(userId, collectionWindow.UserId);
        Assert.Equal(startDate, collectionWindow.StartDate);
        Assert.Equal(endDate, collectionWindow.EndDate);
        Assert.True(collectionWindow.CreatedAtUtc <= DateTime.UtcNow);
    }

    [Fact]
    public void Create_WithEndDateBeforeStartDate_ShouldThrowArgumentException()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var startDate = new DateOnly(2025, 1, 31);
        var endDate = new DateOnly(2025, 1, 1);

        // Act & Assert
        var exception = Assert.Throws<ArgumentException>(() =>
            CollectionWindow.Create(userId, startDate, endDate));
        Assert.Contains("End date cannot be before start date", exception.Message);
    }

    [Fact]
    public void Create_WithEqualStartAndEndDate_ShouldCreateCollectionWindow()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var date = new DateOnly(2025, 1, 15);

        // Act
        var collectionWindow = CollectionWindow.Create(userId, date, date);

        // Assert
        Assert.Equal(date, collectionWindow.StartDate);
        Assert.Equal(date, collectionWindow.EndDate);
    }

    [Fact]
    public void Create_WithEmptyUserId_ShouldThrowArgumentException()
    {
        // Arrange
        var userId = Guid.Empty;
        var startDate = new DateOnly(2025, 1, 1);
        var endDate = new DateOnly(2025, 1, 31);

        // Act & Assert
        var exception = Assert.Throws<ArgumentException>(() =>
            CollectionWindow.Create(userId, startDate, endDate));
        Assert.Contains("User ID is required", exception.Message);
    }

    [Fact]
    public void Update_WithValidDates_ShouldUpdateDates()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var collectionWindow = CollectionWindow.Create(
            userId,
            new DateOnly(2025, 1, 1),
            new DateOnly(2025, 1, 31));

        var newStartDate = new DateOnly(2025, 2, 1);
        var newEndDate = new DateOnly(2025, 2, 28);

        // Act
        collectionWindow.Update(newStartDate, newEndDate);

        // Assert
        Assert.Equal(newStartDate, collectionWindow.StartDate);
        Assert.Equal(newEndDate, collectionWindow.EndDate);
    }

    [Fact]
    public void Update_WithEndDateBeforeStartDate_ShouldThrowArgumentException()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var collectionWindow = CollectionWindow.Create(
            userId,
            new DateOnly(2025, 1, 1),
            new DateOnly(2025, 1, 31));

        var newStartDate = new DateOnly(2025, 2, 28);
        var newEndDate = new DateOnly(2025, 2, 1);

        // Act & Assert
        var exception = Assert.Throws<ArgumentException>(() =>
            collectionWindow.Update(newStartDate, newEndDate));
        Assert.Contains("End date cannot be before start date", exception.Message);
    }
}
