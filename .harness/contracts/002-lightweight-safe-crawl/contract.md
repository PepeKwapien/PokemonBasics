---
id: 002
title: A crawl with low memory use that keeps the old data when it fails
status: done # draft | ready | in-development | in-review | in-testing | done | blocked
---

# A crawl with low memory use that keeps the old data when it fails

First of three contracts that renew the crawler: 002 (this one), [003](../003-current-data-and-evolutions/contract.md) (current data and evolutions), [004](../004-alternate-form-links/contract.md) (alternate forms).

## Goal

The owner can run a crawl without it taking up to 2 GB of memory, and without the risk of ending up with an empty or half-filled database. A crawl whose mapping failed can be repeated without downloading everything again.

Where the memory goes today:

- every PokeAPI answer stays in memory as a DTO until the end;
- the entities do too. Pokemon moves alone are about 665,000 rows, built as one list and saved in one go;
- `ClearContext` loads every table into memory in order to delete it.

So storing the answers elsewhere isn't enough: the rows must also be deleted and saved in small parts.

## Scope

**In scope**

- Keeping PokeAPI's answers in files on disk instead of in memory, and reusing them on request.
- Emptying and filling the tables without loading whole large tables.
- A crawl that either replaces all data or changes nothing (known issue K6).
- HTTP errors and retries when downloading (known issue K7).
- Running the crawler from any terminal, and a guide that covers how to run it and every setting.

**Out of scope**

- Which rows a crawl produces: names, evolutions, forms and new regions belong to 003 and 004.
- Updating only what changed. A crawl still rebuilds everything (decision D2).
- Redis or another service.
- Making the crawl faster, and downloading images (`ImageManager`).

## Requirements

**Memory**

- **R1.** The crawler's peak memory (working set) stays under 500 MB for a full crawl, with today's PokeAPI data.
- **R2.** PokeAPI's answers are stored as files, and a mapper reads what it needs from them. The large collections (Pokemon with their moves) are never in memory as a whole.
- **R3.** Rows of large tables are saved in parts, and saved rows don't stay in memory. Emptying a table doesn't load its rows.

**Files**

- **R4.** The folder is configurable, is created when missing, and is ignored by git.
- **R5.** By default a crawl downloads everything again and replaces the files. A setting makes it reuse them: only missing answers are downloaded.
- **R6.** An interrupted download never leaves a file that a later crawl takes for a complete answer.
- **R7.** Only items PokeAPI lists in the current data set are mapped. A file left over from an earlier crawl adds no row.

**Failures**

- **R8.** A failed request (no connection, timeout, status 429 or 5xx) is repeated up to 3 times with a growing pause. `Retry-After` is respected.
- **R9.** When an answer can't be fetched (retries used up, or another error status such as 404), or isn't valid JSON, the crawl stops before it changes the database. The log names the address and the reason.
- **R10.** Emptying and filling the tables succeed or fail together. After any failure the database holds exactly the data from before the crawl.
- **R11.** While a crawl runs, the API keeps answering with the old data. The new data appears all at once at the end.

**Result**

- **R12.** The same answers produce the same rows as before this contract, apart from the ids.
- **R13.** The crawl ends with a summary in the log: success or failure, duration, peak memory, and the number of rows per table. The process exit code is 0 only on success.

**Running and documentation**

- **R14.** The crawler runs with one `dotnet` command from any terminal (cmd, PowerShell, bash, the one in VS Code) and from any folder. Visual Studio isn't needed.
- **R15.** Every setting, the connection string included, can be given for a run without editing a tracked file. `Config/appsettings.json` holds the defaults.
- **R16.** A missing connection string or an unreachable database is reported before anything is downloaded.
- **R17.** `PokemonBasics.ExternalApiCrawler/README.md` is the guide for running the crawler, and the root README links to it. It is written for someone who has just cloned the repository, and contains:
  - what is needed first (.NET SDK, Postgres, the migrations applied, with the command);
  - a clear warning that a successful crawl replaces all data in the database;
  - commands to copy for cmd, PowerShell and bash: a normal crawl, a crawl that reuses the files, and a crawl with another connection string;
  - a table of every setting and switch: name, meaning, default, allowed values, how to override it;
  - where the downloaded files and the logs are, and how to delete the files;
  - how to see whether it worked (summary, exit code), and what to do when it failed.

## Acceptance criteria

**Memory**

- **AC1** (R1, R13). Given a full crawl, when it ends, then the summary shows a peak below 500 MB. _Measured on the throwaway database, see Testing with a throwaway database._
- **AC2** (R2). Given a crawl of many Pokemon, when Pokemon moves are mapped, then the number of Pokemon answers held at once doesn't grow with the number of Pokemon.
- **AC3** (R3). Given more rows than fit in one part, when they are saved, then they are saved in several parts, every row exactly once, and none stays tracked by the db context.

**Files**

- **AC4** (R2, R4). Given the folder doesn't exist, when a crawl downloads, then the folder is created and holds one file per answer. `git status` shows none of them.
- **AC5** (R5). Given files from an earlier crawl and the default configuration, when a crawl runs, then every answer is requested again and the files have the new content.
- **AC6** (R5). Given a complete set of files and reuse turned on, when a crawl runs, then no request is sent to PokeAPI. Given one file is missing, then only that one is requested.
- **AC7** (R6). Given a download was interrupted halfway through an answer, when a crawl runs with reuse turned on, then that answer is downloaded again.
- **AC8** (R7). Given a file of a Pokemon that PokeAPI no longer lists, when a crawl runs, then no row is created for it.

