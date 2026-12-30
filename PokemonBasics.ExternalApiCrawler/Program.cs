using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using PokemonBasics.Logger;

namespace PokemonBasics.ExternalApiCrawler
{
    internal class Program
    {
        static async Task<int> Main(string[] args)
        {
            IConfiguration config;
            SerilogLogger logger;

            try
            {
                config = CrawlerConfiguration.Create(args);

                // Logger. The crawler waits when the queue is full, because a skipped item must always be logged
                LoggerOptions loggerOptions = config.GetRequiredSection(LoggerOptions.SectionName).Get<LoggerOptions>() ?? new LoggerOptions();
                logger = new SerilogLogger(SerilogConfiguration.Create(loggerOptions, AppContext.BaseDirectory, waitWhenQueueIsFull: true).CreateLogger());
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"The crawler can't start: {ex.Message.TrimEnd('.')}. {Orchestrator.OldDataWasKept}");
                return 1;
            }

            IOrchestrator? orchestrator = null;
            string DatabaseState() => orchestrator?.DatabaseState ?? Orchestrator.OldDataWasKept;

            // Write the messages that are still waiting, however the crawler ends. With "using" the logger would be closed before a crash is logged
            AppDomain.CurrentDomain.ProcessExit += (_, _) => logger.Dispose();
            Console.CancelKeyPress += (_, _) => logger.Close($"The crawl was interrupted. {DatabaseState()}");
            AppDomain.CurrentDomain.UnhandledException += (_, eventArgs) =>
                logger.Close($"The crawler stopped because of an error: {eventArgs.ExceptionObject}{Environment.NewLine}{DatabaseState()}");

            using ServiceProvider serviceProvider = new ServiceCollection()
                .AddCrawler(config, logger)
                .BuildServiceProvider(validateScopes: true);
            using IServiceScope scope = serviceProvider.CreateScope();

            try
            {
                orchestrator = scope.ServiceProvider.GetRequiredService<IOrchestrator>();
            }
            // The settings are read when a service first needs them
            catch (Exception ex)
            {
                logger.Close($"The crawler can't start: {ex.Message.TrimEnd('.')}. {DatabaseState()}");
                return 1;
            }

            bool result = await orchestrator.Start();

            /*var imageManager = scope.ServiceProvider.GetService<IImageManager>();
            await imageManager.Run();*/

            return result ? 0 : 1;
        }
    }
}
