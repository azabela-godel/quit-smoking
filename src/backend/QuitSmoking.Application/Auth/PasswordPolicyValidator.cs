using System.Text.RegularExpressions;

namespace QuitSmoking.Application.Auth;

public static partial class PasswordPolicyValidator
{
    private const int MinLength = 8;

    public static bool TryValidate(string password, out string errorMessage)
    {
        if (string.IsNullOrWhiteSpace(password) || password.Length < MinLength)
        {
            errorMessage = "Password must be at least 8 characters long.";
            return false;
        }

        if (!password.Any(char.IsUpper))
        {
            errorMessage = "Password must contain at least one uppercase letter.";
            return false;
        }

        if (!password.Any(char.IsLower))
        {
            errorMessage = "Password must contain at least one lowercase letter.";
            return false;
        }

        if (!password.Any(char.IsDigit))
        {
            errorMessage = "Password must contain at least one digit.";
            return false;
        }

        if (!SpecialCharRegex().IsMatch(password))
        {
            errorMessage = "Password must contain at least one special character.";
            return false;
        }

        errorMessage = string.Empty;
        return true;
    }

    [GeneratedRegex("[^a-zA-Z0-9]")]
    private static partial Regex SpecialCharRegex();
}
