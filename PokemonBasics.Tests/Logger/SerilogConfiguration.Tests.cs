using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Threading;
using Microsoft.Extensions.Configuration;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using PokemonBasics.Logger;
using PokemonBasics.Tests.TestHelpers;
using Serilog.Sinks.File;
using SerilogCore = Serilog.Core;

namespace PokemonBasics.Tests.Logger
{
    [TestClass]
    public class SerilogConfigurationTests
    {
        private readonly TemporaryFolder _folder = new();
        private readonly StringWriter _console = new();
        private readonly StringWriter _consoleError = new();
        private readonly TextWriter _originalConsole = Console.Out;
        private readonly TextWriter _originalConsoleError = Console.Error;
        private readonly LoggerOptions _options = new() { File = new() { Name = "Test" } };

        [TestInitialize]
        public void Initialize()
        {
            Console.SetOut(_console);
            Console.SetError(_consoleError);
        }

        [TestCleanup]
        public void Cleanup()
        {
            SetSerilogClock(() => DateTime.Now);
            Console.SetOut(_originalConsole);
            Console.SetError(_originalConsoleError);
            _folder.Dispose();
        }

        [TestMethod]
        public void EachTargetHasItsOwnMinimumLevel()
        {
            // Arrange
            _options.Console.Level = MinimalLoggerLevel.Information;
            _options.File.Level = MinimalLoggerLevel.Debug;

            // Act
            LogOneMessagePerLevel();

            // Assert
            CollectionAssert.AreEqual(new[] { "INF", "WRN", "ERR" }, Levels(_console.ToString()));
            CollectionAssert.AreEqual(new[] { "DBG", "INF", "WRN", "ERR" }, Levels(_folder.ReadLogs()));
        }

        [TestMethod]
        public void ConsoleCanHaveALowerLevelThanTheFile()
        {
            // Arrange
            _options.Console.Level = MinimalLoggerLevel.Debug;
            _options.File.Level = MinimalLoggerLevel.Error;

            // Act
            LogOneMessagePerLevel();

            // Assert
            CollectionAssert.AreEqual(new[] { "DBG", "INF", "WRN", "ERR" }, Levels(_console.ToString()));
            CollectionAssert.AreEqual(new[] { "ERR" }, Levels(_folder.ReadLogs()));
        }

        [TestMethod]
        public void FileTurnedOff_CreatesNoFolder()
        {
            // Arrange
            _options.File.Enabled = false;

            // Act
            LogOneMessagePerLevel();

            // Assert
            CollectionAssert.AreEqual(new[] { "INF", "WRN", "ERR" }, Levels(_console.ToString()));
            Assert.IsFalse(Directory.Exists(_folder.Logs));
        }

        [TestMethod]
        public void ConsoleTurnedOff_WritesOnlyToTheFile()
        {
            // Arrange
            _options.Console.Enabled = false;

            // Act
            LogOneMessagePerLevel();

            // Assert
            Assert.AreEqual("", _console.ToString());
            CollectionAssert.AreEqual(new[] { "DBG", "INF", "WRN", "ERR" }, Levels(_folder.ReadLogs()));
        }

        [DataTestMethod]
        [DataRow("Console")]
        [DataRow("File")]
        public void UnknownLevelInConfiguration_IsNamedInTheError(string target)
        {
            // Arrange
            IConfiguration configuration = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?> { [$"LoggerSettings:{target}:Level"] = "Loud" })
                .Build();

            // Act
            var exception = Assert.ThrowsException<InvalidOperationException>(() => configuration.GetSection(LoggerOptions.SectionName).Get<LoggerOptions>());

            // Assert
            StringAssert.Contains(exception.Message, "Loud");
        }

        [TestMethod]
        public void LevelNumberThatDoesNotExist_IsNamedInTheError()
        {
            // Arrange
            _options.File.Level = (MinimalLoggerLevel)7;

            // Act
            var exception = Assert.ThrowsException<ArgumentOutOfRangeException>(() => CreateLogger());

            // Assert
            StringAssert.Contains(exception.Message, "7");
        }

