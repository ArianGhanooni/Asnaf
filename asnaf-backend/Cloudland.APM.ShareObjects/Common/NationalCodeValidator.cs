using System;
using System.Linq;

namespace Cloudland.APM.ShareObjects.Common;

public static class NationalCodeValidator
{
    /// <summary>
    /// Validates Iranian 10-digit National Code (کد ملی) according to official checksum algorithm.
    /// </summary>
    public static bool IsValidIranianNationalCode(this string? nationalCode)
    {
        if (string.IsNullOrWhiteSpace(nationalCode))
            return false;

        var normalized = nationalCode.NormalizeDigits().Trim();

        // Must be numeric and between 8 to 10 digits (pad with leading zeros if 8 or 9)
        if (normalized.Length < 8 || normalized.Length > 10 || !normalized.All(char.IsDigit))
            return false;

        if (normalized.Length < 10)
            normalized = normalized.PadLeft(10, '0');

        // Check if all digits are identical (e.g. 0000000000, 1111111111), which are invalid
        if (normalized.Distinct().Count() == 1)
            return false;

        var sum = 0;
        for (var i = 0; i < 9; i++)
        {
            sum += (normalized[i] - '0') * (10 - i);
        }

        var remainder = sum % 11;
        var checkDigit = normalized[9] - '0';

        return remainder < 2 ? checkDigit == remainder : checkDigit == (11 - remainder);
    }
}

