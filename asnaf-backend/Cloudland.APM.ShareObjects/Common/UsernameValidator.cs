using System.Text.RegularExpressions;

namespace Cloudland.APM.ShareObjects.Common;

public static class UsernameValidator
{
    private static readonly Regex ValidUsernameRegex = new(@"^[a-zA-Z0-9._-]{3,50}$", RegexOptions.Compiled);

    /// <summary>
    /// Normalizes a username by converting Persian/Arabic digits and trimming whitespace.
    /// </summary>
    public static string NormalizeUsername(this string? username)
    {
        if (string.IsNullOrWhiteSpace(username))
            return string.Empty;

        return username.NormalizeDigits().Trim().ToLowerInvariant();
    }

    /// <summary>
    /// Validates whether the username contains 3 to 50 ASCII alphanumeric, dot, underscore, or hyphen characters.
    /// </summary>
    public static bool IsValidUsername(this string? username)
    {
        if (string.IsNullOrWhiteSpace(username))
            return false;

        var normalized = username.NormalizeUsername();
        return ValidUsernameRegex.IsMatch(normalized);
    }
}

