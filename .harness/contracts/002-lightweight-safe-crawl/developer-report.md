# Developer report: 002 A crawl with low memory use that keeps the old data when it fails

**Status:** implemented
**Date:** 2026-12-30
**Needs:** new migration: no · new crawl: no · change in PokeWeakness: no

## Summary

A full crawl now peaks at **214 MB** instead of 2,507 MB and takes the same time (about 8 minutes from files, 1.5 more with the download). It replaces all data in one transaction: whatever goes wrong, the old data stays, and the API answers with it until the last moment. PokeAPI's answers are kept as files, and `AnswerFiles:Reuse=true` repeats a crawl without downloading them. The crawler runs with one `dotnet run` command from any terminal, and its new README has every command and setting.

A crawl of today's real PokeAPI data still fails (region "orre", then evolutions), as the contract says. That is contract 003.

## Requirement traceability

Tests: **AD** `AnswerDownloaderTests`, **AS** `AnswerStoreTests`, **OR** `OrchestratorTests` (whole crawler, fake PokeAPI, mocked database), **MM** `PokemonMoveMapperTests`, **CC** `CrawlerConfigurationTests`, **CP** `CrawlerProcessTests` (separate process), **SL** `SerilogLoggerTests`, **RQ** `RequestersTests`, **CS** `CrawlerServicesTests`. **Container** = the runs below.

| Req | Implemented in | Shown by |
| --- | --- | --- |
| R1 | all of R2 and R3 | AC1: container runs 1–4 |
| R2 | `Answers/AnswerStore.cs`, `Orchestrator.GetDtos` (Pokemon stay an `IEnumerable`) | AC2: MM `SavesManyRowsInParts…` (never reads ahead of the part), AS `ReadsAnItemOnlyWhenItIsNeeded` |
| R3 | `PokemonMoveMapper` (parts of 5,000), `Mapper.StartChain` + `StopTracking`, `CrawlDatabase.BeginReplacement` | AC3: MM `SavesManyRowsInParts…`; OR `Success_ForgetsTheSavedRows…` |
| R4 | `AnswerFilesOptions`, `.gitignore` | AC4: AS `CreatesTheFolder…`; git: run 6 |
| R5 | `AnswerStore.Get` | AC5: AS `DownloadsEverythingAgainByDefault`. AC6: AS `Reuse_SendsNoRequest…`, `Reuse_RequestsOnlyTheMissingFile`. Both: run 6 |
| R6 | `AnswerStore.Save` (`.tmp`, then rename) | AC7: AS `Reuse_IgnoresWhatAnInterruptedDownloadLeft`, `Reuse_DownloadsAnUnreadableFileAgain`, `AFailedDownload…`; AD `…LostInTheMiddleOfAnAnswer` |
| R7 | `AnswerStore.GetCollectionFromRestfulPoint` | AC8: AS `ReturnsOnlyItemsOfTheList`, OR `FileOfAPokemonThatIsNotListed…` |
| R8 | `Answers/AnswerDownloader.cs` | AC9: AD `RepeatsAFailedRequest…`, `RepeatsWhen…`, `RepeatsAfterATimeout`, `WaitsAsLongAsRetryAfterAsks` |
| R9 | `AnswerDownloader`, `AnswerStore.Deserialize`, `Orchestrator.Start` | AC10, AC11: AD `StopsAfterThreeRepetitions`, `DoesNotRepeatOtherErrors`; AS `AnAnswerThatIsNotJson…`; OR `FailedDownload_DoesNotTouchTheTables` |
| R10 | `Database/CrawlDatabase.cs`, `Orchestrator.Start` | AC12: container run 2; OR `FailedMapper_RollsBack…`; `CrawlDatabaseTests` (the commands). AC13: OR `Failed…`, `LostConnection…`, CP, container runs 2 and 5, revision 2 |
| R11 | `CrawlDatabase` (one transaction, `DELETE`) | AC14: container run 4 |
| R12 | mappers unchanged except for how `PokemonMoveMapper` saves | AC15: mapper tests, expected rows unchanged. Container run 3 |
| R13 | `Orchestrator.Start`, `Program.Main` | AC16: container run 1, OR `Success_Commits…` |
| R14 | `Program`, `CrawlerConfiguration` | AC17: the guide's commands run in cmd, PowerShell and bash, from the root and from `C:\`; in cmd and PowerShell against an address without a database, so there only the start and the settings were checked |
| R15 | `CrawlerConfiguration` | AC18: CC, container runs (setting and connection string always from outside) |
| R16 | `CrawlDatabase.CheckConnection`, called first in `Orchestrator.Start` | AC19: CP `ProblemWithTheDatabase…`, OR `UnreachableDatabase…` |
| R17 | `PokemonBasics.ExternalApiCrawler/README.md` | AC20: CC `TheReadmeHasEverySettingWithItsDefault` |

