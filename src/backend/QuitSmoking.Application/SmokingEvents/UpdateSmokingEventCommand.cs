namespace QuitSmoking.Application.SmokingEvents;

public sealed record UpdateSmokingEventCommand(Guid EventId, Guid UserId, DateTime EventTimeUtc, int Count);
