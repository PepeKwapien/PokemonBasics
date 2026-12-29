using System.Collections.Generic;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using PokemonBasics.API.Helpers;
using Serilog;
using Serilog.Core;
using Serilog.Events;

namespace PokemonBasics.Tests.API.Helpers
{
    [TestClass]
    public class LineBreakEnricherTests
    {
        [DataTestMethod]
        [DataRow("mew\nfake", "mew\\nfake")]
        [DataRow("mew\r\nfake", "mew\\r\\nfake")]
        [DataRow("mew\u2028\u0085\u001b[31m", "mew\\u2028\\u0085\\u001b[31m")]
        [DataRow("Farfetch'd \u2640 \\n", "Farfetch'd \u2640 \\n")]
        public void EscapesOnlyLineBreaksAndControlCharacters(string name, string expected)
        {
            // Arrange
            ListSink sink = new();
            using Serilog.Core.Logger logger = new LoggerConfiguration().Enrich.With<LineBreakEnricher>().WriteTo.Sink(sink).CreateLogger();

            // Act
            logger.Information("{Name:l} {Number}", name, 7);

            // Assert
            Assert.AreEqual($"{expected} 7", sink.Events.Single().RenderMessage());
        }

        private class ListSink : ILogEventSink
        {
            public List<LogEvent> Events { get; } = new();

            public void Emit(LogEvent logEvent)
            {
                Events.Add(logEvent);
            }
        }
    }
}
