using System;
using System.IO;
using System.Linq;

namespace PokemonBasics.Tests.TestHelpers
{
    public sealed class TemporaryFolder : IDisposable
    {
        public string Path { get; } = Directory.CreateTempSubdirectory("PokemonBasics").FullName;
        public string Logs => System.IO.Path.Combine(Path, "Logs");

        public string[] LogFiles => Directory.Exists(Logs)
            ? Directory.GetFiles(Logs).OrderBy(file => file, StringComparer.Ordinal).ToArray()
            : Array.Empty<string>();

        // Also works while an application still has the files open
        public string ReadLogs()
        {
            return string.Concat(LogFiles.Select(file =>
            {
                using FileStream stream = new(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
                using StreamReader reader = new(stream);
                return reader.ReadToEnd();
            }));
        }

        public string[] ReadLogLines()
        {
            return ReadLogs().Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);
        }

        // A file in the place of the log folder, so the folder can't be created
        public void BlockLogFolder()
        {
            File.WriteAllText(Logs, "");
        }

        public void Dispose()
        {
            Directory.Delete(Path, true);
        }
    }
}
