namespace QuitSmoking.Infrastructure.Security;

public sealed class JwtSettings
{
    public const string SectionName = "Jwt";

    public string Secret { get; set; } = string.Empty;
    public string Issuer { get; set; } = "QuitSmoking";
    public string Audience { get; set; } = "QuitSmoking";
    public int AccessTokenExpirationMinutes { get; set; } = 15;
}
