# Quality

The gates, the definition of done, what must be tested, and the known issues that already exist (so they aren't blamed on new work).

## Quality gates

Run from the repository root with the Bash tool, one after another (they share build output). The developer runs all of them before handing over; the tester runs them again.

| Gate | Command | Passes when |
| --- | --- | --- |
| Build | `DOTNET_CLI_UI_LANGUAGE=en dotnet build PokemonBasics.sln -nologo -v q --no-incremental 2>&1 \| tail -n 5` | 0 errors, **no more than 388 warnings** (baseline) |
| Tests | `DOTNET_CLI_UI_LANGUAGE=en dotnet test PokemonBasics.sln -nologo -v q --no-build 2>&1 \| tail -n 30` | all pass, except the known failure K1 (baseline: 113 passed, 1 failed) |
| Migrations | `dotnet ef migrations has-pending-model-changes --project DataAccess --startup-project PokemonAPI --no-build` | only when `Models` or `DataAccess` changed: "No changes have been made to the model" |

- `--no-incremental` matters: an incremental build hides the warnings of projects it skips.
- To find new warnings, filter the build output by the files you changed.
- A gate that can't run is reported as **not run** with the reason, never as passed.
- When a change lowers a baseline or fixes K1, update this file in the same change.
- When a change touches startup, configuration or an endpoint, also start the API ([map.md](map.md#running)) and call it. Without a database only Swagger and validation answer; say what was not checked.

Baselines measured on 2026-12-29 at commit f2da2a5.

## Definition of done

1. Every acceptance criterion is met and shown: by a test, or by a manual step in the developer report.
2. All gates pass.
3. New or changed logic has tests, including failure paths.
4. The checklist below holds.
5. The harness describes the new reality: [features.md](features.md) always, the others when affected.
6. The tester report says `PASS` or `PASS WITH NOTES`.

## What must be tested

**Required**
- Mappers: every mapped field, missing optional data, missing English text, a skipped item, a relation that can't be found.
- Evolution rules: each new species exception, with the real number of forms and details.
- Services: the calculation and its boundaries (multipliers 0, 0.25, 0.5, 1, 2, 4), one and two types.
- Repositories: match, no match, letter case.
- Controllers: each status code, and what the body holds.
- DTOs: `From...` with null and empty relations; `Equals` when it changed.

**Optional:** property-only classes, dependency registration.

Each test must fail if the behavior it describes breaks.

## Safety and compatibility checklist

- [ ] No crawl, `database update` or other write to a real database was run.
- [ ] No connection string, password, token or key was added to a committed file.
- [ ] Input is validated; no exception text or stack trace reaches a response.
- [ ] Existing routes and response fields are unchanged, or the contract asks for the change and names the effect on PokeWeakness.
- [ ] The report says whether the change needs a migration or a new crawl.

## Known issues

Not caused by new work. A contract may fix one when it touches that area; then remove it here.

| # | Area | Issue |
| --- | --- | --- |
| K1 | Tests | `EntityFinderHelperTests.FindPokemonByName_ThrowsIfPokemonDoesNotExist` fails. Commit 940e582 changed the method to return null instead of throwing, and the mappers rely on that; the test still expects the exception. |
| K5 | Docker | The `Dockerfile` in the root uses .NET 6 images; the projects target .NET 8. Use `PokemonAPI/Dockerfile`. |
| K6 | Crawler | A crawl isn't atomic: when a mapper fails, the old data is gone and the new data is partial. |
| K7 | Crawler | `RequesterHelper.Get` doesn't check the HTTP status and doesn't retry, so one error answer fails the crawl or gives a DTO full of nulls. |
| K8 | Crawler | `FindRegionalFormsInSpecies` can return null elements. `EvolutionMapper` skips them in one branch only, and `AlternateFormMapper` assumes the default form exists: elsewhere a skipped Pokemon causes a `NullReferenceException`. |
| K9 | API | `random` returns entities instead of a DTO and has no upper limit on `size`. |
| K10 | API | Repositories load whole tables and filter in memory (`AsEnumerable`), on every request. |
| K11 | Packages | `Models` is on EF Core 8.0.8, the rest on 9.0.0. It brings in `Microsoft.Extensions.Caching.Memory` 8.0.0, which has a high severity advisory. |
| K12 | Build | 388 warnings, mostly CS8618 (non-nullable property without a value). |
| K13 | Tests | No tests for the requesters, `Orchestrator`, `ImageManager` or `Logger`. |
| K14 | CI | No pipeline; gates run locally only. |
| K15 | Security | A custom Postgres password was committed in `DataAccess/App.config` (4bee3fa) and `PokemonAPI/docker-compose.yml` (b3f9726) and replaced by a placeholder in 5fcab10. It is still in the history of `origin/main`: treat it as leaked and change it wherever it is used. |
