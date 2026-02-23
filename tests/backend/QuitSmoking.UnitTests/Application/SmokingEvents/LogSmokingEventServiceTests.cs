using QuitSmoking.Application.Common;
using QuitSmoking.Application.SmokingEvents;
using QuitSmoking.Domain.SmokingEvents;

namespace QuitSmoking.UnitTests.Application.SmokingEvents;

public sealed class LogSmokingEventServiceTests
{
    [Fact]
    public async Task LogAsync_WithValidCommand_PersistsEvent()
    {
        var repository = new FakeSmokingEventRepository();
        var service = new LogSmokingEventService(repository);
        var userId = Guid.NewGuid();
        var eventTime = DateTime.UtcNow;

        var result = await service.LogAsync(new LogSmokingEventCommand(userId, eventTime, 5));

        Assert.True(result.Succeeded);
        Assert.NotNull(repository.AddedEvent);
        Assert.Equal(userId, repository.AddedEvent!.UserId);
        Assert.Equal(eventTime, repository.AddedEvent.EventTimeUtc);
        Assert.Equal(5, repository.AddedEvent.Count);
        Assert.True(repository.SaveChangesCalled);
    }

    [Fact]
    public async Task LogAsync_WithNullEventTime_DefaultsToUtcNow()
    {
        var repository = new FakeSmokingEventRepository();
        var service = new LogSmokingEventService(repository);
        var userId = Guid.NewGuid();
        var before = DateTime.UtcNow;

        var result = await service.LogAsync(new LogSmokingEventCommand(userId, null, 5));

        var after = DateTime.UtcNow;
        Assert.True(result.Succeeded);
        Assert.NotNull(repository.AddedEvent);
        Assert.True(repository.AddedEvent!.EventTimeUtc >= before);
        Assert.True(repository.AddedEvent.EventTimeUtc <= after);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(-100)]
    public async Task LogAsync_WithInvalidCount_ReturnsFailure(int invalidCount)
    {
        var repository = new FakeSmokingEventRepository();
        var service = new LogSmokingEventService(repository);
        var userId = Guid.NewGuid();

        var result = await service.LogAsync(new LogSmokingEventCommand(userId, DateTime.UtcNow, invalidCount));

        Assert.False(result.Succeeded);
        Assert.Contains("greater than zero", result.ErrorMessage);
        Assert.Null(repository.AddedEvent);
        Assert.False(repository.SaveChangesCalled);
    }

    [Fact]
    public async Task LogAsync_WithEmptyUserId_ReturnsFailure()
    {
        var repository = new FakeSmokingEventRepository();
        var service = new LogSmokingEventService(repository);

        var result = await service.LogAsync(new LogSmokingEventCommand(Guid.Empty, DateTime.UtcNow, 5));

        Assert.False(result.Succeeded);
        Assert.Contains("User ID", result.ErrorMessage);
        Assert.Null(repository.AddedEvent);
    }

    private sealed class FakeSmokingEventRepository : ISmokingEventRepository
    {
        public SmokingEvent? AddedEvent { get; private set; }
        public bool SaveChangesCalled { get; private set; }

        public Task<SmokingEvent?> FindByIdAsync(Guid id, CancellationToken cancellationToken = default)
        {
            return Task.FromResult<SmokingEvent?>(null);
        }

        public Task<List<SmokingEvent>> FindByUserIdAsync(Guid userId, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(new List<SmokingEvent>());
        }

        public Task<List<SmokingEvent>> FindByUserIdAndDateRangeAsync(
            Guid userId,
            DateTime startUtc,
            DateTime endUtc,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult(new List<SmokingEvent>());
        }

        public Task AddAsync(SmokingEvent smokingEvent, CancellationToken cancellationToken = default)
        {
            AddedEvent = smokingEvent;
            return Task.CompletedTask;
        }

        public void Update(SmokingEvent smokingEvent)
        {
        }

        public void Delete(SmokingEvent smokingEvent)
        {
        }

        public Task SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            SaveChangesCalled = true;
            return Task.CompletedTask;
        }
    }
}
