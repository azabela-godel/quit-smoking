using System.ComponentModel.DataAnnotations;

namespace QuitSmoking.Contracts.Auth;

public sealed class RefreshTokenRequest
{
    [Required]
    public string RefreshToken { get; set; } = string.Empty;
}
