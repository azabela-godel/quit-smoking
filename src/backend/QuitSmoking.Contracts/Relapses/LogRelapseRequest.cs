namespace QuitSmoking.Contracts.Relapses;

public sealed record LogRelapseRequest(DateTime? RelapseTimeUtc, string? Note);
