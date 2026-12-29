# Tester report: 001 Reliable logging in the API and the crawler

**Verdict:** PASS WITH NOTES
**Date:** 2026-12-29
**Diff reviewed:** `9a8370f..working tree`, 39 files (all changes are uncommitted)

## Summary

All 25 acceptance criteria are met and all gates pass. I found no bug in the production code. One delivered test proved nothing; I fixed it. The crawler itself was not run, so its real log file and its Ctrl+C handling are confirmed only in your next crawl.

## Quality gates (run by the tester)

| Gate | Result |
| --- | --- |
| Build | 0 errors, 384 warnings (baseline 384) |
| Tests | 162 passed as delivered; 164 passed with my two tests |
| Migrations | "No changes have been made to the model"; `dotnet ef` logs no fatal error |
| API started and called | Windows, and a Linux container built from this code; no database. 400, 404, 500 and Swagger. Not checked: answers from a filled database |

## Acceptance criteria

Test classes: **SC** `SerilogConfigurationTests`, **SL** `SerilogLoggerTests`, **RL** `RequestLoggingTests`, **AP** `ApiProcessTests`. "Live" is my own run.

| AC | Result | Evidence |
| --- | --- | --- |
| AC1 | ✅ met | SC `EachTargetHasItsOwnMinimumLevel` |
| AC2 | ✅ met | SC `FileTurnedOff_CreatesNoFolder` |
| AC3 | ✅ met | AP `UnknownLevel_StopsTheApiAndIsNamed`; the crawler reads the same options (SC `UnknownLevelInConfiguration_IsNamedInTheError`) |
| AC4 | ✅ met | SC `ExceptionEntry_HasTimestampLevelMessageTypeAndStackTrace` |
| AC5 | ✅ met | SC `DateChange_StartsANewFile` (Serilog's clock moved to the next day) |
| AC6 | ✅ met | SC `OldFiles_AreDeleted` |
| AC7 | ✅ met | SC and SL tests start without the folder; live in the container |
| AC8 | ✅ met | AP `BrokenLogFolder_DoesNotChangeTheResponse`; live in a read-only container: 400, messages and the problem on the console |
| AC9 | ✅ met | SL `BrokenLogFolder_DoesNotThrow` |
| AC10 | ✅ met | SC `SlowFile_DoesNotBlockTheCallerAndNothingIsLostWhenClosed` |
| AC11 | ✅ met | RL `ConcurrentRequests_EachHaveOneWholeLine` |
| AC12 | ✅ met | SC `SlowFile_…`; live: after `docker stop` the exit code is 0 and the shutdown line is in the file |
| AC13 | ✅ met | SL `MoreMessagesThanTheQueueHolds_AreAllWrittenInOrder` |
| AC14 | ✅ met | RL `RejectedSize_LogsAWarningAndOneRequestLine` |
| AC15 | ✅ met | RL `UnknownPokemon_LogsItsName` |
| AC16 | ✅ met | RL `SearchWithoutMatches_LogsZeroMatches` |
| AC17 | ✅ met | AP `UnreachableDatabase_LogsTheExceptionAndHidesItFromTheResponse` |
| AC18 | ✅ met | same test; live in the container: 500 with an empty body |
| AC19 | ✅ met | AP `DefaultSettings_ShowTheAddressAndOnlyOurRequestLine` |
| AC20 | ✅ met | AP `Docker_…` (2 tests); live: no `/app/Logs` by default, `API-20261229.log` with the variable |
| AC21 | ✅ met | AP `MissingCorsSettings_ShowTheErrorAndFail` |
| AC22 | ✅ met | no diff in `PokemonBasics.Tests/ExternalApiCrawler`, all pass |
| AC23 | ✅ met | SL `ReturnsTrueAndWritesOnlyFromTheMinimumLevel`, `ReturnsFalseWhenEveryTargetIsOff` |
| AC24 | ✅ met | search: no `FileLogger`, no `Logging` section, no old keys |
| AC25 | ✅ met | `docker compose config` valid as committed and with the lines uncommented; volume at `/app/Logs`; the file was on a volume in a live container; `map.md` describes it |

## Findings

### F1 (low, fixed by the tester): the line break test passed without the feature
- **Where:** `PokemonBasics.Tests/API/Logging/RequestLogging.Tests.cs`, `LineBreakInAName_DoesNotStartANewLine`
- **What happened:** with `.Enrich.With<LineBreakEnricher>()` removed from the API's `Program.cs`, all tests still passed. The test looked for a line ending in `[ERR] Fake`, but the forged line goes on with `doesn't exist`. The feature itself works.
- **Fix:** the test now requires the escaped name in both lines. It fails without the enricher.

### F2 (low): test baseline in `quality.md`
- **Where:** `.harness/quality.md`, Tests gate
- **What happens:** it says 162; with my two tests it is 164. I may not edit that file.
- **Suggested fix:** change it to 164.

## Test coverage

Added:
- SC `FullDisk_DoesNotThrowAndIsReportedOnTheConsole`: R7 names a full disk, only a broken folder was tested.
- SL `ClosedLogger_CanBeUsedAndClosedAgain`: the crawler relies on it after Ctrl+C.

I broke the code in seven ways in a copy (levels, closing, exit code, rolling, queue, problem reporting, escaping). The tests caught all but the one in F1.

Not covered:
- The crawler's `Program` (K13). A small program with the same handlers wrote everything to the file after a normal end and after a crash. Ctrl+C was not tried.
- That the API's `Program` picks "drop when full". Only the setting itself is tested; I checked the value by reading `Program.CreateLogger`.

**For the owner, in the next crawl:** check that `Logs/ExternalApiCrawler-<date>.log` in the repository root has the Debug entries and ends with the last step.

## Safety and compatibility checklist

- [x] No crawl, `database update` or write to a real database was run.
- [x] No secret added to a committed file. The test password was in no log.
- [x] Input is validated; no exception text or stack trace in a response outside Development.
- [x] Routes and response fields unchanged; PokeWeakness is not affected.
- [x] The developer report says no migration and no new crawl are needed: correct.

## Harness docs

Accurate, except the number in F2.

## Notes and follow-ups

- If a database password contains an unquoted `;`, Npgsql's error can name the part after it as an unknown setting, and that error is logged. Quote such a password in the connection string.
- A second API started from the same folder writes to `API-<date>_001.log`. It counts towards the 14 files.
- Follow-up from the contract: `Console.WriteLine` in the crawler's `RequesterHelper` and `Program`.
