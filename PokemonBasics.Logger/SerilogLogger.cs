using Serilog.Events;

namespace PokemonBasics.Logger
{
    public class SerilogLogger : ILogger, IDisposable
    {
        private readonly Serilog.Core.Logger _logger;
        private readonly Lock _lock = new();
        private bool _closed;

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

        // Writes an error as the last message, also when other threads are still logging
        public void Close(string lastMessage)
        {
            lock (_lock)
            {
                Error(lastMessage);
                Dispose();
            }
        }

        // Writes the messages that are still waiting
        public void Dispose()
        {
            lock (_lock)
            {
                _closed = true;
                _logger.Dispose();
            }
        }

        private bool Write(LogEventLevel level, string message)
        {
            lock (_lock)
            {
                if (_closed || !_logger.IsEnabled(level))
                {
                    return false;
                }

                // The message is a value, not a template: braces in it must stay as they are
                _logger.Write(level, "{Text:l}", message);

                return true;
            }
        }
    }
}
