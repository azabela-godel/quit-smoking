namespace QuitSmoking.Application.Relapses;

public sealed record LogRelapseCommand(Guid UserId, DateTime? RelapseTimeUtc, string? Note);
