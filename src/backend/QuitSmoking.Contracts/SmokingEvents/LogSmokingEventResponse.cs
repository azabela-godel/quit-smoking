namespace QuitSmoking.Contracts.SmokingEvents;

public sealed record LogSmokingEventResponse(Guid Id, DateTime EventTimeUtc, int Count);
