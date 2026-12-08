namespace AppStarter.Application.Services.TimeZoneService
{
    /// <summary>
    /// One rule for time in the whole project:
    ///   SAVE in UTC  ->  _timeZone.GetUtcNow()
    ///   SHOW in the app's local time  ->  _timeZone.ToLocalTime(utcValue)
    /// Never use DateTime.Now: it is the SERVER's clock, and the server may be in another country.
    /// The time zone comes from appsettings.json: "App": { "TimeZoneId": "Asia/Gaza" }.
    /// </summary>
    public interface ITimeZoneService
    {
        DateTime GetUtcNow();

        DateTime ToLocalTime(DateTime utcDateTime);

        /// <summary>Converts a date/time the user typed (local time) to UTC before saving it.</summary>
        DateTime ToUtc(DateTime localDateTime);
    }
}
