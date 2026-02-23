using QuitSmoking.Domain.SmokingEvents;

namespace QuitSmoking.UnitTests.Domain.SmokingEvents;

public sealed class SmokingEventTests
{
    [Fact]
    public void Create_WithValidData_CreatesEvent()
    {
        var userId = Guid.NewGuid();
        var eventTime = DateTime.UtcNow;

        var smokingEvent = SmokingEvent.Create(userId, eventTime, 5);

        Assert.NotEqual(Guid.Empty, smokingEvent.Id);
        Assert.Equal(userId, smokingEvent.UserId);
        Assert.Equal(eventTime, smokingEvent.EventTimeUtc);
        Assert.Equal(5, smokingEvent.Count);
    }

    [Fact]
    public void Create_WithNullEventTime_DefaultsToUtcNow()
    {
        var userId = Guid.NewGuid();
        var before = DateTime.UtcNow;

        var smokingEvent = SmokingEvent.Create(userId, null, 10);

        var after = DateTime.UtcNow;
        Assert.True(smokingEvent.EventTimeUtc >= before);
        Assert.True(smokingEvent.EventTimeUtc <= after);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(-100)]
    public void Create_WithInvalidCount_ThrowsArgumentException(int invalidCount)
    {
        var userId = Guid.NewGuid();

        var exception = Assert.Throws<ArgumentException>(() =>
            SmokingEvent.Create(userId, DateTime.UtcNow, invalidCount));

        Assert.Equal("count", exception.ParamName);
        Assert.Contains("greater than zero", exception.Message);
    }

    [Fact]
    public void Create_WithEmptyUserId_ThrowsArgumentException()
    {
        var exception = Assert.Throws<ArgumentException>(() =>
            SmokingEvent.Create(Guid.Empty, DateTime.UtcNow, 5));

        Assert.Equal("userId", exception.ParamName);
    }

    [Fact]
    public void Update_WithValidData_UpdatesEvent()
    {
        var smokingEvent = SmokingEvent.Create(Guid.NewGuid(), DateTime.UtcNow, 5);
        var newEventTime = DateTime.UtcNow.AddHours(-1);

        smokingEvent.Update(newEventTime, 10);

        Assert.Equal(newEventTime, smokingEvent.EventTimeUtc);
        Assert.Equal(10, smokingEvent.Count);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Update_WithInvalidCount_ThrowsArgumentException(int invalidCount)
    {
        var smokingEvent = SmokingEvent.Create(Guid.NewGuid(), DateTime.UtcNow, 5);

        var exception = Assert.Throws<ArgumentException>(() =>
            smokingEvent.Update(DateTime.UtcNow, invalidCount));

        Assert.Equal("count", exception.ParamName);
    }
}