### Runs on the throwaway database

`pokemon-basics-test-002`: Postgres 18.4, port 55432, no volume (tmpfs), removed afterwards. PokeAPI was downloaded once (4,640 files, 292 MB).

Edited copy of the files, as the contract describes: `version-group/12.json` and `13.json` (region "orre" taken out), `evolution-chain/31.json`, `106.json`, `287.json`, `470.json` (Geodude, Qwilfish, Yamask, Kubfu get no evolutions).

| # | Run | Result |
| --- | --- | --- |
| 0 | Download and crawl of the real data into empty tables | fails on "orre" after 1:30, peak 195 MB, exit code 1, tables empty again |
| 1 | Edited copy, reuse | success in 8:16, **peak 214 MB**, all 17 tables listed (665,810 Pokemon moves), exit code 0 |
| 2 | Real data, reuse, on the filled database | fails on "orre" after eight mappers had saved, exit code 1. A checksum of every table, ids included, is the same as before. Last log entry: `… The old data was kept` |
| 3 | The code of `HEAD` with the edited copy (served by a local web server) | 684,485 lines of all rows without ids: **identical** to run 1. Peak 2,507 MB |
| 4 | Edited copy with Pikachu's HP changed from 35 to 99, on the filled database, while the API was asked for `general/pikachu` every 2 seconds | 226 answers during the crawl: all status 200 with the old HP, 62 ms on average, slowest 188 ms. After the crawl: HP 99. Success in 8:17, peak 217 MB |
| 5 | Interrupted (Ctrl+Break) while Pokemon moves were being saved | exit code not 0, last entry `The crawl was interrupted. The old data was kept`, checksums of all tables as before |
| 6 | The guide's commands with the default folder, against a local web server with the downloaded files | normal crawl twice: 4,640 requests each time. One file deleted, then `Reuse` from `C:\`: only that file requested. `git status` unchanged |

## Decisions and rationale

### One transaction around emptying and filling, with `DELETE`
- **Alternatives considered:** filling a second schema or database and swapping it; `TRUNCATE`.
- **Why:** Postgres gives R10 and R11 for free: others see the old rows until the commit, and a lost connection is a rollback. `TRUNCATE` locks the tables, so the API would wait for the whole crawl. A swap needs rights and logic that the project doesn't have.
- **Trade-offs:** during a crawl the database holds both sets of rows, and Postgres frees the space of the old ones later.

### Raw answers as files, read again by whoever needs them
- **Chosen:** the unchanged bytes of PokeAPI, one file per answer, pages of lists included.
- **Why:** 003 and 004 need fields today's DTOs don't have. With the raw answers they can reuse the files.
- **Trade-offs:** 292 MB on disk instead of much less.

### Only the Pokemon are read lazily, only the Pokemon moves are saved in parts
- **Alternatives considered:** streaming and parts for every mapper.
- **Why:** the other collections and tables are small (the next largest table has 11,095 rows), and the lookups need them as lists. 14 of 15 mappers and their tests stay as they are. 214 MB shows that it is enough.
- **Trade-offs:** `PokemonMoveMapper.MapToDb` saves while its result is enumerated, which is unusual. It is commented and in `crawler.md`.

### Hand-written retry instead of a package
- **Why:** it is one loop, and the log messages and the pause can be exactly what the contract asks. Pauses: 2, 5 and 15 seconds, or `Retry-After` when it is longer.
- **Trade-offs:** none noticed; a package (`Microsoft.Extensions.Http.Resilience`) could replace it in one class.

### When one download fails, the others stop
- **Why:** otherwise the crawl goes on downloading for minutes although it can't succeed. What was downloaded is kept for `Reuse`.

### Standard .NET settings, but strict arguments
- **Chosen:** file, then environment variable (`ConnectionStrings__DefaultDatabase`), then argument (`--AnswerFiles:Reuse=true`). An unknown argument stops the crawler.
- **Alternatives considered:** short switches (`--reuse`); the API's `DB_CONNECTION_STRING`.
- **Why:** one rule covers every setting, so the guide stays short. .NET silently ignores a mistyped argument; here that could replace the data of the wrong database. For the same reason the crawler doesn't pick up the variable meant for the API.
- **Trade-offs:** longer arguments. A mistyped environment variable can't be detected.

### Service registration moved from `Program` to `CrawlerServices`
- **Why:** the tests run the whole crawler with only the network and the database replaced. That covers most of K13.

