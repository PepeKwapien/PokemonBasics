# Developer report: 004 Megas and other alternate forms with their kind and base

**Status:** implemented
**Date:** 2026-12-31
**Needs:** new migration: yes (`20261231105938_AlternateFormKinds`) · new crawl: yes · change in PokeWeakness: no

## Summary

Every alternate form now has its kind, a regional form also its region, and a mega or Gigantamax form the Pokemon it changes from. Tatsugiri Droopy Mega now changes from Tatsugiri Droopy, and keeps its link to the default Pokemon, Tatsugiri Curly. A crawl on a throwaway database gave 326 rows with exactly the numbers of AC16, and none of them lacks its Pokemon. What can't be linked no longer stops the crawl (K8): it is in the list at the end. The words looked for in form names are an enum, and a typo in an exception of the settings is in that list too (revision 1). The API has no code changes.

## Questions for the owner

None.

## Requirement traceability

Code is in `AlternateFormMapper` unless named. Tests: **AF** `AlternateFormMapperTests` (all real species and forms), **RQ** `RequestersTests`, **OR** `OrchestratorTests`. AF `MapsTheAlternateFormsOfASpecies` has one line per species. **DB** = the crawl below.

| Req | Implemented in | Shown by |
| --- | --- | --- |
| R1 | `MapSpecies` | AC7: AF `MapsTheAlternateForms…` (bulbasaur). AF `EveryNonDefaultVariety…`; DB |
| R2 | `FindKind`, `AlternateFormKind`, `PokemonFormDto`, `PokemonFormsRequester` | AC1, AC2, AC3, AC5, AC6: AF `MapsTheAlternateForms…`. AC4: AF `PikachusCaps_AreNotRegional`. RQ `Forms_AreFetched…`, OR `FormsOfTheDownloadedPokemon…` |
| R3 | `FindKind` | AC2, AC3: as above; AF `NewRegionOfPokeApi_IsRecognised` |
| R4 | `MapSpecies` (`ChangesFrom`) | AC1, AC6, AC8: AF `MapsTheAlternateForms…` |
| R5 | `FindChangesFrom`, `AlternateFormOptions` | AC8, AC9, AC10, AC12 (Floette): AF `MapsTheAlternateForms…`. AC11: AF `MegaOfTheOnlyOtherPokemon…`. AC12 (Zygarde): AF `ZygardeMega…` |
| R6 | `FindChangesFrom` | AC13: AF `MegaThatFitsNoPokemon…`. AC14: AF `ExceptionThatNamesNoOtherPokemon…` |
| R7 | `MapSpecies` | AC15: AF `DefaultPokemonThatWasNotSaved…` |
| R8 | `FormNamePart`, `ListUnusedExceptions` | AC17: AF `ExceptionForAFormThatIsNoMegaOrGigantamax…`, `EveryNonDefaultVariety…`; OR `ExceptionsOfTheSettings…`. Enum: AF `EveryFormNamePart…` |
| all | | AC16: AF `EveryNonDefaultVariety…`; DB |

### Run on the throwaway database

Done before revision 1 and not repeated: the revision doesn't change the mapping, and AC16 passes again on all real forms.

`pokemon-basics-test-004`: Postgres 18.4 on 127.0.0.1:55434, no volume (tmpfs), removed afterwards. Docker Desktop wasn't running; I started it for this and stopped it again.

The crawl reused a copy of the unedited files of 2026-12-30 and downloaded only what was missing: 326 forms, nothing else. So the forms are from 2026-12-31 and the rest from the day before.

| What | Result |
| --- | --- |
| Migration | up, down and up again with a row in `AlternateForms`: no error, the row stayed |
| Crawl | exit code 0 after 10:12, peak 234 MB |
| AC16 | 326 rows: 97 Mega, 34 Gigantamax, 58 Regional, 12 Totem, 125 Other |
| Every row | original, form, kind, region and "changes from" equal a separate calculation from the raw answers: 326 of 326 |
| Skipped links | 1, Phione into Manaphy, as after 003 |
| Forms and evolutions | no `Evolution` row has a mega |

## Decisions and rationale

### Only the forms of non-default varieties are downloaded, after the Pokemon
- **Chosen:** `PokemonFormsRequester` gets the Pokemon and follows the addresses of their forms. It runs after the other requesters.
- **Alternatives considered:** the full `pokemon-form` list, which needs no waiting but more than 1,000 extra requests.
- **Why:** the contract expects about 330 requests; it was 326.
- **Trade-offs:** it isn't an `IRequester`, because it needs an input. The Pokemon files are read once more.

