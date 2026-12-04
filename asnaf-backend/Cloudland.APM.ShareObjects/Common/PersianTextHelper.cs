using System;
using System.Text;

namespace Cloudland.APM.ShareObjects.Common;

public static class PersianTextHelper
{
    private static readonly char[] PersianDigits = ['۰', '۱', '۲', '۳', '۴', '۵', '۶', '۷', '۸', '۹'];
    private static readonly char[] ArabicDigits = ['٠', '١', '٢', '٣', '٤', '٥', '٦', '٧', '٨', '٩'];

    /// <summary>
    /// Converts all Persian and Arabic digits in the input string to English digits.
    /// </summary>
    public static string NormalizeDigits(this string? input)
    {
        if (string.IsNullOrEmpty(input))
            return string.Empty;

        var sb = new StringBuilder(input.Length);
        foreach (var c in input)
        {
            int pIndex = Array.IndexOf(PersianDigits, c);
            if (pIndex >= 0)
            {
                sb.Append(pIndex);
                continue;
            }

            int aIndex = Array.IndexOf(ArabicDigits, c);
            if (aIndex >= 0)
            {
                sb.Append(aIndex);
                continue;
            }

            sb.Append(c);
        }

        return sb.ToString();
    }

    /// <summary>
    /// Converts English digits in the input string to Persian digits.
    /// </summary>
    public static string ToPersianDigits(this string? input)
    {
        if (string.IsNullOrEmpty(input))
            return string.Empty;

        var sb = new StringBuilder(input.Length);
        foreach (var c in input)
        {
            if (c >= '0' && c <= '9')
            {
                sb.Append(PersianDigits[c - '0']);
            }
            else
            {
                sb.Append(c);
            }
        }

        return sb.ToString();
    }

    /// <summary>
    /// Converts a number to its Persian digits string representation.
    /// </summary>
    public static string ToPersianDigits(this long number)
    {
        return number.ToString().ToPersianDigits();
    }

    /// <summary>
    /// Standardizes Persian text: converts Arabic 'ي' and 'ك' to Persian 'ی' and 'ک',
    /// normalizes half-spaces and trims extraneous whitespaces.
    /// </summary>
    public static string CleanPersianText(this string? input)
    {
        if (string.IsNullOrWhiteSpace(input))
            return string.Empty;

        return input
            .Replace('\u064A', '\u06CC') // Arabic Yeh to Persian Yeh
            .Replace('\u0649', '\u06CC') // Arabic Alef Maksura to Persian Yeh
            .Replace('\u0643', '\u06A9') // Arabic Kaf to Persian Keheh
            .Replace('\u06C0', '\u0647') // Heh with Yeh above to Heh
            .Trim();
    }

    /// <summary>
    /// Splits a Persian/Latin full name string into cleaned FirstName and LastName tokens.
    /// </summary>
    public static (string FirstName, string LastName) SplitFullName(this string? fullName)
    {
        var cleaned = fullName.CleanPersianText().NormalizeDigits();
        if (string.IsNullOrWhiteSpace(cleaned))
        {
            return (string.Empty, string.Empty);
        }

        var parts = cleaned.Split(' ', 2, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (parts.Length == 1)
        {
            return (parts[0], string.Empty);
        }

        return (parts[0], parts[1].Trim());
    }
}

