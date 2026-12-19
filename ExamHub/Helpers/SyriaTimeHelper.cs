namespace ExamHub.Helpers;

public static class SyriaTimeHelper
{
    private static readonly TimeZoneInfo SyriaTimeZone = ResolveSyriaTimeZone();

    public static DateTime Now => ConvertFromUtc(DateTime.UtcNow);

    public static DateTime ConvertFromUtc(DateTime utcDateTime)
    {
        var utc = utcDateTime.Kind == DateTimeKind.Utc
            ? utcDateTime
            : DateTime.SpecifyKind(utcDateTime, DateTimeKind.Utc);

        if (SyriaTimeZone is not null)
        {
            return DateTime.SpecifyKind(
                TimeZoneInfo.ConvertTimeFromUtc(utc, SyriaTimeZone),
                DateTimeKind.Unspecified);
        }

        return DateTime.SpecifyKind(utc.AddHours(3), DateTimeKind.Unspecified);
    }

    public static DateTime NormalizeSyria(DateTime dateTime)
    {
        return dateTime.Kind == DateTimeKind.Utc
            ? ConvertFromUtc(dateTime)
            : DateTime.SpecifyKind(dateTime, DateTimeKind.Unspecified);
    }

    private static TimeZoneInfo? ResolveSyriaTimeZone()
    {
        string[] candidateIds = { "Asia/Damascus", "Syria Standard Time" };
        foreach (var id in candidateIds)
        {
            try
            {
                return TimeZoneInfo.FindSystemTimeZoneById(id);
            }
            catch (TimeZoneNotFoundException)
            {
            }
            catch (InvalidTimeZoneException)
            {
            }
        }
        return null;
    }
}