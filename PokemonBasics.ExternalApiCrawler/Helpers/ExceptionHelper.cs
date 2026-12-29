using PokemonBasics.Logger;
using System.Diagnostics.CodeAnalysis;

namespace PokemonBasics.ExternalApiCrawler.Helpers
{
    public class ExceptionHelper
    {
        [DoesNotReturn]
        public static void LogAndThrow<T>(string errorMessage, ILogger? logger = null) where T : Exception
        {
            logger?.Error(errorMessage);
            throw Activator.CreateInstance(typeof(T), errorMessage) as T ?? new Exception(errorMessage);
        }
    }
}
