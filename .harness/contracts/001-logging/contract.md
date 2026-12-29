---
id: 001
title: Reliable logging in the API and the crawler
status: done # draft | ready | in-development | in-review | in-testing | done | blocked
---

# Reliable logging in the API and the crawler

## Goal

The API and the crawler log to the console and to a file, each with its own minimum level, without slowing down or breaking the work they log. It is for the owner, who needs to see what the API did and why a request failed.

Today the API has only the default .NET console logging. The crawler uses the custom `FileLogger`, which:

- isn't thread-safe, so it can't be used by concurrent requests;
- writes to disk synchronously, inside the caller;
- picks the file name once, so a process that runs past midnight stays in the old day's file;
- joins paths with `\`, which is wrong in the Linux container;
- needs the log folder to exist already, and throws into the caller when a write fails, so a logging problem can stop a crawl;
- can't write to the console.

## Scope

**In scope**

- Serilog as the implementation in both applications, writing to console and file.
- API: a line per request, unhandled exceptions, and a few key events from our own code.
- Crawler: Serilog behind the existing `PokemonBasics.Logger.ILogger`; `FileLogger` is removed.
- Levels, file location and retention in configuration.
- Tests, and updates to the harness and the README.

**Out of scope**

- Changing the `ILogger` interface, or what the mappers, requesters and `Orchestrator` log.
- The `Console.WriteLine` calls in the crawler's `RequesterHelper` and `Program` (follow-up).
- Sending logs to an external service (Seq, Elasticsearch, cloud), metrics and tracing.
- Changing routes, status codes or response bodies.
- Making controllers, services or repositories asynchronous.

## Requirements

**Both applications**

- **R1.** Messages go to the console and to a file. Each can be turned on or off, and has its own minimum level, in configuration, without a code change.
- **R2.** Levels, from lowest: Debug, Information, Warning, Error. A target receives its minimum level and everything above it.
- **R3.** Every entry has a timestamp with milliseconds, its level and its message. An entry with an exception also has the type, message and stack trace.
- **R4.** The file rolls daily, also while the process is running. The last 14 files are kept and older ones deleted; the number is configurable.
- **R5.** The log folder is created when missing. Paths work on Windows and Linux.
- **R6.** Writing to the file happens in the background: the code that logs doesn't wait for the disk.
- **R7.** A logging failure (folder not writable, disk full) never fails a request, the API's start or a crawl. It is reported on the console.
- **R8.** Messages still waiting are written before the process ends, after a normal stop and after a fatal error.

**API**

- **R9.** Each request produces one line with the method, path, status code and duration. Status 5xx is logged as Error, everything else as Information.
- **R10.** An unhandled exception is logged as Error with its stack trace.
- **R11.** Key events are logged through the standard .NET `ILogger<T>`: an unknown Pokemon in `general` (Information), a rejected `size` in `random` (Warning), the number of matches in `search` (Debug).
- **R12.** Messages of .NET and EF Core go to the same targets, from Warning up. The host's start and stop messages (such as the address it listens on) stay visible.
- **R13.** In the `Docker` environment only the console is on by default. The file can be turned on through configuration, environment variables included.
- **R18.** `docker-compose.yml` shows how to turn the file on: the environment variable and a volume for the log folder are there, commented out, so the default stays console only. `map.md` explains it in a short note.
- **R14.** A fatal error during startup is logged to the console before the process ends.

**Crawler**

- **R15.** The mappers, requesters and `Orchestrator` keep using `PokemonBasics.Logger.ILogger`, and their existing tests pass unchanged.
- **R16.** Every message the crawler logs at an enabled level is written; none is dropped, however fast they come.
- **R17.** `FileLogger` and settings that no longer have an effect are removed.

## Acceptance criteria

**Targets and levels**

- **AC1** (R1, R2). Given the console at Information and the file at Debug, when one message of each level is logged, then the console has three (Information, Warning, Error) and the file has all four.
- **AC2** (R1). Given the file is turned off, when messages are logged, then they appear on the console and no file or folder is created.
- **AC3** (R2). Given a level that doesn't exist in the configuration (`"Loud"`), when the application starts, then it stops with an error that names the value.
- **AC4** (R3). Given an exception is logged, when I read the file, then the entry has the timestamp, level, message, exception type and stack trace.

**File**

- **AC5** (R4). Given a running process, when the date changes, then the next message goes to a new file with the new date in its name.
- **AC6** (R4). Given 14 log files, when a new one is started, then the oldest is deleted and 14 remain.
- **AC7** (R5). Given the log folder doesn't exist, when the first message is logged, then the folder and the file are created.
- **AC8** (R7). Given a log folder that can't be created or written, when the API starts and gets a request, then the response is the same as with a working file, and the console shows both the messages and the logging problem.
- **AC9** (R7, R15). Given the same broken folder, when a crawler class logs through `ILogger`, then no exception reaches it.

**Working in the background**

- **AC10** (R6). Given a file target that takes 1 second per write, when a message is logged, then the call returns without waiting for it.
- **AC11** (R6, R9). Given 200 concurrent requests, when they are finished and the API has stopped, then the file has exactly 200 request lines, each whole and on its own line.
- **AC12** (R8). Given messages are still waiting, when the application stops normally, then all of them are in the file.
- **AC13** (R8, R16). Given more messages than the queue holds, when they are logged through the crawler's `ILogger` and the logger is closed, then all of them are in the file, in order.

**API**

- **AC14** (R9). When I call `GET /pokemon/random?size=0`, then the response is still 400, and the log has one request line with `GET`, `/pokemon/random`, 400 and the duration, plus a Warning with the rejected size.
- **AC15** (R11). Given no Pokemon named `missingno`, when I call `GET /pokemon/general/missingno`, then the response is still 404 and the log has an Information entry with that name.
- **AC16** (R11). Given a search without matches, when I call it with the level at Debug, then the response is still an empty array with status 200 and the log has an entry with 0 matches.
- **AC17** (R9, R10). Given the database can't be reached, when I call `GET /pokemon/general/pikachu`, then the status is 500, the log has the exception with its stack trace, and the request line is an Error.
- **AC18** (R10). Given the same failure outside the Development environment, then the response has no exception text or stack trace.
- **AC19** (R12). When the API starts with the default configuration, then the console shows the address it listens on, and a successful request doesn't add .NET's own request messages or SQL.
- **AC20** (R13). Given `ASPNETCORE_ENVIRONMENT=Docker`, when the API starts and gets a request, then the console has the request line and no log file exists. When the file is turned on with an environment variable, then it does.
- **AC25** (R18). Given the log lines in `docker-compose.yml` are uncommented, when the file is checked with `docker compose config`, then it is valid, the variable is the one that turns the file on, and the volume is mounted at the folder the API writes to. As committed, the lines are commented out and `map.md` describes them.
- **AC21** (R14). Given the CORS settings are missing, when the API starts, then the console shows the error with its stack trace and the exit code isn't 0.

**Crawler and cleanup**

- **AC22** (R15). Given the existing mapper tests, when they run without changes, then they pass.
- **AC23** (R15). Given each of `Debug`, `Info`, `Warn` and `Error`, when it is called below the minimum level of every target, then it returns `false` and writes nothing; otherwise it returns `true`.
- **AC24** (R17). When I search the solution, then `FileLogger` is gone, and the `Logging` sections the API no longer reads are removed.

## Business rules and edge cases

Default values:

|               | Console     | File  | File name                                                                 |
| ------------- | ----------- | ----- | ------------------------------------------------------------------------- |
| API           | Information | Debug | `Logs/` in the API's folder, contains `API` and the date                  |
| API in Docker | Information | off   |                                                                           |
| Crawler       | Information | Debug | the `Logs` folder it uses now, contains `ExternalApiCrawler` and the date |

- **Full queue:** the API drops messages rather than make requests wait. The crawler waits instead, because a skipped item must always be logged (priority 2 in `project.md`).
- **Size limit:** if a file has one, reaching it starts another file; logging never just stops.
- **Text from the user:** a Pokemon name with a line break (`%0A`) must not start a new line that looks like a separate entry.
- **Secrets:** the connection string, password and SQL parameter values are never logged.
- **Times** are local, as now.
- `dotnet ef` commands start the API's `Program`. They must keep working and must not log a fatal error.
- Log files are never committed (`*.log` is already ignored by git).

## API notes

No new or changed endpoints.

## Data notes

No change to the database: no migration and no new crawl needed.

The crawler side is verified with unit tests only. The owner confirms it in the next real crawl, since a crawl empties every table.

## Effect on consumers

None. PokeWeakness gets the same routes, status codes and bodies.

## Preferences

- Serilog instead of repairing `FileLogger`. The new packages are agreed; keep them to what this contract needs.
- The API uses the standard `ILogger<T>`, not `PokemonBasics.Logger.ILogger`.
- The crawler keeps its own `ILogger` (decision D7). Update D7 to say what is behind it now.

## Open questions

Not blocking. These defaults were proposed while drafting; the owner confirms them by setting the status to `ready`:

- The levels in the table above.
- The API drops messages when the queue is full, instead of making requests wait.

## Changes

- 2026-12-29: added R18 and AC25 (commented-out variable and log volume in `docker-compose.yml`, note in `map.md`). Why: without a volume the files are lost when the container is recreated, and nothing showed how to turn them on.
