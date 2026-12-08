using AppStarter.Application.Services.TimeZoneService;
using Microsoft.Extensions.Configuration;

namespace AppStarter.Infrastructure.Services.TimeZoneService
{
    public class TimeZoneService : ITimeZoneService
    {
        private readonly TimeZoneInfo _timeZone;

        public TimeZoneService(IConfiguration configuration)
        {
            // IANA ids ("Asia/Gaza", "Asia/Riyadh", "Europe/London") work on Windows and Linux in .NET 6+.
            var timeZoneId = configuration["App:TimeZoneId"];
            _timeZone = string.IsNullOrWhiteSpace(timeZoneId)
                ? TimeZoneInfo.Utc
                : TimeZoneInfo.FindSystemTimeZoneById(timeZoneId);
        }

        public DateTime GetUtcNow() => DateTime.UtcNow;

        public DateTime ToLocalTime(DateTime utcDateTime)
            => TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utcDateTime, DateTimeKind.Utc), _timeZone);

        public DateTime ToUtc(DateTime localDateTime)
            => TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(localDateTime, DateTimeKind.Unspecified), _timeZone);
    }
}
