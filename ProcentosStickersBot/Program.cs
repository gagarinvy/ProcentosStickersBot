using System;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Serilog;

namespace ProcentosStickersBot
{
    internal class Program
    {
        private static readonly AutoResetEvent WaitHandle = new AutoResetEvent(false);
        private static ILogger _logger;

        private static async Task Main(string[] args)
        {
            AppDomain.CurrentDomain.UnhandledException += CurrentDomainOnUnhandledException;
            TaskScheduler.UnobservedTaskException += TaskSchedulerOnUnobservedTaskException;

            var builder = new ConfigurationBuilder()
                .AddJsonFile("appsettings.json")
                .AddEnvironmentVariables();

#if DEBUG
            builder.AddUserSecrets<Startup>();
#endif

            var startup = new Startup(builder.Build());

            _logger = startup.Logger;

            _logger?.Information("App {appName} of version {version} ({informationalVersion}) started",
                Assembly.GetExecutingAssembly().FullName,
                Assembly.GetExecutingAssembly().GetCustomAttribute<AssemblyFileVersionAttribute>()?.Version,
                Assembly.GetExecutingAssembly().GetCustomAttribute<AssemblyInformationalVersionAttribute>()?
                    .InformationalVersion);

            using (var host = new Host(startup))
            {
                await host.RunAsync();

                Console.CancelKeyPress += (o, e) =>
                {
                    WaitHandle.Set();
                };

                WaitHandle.WaitOne();
            }

            _logger?.Information($"App {Assembly.GetExecutingAssembly().FullName} stopped");
        }

        private static void CurrentDomainOnUnhandledException(object sender, UnhandledExceptionEventArgs unhandledExceptionEventArgs)
        {
            _logger?.Error($"CurrentDomain UnhandledException {unhandledExceptionEventArgs.ExceptionObject}");
        }

        private static void TaskSchedulerOnUnobservedTaskException(object sender, UnobservedTaskExceptionEventArgs unobservedTaskExceptionEventArgs)
        {
            _logger?.Error(unobservedTaskExceptionEventArgs.Exception, "TaskScheduler UnobservedTaskException");
        }
    }
}
