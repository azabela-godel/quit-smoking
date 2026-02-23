namespace QuitSmoking.Contracts.Relapses;

public sealed record LogRelapseResponse(
    Guid Id, 
    DateTime RelapseTimeUtc, 
    string? Note, 
    string GuidanceMessage);
