namespace PokemonBasics.Logger
{
    public class ConsoleTargetOptions
    {
        public bool Enabled { get; set; } = true;
        public MinimalLoggerLevel Level { get; set; } = MinimalLoggerLevel.Information;
    }
}
