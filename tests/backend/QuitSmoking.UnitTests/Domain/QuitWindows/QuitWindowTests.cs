using QuitSmoking.Domain.QuitWindows;

namespace QuitSmoking.UnitTests.Domain.QuitWindows;

public sealed class QuitWindowTests
{
    [Fact]
    public void Create_WithValidParameters_ShouldCreateQuitWindow()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var startDate = new DateOnly(2025, 3, 1);
        var endDate = new DateOnly(2025, 3, 31);

        // Act
        var quitWindow = QuitWindow.Create(userId, startDate, endDate);

        // Assert
        Assert.NotEqual(Guid.Empty, quitWindow.Id);
        Assert.Equal(userId, quitWindow.UserId);
        Assert.Equal(startDate, quitWindow.StartDate);
        Assert.Equal(endDate, quitWindow.EndDate);
        Assert.True(quitWindow.CreatedAtUtc <= DateTime.UtcNow);
    }

    [Fact]
    public void Create_WithEndDateBeforeStartDate_ShouldThrowArgumentException()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var startDate = new DateOnly(2025, 3, 31);
        var endDate = new DateOnly(2025, 3, 1);

        // Act & Assert
        var exception = Assert.Throws<ArgumentException>(() =>
            QuitWindow.Create(userId, startDate, endDate));
        Assert.Contains("End date cannot be before start date", exception.Message);
    }

    [Fact]
    public void Create_WithWindowShorterThanMinimum_ShouldThrowArgumentException()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var startDate = new DateOnly(2025, 3, 1);
        var endDate = new DateOnly(2025, 3, 5); // Only 5 days, minimum is 7

        // Act & Assert
        var exception = Assert.Throws<ArgumentException>(() =>
            QuitWindow.Create(userId, startDate, endDate));
        Assert.Contains("must be at least 7 days", exception.Message);
    }

    [Fact]
    public void Create_WithExactlyMinimumDuration_ShouldCreateQuitWindow()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var startDate = new DateOnly(2025, 3, 1);
        var endDate = new DateOnly(2025, 3, 7); // Exactly 7 days

        // Act
        var quitWindow = QuitWindow.Create(userId, startDate, endDate);

        // Assert
        Assert.Equal(startDate, quitWindow.StartDate);
        Assert.Equal(endDate, quitWindow.EndDate);
    }

    [Fact]
    public void Create_WithEmptyUserId_ShouldThrowArgumentException()
    {
        // Arrange
        var userId = Guid.Empty;
        var startDate = new DateOnly(2025, 3, 1);
        var endDate = new DateOnly(2025, 3, 31);

        // Act & Assert
        var exception = Assert.Throws<ArgumentException>(() =>
            QuitWindow.Create(userId, startDate, endDate));
        Assert.Contains("User ID is required", exception.Message);
    }

    [Fact]
    public void Update_WithValidDates_ShouldUpdateDates()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var quitWindow = QuitWindow.Create(
            userId,
            new DateOnly(2025, 3, 1),
            new DateOnly(2025, 3, 31));

        var newStartDate = new DateOnly(2025, 4, 1);
        var newEndDate = new DateOnly(2025, 4, 30);

        // Act
        quitWindow.Update(newStartDate, newEndDate);

        // Assert
        Assert.Equal(newStartDate, quitWindow.StartDate);
        Assert.Equal(newEndDate, quitWindow.EndDate);
    }

    [Fact]
    public void Update_WithEndDateBeforeStartDate_ShouldThrowArgumentException()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var quitWindow = QuitWindow.Create(
            userId,
            new DateOnly(2025, 3, 1),
            new DateOnly(2025, 3, 31));

        var newStartDate = new DateOnly(2025, 4, 30);
        var newEndDate = new DateOnly(2025, 4, 1);

        // Act & Assert
        var exception = Assert.Throws<ArgumentException>(() =>
            quitWindow.Update(newStartDate, newEndDate));
        Assert.Contains("End date cannot be before start date", exception.Message);
    }

    [Fact]
    public void Update_WithWindowShorterThanMinimum_ShouldThrowArgumentException()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var quitWindow = QuitWindow.Create(
            userId,
            new DateOnly(2025, 3, 1),
            new DateOnly(2025, 3, 31));

        var newStartDate = new DateOnly(2025, 4, 1);
        var newEndDate = new DateOnly(2025, 4, 3); // Only 3 days

        // Act & Assert
        var exception = Assert.Throws<ArgumentException>(() =>
            quitWindow.Update(newStartDate, newEndDate));
        Assert.Contains("must be at least 7 days", exception.Message);
    }
}
