using System.Text;
using Serilog.Core;
using Serilog.Events;

namespace PokemonBasics.API.Helpers
{
    // A Pokemon name or a path comes from the user: a line break in it would start a line that looks like another log entry
    public class LineBreakEnricher : ILogEventEnricher
    {
        public void Enrich(LogEvent logEvent, ILogEventPropertyFactory propertyFactory)
        {
            foreach (var (name, value) in logEvent.Properties.ToArray())
            {
                if (value is ScalarValue { Value: string text } && text.Any(IsUnsafe))
                {
                    logEvent.AddOrUpdateProperty(new LogEventProperty(name, new ScalarValue(Escape(text))));
                }
            }
        }

        private static string Escape(string text)
        {
            StringBuilder escaped = new();

            foreach (char character in text)
            {
                escaped.Append(character switch
                {
                    '\n' => "\\n",
                    '\r' => "\\r",
                    _ when IsUnsafe(character) => $"\\u{(int)character:x4}",
                    _ => character.ToString()
                });
            }

            return escaped.ToString();
        }

        // The last two are Unicode's own line and paragraph separators
        private static bool IsUnsafe(char character)
        {
            return char.IsControl(character) || character is '\u2028' or '\u2029';
        }
    }
}