### The kind is stored as text
- **Chosen:** an enum in the code, `Mega`, `Gigantamax` and so on as text in the column.
- **Alternatives considered:** a number, like `Regions`.
- **Why:** you can read the table without a key, and a new kind can't shift the numbers.
- **Trade-offs:** renaming a kind in the code needs a new crawl. Old rows have an empty kind until the next crawl; nothing reads them.

### The region is text, and regions come from the games
- **Chosen:** "Alola" as text, like the region of an evolution. The list of regions is the one PokeAPI gives for its games.
- **Alternatives considered:** the enum `Regions`, which needs a code change for a new region; downloading PokeAPI's `region` list.
- **Why:** the contract wants new regions recognised without a code change. The games are already downloaded, and today they name the same 11 regions as the `region` list.
- **Trade-offs:** a region that no game has isn't known. Its forms would be `Other`.

### Caps are a rule in the code, Floette and Zygarde are in the settings
- **Chosen:** a form that ends with `-cap` is never regional. `AlternateForms:ChangesFrom` holds the two exceptions.
- **Alternatives considered:** the five caps as a list in the settings.
- **Why:** the contract lists the caps with the kinds, and counts two exceptions. The rule names no species and also covers a cap added later.

### An exception must name a Pokemon of the same species
- **Chosen:** otherwise it counts as wrong: a warning with the exception, and no Pokemon.
- **Why:** a typing mistake can't link Floette Mega to Pikachu. It also doesn't fall back to the name, because that would give plain Floette (R6: never guessed).

### Form names: an enum for the words, a check for the settings (revision 1)
- **How I read the feedback:** both the words in the code and the names in the settings, because the aim is that a typo can't go unnoticed.
- **Chosen for the words:** `gmax`, `totem` and `cap` are now the enum `FormNamePart`. The value's name is the text that is looked for, so there is no second spelling. A test finds every value in the real forms, because the compiler can't know how PokeAPI spells a word.
- **Chosen for the settings:** no enum, but a check. The Pokemon to change from was already checked; now the form is too. A typo is a warning, and is in the list at the end of the crawl: `Exception floete-mega from floette-eternal in the settings: PokeAPI has no mega or Gigantamax form floete-mega, so it changes nothing`.
- **Why no enum for the settings:** the names are data. All megas and Gigantamax forms and what they change from would be well over 100 values, and a new mega would need a code change instead of a line in the settings.
- **Also no enum:** regions (R3 and the contract want a new one recognised without a code change) and `form_name` in `PokemonFormDto`, which has 130 different values in the real forms and mirrors the answer.
- **Alternatives considered:** stopping the crawl on a typo. The list is where the contract puts a wrong exception (AC14), and a form that PokeAPI renames shouldn't block every crawl.
- **Trade-offs:** after a typo the crawl still saves Floette Mega from plain Floette. The warning tells you; correct the name and crawl again.

## Assumptions

- A name only matches up to a hyphen: `new-red` isn't the start of `new-redder-mega`. No form of today is affected.
- When the Pokemon a mega changes from wasn't saved, the mega has none and is in the list. No other Pokemon is taken.
- A form that wasn't saved as a Pokemon has no row, as before, but is now in the list.
- A variety without any form in PokeAPI is saved as `Other` and listed. Today there is none.

## Changes

- **Models:** `AlternateForm` (`Kind`, `Region`, `ChangesFrom`), new `AlternateFormKind`.
- **DataAccess:** migration `AlternateFormKinds` (3 columns, 1 index, 1 foreign key).
- **ExternalApiCrawler:** `AlternateFormMapper` mostly rewritten; new `PokemonFormsRequester`, `PokemonFormDto`, `AlternateFormOptions`, `FormNamePart`; `Orchestrator`, `CrawlerServices`, `PokemonDto.forms` (now with the address), README.
- **Config keys:** `AlternateForms:ChangesFrom:floette-mega`, `AlternateForms:ChangesFrom:zygarde-mega`.
- **API, packages:** none.

## Tests

304 tests, 33 more than before. Failure paths: no matching Pokemon, a wrong exception (unknown, of another species, itself a mega), an exception for an unknown form, an unsaved default Pokemon, an unsaved form, an unsaved Pokemon to change from, no default variety, a missing form, a failed download of a form.

