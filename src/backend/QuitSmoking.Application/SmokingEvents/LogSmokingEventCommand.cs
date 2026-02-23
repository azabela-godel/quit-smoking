namespace QuitSmoking.Application.SmokingEvents;

public sealed record LogSmokingEventCommand(Guid UserId, DateTime? EventTimeUtc, int Count);
