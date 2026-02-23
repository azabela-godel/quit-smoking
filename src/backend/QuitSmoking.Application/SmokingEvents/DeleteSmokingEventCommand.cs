namespace QuitSmoking.Application.SmokingEvents;

public sealed record DeleteSmokingEventCommand(Guid EventId, Guid UserId);
