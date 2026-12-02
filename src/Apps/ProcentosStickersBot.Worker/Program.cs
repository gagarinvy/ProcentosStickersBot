using ProcentosStickersBot.Worker;

var builder = Host.CreateApplicationBuilder(args);

var configuration = builder.Configuration.Get<Configuration>() ?? new Configuration();

builder.Services.AddProcentosStickersBot(configuration);

var host = builder.Build();

await host.RunAsync();
