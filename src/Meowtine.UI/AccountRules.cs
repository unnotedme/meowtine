using System.Text.RegularExpressions;

namespace Meowtine.UI;

// Checks a form before it is sent. Gives back what is wrong, or "" when it is fine.
public static partial class AccountRules
{
    public const int ShortestPassword = 8;

    public static string CheckEmail(string email) =>
        email.Trim() == "" ? "Enter your email."
        : !LooksLikeEmail().IsMatch(email.Trim()) ? "Check the email. It should look like name@example.com."
        : "";

    public static string CheckPassword(string password) => password == "" ? "Enter your password." : "";

    public static string CheckNewPassword(string password) =>
        password == "" ? "Enter a password."
        : password.Length < ShortestPassword
            ? $"Use at least {ShortestPassword} characters. You have {password.Length}."
        : "";

    [GeneratedRegex(@"^[^\s@]+@[^\s@]+\.[^\s@]+$")]
    private static partial Regex LooksLikeEmail();
}
