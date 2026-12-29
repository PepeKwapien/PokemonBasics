using System.Globalization;
using Serilog;
using Serilog.Debugging;
using Serilog.Events;
using Serilog.Sinks.File;

namespace PokemonBasics.Logger
{
    public static class SerilogConfiguration
    {
        private const string OutputTemplate = "{Timestamp:yyyy-MM-dd HH:mm:ss.fff} [{Level:u3}] {Message:lj}{NewLine}{Exception}";

        // Messages that can wait for the file before the queue is full
        public const int QueueSize = 10000;

        /// <param name="applicationFolder">Where a relative log folder starts</param>
        /// <param name="waitWhenQueueIsFull">True makes the caller wait for the file, false drops the message</param>
        /// <param name="fileHooks">Gives access to the stream of the log file</param>
        public static LoggerConfiguration Create(LoggerOptions options, string applicationFolder, bool waitWhenQueueIsFull, FileLifecycleHooks? fileHooks = null)
        {
            ReportLoggingProblemsOnConsole();

            LogEventLevel consoleLevel = options.Console.Enabled ? ToSerilogLevel(options.Console.Level) : LevelAlias.Off;
            LogEventLevel fileLevel = options.File.Enabled ? ToSerilogLevel(options.File.Level) : LevelAlias.Off;

            LoggerConfiguration configuration = new LoggerConfiguration()
                .MinimumLevel.Is(consoleLevel < fileLevel ? consoleLevel : fileLevel);

            if (options.Console.Enabled)
            {
                configuration.WriteTo.Console(consoleLevel, OutputTemplate, CultureInfo.InvariantCulture);
            }

            if (options.File.Enabled)
            {
                string path = Path.Combine(applicationFolder, options.File.Path, $"{options.File.Name}-.log");

                configuration.WriteTo.Async(
                    target => target.File(
                        path,
                        fileLevel,
                        OutputTemplate,
                        CultureInfo.InvariantCulture,
                        // The default limit of 1 GB makes Serilog stop writing until the next day
                        fileSizeLimitBytes: null,
                        rollingInterval: RollingInterval.Day,
                        retainedFileCountLimit: options.File.RetainedFiles,
                        hooks: fileHooks),
                    QueueSize,
                    waitWhenQueueIsFull);
            }

            return configuration;
        }

        // Serilog doesn't throw into the code that logs, it reports its problems to the SelfLog
        private static void ReportLoggingProblemsOnConsole()
        {
            string lastProblem = "";

            SelfLog.Enable(entry =>
            {
                // An entry is "<timestamp> <problem>". A broken file gives the same problem for every message: show it once
                string problem = entry.Split(' ', 2)[^1];

                if (problem != lastProblem)
                {
                    lastProblem = problem;
                    Console.Error.WriteLine(entry);
                }
            });
        }

        private static LogEventLevel ToSerilogLevel(MinimalLoggerLevel level)
        {
            return level switch
            {
                MinimalLoggerLevel.Debug => LogEventLevel.Debug,
                MinimalLoggerLevel.Information => LogEventLevel.Information,
                MinimalLoggerLevel.Warning => LogEventLevel.Warning,
                MinimalLoggerLevel.Error => LogEventLevel.Error,
                // Reading a number from the configuration doesn't check that the level exists
                _ => throw new ArgumentOutOfRangeException(nameof(level), level, "This log level doesn't exist")
            };
        }
    }
}
