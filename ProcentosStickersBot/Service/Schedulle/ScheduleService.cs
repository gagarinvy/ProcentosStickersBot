using System;
using System.Threading;
using ProcentosStickersBot.Service.Extensions;

namespace ProcentosStickersBot.Service.Schedulle
{
    public static class SchedulerService
    {
        public static Timer Timer { get; set; }

        public static void ScheduleTask(int hour, int min, double intervalInMinutes, Action task)
        {
            var now = DateTimeExtensions.CurrentTimeZoneNow();
            var firstRun = new DateTime(now.Year, now.Month, now.Day, hour, min, 0, 0);
            if (now > firstRun)
            {
                firstRun = firstRun.AddDays(1);
            }
            var timeToGo = firstRun - now;
            if (timeToGo <= TimeSpan.Zero)
            {
                timeToGo = TimeSpan.Zero;
            }
            Timer = new Timer(x => { task.Invoke(); }, null, timeToGo, TimeSpan.FromMinutes(intervalInMinutes));
        }
    }
}
