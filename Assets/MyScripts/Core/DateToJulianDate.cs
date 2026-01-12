using System;
using System.Globalization;

public static class DateToJulianDate
{
    public static int DefaultTimezoneOffsetHours = 8;

    public static bool TryParseDateToJulianDate(string text, out double julianDate)
    {
        julianDate = 0.0;
        if (string.IsNullOrWhiteSpace(text))
            return false;

        if (!DateTime.TryParseExact(
                text.Trim(),
                new[] { "yyyy.MM.dd", "yyyy-MM-dd", "yyyy/MM/dd" },
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out var date))
        {
            return false;
        }

        var localNoon = new DateTime(date.Year, date.Month, date.Day, 12, 0, 0, DateTimeKind.Unspecified);
        var offset = TimeSpan.FromHours(DefaultTimezoneOffsetHours);
        var localDateTime = new DateTimeOffset(localNoon, offset);
        var utc = localDateTime.ToUniversalTime();
        julianDate = ToJulianDate(utc.UtcDateTime);
        return true;
    }

    public static double ToJulianDate(DateTime utcDateTime)
    {
        if (utcDateTime.Kind != DateTimeKind.Utc)
            utcDateTime = DateTime.SpecifyKind(utcDateTime, DateTimeKind.Utc);

        int year = utcDateTime.Year;
        int month = utcDateTime.Month;
        double day = utcDateTime.Day +
                     (utcDateTime.Hour +
                      (utcDateTime.Minute + utcDateTime.Second / 60.0) / 60.0) / 24.0;

        if (month <= 2)
        {
            year -= 1;
            month += 12;
        }

        int a = year / 100;
        int b = 2 - a + a / 4;
        double jd = Math.Floor(365.25 * (year + 4716))
                    + Math.Floor(30.6001 * (month + 1))
                    + day + b - 1524.5;
        return jd;
    }
}
