using System.Globalization;

namespace Cloudland.APM.Utils.Calendar;

public static class JalaliDateHelper
{
    private static readonly PersianCalendar PersianCal = new();
    private static readonly TimeSpan TehranOffset = TimeSpan.FromHours(3.5);

    public static DateTime? ParsePersianDateToUtcStart(string? persianDate)
    {
        if (string.IsNullOrWhiteSpace(persianDate)) return null;
        var normalized = NormalizeDigits(persianDate.Trim());
        var parts = normalized.Split('/', '-', '.');
        if (parts.Length != 3
            || !int.TryParse(parts[0], out var y)
            || !int.TryParse(parts[1], out var m)
            || !int.TryParse(parts[2], out var d))
        {
            return null;
        }

        try
        {
            var localStart = PersianCal.ToDateTime(y, m, d, 0, 0, 0, 0);
            return new DateTimeOffset(localStart, TehranOffset).UtcDateTime;
        }
        catch
        {
            return null;
        }
    }

    public static DateTime? ParsePersianDateToUtcEnd(string? persianDate)
        => ParsePersianDateToUtcStart(persianDate)?.AddDays(1).AddTicks(-1);

    public static DateTime? ParsePersianDateTimeToUtc(string? persianDate, string? timeString)
    {
        if (string.IsNullOrWhiteSpace(persianDate)) return null;
        var normalized = NormalizeDigits(persianDate.Trim());
        var parts = normalized.Split('/', '-', '.');
        if (parts.Length != 3
            || !int.TryParse(parts[0], out var y)
            || !int.TryParse(parts[1], out var m)
            || !int.TryParse(parts[2], out var d))
        {
            return null;
        }

        var nowTehran = DateTimeOffset.UtcNow.ToOffset(TehranOffset);
        int hour = nowTehran.Hour, minute = nowTehran.Minute;
        if (!string.IsNullOrWhiteSpace(timeString))
        {
            var timeNorm = NormalizeDigits(timeString.Trim());
            var timeParts = timeNorm.Split(':', '-');
            if (timeParts.Length >= 2 && int.TryParse(timeParts[0], out var h) && int.TryParse(timeParts[1], out var min))
            {
                hour = Math.Clamp(h, 0, 23);
                minute = Math.Clamp(min, 0, 59);
            }
        }

        try
        {
            var localDateTime = PersianCal.ToDateTime(y, m, d, hour, minute, 0, 0);
            return new DateTimeOffset(localDateTime, TehranOffset).UtcDateTime;
        }
        catch
        {
            return null;
        }
    }

    public static string ToJalaliDateString(DateTime utcDateTime)
    {
        var localTime = new DateTimeOffset(utcDateTime, TimeSpan.Zero).ToOffset(TehranOffset).DateTime;
        var year = PersianCal.GetYear(localTime);
        var month = PersianCal.GetMonth(localTime);
        var day = PersianCal.GetDayOfMonth(localTime);
        return $"{year}/{month:D2}/{day:D2}";
    }

    public static string ToTimeString(DateTime utcDateTime)
    {
        var localTime = new DateTimeOffset(utcDateTime, TimeSpan.Zero).ToOffset(TehranOffset).DateTime;
        return localTime.ToString("HH:mm");
    }

    private static string NormalizeDigits(string input)
    {
        var persianDigits = new[] { '۰', '۱', '۲', '۳', '۴', '۵', '۶', '۷', '۸', '۹' };
        var arabicDigits = new[] { '٠', '١', '٢', '٣', '٤', '٥', '٦', '٧', '٨', '٩' };
        var sb = new System.Text.StringBuilder(input.Length);
        foreach (var c in input)
        {
            var pIdx = Array.IndexOf(persianDigits, c);
            if (pIdx >= 0) { sb.Append(pIdx); continue; }
            var aIdx = Array.IndexOf(arabicDigits, c);
            if (aIdx >= 0) { sb.Append(aIdx); continue; }
            sb.Append(c);
        }
        return sb.ToString();
    }
}
