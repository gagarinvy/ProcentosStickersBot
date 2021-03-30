using System;
using Newtonsoft.Json.Linq;

namespace ProcentosStickersBot.Service.Extensions
{
    public static class DateTimeExtensions
    {
        private const string Unix = "unix";

        public static string CurrentTimeZone { get; set; }

        public static DateTime ToCurrentTimeZone(this DateTime dateTime)
        {
            return string.IsNullOrEmpty(CurrentTimeZone) || dateTime.Kind == DateTimeKind.Local
                ? dateTime
                : TimeZoneInfo.ConvertTime(dateTime, 
                    TimeZoneInfo.FindSystemTimeZoneById("UTC"), 
                    TimeZoneInfo.FindSystemTimeZoneById(CurrentTimeZone));
        }

        public static string ToFormatString(this DateTime dateTime, string dateTimeFormat)
        {
            return dateTimeFormat == Unix
                ? ((DateTimeOffset)dateTime).ToUnixTimeSeconds().ToString() 
                : dateTime.ToString(dateTimeFormat);
        }

        public static DateTime? ToDateTime(this JToken jToken, string dateTimeFormat)
        {
            if (jToken == null || jToken.Type == JTokenType.Null)
            {
                return null;
            }

            return dateTimeFormat == Unix 
                ? DateTimeOffset.FromUnixTimeSeconds((int)jToken).DateTime.ToCurrentTimeZone() 
                : (DateTime)jToken;
        }
    }
}
