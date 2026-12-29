using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Serilog;
using Shuttle.Hopper;
using Shuttle.Hopper.Plugins;
using Shuttle.Middleware;
using Shuttle.Pigeon.MailKit;
using Shuttle.Pigeon.Postmark;
using Shuttle.Pigeon.SendGrid;
using Shuttle.Pigeon.SqlServer;
using Shuttle.Reflection;

namespace Shuttle.Pigeon.Server;

internal class Program
{
    private static async Task Main()
    {
        Directory.SetCurrentDirectory(AppDomain.CurrentDomain.BaseDirectory);

        var configurationFolder = Environment.GetEnvironmentVariable("CONFIGURATION_FOLDER");

        if (string.IsNullOrEmpty(configurationFolder))
        {
            throw new ApplicationException("Environment variable `CONFIGURATION_FOLDER` has not been set.");
        }

        var appsettingsPath = Path.Combine(configurationFolder, "appsettings.json");

        if (!File.Exists(appsettingsPath))
        {
            throw new ApplicationException($"File '{appsettingsPath}' cannot be accessed/found.");
        }

        var configuration = new ConfigurationBuilder()
            .AddUserSecrets<Program>(true)
            .AddEnvironmentVariables()
            .AddJsonFile(appsettingsPath)
            .Build();

        Log.Logger = new LoggerConfiguration()
            .ReadFrom.Configuration(configuration)
            .CreateLogger();

        await Host.CreateDefaultBuilder()
            .ConfigureServices(services =>
            {
                services
                    .AddSingleton(configuration)
                    .AddLogging(loggingBuilder =>
                    {
                        loggingBuilder.ClearProviders();
                        loggingBuilder.AddSerilog();
                    })
                    .AddMiddleware(options =>
                    {
                        options.MiddlewareFailed += (eventArgs, _) =>
                        {
                            Log.Error(eventArgs.Exception.AllMessages());
                            return Task.CompletedTask;
                        };
                    })
                    .Services
                    .AddHopper(options =>
                    {
                        configuration.GetSection(HopperOptions.SectionName).Bind(options);
                    })
                    .UseTransportPlugins(configuration, options =>
                    {
                        options.PluginFolder = Environment.GetEnvironmentVariable("TRANSPORTS_FOLDER") ?? TransportPluginOptions.DefaultFolder;
                        options.SettingsFolder = Path.Combine(configurationFolder, TransportPluginOptions.DefaultFolder);
                    })
                    .AddMessageHandlersFrom(typeof(Program).Assembly)
                    .Services
                    .AddPigeon(pigeonBuilder =>
                    {
                        configuration.GetSection(PigeonOptions.SectionName).Bind(pigeonBuilder.Options);

                        pigeonBuilder.TryAddMailKit(configuration);
                        pigeonBuilder.TryAddPostmark(configuration);
                        pigeonBuilder.TryAddSendGrid(configuration);

                        pigeonBuilder
                            .UseSqlServer(builder =>
                            {
                                builder.Options.ConnectionString = configuration.GetConnectionString("Pigeon") ?? throw new ApplicationException("Missing connection string 'Pigeon'.");
                            });
                    });
            })
            .Build()
            .RunAsync();
    }
}