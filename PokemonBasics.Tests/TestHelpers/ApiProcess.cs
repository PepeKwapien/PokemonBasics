using System;
using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;

namespace PokemonBasics.Tests.TestHelpers
{
    // The API as a separate process, to see its console and its exit code. Its database can't be reached
    public sealed class ApiProcess : IDisposable
    {
        public const string DatabasePassword = "PasswordThatMustNotBeLogged";

        private static readonly TimeSpan _timeout = TimeSpan.FromSeconds(30);
        private readonly StringBuilder _console = new();
        private readonly Process _process;

        public ApiProcess(TemporaryFolder folder, string environment, bool withSettings = true, params (string Name, string Value)[] variables)
        {
            if (withSettings)
            {
                foreach (string file in Directory.GetFiles(AppContext.BaseDirectory, "appsettings*.json"))
                {
                    File.Copy(file, Path.Combine(folder.Path, Path.GetFileName(file)));
                }
            }

            ProcessStartInfo startInfo = new("dotnet")
            {
                ArgumentList = { Path.Combine(AppContext.BaseDirectory, "PokemonBasics.API.dll") },
                WorkingDirectory = folder.Path,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };
            startInfo.Environment["ASPNETCORE_ENVIRONMENT"] = environment;
            startInfo.Environment["ASPNETCORE_URLS"] = "http://127.0.0.1:0";
            startInfo.Environment["DB_CONNECTION_STRING"] = $"Host=127.0.0.1;Port=1;Database=none;Username=none;Password={DatabasePassword}";
            foreach (var (name, value) in variables)
            {
                startInfo.Environment[name] = value;
            }

            _process = new Process() { StartInfo = startInfo };
            _process.OutputDataReceived += (_, line) => AddLine(line.Data);
            _process.ErrorDataReceived += (_, line) => AddLine(line.Data);
            _process.Start();
            _process.BeginOutputReadLine();
            _process.BeginErrorReadLine();
        }

        public string Console
        {
            get
            {
                lock (_console)
                {
                    return _console.ToString();
                }
            }
        }

        public HttpClient CreateClient()
        {
            string address = WaitForConsole(@"Now listening on: (http://\S+)").Groups[1].Value;
            return new HttpClient() { BaseAddress = new Uri(address) };
        }

        public Match WaitForConsole(string pattern)
        {
            Match match = Match.Empty;
            if (!SpinWait.SpinUntil(() => (match = Regex.Match(Console, pattern)).Success, _timeout))
            {
                throw new TimeoutException($"'{pattern}' is not on the console:{Environment.NewLine}{Console}");
            }

            return match;
        }

        public int WaitForExit()
        {
            if (!_process.WaitForExit(_timeout))
            {
                throw new TimeoutException($"The API didn't stop:{Environment.NewLine}{Console}");
            }

            // Without a time limit it also waits for the rest of the output
            _process.WaitForExit();
            return _process.ExitCode;
        }

        public void Dispose()
        {
            if (!_process.HasExited)
            {
                _process.Kill();
            }

            _process.WaitForExit();
            _process.Dispose();
        }

        private void AddLine(string? line)
        {
            lock (_console)
            {
                _console.AppendLine(line);
            }
        }
    }
}
