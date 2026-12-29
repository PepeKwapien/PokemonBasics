using PokemonBasics.ExternalApiCrawler.Requesters;
using PokemonBasics.ExternalApiCrawler.Options;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using PokemonBasics.ExternalApiCrawler.Mappers;
using PokemonBasics.DataAccess;
using Microsoft.EntityFrameworkCore;
using PokemonBasics.Logger;
using PokemonBasics.ExternalApiCrawler.ImageManagerNS;

namespace PokemonBasics.ExternalApiCrawler
{
    internal class Program
    {
        static async Task Main(string[] args)
        {
            // Set up configuration builder
            IConfiguration config = new ConfigurationBuilder()
               .AddJsonFile("Config/appsettings.json")
               .Build();

            // Bind class with options for http client
            ExternalApiOptions externalOptions = new();
            config.GetRequiredSection("ExternalApiSettings").Bind(externalOptions);

            // Logger. The crawler waits when the queue is full, because a skipped item must always be logged
            LoggerOptions loggerOptions = config.GetRequiredSection(LoggerOptions.SectionName).Get<LoggerOptions>() ?? new LoggerOptions();
            var logger = new SerilogLogger(SerilogConfiguration.Create(loggerOptions, AppContext.BaseDirectory, waitWhenQueueIsFull: true).CreateLogger());

            // Write the messages that are still waiting, however the crawler ends. With "using" the logger would be closed before a crash is logged
            AppDomain.CurrentDomain.ProcessExit += (_, _) => logger.Dispose();
            Console.CancelKeyPress += (_, _) => logger.Dispose();
            AppDomain.CurrentDomain.UnhandledException += (_, eventArgs) =>
            {
                logger.Error($"The crawler stopped because of an error: {eventArgs.ExceptionObject}");
                logger.Dispose();
            };

            var serviceCollection = new ServiceCollection();

            // Options
            serviceCollection
                .Configure<ExternalApiOptions>(config.GetRequiredSection("ExternalApiSettings"))
                .Configure<ImageOptions>(config.GetRequiredSection("ImageSettings"));

            // DbContext
            serviceCollection
                .AddDbContext<IPokemonDatabaseContext, PokemonDatabaseContext>(options => options.UseNpgsql(config.GetConnectionString("DefaultDatabase")));

            // Http client
            serviceCollection.AddHttpClient(externalOptions.ClientName, client =>
            {
                client.BaseAddress = new Uri(externalOptions.BaseUrl);
            });

            // Logger
            serviceCollection.AddSingleton<ILogger>(logger);

            // Requesters
            serviceCollection
                .AddScoped<IPokemonTypesRequester, PokemonTypesRequester>()
                .AddScoped<IPokemonAbilitiesRequester, PokemonAbilitiesRequester>()
                .AddScoped<IPokemonMovesRequester, PokemonMovesRequester>()
                .AddScoped<IGenerationsRequester, GenerationsRequester>()
                .AddScoped<IPokeballsRequester, PokeballsRequester>()
                .AddScoped<IGamesRequester, GamesRequester>()
                .AddScoped<IPokedexesRequester, PokedexesRequester>()
                .AddScoped<IPokemonsRequester, PokemonsRequester>()
                .AddScoped<IPokemonSpeciesRequester, PokemonSpeciesRequester>()
                .AddScoped<IEvolutionsRequester, EvolutionsRequester>();

            // Mappers
            serviceCollection
                .AddScoped<AbilityMapper>()
                .AddScoped<PokemonAbilityMapper>()
                .AddScoped<GameMapper>()
                .AddScoped<GameVersionMapper>()
                .AddScoped<GenerationMapper>()
                .AddScoped<MoveMapper>()
                .AddScoped<PokemonMoveMapper>()
                .AddScoped<PokeballMapper>()
                .AddScoped<PokedexMapper>()
                .AddScoped<PokemonEntryMapper>()
                .AddScoped<EvolutionMapper>()
                .AddScoped<PokemonMapper>()
                .AddScoped<AlternateFormMapper>()
                .AddScoped<DamageMultiplierMapper>()
                .AddScoped<PokemonTypeMapper>();

            // ImageManager
            serviceCollection.AddScoped<IImageManager, ImageManager>();

            // Orchestrator
            serviceCollection.AddScoped<IOrchestrator, Orchestrator>();
            
            // Build service provider
            var serviceProvider = serviceCollection.BuildServiceProvider();

            using (var scope = serviceProvider.CreateScope())
            {
                var orchestrator = scope.ServiceProvider.GetRequiredService<IOrchestrator>();
                bool result = await orchestrator.Start();
                Console.WriteLine($"{(result ? "Yay" : "Nay")}");

                /*var imageManager = scope.ServiceProvider.GetService<IImageManager>();
                await imageManager.Run();*/
            }
        }
    }
}