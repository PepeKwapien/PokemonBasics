# Developer report: 001 Reliable logging in the API and the crawler

**Status:** implemented
**Date:** 2026-12-29
**Needs:** new migration: no · new crawl: no · change in PokeWeakness: no

## Summary

The API and the crawler log through Serilog to the console (Information) and to a daily file (Debug). Each target has its own switch and level in `LoggerSettings`. The API writes one line per request, unhandled exceptions, startup failures and three events of our own. The file is written in the background, and a broken log folder only gives a notice on the console. In Docker only the console is on; `docker-compose.yml` has the commented-out lines that turn the file on (R18, added while this was in development). Routes, status codes and bodies are unchanged.

The crawler was **not run**: its logger is covered by unit tests, its exit handling by a throwaway program with the same code.

## Requirement traceability

Test classes: **SC** `SerilogConfigurationTests`, **SL** `SerilogLoggerTests`, **RL** `RequestLoggingTests` (whole API in memory), **AP** `ApiProcessTests` (API as a separate process), **PC** `PokemonControllerTests`.

| Req | Implemented in | Covered by |
| --- | --- | --- |
| R1, R2 | `PokemonBasics.Logger/SerilogConfiguration.cs`, `LoggerOptions.cs`, `ConsoleTargetOptions.cs`, `FileTargetOptions.cs` | AC1: SC `EachTargetHasItsOwnMinimumLevel`, `ConsoleCanHaveALowerLevelThanTheFile`. AC2: SC `FileTurnedOff_…`, `ConsoleTurnedOff_…`. AC3: SC `UnknownLevelInConfiguration_…`, `LevelNumberThatDoesNotExist_…`, AP `UnknownLevel_…` |
| R3 | `SerilogConfiguration.OutputTemplate` | AC4: SC `ExceptionEntry_…` |
| R4 | `SerilogConfiguration.Create` | AC5: SC `DateChange_StartsANewFile`. AC6: SC `OldFiles_AreDeleted` |
| R5 | same | AC7: every SC test that reads the file (the folder never exists before). Linux: container check below |
| R6 | same (`WriteTo.Async`) | AC10: SC `SlowFile_…`. AC11: RL `ConcurrentRequests_…` |
| R7 | same (`ReportLoggingProblemsOnConsole`) | AC8: AP `BrokenLogFolder_…`. AC9: SL `BrokenLogFolder_DoesNotThrow`, SC `BrokenLogFolder_…` |
| R8 | API `Program.Main` (`finally`), crawler `Program.Main` (exit handlers) | AC12: SC `SlowFile_…`, RL (all). AC13: SL `MoreMessagesThanTheQueueHolds_…`. Crawler exit: throwaway program only |
| R9 | API `Program` (`UseSerilogRequestLogging`) | AC14: RL `RejectedSize_…`. AC17: AP `UnreachableDatabase_…` |
| R10 | .NET's own error entry, kept by the level overrides | AC17, AC18: AP `UnreachableDatabase_…` |
| R11 | `PokemonController` | AC14–AC16: RL `RejectedSize_…`, `UnknownPokemon_…`, `SearchWithoutMatches_…`; PC `…Logs…` |
| R12 | API `Program.CreateLogger` | AC19: AP `DefaultSettings_…` |
| R13 | `appsettings.Docker.json` | AC20: AP `Docker_WritesOnlyToTheConsole`, `Docker_WritesToTheFile…` |
| R14 | API `Program.Main` (`catch`) | AC21: AP `MissingCorsSettings_…` (console on and off) |
| R15 | `PokemonBasics.Logger/SerilogLogger.cs` | AC22: tests in `PokemonBasics.Tests/ExternalApiCrawler` unchanged and passing. AC23: SL `ReturnsTrueAndWritesOnly…`, `ReturnsFalseWhen…` |
| R16 | crawler `Program` (`waitWhenQueueIsFull: true`) | AC13 |
| R17 | `FileLogger`, old `LoggerSettings` keys and `Logging` sections removed | AC24: search of the solution |
| R18 | `docker-compose.yml`, `map.md` | AC25: `docker compose config` on a copy with the lines uncommented: valid, `LoggerSettings__File__Enabled: "true"`, volume at `/app/Logs` |

Edge cases: a line break in a name (`LineBreakEnricherTests`, RL `LineBreakInAName_…`), a full API queue (SC `FullQueue_…`), the password not logged (AP `UnreachableDatabase_…`), delivered defaults (SC `DefaultSettings`).

## Decisions and rationale

### One Serilog setup in `PokemonBasics.Logger`, used by both applications
- **Alternatives considered:** a setup in each application.
- **Why:** format, retention and failure handling can't drift apart. The API now references this project, but still logs through `ILogger<T>` as the contract asks.

### Own small settings instead of `Serilog.Settings.Configuration`
- **Chosen:** `LoggerSettings: { Console: {…}, File: {…} }`, read into `LoggerOptions`.
- **Why:** "file off" is one readable variable (`LoggerSettings__File__Enabled`). Serilog's format needs array indexes and has no on/off switch.
- **Trade-offs:** another Serilog option needs a code change.

