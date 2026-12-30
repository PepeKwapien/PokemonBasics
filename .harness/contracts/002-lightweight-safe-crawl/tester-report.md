# Tester report: 002 A crawl with low memory use that keeps the old data when it fails

**Verdict:** PASS
**Date:** 2026-12-30 (re-test after revision 2)
**Diff reviewed:** `e89f70b..working tree`, 39 changed files and the new ones (without the contracts)

## Summary

All 20 acceptance criteria are met, and the four low findings of the first test are resolved. No new findings. Since that test only `CrawlDatabase.cs`, `Orchestrator.cs`, their tests and documentation changed. I repeated the real runs with the current code, among them a full crawl over a filled database, which the developer hadn't repeated after revision 2. Safe to merge.

## Earlier findings

| Finding | Result | Evidence |
| --- | --- | --- |
| F1: advice in the guide could lose a Pokemon | resolved | README, row `... couldn't be fetched`, recommends a normal crawl and says when `Reuse` is safe. The mixing itself stays possible, documented |
| F2: `Games` emptied before `Pokeballs` | resolved | run 5, with every pokeball referring to a game: the tables were emptied. Test `BeginReplacement_EmptiesEveryTableInAnOrderTheForeignKeysAllow` fails with the old order |
| F3: last line without the reason of the database | resolved | run 5. The developer's different fix is right: it keeps the address of a bad answer and "Apply the migrations first" |
| F4: harness files behind | resolved | `tester.md`, `quality.md` (baseline 231, K13) |

## Quality gates (run by the tester)

| Gate | Result |
| --- | --- |
| Build | 0 errors, 14 warnings (baseline 14) |
| Tests | 231 passed, 0 failed |
| Migrations | no pending model changes |
| API started and called | yes, on the throwaway database during runs 3 and 4 |

## Runs on the throwaway database

`pokemon-basics-test-002`: Postgres 18.4, port 55432, tmpfs, made-up password, removed afterwards. Used the files downloaded earlier; the edited copy differs only in the six files the contract allows. All runs with `Reuse`; PokeAPI was not called.

| # | Run | Result |
| --- | --- | --- |
| 1 | Edited copy, empty tables | success in 8:16, **peak 214 MB**, exit code 0, 17 tables listed, 665,810 Pokemon moves, 0 requests |
| 2 | Unchanged files, filled database | fails on "orre", exit code 1, `… The old data was kept`. Checksums of all tables (ids included) unchanged |
| 3 | Interrupted (Ctrl+Break) while Pokemon moves were saved | exit code not 0, last entry `The crawl was interrupted. The old data was kept`, checksums unchanged |
| 4 | Edited copy over the filled database, Pikachu's HP set to 1 before it | success in 8:15, peak 215 MB, exit code 0. HP 35 after it |
| 5 | Connection terminated while Pokemon moves were saved | exit code 1, `57P01: terminating connection due to administrator command. The old data was kept`, checksums unchanged |

The API was asked for `general/pikachu` every 2 seconds during runs 3 and 4: 249 of 249 answers had status 200 and the old HP, the slowest took 173 ms. The password is in no output or log of the runs.

The comparison with the rows of the old code (684,485 lines, identical) is from the first test and wasn't repeated: no mapper, requester or answer class changed since.

## Acceptance criteria

| AC | Result | Evidence |
| --- | --- | --- |
| AC1 | ✅ met | runs 1 and 4: 214 and 215 MB |
| AC2 | ✅ met | `SavesManyRowsInPartsAndForgetsThem`, `Pokemon_AreReadFromTheirFilesByTheMappersAndNotKeptAsAList` |
| AC3 | ✅ met | `SavesManyRowsInPartsAndForgetsThem`; run 1 |
| AC4 | ✅ met | `CreatesTheFolderWithOneFilePerAnswer`; `git check-ignore PokeApiAnswers/pokemon/1.json` |
| AC5 | ✅ met | `DownloadsEverythingAgainByDefault` |
| AC6 | ✅ met | `Reuse_SendsNoRequestWhenAllFilesAreThere`, `Reuse_RequestsOnlyTheMissingFile`; run 1 |
| AC7 | ✅ met | `Reuse_IgnoresWhatAnInterruptedDownloadLeft`, `Reuse_DownloadsAnUnreadableFileAgain` |
| AC8 | ✅ met | `ReturnsOnlyItemsOfTheList`, `FileOfAPokemonThatIsNotListed_GivesNoRow` |
| AC9 | ✅ met | `RepeatsAFailedRequestAndLogsEachFailure` |
| AC10 | ✅ met | `StopsAfterThreeRepetitions`, `FailedDownload_DoesNotTouchTheTables` (503) |
| AC11 | ✅ met | `DoesNotRepeatOtherErrors`, `AnAnswerThatIsNotJson_ThrowsAndKeepsTheOldFile`, `FailedDownload_DoesNotTouchTheTables` (404, no JSON) |
| AC12 | ✅ met | runs 2, 3 and 5 |
| AC13 | ✅ met | runs 2, 3 and 5; `CrawlerProcessTests`. Two deliberate exceptions: a lost commit says "check which data the database has", and wrong arguments are reported on the console only |
| AC14 | ✅ met | runs 3 and 4 |
| AC15 | ✅ met | diff of the mapper tests: only `.ToList()` added to an existing test |
| AC16 | ✅ met | runs 1 and 4 |
| AC17 | ✅ met | the guide's commands in cmd and PowerShell, from the root and from `C:\`, against an address without a database: right settings used. In bash the full crawls ran from `C:\` with the built program; `dotnet run` in bash was checked in the first test |
| AC18 | ✅ met | same runs: argument over variable over file, `git status` unchanged |
| AC19 | ✅ met | same runs and `ProblemWithTheDatabase_StopsBeforeTheFirstRequest`: exit code 1, no request, no password in the log |
| AC20 | ✅ met | `TheReadmeHasEverySettingWithItsDefault` |

## Findings

None.

## Test coverage

No gaps found, no tests added. In a scratch copy I undid the changes of revision 2 one by one (old order of the deletes, plain `ex.Message`, unwrapping before the connection check, no rollback): each made at least one test fail.

Not covered by automated tests: rollback, locks and `CheckConnection` against a real Postgres (K13); the runs above cover them.

## Safety and compatibility checklist

- [x] No write to a real database: only the container the contract allows.
- [x] No secret in a tracked file; `Config/appsettings.json` keeps its placeholders.
- [x] Input validated, no exception text in responses: the API's code is unchanged.
- [x] Routes and response fields unchanged. No effect on PokeWeakness.
- [x] The report says: no migration, no new crawl needed.

## Harness docs

Accurate. `features.md`, `crawler.md`, `conventions.md`, `map.md`, `project.md`, `quality.md` and both READMEs match the behavior.

## Notes and follow-ups

- As the contract says, a crawl of today's PokeAPI data fails until 003.
- From reading, not reproduced: Ctrl+C in the last moments before the commit can log "The old data was kept" while the main thread still commits (`Program.cs`, `CancelKeyPress`). The data stays consistent.
- `Retry-After` has no upper limit: a server that asks for an hour makes the crawl wait an hour. The warning shows the time.
