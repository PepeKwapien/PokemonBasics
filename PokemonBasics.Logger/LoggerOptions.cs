namespace PokemonBasics.Logger
{
    public class LoggerOptions
    {
        public const string SectionName = "LoggerSettings";

        public ConsoleTargetOptions Console { get; set; } = new();
        public FileTargetOptions File { get; set; } = new();
    }
}
