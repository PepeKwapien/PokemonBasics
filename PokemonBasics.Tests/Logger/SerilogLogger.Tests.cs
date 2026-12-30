using System;
using System.IO;
using System.Linq;
using System.Threading;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using PokemonBasics.Logger;
using PokemonBasics.Tests.TestHelpers;

namespace PokemonBasics.Tests.Logger
{
    [TestClass]
    public class SerilogLoggerTests
    {
        private readonly TemporaryFolder _folder = new();
        private readonly LoggerOptions _options = new() { Console = new() { Enabled = false } };

        [TestCleanup]
        public void Cleanup()
        {
            _folder.Dispose();
        }

        [DataTestMethod]
        [DataRow(MinimalLoggerLevel.Debug, new[] { "DBG", "INF", "WRN", "ERR" })]
        [DataRow(MinimalLoggerLevel.Information, new[] { "INF", "WRN", "ERR" })]
        [DataRow(MinimalLoggerLevel.Warning, new[] { "WRN", "ERR" })]
        [DataRow(MinimalLoggerLevel.Error, new[] { "ERR" })]
        public void ReturnsTrueAndWritesOnlyFromTheMinimumLevel(MinimalLoggerLevel level, string[] expected)
        {
            // Arrange
            _options.File.Level = level;
            bool[] results;

            // Act
            using (SerilogLogger logger = CreateLogger())
            {
                results = new[] { logger.Debug("Message"), logger.Info("Message"), logger.Warn("Message"), logger.Error("Message") };
            }

            // Assert
            CollectionAssert.AreEqual(new[] { "DBG", "INF", "WRN", "ERR" }.Select(name => expected.Contains(name)).ToArray(), results);
            CollectionAssert.AreEqual(expected, _folder.ReadLogLines().Select(line => line.Split('[', ']')[1]).ToArray());
        }

        [TestMethod]
        public void Close_WritesItsMessageLastWhileOthersAreLogging()
        {
            // Arrange
            using SerilogLogger logger = CreateLogger();
            using CountdownEvent started = new(2);
            Thread[] others = Enumerable.Range(0, 2).Select(_ => new Thread(() =>
            {
                logger.Info("Message");
                started.Signal();
                while (logger.Info("Message"))
                {
                }
            })).ToArray();
            Array.ForEach(others, thread => thread.Start());
            started.Wait();

            // Act
            logger.Close("The end");

            // Assert. The threads end because a closed logger returns false
            Array.ForEach(others, thread => thread.Join());
            StringAssert.EndsWith(_folder.ReadLogLines().Last(), "[ERR] The end");
        }

        [TestMethod]
        public void ReturnsFalseWhenEveryTargetIsOff()
        {
            // Arrange
            _options.File.Enabled = false;
            using SerilogLogger logger = CreateLogger();

            // Act
            bool[] results = { logger.Debug("Message"), logger.Info("Message"), logger.Warn("Message"), logger.Error("Message") };

            // Assert
            Assert.IsFalse(results.Any(result => result));
            Assert.IsFalse(Directory.Exists(_folder.Logs));
        }

        [TestMethod]
        public void WritesTheMessageUnchanged()
        {
            // Arrange
            const string message = "Object {Name} {0} \"quoted\" {{x}";

            // Act
            using (SerilogLogger logger = CreateLogger())
            {
                logger.Info(message);
            }

            // Assert
            StringAssert.EndsWith(_folder.ReadLogLines().Single(), $"[INF] {message}");
        }

        [TestMethod]
        public void BrokenLogFolder_DoesNotThrow()
        {
            // Arrange
            _folder.BlockLogFolder();
            using SerilogLogger logger = CreateLogger();

            // Act and assert
            Assert.IsTrue(logger.Error("Message"));
        }

        // Ctrl+C closes the logger while the crawler is still working, and the end of the process closes it again
        [TestMethod]
        public void ClosedLogger_CanBeUsedAndClosedAgain()
        {
            // Arrange
            SerilogLogger logger = CreateLogger();
            logger.Info("Before");
            logger.Dispose();

            // Act
            logger.Info("After");
            logger.Dispose();

            // Assert
            StringAssert.EndsWith(_folder.ReadLogLines().Single(), "[INF] Before");
        }

        [TestMethod]
        public void MoreMessagesThanTheQueueHolds_AreAllWrittenInOrder()
        {
            // Arrange
            int count = SerilogConfiguration.QueueSize * 3;
            DateTime diskIsReady = DateTime.UtcNow.AddSeconds(1);
            SlowFileHooks hooks = new(() => System.Threading.SpinWait.SpinUntil(() => DateTime.UtcNow >= diskIsReady));

            // Act
            using (SerilogLogger logger = CreateLogger(hooks))
            {
                for (int i = 0; i < count; i++)
                {
                    logger.Debug($"Message {i}");
                }
            }

            // Assert
            string[] messages = _folder.ReadLogLines().Select(line => line[(line.IndexOf(']') + 2)..]).ToArray();
            CollectionAssert.AreEqual(Enumerable.Range(0, count).Select(i => $"Message {i}").ToArray(), messages);
        }

        private SerilogLogger CreateLogger(SlowFileHooks? hooks = null)
        {
            return new SerilogLogger(SerilogConfiguration.Create(_options, _folder.Path, waitWhenQueueIsFull: true, hooks).CreateLogger());
        }
    }
}
