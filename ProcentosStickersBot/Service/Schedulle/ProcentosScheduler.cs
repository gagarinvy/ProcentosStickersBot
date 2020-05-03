using System;

namespace ProcentosStickersBot.Service.Schedulle
{
    public static class ProcentosScheduler
    {
        public static void IntervalInMinutes(int hour, int min, double interval, Action task)
        {
            SchedulerService.ScheduleTask(hour, min, interval, task);
        }
    }
}