### A base class for the requesters (revision 1)
- **Chosen:** `Requester<T>` holds the answer store and the options, `GetCollection` stays abstract. It has the same style as `Mapper<T>`.
- **Alternatives considered:** the base class also does `GetCollection`, and a requester only names its path. That is shorter for eight of them, but Games and Pokeballs combine resources and would have to go around it.
- **Trade-offs:** C# doesn't inherit constructors, so each requester still has a one-line constructor that calls `base(...)`.

### Requesters and answer classes are singletons, the rest stays scoped (revision 1)
- **Why it works now:** the service that had to be scoped is the database context. The requesters never needed it; only the mappers, `CrawlDatabase`, `ImageManager` and `Orchestrator` do. They stay scoped, because `AddDbContext` registers the context so and they must share one.
- **Guard:** the crawler now starts with `validateScopes: true`. A singleton that gets a scoped service stops the start with a clear message, instead of silently keeping its own context outside the transaction. CS checks it too.
- **Trade-offs:** after a failed download `AnswerStore` stays stopped for the rest of the process. One process does one crawl, so nothing changes today. If one process should ever repeat a crawl, that has to be reset.

### Ctrl+C also ends with "The old data was kept"
- **Why:** it is the most likely way a 10-minute crawl ends early. `SerilogLogger.Close` makes it the last entry while other threads still log.

## Assumptions

- **`Reuse` after an interrupted normal crawl mixes new and older files**, because "only missing answers are downloaded". Each file is complete, but the set isn't from one moment. An item can then be missing without any message (F1 of the tester). The guide says so, and recommends a normal crawl after a failed download. The alternative, treating older files as missing, would download again after a failed crawl.
- A file that isn't valid JSON counts as missing with `Reuse`, and is downloaded again.
- After a failure the summary lists the rows too, counted after the rollback. When the database can't be reached there is nothing to count.
- Missing tables are also reported before the download ("Apply the migrations first").
- If the connection is lost exactly during the commit, nobody can know the result. The last entry then says to check the database instead of claiming that the old data was kept.
- A problem with the arguments or the log settings is reported on the console only, because there is no log yet.
- "Yay" / "Nay" on the console is replaced by the summary.

## Changes

- **ExternalApiCrawler:** new `Answers/`, `Database/`, `Requesters/Requester.cs`, `CrawlerConfiguration`, `CrawlerServices`, `AnswerFilesOptions`, `README.md`. Rewritten: `Orchestrator` (its steps), `Program`, all requesters (they only name their path now). `RequesterHelper` keeps only the image methods.
- **DataAccess:** `IPokemonDatabaseContext.StopTracking()`. **Logger:** `SerilogLogger.Close(message)`.
- **Config:** new section `AnswerFiles` (`Path`, `Reuse`). `.gitignore` and `.dockerignore`: `PokeApiAnswers`.
- **Packages:** none.

## Tests

67 more (164 → 231): 60 by the developer, 4 by the tester, 3 in revision 2. `RequesterHelper.Tests.cs` is deleted, because the methods it tested are gone; `AnswerStoreTests` checks the same behavior (reading an object, the pages of a list, every address requested). In `PokemonMoveMapperTests` one line changed: `MapToDb().ToList()`.

The tester added `CrawlDatabaseTests` for the commands of `CrawlDatabase`. Rollback and locks can't be shown without Postgres, so only the container runs cover them (K13 in `quality.md`).

## Quality gates

| Gate | Result |
| --- | --- |
| Build | 0 errors, 14 warnings (baseline was 15, now 14) |
| Tests | 231 passed, 0 failed |
| Migrations | no pending model changes |
| API started and called | yes, on the throwaway database during run 4. Not repeated in revision 2, which changes nothing in the API |

## How to verify manually

Steps 1–3 need no database.

1. **AC19:** in the repository root run `dotnet run --project PokemonBasics.ExternalApiCrawler`. It stops at once with "The connection string is missing", and `echo $?` (bash) or `$LASTEXITCODE` (PowerShell) shows 1.
2. **AC4:** `git check-ignore PokeApiAnswers/pokemon/1.json` prints the path, so git ignores the folder.
3. **AC20:** compare the table in `PokemonBasics.ExternalApiCrawler/README.md` with `Config/appsettings.json`.
4. **AC12, AC13, on a database you can lose:** follow the guide with today's PokeAPI data. After about 2 minutes the crawl fails on "orre", and the last line says that the old data was kept. Its rows are as before.
5. **AC6:** run it again with `-- --AnswerFiles:Reuse=true`. It fails at the same place within seconds, without a line "Reaching endpoint".

## Harness updates