        [TestMethod]
        public void ExceptionEntry_HasTimestampLevelMessageTypeAndStackTrace()
        {
            // Arrange
            using (SerilogCore.Logger logger = CreateLogger())
            {
                // Act
                try
                {
                    throw new FormatException("Bad berry");
                }
                catch (FormatException exception)
                {
                    logger.Error(exception, "Couldn't bake");
                }
            }

            // Assert
            string log = _folder.ReadLogs();
            StringAssert.Matches(log, new Regex(@"^\d{4}-\d{2}-\d{2} \d{2}:\d{2}:\d{2}\.\d{3} \[ERR\] Couldn't bake\r?\n"));
            StringAssert.Contains(log, "System.FormatException: Bad berry");
            StringAssert.Contains(log, $"at {typeof(SerilogConfigurationTests).FullName}.{nameof(ExceptionEntry_HasTimestampLevelMessageTypeAndStackTrace)}");
        }

        [TestMethod]
        public void DateChange_StartsANewFile()
        {
            // Arrange: the clock is changed as soon as the first message is written
            DateTime today = DateTime.Today;
            DateTime tomorrow = today.AddDays(1);

            // Act
            using (SerilogCore.Logger logger = CreateLogger(new SlowFileHooks(() => SetSerilogClock(() => tomorrow))))
            {
                logger.Information("Before midnight");
                logger.Information("After midnight");
            }

            // Assert
            CollectionAssert.AreEqual(new[] { LogFileName(today), LogFileName(tomorrow) }, LogFileNames());
            StringAssert.Contains(File.ReadAllText(_folder.LogFiles[0]), "Before midnight");
            StringAssert.Contains(File.ReadAllText(_folder.LogFiles[1]), "After midnight");
        }

        [DataTestMethod]
        [DataRow(14)]
        [DataRow(3)]
        public void OldFiles_AreDeleted(int retainedFiles)
        {
            // Arrange
            _options.File.RetainedFiles = retainedFiles;
            Directory.CreateDirectory(_folder.Logs);
            DateTime today = DateTime.Today;
            for (int daysAgo = 1; daysAgo <= retainedFiles; daysAgo++)
            {
                File.WriteAllText(Path.Combine(_folder.Logs, LogFileName(today.AddDays(-daysAgo))), "");
            }

            // Act
            LogOneMessagePerLevel();

            // Assert
            string[] expected = Enumerable.Range(0, retainedFiles).Reverse().Select(daysAgo => LogFileName(today.AddDays(-daysAgo))).ToArray();
            Assert.AreEqual(string.Join(", ", expected), string.Join(", ", LogFileNames()));
        }

        [TestMethod]
        public void BrokenLogFolder_DoesNotThrowAndIsReportedOnTheConsole()
        {
            // Arrange
            _folder.BlockLogFolder();

            // Act
            LogOneMessagePerLevel();

            // Assert
            CollectionAssert.AreEqual(new[] { "INF", "WRN", "ERR" }, Levels(_console.ToString()));
            StringAssert.Contains(_consoleError.ToString(), _folder.Logs);
            Assert.AreEqual(1, Regex.Matches(_consoleError.ToString(), "could not be opened or created").Count, "Once, not for every message");
        }

        [TestMethod]
        public void FullDisk_DoesNotThrowAndIsReportedOnTheConsole()
        {
            // Arrange
            SerilogCore.Logger logger = CreateLogger(new SlowFileHooks(() => throw new IOException("The disk is full")));

            // Act: closing writes the waiting messages, so it meets the full disk too
            logger.Information("Message");
            logger.Error("Message");
            logger.Dispose();

            // Assert
            CollectionAssert.AreEqual(new[] { "INF", "ERR" }, Levels(_console.ToString()));
            StringAssert.Contains(_consoleError.ToString(), "The disk is full");
        }

