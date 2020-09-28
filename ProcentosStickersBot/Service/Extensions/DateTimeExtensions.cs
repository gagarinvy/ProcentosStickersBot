using System;

namespace ProcentosStickersBot.Service.Extensions
{
    public static class DateTimeExtensions
    {
        public static string CurrentTimeZone { get; set; }

        public static DateTime Now()
        {
            return string.IsNullOrEmpty(CurrentTimeZone) 
                ? DateTime.UtcNow 
                : TimeZoneInfo.ConvertTime(DateTime.UtcNow, TimeZoneInfo.FindSystemTimeZoneById(CurrentTimeZone));
        }
    }
}
