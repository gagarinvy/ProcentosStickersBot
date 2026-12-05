using ProcentosStickersBot.Worker;
using Serilog;
using Serilog.Formatting.Compact;

var builder = Host.CreateApplicationBuilder(args);

Log.Logger = new LoggerConfiguration()
    .ReadFrom.Configuration(builder.Configuration)
    .Enrich.FromLogContext()
    .WriteTo.Console(new RenderedCompactJsonFormatter())
    .CreateLogger();

// Логи самого хоста тоже уходят в Serilog
builder.Services.AddSerilog();

var configuration = builder.Configuration.Get<Configuration>() ?? new Configuration();

builder.Services.AddProcentosStickersBot(configuration, Log.Logger);

var host = builder.Build();

await host.RunAsync();
