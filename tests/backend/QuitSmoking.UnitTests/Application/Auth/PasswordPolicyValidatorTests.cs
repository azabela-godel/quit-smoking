using QuitSmoking.Application.Auth;

namespace QuitSmoking.UnitTests.Application.Auth;

public sealed class PasswordPolicyValidatorTests
{
    [Fact]
    public void TryValidate_WhenPasswordMeetsRequirements_ReturnsTrue()
    {
        var result = PasswordPolicyValidator.TryValidate("ValidPass1!", out var error);

        Assert.True(result);
        Assert.Equal(string.Empty, error);
    }

    [Fact]
    public void TryValidate_WhenPasswordTooShort_ReturnsFalse()
    {
        var result = PasswordPolicyValidator.TryValidate("Aa1!", out var error);

        Assert.False(result);
        Assert.Equal("Password must be at least 8 characters long.", error);
    }

    [Fact]
    public void TryValidate_WhenPasswordMissingSpecialCharacter_ReturnsFalse()
    {
        var result = PasswordPolicyValidator.TryValidate("ValidPass1", out var error);

        Assert.False(result);
        Assert.Equal("Password must contain at least one special character.", error);
    }
}