`crawler.md` (flow, files, memory and transaction, configuration), `conventions.md` (requesters, new mapper steps, tests), `features.md`, `map.md`, `project.md` (priority 5, glossary), `quality.md` (K6 and K7 removed, K12 and K13 updated, baselines), root README.

## Risks and follow-ups

- A crawl on the real data needs 003 before it can succeed.
- A request to the API that runs in the very moment of the commit can combine old and new rows, because the API reads with several queries. It is a matter of milliseconds.
- `Reuse` can't tell from which crawl a file is. If a normal crawl deleted the old files first, `Reuse` would always be safe, but a failed download would cost the older set. That is a change of scope, so only the guide changed (F1).
- Two crawls at the same time aren't prevented (as before). An advisory lock would be a small addition.
- Most of the 8 minutes are 665,000 single lookups of a game by name. A dictionary would make the crawl much faster (out of scope).

## Revisions

### Revision 1 (2026-12-30)

| Feedback | What changed |
| --- | --- |
| A generic base class for the requesters | `Requesters/Requester.cs`; all ten requesters derive from it, their interfaces are unchanged |
| No magic literals, constants everywhere | `SectionName` in `ExternalApiOptions` and `ImageOptions`, like `AnswerFilesOptions` and `LoggerOptions`. `CrawlerConfiguration.ConnectionStringName` and `ConnectionStringSetting` (also used by the messages of `CrawlDatabase`). Also constants now: the path of the settings file, the database timeout, the `<EDIT_` placeholder and the sentence "The old data was kept" (`Orchestrator.OldDataWasKept`). The names and values of the settings are the same |
| Can the requesters be singletons? | Yes, done, together with `AnswerStore` and `AnswerDownloader`. See the decision above |

The tests keep the setting names as text on purpose: they check the names the README promises. The rules are now in `conventions.md`.

**Follow-up:** the API's `Program.cs` also has literals (`"Default"`, `"DB_CONNECTION_STRING"`, the CORS keys). Not touched, because this contract is about the crawler.

**Gates run again:** build 0 errors and 14 warnings, 224 tests passed (one new: CS), no pending model changes. The new test fails when `CrawlDatabase` is made a singleton.

**Run again on a new throwaway container** (`pokemon-basics-test-002`, port 55432, tmpfs, removed afterwards), with the same downloaded files, `Reuse` on, no request sent to PokeAPI:

1. Edited copy: success in 8:21, peak 214 MB, exit code 0, the same number of rows in all 17 tables as before the revision.
2. Unchanged files on the filled database: fails on "orre", exit code 1, last entry `… The old data was kept`. The checksum of every table, ids included, is the same as before the run.

The content of the rows wasn't compared with the first round again (runs 3 to 6 above weren't repeated): no mapper changed in this revision.

### Revision 2 (2026-12-30): the tester's findings F1–F4

| Finding | What changed |
| --- | --- |
| F1 | README of the crawler: after `... couldn't be fetched` it recommends a normal crawl, and `Reuse` only when the folder was empty before the failed one. The section about the files and `crawler.md` name the consequence. The code is the same |
| F2 | `CrawlDatabase.BeginReplacement` empties `Pokeballs` before `Games`. The exception for it in `CrawlDatabaseTests` is gone; without the new order that test fails |
| F3 | `Orchestrator.GetReason`: for a database error the last line has the reason of Postgres. New row in the README for a lost connection. Tests: OR `FailedSave_…`, `LostConnection_…`, `MissingTables_…` |
| F4 | `tester.md` names `CrawlDatabase.BeginReplacement`; `quality.md` has the baseline 231 and the new K13 |

**F3 differs from the suggested fix.** `ex.GetBaseException().Message` for every error would lose good messages: the address of an answer that isn't JSON (R9) and "Apply the migrations first". With it `FailedDownload_…` (JSON) and `MissingTables_…` fail. So only errors of the database are unwrapped, and only after the connection check. A Postgres error is shown as code and text, because its full message can have several lines; the entry before it has everything.

**Gates run again:** build 0 errors and 14 warnings, 231 tests passed, no pending model changes.

**Run on a new throwaway container** (`pokemon-basics-test-002`, port 55432, tmpfs, removed afterwards), edited copy of the files, no request to PokeAPI. The old data was one pokeball that refers to a game, the case of F2:

- Deleting `Games` first is refused by Postgres (`FK_Pokeballs_Games_GameId`). The crawler empties all tables and goes on to the mappers.
- Its connection was then ended with `pg_terminate_backend`: exit code 1, last line `… 57P01: terminating connection due to administrator command. The old data was kept`, and the old rows are the same as before (checksum).

A full successful crawl wasn't repeated: no mapper changed, and the order of the deletes has no effect on the new rows.
