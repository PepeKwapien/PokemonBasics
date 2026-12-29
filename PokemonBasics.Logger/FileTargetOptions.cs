namespace PokemonBasics.Logger
{
    public class FileTargetOptions
    {
        public bool Enabled { get; set; } = true;
        public MinimalLoggerLevel Level { get; set; } = MinimalLoggerLevel.Debug;

        // A relative path starts at the application's folder
        public string Path { get; set; } = "Logs";

        // The date is added to it: "API" becomes "API-20261229.log"
        public string Name { get; set; } = "Log";
        public int RetainedFiles { get; set; } = 14;
    }
}
