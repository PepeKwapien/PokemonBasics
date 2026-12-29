using Serilog.Events;

namespace PokemonBasics.Logger
{
    public class SerilogLogger : ILogger, IDisposable
    {
        private readonly Serilog.Core.Logger _logger;

        public SerilogLogger(Serilog.Core.Logger logger)
        {
            _logger = logger;
        }

        public bool Debug(string message)
        {
            return Write(LogEventLevel.Debug, message);
        }

        public bool Info(string message)
        {
            return Write(LogEventLevel.Information, message);
        }

        public bool Warn(string message)
        {
            return Write(LogEventLevel.Warning, message);
        }

        public bool Error(string message)
        {
            return Write(LogEventLevel.Error, message);
        }

        // Writes the messages that are still waiting
        public void Dispose()
        {
            _logger.Dispose();
        }

        private bool Write(LogEventLevel level, string message)
        {
            if (!_logger.IsEnabled(level))
            {
                return false;
            }

            // The message is a value, not a template: braces in it must stay as they are
            _logger.Write(level, "{Text:l}", message);

            return true;
        }
    }
}
