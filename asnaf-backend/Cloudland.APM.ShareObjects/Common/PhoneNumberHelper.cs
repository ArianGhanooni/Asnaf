using System;
using System.Text.RegularExpressions;

namespace Cloudland.APM.ShareObjects.Common;

public static class PhoneNumberHelper
{
    private static readonly Regex IranianMobileRegex = new(@"^09\d{9}$", RegexOptions.Compiled);
    private static readonly Regex IranianPhoneRegex = new(@"^0[1-9]\d{9}$", RegexOptions.Compiled);

    /// <summary>
    /// Normalizes Iranian mobile phone numbers to the canonical 11-digit 09xxxxxxxxx format.
    /// Handles prefixes such as +98, 0098, 98, or 9xxxxxxxxx.
    /// </summary>
    public static string NormalizeIranianMobile(this string? mobile)
    {
        if (string.IsNullOrWhiteSpace(mobile))
            return string.Empty;

        var normalized = mobile.NormalizeDigits().Trim();

        // Remove non-digit characters (+, -, spaces, parentheses)
        normalized = Regex.Replace(normalized, @"[^\d]", "");

        if (normalized.StartsWith("0098") && normalized.Length == 14)
        {
            normalized = "0" + normalized[4..];
        }
        else if (normalized.StartsWith("98") && normalized.Length == 12)
        {
            normalized = "0" + normalized[2..];
        }
        else if (normalized.StartsWith('9') && normalized.Length == 10)
        {
            normalized = "0" + normalized;
        }

        return normalized;
    }

    /// <summary>
    /// Checks if the input is a valid 11-digit Iranian mobile number starting with 09.
    /// </summary>
    public static bool IsValidIranianMobile(this string? mobile)
    {
        if (string.IsNullOrWhiteSpace(mobile))
            return false;

        var normalized = mobile.NormalizeIranianMobile();
        return IranianMobileRegex.IsMatch(normalized);
    }

    /// <summary>
    /// Normalizes Iranian landline or mobile phone numbers (e.g. 061-32214510 -> 06132214510).
    /// Handles Persian/Arabic digits, dashes, spaces, and +98/0098 prefixes.
    /// </summary>
    public static string NormalizeIranianPhone(this string? phone)
    {
        if (string.IsNullOrWhiteSpace(phone))
            return string.Empty;

        var normalized = phone.NormalizeDigits().Trim();
        normalized = Regex.Replace(normalized, @"[^\d]", "");

        if (normalized.StartsWith("0098") && normalized.Length == 14)
        {
            normalized = "0" + normalized[4..];
        }
        else if (normalized.StartsWith("98") && normalized.Length == 12)
        {
            normalized = "0" + normalized[2..];
        }
        else if (normalized.StartsWith('9') && normalized.Length == 10)
        {
            normalized = "0" + normalized;
        }

        return normalized;
    }

    /// <summary>
    /// Validates Iranian 11-digit landline (0xx-xxxxxxxx) or mobile (09xxxxxxxxx) phone numbers.
    /// </summary>
    public static bool IsValidIranianPhone(this string? phone)
    {
        if (string.IsNullOrWhiteSpace(phone))
            return false;

        var normalized = phone.NormalizeIranianPhone();
        return IranianPhoneRegex.IsMatch(normalized);
    }
}