- I broke eight rules one at a time in a copy of the repository (the caps, longest match, hyphens, megas as a match, only candidate, guessing, exceptions). Tests failed each time.
- Revision 1, the same way: a typo in each value of the enum and in each side of an exception in the settings file, and the check removed. Tests failed each time.
- **Changed in revision 1:** `OrchestratorTests` clears the exceptions, because its fake PokeAPI has no Floette and Zygarde. One new test keeps them.
- **Replaced:** the two old tests of `AlternateFormMapper` used invented data; Meowth and Bulbasaur are now checked with real data.
- **Changed only to compile:** two lines in `EvolutionMapperTests`, because `PokemonDto.forms` has another type.
- **Test data:** `pokemon-form.json`, 326 real forms cut down (29 KB).

## Quality gates

| Gate | Result |
| --- | --- |
| Build | 0 errors, 13 warnings (baseline 13) |
| Tests | 304 passed, 0 failed (baseline was 271, now 304) |
| Migrations | no pending model changes |
| API started and called | before revision 1, which doesn't touch the API: yes, on the throwaway database after the crawl: `search/tatsugiri` 200, `general/floette mega` 200, unknown name 404, `random?size=2` 200, `random?size=0` 400 |

## How to verify manually

Step 1 needs no database.

1. **AC1–AC15:** open `AlternateFormMapper.Tests.cs`. `MapsTheAlternateFormsOfASpecies` lists each form as "form, kind and region, default Pokemon, changes from"; compare it with the games. Run it with `dotnet test PokemonBasics.sln --filter "FullyQualifiedName~AlternateFormMapperTests"`.
2. **AC16:** on a database you can lose, apply the migration and run a crawl, as in the crawler's README. The end of the log has `AlternateForms: 326` and one skipped link (more when PokeAPI has new data). Then:
   ```sql
   SELECT "Kind", count(*), count("Region") AS regions, count("ChangesFromId") AS changes FROM "AlternateForms" GROUP BY "Kind";
   ```
   Expected: Mega 97 (97 changes), Gigantamax 34 (34 changes), Regional 58 (58 regions), Totem 12, Other 125.
3. **AC8, AC12:**
   ```sql
   SELECT v."Name", a."Kind", o."Name" AS original, c."Name" AS changes_from
   FROM "AlternateForms" a JOIN "Pokemons" v ON v."Id" = a."VariantId" JOIN "Pokemons" o ON o."Id" = a."OriginalId" LEFT JOIN "Pokemons" c ON c."Id" = a."ChangesFromId"
   WHERE o."Name" IN ('Tatsugiri Curly', 'Floette', 'Zygarde 50') AND a."Kind" = 'Mega';
   ```
   Expected: each Tatsugiri mega from its own form, Floette Mega from Floette Eternal, Zygarde Mega from Zygarde Complete.

## Harness updates

`crawler.md` (alternate forms, order of the download, skipped links), `project.md` (glossary), `features.md`, `map.md` (migration), `conventions.md` (requester, test data, typos), `quality.md` (test baseline, K8 removed). The crawler's README has the two settings and explains the new lines in the list.

## Risks and follow-ups

- **After the merge:** apply the migration, then crawl. The new crawler doesn't work on the old tables.
- **A new mega can be linked to the wrong Pokemon without a warning** when its name starts with one Pokemon but it changes from another, like Floette Mega. Only an exception fixes that, so check new megas when PokeAPI adds them.
- If PokeAPI ever renames `gmax`, `totem` or `cap`, those forms get another kind without a warning. The tests use saved answers, so they don't notice either; the numbers of step 2 do.
- A typo in the name of a setting itself, such as `ChangeFrom`, isn't noticed by the crawler. In the repository a test fails; this holds for all settings.
- An argument can only change the two exceptions; a new one needs a line in `Config/appsettings.json`.

## Revisions

### Revision 1 (2026-12-31)
- **Feedback:** "I would like the name forms to be encapsulated in some sort of enum and not just magical strings that can have typos in future"
- **Changed:** the words `gmax`, `totem` and `cap` are the enum `FormNamePart`; an exception in the settings for an unknown form is a warning and in the list. R8 and AC17 in the contract, 6 new tests, a rule in `conventions.md`. No change of the mapping, the tables or the migration.
- **Gates run again:** build 0 errors and 13 warnings, 304 tests passed, no pending model changes.
