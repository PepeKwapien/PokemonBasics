using System.Text.RegularExpressions;
using Microsoft.Extensions.Configuration;

namespace PokemonBasics.ExternalApiCrawler
{
    // The settings of one run: the file has the defaults, an environment variable wins over it, and an argument over both
    public static class CrawlerConfiguration
    {
        public const string ConnectionStringName = "DefaultDatabase";
        public const string ConnectionStringSetting = $"ConnectionStrings:{ConnectionStringName}";
        private const string DefaultsFile = "Config/appsettings.json";

        public static IConfiguration Create(string[] args)
        {
            IConfigurationRoot defaults = new ConfigurationBuilder()
                .AddJsonFile(DefaultsFile)
                .Build();

            CheckArguments(args, defaults);

            return new ConfigurationBuilder()
                .AddConfiguration(defaults)
                .AddEnvironmentVariables()
                .AddCommandLine(args)
                .Build();
        }

        // .NET ignores an argument it doesn't understand. Here a typo would mean a crawl into the wrong database
        private static void CheckArguments(string[] args, IConfiguration defaults)
        {
            for (int i = 0; i < args.Length; i++)
            {
                Match match = Regex.Match(args[i], "^--([^=]+)=", RegexOptions.Singleline);

                if (!match.Success)
                {
                    // It can be a piece of a connection string without quotes, so it isn't shown
                    throw new ArgumentException($"Argument number {i + 1} isn't in the form --Section:Setting=value. A value with a space or a semicolon needs quotes");
                }

                // A list can get more items than the file has
                string setting = Regex.Replace(match.Groups[1].Value, @":\d+$", ":0");

                if (defaults[setting] == null)
                {
                    throw new ArgumentException($"There is no setting {match.Groups[1].Value}. All settings are in the README of the crawler");
                }
            }
        }
    }
}
