using Serilog;
using tailscale_ping_service;

string diagnosticLogPath = Path.Combine(AppContext.BaseDirectory, "logs", "tailscale-ping-.txt");
Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Debug()
    .WriteTo.File(diagnosticLogPath, rollingInterval: RollingInterval.Day, retainedFileCountLimit: 3)
    .CreateLogger();
try
{
    Log.Information("Starting application.");
    var host = Host.CreateDefaultBuilder(args)
        .UseWindowsService(options => { options.ServiceName = "TailscalePingService"; })
        .UseSerilog()
        .ConfigureServices(services => { services.AddHostedService<Worker>(); })
        .Build();
    await host.RunAsync();
}
catch (Exception ex)
{
    Log.Fatal(ex, "Application terminated unexpectedly");
}
finally
{
    Log.CloseAndFlush();
}