### Startup failure: caught in `Main`, exit code 1
- **Why:** the entry reaches the file too, and the queue is written before the process ends. When the console is off or the settings can't be read, the error still goes to the error output.
- **Trade-offs:** the body of `Main` is indented; review `Program.cs` with `git diff -w`.

### Line breaks are escaped in the values, not in the whole message
- **Why:** the crawler's `Orchestrator` logs stack traces as messages, and they should stay readable. Only the API gets text from users.
- **Trade-offs:** EF Core puts a whole exception into one of its values, so that entry is one very long line. The readable stack trace follows it.

### A repeated logging problem is shown once
- **Why:** Serilog reports the broken file for every message; in a crawl that would bury the console.

### Named volume in `docker-compose.yml`
- **Alternatives considered:** a folder of the host (`./Logs:/app/Logs`), where the files can be opened directly.
- **Why:** it follows the database volume in the same file. `map.md` has the command that copies the files out.

## Assumptions

- A relative log folder starts at the crawler's build output, not the current folder. From Visual Studio that is the same `Logs` in the repository root as before; `dotnet run` now ends up there too.
- `size=abc` is rejected by .NET before our code, so it has a request line (400) but no Warning.
- Request lines don't contain the query string.
- No size limit on a file.
- "Local time" in a container is the container's, normally UTC.

## Changes

- **Logger:** `SerilogConfiguration`, `SerilogLogger`, `LoggerOptions`, `ConsoleTargetOptions`, `FileTargetOptions` added; `FileLogger` removed; `MinimalLoggerLevel` members renamed to `Information` and `Warning`, the names used in the settings.
- **API:** `Program`, `PokemonController`, `Helpers/LineBreakEnricher.cs`, `appsettings.json`, `appsettings.Docker.json` (new), `docker-compose.yml`. `appsettings.Development.json` and `appsettings.Production.json` deleted: they held only the `Logging` section.
- **Crawler:** `Program`, `Config/appsettings.json`; `Options/LoggerOptions.cs` moved to Logger.
- **Packages:** `Serilog.Sinks.Console` 6.1.1, `.File` 7.0.0, `.Async` 2.1.0 (Logger); `Serilog.AspNetCore` 10.0.0 (API: `ILogger<T>` and request lines); `Microsoft.AspNetCore.Mvc.Testing` 10.0.16 (tests only: runs the whole API in memory). Version 10 of `Serilog.AspNetCore` matches .NET 10.

## Tests

48 new test cases (114 → 162). `PokemonControllerTests` changed only in the constructor call, plus new tests, including the first ones for `random` and `search`. The date change test replaces a private field of `Serilog.Sinks.File`; it fails with a clear message if an update renames it. The test run now takes about 10 s, because some tests start the API.

## Quality gates

| Gate | Result |
| --- | --- |
| Build | 0 errors, 384 warnings (baseline was 388) |
| Tests | 162 passed, 0 failed |
| Migrations | "No changes have been made to the model" (run because `dotnet ef` starts `Program`) |
| API started and called | Locally and as a Linux container, without a database: 400, 500 and Swagger; file off and on; `docker stop` gives exit code 0 and the last messages are in the file. Not checked: answers from a filled database |

## How to verify manually

Run the API from `PokemonBasics.API`, with your connection string in `DB_CONNECTION_STRING`:
`ASPNETCORE_ENVIRONMENT=Development ASPNETCORE_URLS=http://localhost:5199 dotnet run --no-launch-profile`

1. **Targets:** call `/pokemon/search/zzzzzzzzzz`. The console has the request line; `PokemonBasics.API/Logs/API-<date>.log` also has `[DBG] Search for zzzzzzzzzz found 0 matches`.
2. **Events:** `/pokemon/random?size=0` → 400 and a `[WRN]` line. `/pokemon/general/missingno` → 404 and an `[INF]` line with the name.
3. **Failure:** start it with `DB_CONNECTION_STRING="Host=127.0.0.1;Port=1;Database=x;Username=x;Password=x"` and `ASPNETCORE_ENVIRONMENT=Production`, call `/pokemon/general/pikachu` → 500 with an empty body; the log has `[ERR]` entries with the stack trace.
4. **Bad level:** add `LoggerSettings__Console__Level=Loud` → it stops with an error that names `Loud`.
5. **Docker:** uncomment the three places in `docker-compose.yml`, run `docker compose config`, then start it with an image built from this code (the published `pokemon-api.1.0` doesn't have this feature).
6. **Crawler:** in your next real crawl, check `Logs/ExternalApiCrawler-<date>.log` in the repository root.

## Harness updates

`features.md` (Logging, index), `map.md` (projects, settings, Docker note), `crawler.md` (log path), `conventions.md` (D7, how to log, how to test the whole API), `quality.md` (baselines, K12, K13). README: Logger and Logging.

## Risks and follow-ups

- **Your local crawler settings:** if you keep an edited copy of `Config/appsettings.json`, move it to the new `LoggerSettings` shape. The old keys are ignored without an error.
- After the log file can't be opened, Serilog tries again only after about 30 minutes; messages in between are only on the console.
- One failed request gives about four Error entries (EF Core twice, the request line, .NET), each with a stack trace.
- `dotnet ef` prints a harmless line, "Ignoring added logger provider …".
- Follow-up, out of scope in the contract: `Console.WriteLine` in the crawler's `RequesterHelper` and `Program`.
