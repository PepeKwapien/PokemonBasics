using PokemonBasics.DataAccess;
using Microsoft.EntityFrameworkCore;
using PokemonBasics.API.Helpers;
using PokemonBasics.API.Repositories;
using PokemonBasics.API.Services;
using PokemonBasics.Logger;
using Serilog;
using Serilog.Events;

namespace PokemonBasics.API
{
    public class Program
    {
        public static int Main(string[] args)
        {
            LoggerOptions? loggerOptions = null;
            Serilog.Core.Logger? logger = null;

            try
            {
                var builder = WebApplication.CreateBuilder(args);

                loggerOptions = builder.Configuration.GetSection(LoggerOptions.SectionName).Get<LoggerOptions>() ?? new LoggerOptions();
                logger = CreateLogger(loggerOptions, builder.Environment.ContentRootPath);
                builder.Services.AddSerilog(logger);

                string? dbConnectionString = Environment.GetEnvironmentVariable("DB_CONNECTION_STRING") ?? builder.Configuration.GetConnectionString("Default");

                // Add services to the container.
                builder.Services.AddDbContext<IPokemonDatabaseContext, PokemonDatabaseContext>(options => options.UseNpgsql(dbConnectionString));

                // Repositories
                builder.Services.AddScoped<IPokemonRepository, PokemonRepository>();
                builder.Services.AddScoped<IPokemonTypeRepository, PokemonTypeRepository>();
                builder.Services.AddScoped<IAbilityRepository, AbilityRepository>();

                // Services
                builder.Services.AddScoped<IPokemonService, PokemonService>();
                builder.Services.AddScoped<IPokemonTypeService, PokemonTypeService>();
                builder.Services.AddScoped<IAbilityService, AbilityService>();

                builder.Services.AddControllers();
                // Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
                builder.Services.AddEndpointsApiExplorer();
                builder.Services.AddSwaggerGen();

                string? pokeWeaknessCorsName = builder.Configuration.GetValue<string>("Cors:PokeWeakness:Name");
                string? pokeWeaknessCorsUrl = builder.Configuration.GetValue<string>("Cors:PokeWeakness:Url");

                builder.Services.AddCors(options => options.AddPolicy(pokeWeaknessCorsName,
                    builder => builder
                    .WithOrigins(pokeWeaknessCorsUrl)
                    .AllowAnyMethod()
                    .AllowAnyHeader()));

                var app = builder.Build();

                // First, so that it also sees the requests answered by the middleware below
                app.UseSerilogRequestLogging(options => options.Logger = logger);

                // Configure the HTTP request pipeline.
                app.UseSwagger();
                if (app.Environment.IsDevelopment() || app.Environment.EnvironmentName == "Docker")
                {
                    app.UseSwaggerUI();
                }

                app.UseHttpsRedirection();
                app.UseCors(pokeWeaknessCorsName);
                app.UseAuthorization();

                app.MapControllers();

                app.Run();

                return 0;
            }
            // "dotnet ef" stops the application with a HostAbortedException once it has the services
            catch (Exception ex) when (ex is not HostAbortedException)
            {
                logger?.Fatal(ex, "The API stopped because of an error");

                if (logger == null || !loggerOptions!.Console.Enabled)
                {
                    Console.Error.WriteLine(ex);
                }

                return 1;
            }
            finally
            {
                // Writes the messages that are still waiting
                logger?.Dispose();
            }
        }

        private static Serilog.Core.Logger CreateLogger(LoggerOptions options, string contentRootPath)
        {
            // A request must not wait for the log file, so messages are dropped when the queue is full
            return SerilogConfiguration.Create(options, contentRootPath, waitWhenQueueIsFull: false)
                .MinimumLevel.Override("Microsoft", LogEventLevel.Warning)
                .MinimumLevel.Override("Microsoft.Hosting.Lifetime", LogEventLevel.Information)
                .MinimumLevel.Override("System", LogEventLevel.Warning)
                // The database driver logs every SQL command at Information
                .MinimumLevel.Override("Npgsql", LogEventLevel.Warning)
                .Enrich.With<LineBreakEnricher>()
                .CreateLogger();
        }
    }
}