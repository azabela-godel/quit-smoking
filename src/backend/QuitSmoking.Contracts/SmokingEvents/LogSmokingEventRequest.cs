namespace QuitSmoking.Contracts.SmokingEvents;

public sealed record LogSmokingEventRequest(DateTime? EventTimeUtc, int Count);
