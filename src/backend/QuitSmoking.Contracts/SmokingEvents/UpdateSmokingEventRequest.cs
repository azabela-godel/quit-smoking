namespace QuitSmoking.Contracts.SmokingEvents;

public sealed record UpdateSmokingEventRequest(DateTime EventTimeUtc, int Count);
