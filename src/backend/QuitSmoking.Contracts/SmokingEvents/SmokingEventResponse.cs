namespace QuitSmoking.Contracts.SmokingEvents;

public sealed record SmokingEventResponse(
    Guid Id,
    DateTime EventTimeUtc,
    int Count);
