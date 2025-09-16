using MentorByKarthik.Functions.Interface;
using MentorByKarthik.Functions.Services;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

var host = new HostBuilder()
    .ConfigureFunctionsWebApplication()
    .ConfigureAppConfiguration((context, config) =>
    {
        config.AddJsonFile("local.settings.json", optional: true, reloadOnChange: true)
              .AddEnvironmentVariables();
    })
    .ConfigureServices(services =>
    {
        services.AddHttpClient(); // Register HttpClient
        services.AddApplicationInsightsTelemetryWorkerService();
        services.ConfigureFunctionsApplicationInsights();
        services.AddScoped<IEmailNotification, EmailNotification>();
        services.AddScoped<IEmailTemplateBuilder, EmailTemplateBuilder>();

    })
     .ConfigureLogging(logging =>
     {
         logging.AddConsole();
     })
    .Build();

host.Run();