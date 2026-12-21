using System.Net.Mail;
using System.Text.RegularExpressions;

namespace AgriSense.Services;

public static partial class InputValidation
{
    [GeneratedRegex(@"^[A-Za-z0-9][A-Za-z0-9_.-]{2,31}$")]
    private static partial Regex UsernamePattern();

    public static bool Username(string? value) => value is not null && UsernamePattern().IsMatch(value.Trim());
    public static bool Email(string? value) => value is { Length: > 3 and <= 254 } &&
        MailAddress.TryCreate(value.Trim(), out var a) && a.Address.Equals(value.Trim(), StringComparison.OrdinalIgnoreCase);
    public static string? PasswordError(string? password, string? email = null, string? username = null)
    {
        if (password is not { Length: >= 12 and <= 128 }) return "كلمة المرور يجب أن تكون بين 12 و128 حرفًا.";
        if (!password.Any(char.IsUpper) || !password.Any(char.IsLower) || !password.Any(char.IsDigit) || !password.Any(char.IsPunctuation) && !password.Any(char.IsSymbol))
            return "كلمة المرور يجب أن تحتوي على حرف كبير وصغير ورقم ورمز.";
        var lower = password.ToLowerInvariant();
        if (!string.IsNullOrWhiteSpace(email) && lower.Contains(email.ToLowerInvariant())) return "لا تستخدم البريد الإلكتروني داخل كلمة المرور.";
        if (!string.IsNullOrWhiteSpace(username) && lower.Contains(username.ToLowerInvariant())) return "لا تستخدم اسم المستخدم داخل كلمة المرور.";
        return null;
    }
}