**Failures**

- **AC9** (R8). Given PokeAPI answers 503 twice and then 200, when the answer is fetched, then the crawl continues and both failures are logged as warnings.
- **AC10** (R8, R9). Given PokeAPI keeps answering 503, when the retries are used up, then the crawl stops, no table was touched, and the log has the address and the status.
- **AC11** (R9). Given a listed item answers 404, or answers with text that isn't JSON, when it is fetched, then the crawl stops the same way.
- **AC12** (R10). Given a filled database and a mapper that throws after others have saved, when the crawl ends, then the database has all its old rows and none of the new ones.
- **AC13** (R10, R13). Given any failure, when the process ends, then the exit code isn't 0 and the last log entry says that the old data was kept.
- **AC14** (R11). Given a crawl that has emptied the tables but hasn't finished, when I call `GET /pokemon/general/pikachu`, then I get the old answer with status 200, without waiting for the crawl.

**Result**

- **AC15** (R12). Given the existing mapper tests, when they run, then their expected rows are unchanged. Only how a test hands data to a mapper may change.
- **AC16** (R12, R13). Given a successful crawl, when it ends, then the summary lists every table with its number of rows, and the exit code is 0.

**Running and documentation**

- **AC17** (R14, R17). Given a fresh clone and only the guide, when its commands are run in cmd, in PowerShell and in bash, then each starts the crawler as described. The same command works from the repository root and from another folder, when the project path is given.
- **AC18** (R15). Given the connection string and the reuse setting are given from outside the file, when the crawler starts, then it uses them, and `git status` shows no changed file.
- **AC19** (R16). Given the placeholder connection string, or a database that doesn't answer, when the crawler starts, then it stops with a clear message before the first request to PokeAPI, and the exit code isn't 0. The message doesn't show the password.
- **AC20** (R17). Given the guide's table, when it is compared with the settings the crawler reads, then each one is in the table with its real default, and the table has none that doesn't exist.

## Business rules and edge cases

- **An empty database** (first crawl) works the same way. After a failure it is empty again.
- **Text** with special characters (é, ♀, ’) is the same after being stored in a file and read back.
- **Load on PokeAPI:** no more requests at the same time than today (one per resource).
- **Order of the mappers** stays as in `crawler.md`.
- **Secrets:** the connection string is never written to the files or the log.

## Testing with a throwaway database

The owner allows the developer and the tester to run the crawler and `dotnet ef database update` for this contract, against **one database only: a Postgres they start themselves in a local Docker container named `pokemon-basics-test-002`**. This is the permission the hard rules in `workflow.md` ask for. AC1, AC12, AC14 and AC16 are shown there.

- The container is new, has no volume, uses a free port other than 5432 and a made-up password, and is removed when the work is done. No other container or database is touched.
- Before each run, check that the connection string points to that container. It never goes into a tracked file: `Config/appsettings.json` keeps its placeholders.
- PokeAPI is downloaded in full once. Later runs reuse the files.
- **Today's data stops the crawl until 003**, before the Pokemon moves that need the most memory. So AC1 and AC16 run with reuse turned on, on a copy of the files in which only what stops the crawl is changed: the region "orre" is taken out of its version groups, and the evolution chains that throw (Qwilfish, Yamask, Geodude and Kubfu on 2026-12-29) get no evolutions. The report lists the changed files. Don't change the mappers to get past it.
- The unchanged files are a real case for AC12 and AC13: the crawl fails, and the old rows are still there.

Automated tests still use no database and don't call PokeAPI, so the gates run without Docker.

## API notes

No new or changed endpoints.

## Data notes

No new PokeAPI resources, tables or columns, so no migration.

**A crawl of today's PokeAPI data still fails after this contract**, first because the region "orre" is unknown and then on some evolutions. That is fixed in 003. The difference is that the failure no longer costs the existing data.

## Effect on consumers

None. PokeWeakness gets the same answers, also while a crawl runs.

## Preferences

- One JSON file per PokeAPI answer, kept between runs (the owner's choice over Redis and over deleting them afterwards).
- No new service to run. A new package only with a reason in the report.
- Settings are documented in full in the crawler's README only. `crawler.md` and the root README link to it, so there is one place to keep current.
- Remove K6 and K7 from `quality.md`, and update `crawler.md`, `project.md` (priority 5) and the README, which mention the 2 GB.

## Open questions

Not blocking. The owner confirms these defaults by setting the status to `ready`:

- The limit of 500 MB.
- 3 retries.

## Changes

- 2026-12-30: the owner allowed a throwaway Postgres in Docker for the agents. Added the section about it, and AC1 is measured there instead of by the owner. Why: rollback, reading during a crawl and memory can't be proven with mocks.
- 2026-12-30: added R14–R17 and AC17–AC20 (running from any terminal, settings without editing tracked files, a guide with every setting). Why: the owner wants the crawler to be easy to run outside Visual Studio, and every switch documented.