        [TestMethod]
        public void SlowFile_DoesNotBlockTheCallerAndNothingIsLostWhenClosed()
        {
            // Arrange
            _options.Console.Enabled = false;
            SerilogCore.Logger logger = CreateLogger(new SlowFileHooks(() => Thread.Sleep(1000)));
            Stopwatch stopwatch = Stopwatch.StartNew();

            // Act
            logger.Information("First");
            logger.Information("Second");
            TimeSpan elapsed = stopwatch.Elapsed;
            logger.Dispose();

            // Assert
            Assert.IsTrue(elapsed < TimeSpan.FromMilliseconds(500), $"Logging took {elapsed}");
            Assert.AreEqual(2, _folder.ReadLogLines().Length);
        }

        [TestMethod]
        public void FullQueue_DropsMessagesInsteadOfWaiting()
        {
            // Arrange
            _options.Console.Enabled = false;
            using ManualResetEventSlim diskIsReady = new();
            SerilogCore.Logger logger = CreateLogger(new SlowFileHooks(diskIsReady.Wait));

            // Act: would never end if it waited for the disk
            for (int i = 0; i < SerilogConfiguration.QueueSize + 500; i++)
            {
                logger.Information("Message {Number}", i);
            }
            diskIsReady.Set();
            logger.Dispose();

            // Assert: at most the queue and the one being written
            int written = _folder.ReadLogLines().Length;
            Assert.IsTrue(written >= SerilogConfiguration.QueueSize && written <= SerilogConfiguration.QueueSize + 1, $"{written} messages were written");
        }

        // The settings the applications are delivered with
        [DataTestMethod]
        [DataRow("appsettings.json", null, true, "API")]
        [DataRow("appsettings.json", "appsettings.Docker.json", false, "API")]
        [DataRow("Config/appsettings.json", null, true, "ExternalApiCrawler")]
        public void DefaultSettings(string file, string? environmentFile, bool fileEnabled, string name)
        {
            // Arrange
            IConfigurationBuilder builder = new ConfigurationBuilder().SetBasePath(AppContext.BaseDirectory).AddJsonFile(file);
            if (environmentFile != null)
            {
                builder.AddJsonFile(environmentFile);
            }

            // Act
            LoggerOptions? options = builder.Build().GetRequiredSection(LoggerOptions.SectionName).Get<LoggerOptions>();

            // Assert
            Assert.IsNotNull(options);
            Assert.IsTrue(options.Console.Enabled);
            Assert.AreEqual(MinimalLoggerLevel.Information, options.Console.Level);
            Assert.AreEqual(fileEnabled, options.File.Enabled);
            Assert.AreEqual(MinimalLoggerLevel.Debug, options.File.Level);
            Assert.AreEqual(name, options.File.Name);
            Assert.AreEqual(14, options.File.RetainedFiles);
        }

        private SerilogCore.Logger CreateLogger(FileLifecycleHooks? fileHooks = null)
        {
            return SerilogConfiguration.Create(_options, _folder.Path, waitWhenQueueIsFull: false, fileHooks).CreateLogger();
        }

        private void LogOneMessagePerLevel()
        {
            using SerilogCore.Logger logger = CreateLogger();
            logger.Debug("Message");
            logger.Information("Message");
            logger.Warning("Message");
            logger.Error("Message");
        }

        private string?[] LogFileNames()
        {
            return _folder.LogFiles.Select(Path.GetFileName).ToArray();
        }

        private static string[] Levels(string log)
        {
            return Regex.Matches(log, @"\[(\w{3})\] Message").Select(match => match.Groups[1].Value).ToArray();
        }

        private static string LogFileName(DateTime date)
        {
            return $"Test-{date:yyyyMMdd}.log";
        }

        // Serilog has no public way to change its clock
        private static void SetSerilogClock(Func<DateTime> now)
        {
            FieldInfo? clock = typeof(FileSink).Assembly
                .GetType("Serilog.Sinks.File.Clock")?
                .GetField("_dateTimeNow", BindingFlags.Static | BindingFlags.NonPublic);
            Assert.IsNotNull(clock, "Serilog.Sinks.File changed its clock");
            clock.SetValue(null, now);
        }
    }
}
