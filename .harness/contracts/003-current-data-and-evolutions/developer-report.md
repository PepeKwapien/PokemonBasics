# Developer report: 003 Current Pokemon data with correct evolutions

**Status:** implemented
**Date:** 2026-12-31
**Needs:** new migration: yes (`20261230233150_CurrentEvolutionsAndAbilitySlug`) · new crawl: yes · change in PokeWeakness: no

## Summary

A crawl of the unedited PokeAPI data works: 1,351 Pokemon, 702 evolutions and one skipped link, in 9 minutes with a peak of 212 MB. Every evolution links exactly the forms PokeAPI names, and the pairing by position and the list of special species are gone. Each evolution also has its game, whether it is the default method, and all other conditions PokeAPI has. What can't be linked is skipped and listed at the end of the crawl; today that is only Phione into Manaphy. Both Calyrex have their own "As One", and Stellar and "???" are no longer saved. Every move of a Pokemon now says how it is learned (revision 1; checked on all real answers, but not yet in a crawl). The API has no code changes.

## Questions for the owner

None. The owner accepted the nullable region of generations on 2026-12-31.

## Requirement traceability

Tests: **EV** `EvolutionMapperTests` (all real chains, species and Pokemon), **GA** `GameMapperTests`, **GE** `GenerationMapperTests`, **PX** `PokedexMapperTests`, **PA** `PokemonAbilityMapperTests`, **AB** `AbilityMapperTests`, **TY** `PokemonTypeMapperTests`, **DM** `DamageMultiplierMapperTests`, **MO** `MoveMapperTests`, **OR** `OrchestratorTests` (whole crawler, fake PokeAPI, mocked database). **PM** `PokemonMoveMapperTests`. **DB** = the crawl on the throwaway database below, before revision 1.

| Req | Implemented in | Shown by |
| --- | --- | --- |
| R1, R2 | `EvolutionMapper.FindPokemon` | AC1–AC8, AC10: EV `LinksTheFormsThatPokeApiNames` (14 chains), `PokemonThatDoNotEvolveInTheGames…`; DB |
| R3 | `EvolutionMapper.MapEvolutions` | AC9: EV `TwoMethodsForOnePair…`. AC12: EV `EveryDetailGivesOneRow…` (702 rows, 1 skipped) |
| R4 | `EvolutionMapper` (exceptions and pairing removed) | AC11: EV `UnknownSpeciesWithTwoVarieties…`; a search for all 1,025 species names in `EvolutionMapper`, `EntityFinderHelper` and `SkippedLinks` finds none |
| R5 | `EvolutionMapper.CreateEvolution`, mapping unchanged | AC16: EV `MapsEveryCondition`, `ConditionsPokeApiDoesNotHave…` |
| R6 | `Evolution`, `EvolutionDetail`, `CreateEvolution` | AC13: EV `MapsAllowedNatures`. AC14: EV `OnlyTheDefaultMethodIsMarked`. AC15: EV `MapsTheChance…`; DB |
| R7 | `EvolutionMapper.FindPokemon`, `MapEvolutions` | AC17: EV `NamedFormThatNoPokemon…`, `FormThatTwoPokemonHave…`. AC18: EV `EveryDetail…`. AC19: EV `PokemonThatWasNotSaved…`, `SpeciesWithoutADefaultVariety…` |
| R8 | `SkippedLinks`, `Orchestrator.LogSkippedLinks` | AC20: OR `SkippedLinks_AreListedAtTheEnd`, `…AfterAFailure`, `Success_Commits…` ("none"); DB |
| R9 | `RegionHelper`, `Regions.Orre`, `GameMapper`, `GenerationMapper`, `PokedexMapper` | AC21: GA `RegionsOfAllGamesOfPokeApi…`, `UnknownRegion…`; GE, PX `UnknownRegion…`; DB |
| R10 | `Ability.Slug`, `AbilityMapper`, `EntityFinderHelper.FindAbilityBySlug` | AC22: PA `AbilitiesWithTheSameEnglishName…` (effects shortened); DB |
| R11 | `PokemonTypeMapper.IsUsed`, `DamageMultiplierMapper` | AC24: TY `TypesOfPokeApi…`, `InventedType…`; DM `TypeThatNothingUses…`. AC25: DB |
| R12 | `VersionGroupDetails.move_learn_method`, `PokemonMoveMapper` | AC26: PM `MapsHowAMoveIsLearned_FromAnAnswerOfPokeApi`, `MethodIsNullWhenPokeApiHasNone`; all real answers (revision 1) |
| all | | AC23: DB |

### Run on the throwaway database

`pokemon-basics-test-003`: Postgres 18.4, bound to 127.0.0.1:55433, no volume (tmpfs), removed afterwards. Docker Desktop wasn't running; I started it for this and stopped it again. PokeAPI wasn't downloaded again: the crawl used the 4,640 unedited files of 2026-12-30 (0 requests, no file changed).

| What | Result |
| --- | --- |
| Migration | up, down and up again with rows in `Generations` and `Abilities`; no error |
| AC23 | exit code 0 after 9:06, peak 212 MB. `Pokemons`: 1351 = the `count` in PokeAPI's list, none skipped |
| AC12, AC18, AC20 | `Evolutions`: 702, all with a game. The log ends with `Skipped links: 1`, `Evolution of phione into manaphy: PokeAPI gives no details` |
| AC1, AC2–AC9, AC13–AC15 | the rows of these species, read with SQL, are as in the contract |
| AC21 | Colosseum and Xd have the region -3 (Orre) |
| AC22 | Calyrex Ice → `as-one-glastrier` (Chilling Neigh), Calyrex Shadow → `as-one-spectrier` (Grim Neigh); in the API: the right effect for Calyrex Ice |
| AC24 | 19 types: Shadow is there, Stellar and "???" aren't |
| AC25 | `GET /pokemon/general/pikachu`: 200, no Stellar, "???" or Shadow anywhere |
| Other endpoints | `search/raichu` 200 (4 results), `general/zygarde mega` 200 with an empty ability list, unknown name 404, `random?size=2` 200, `random?size=0` 400 |

## Decisions and rationale

### Forms are looked up in the Pokemon's own answers
- **Chosen:** a lookup from species and form to Pokemon, built from the `forms` of every Pokemon. It has to match exactly one.
- **Alternatives considered:** matching the form's name with the Pokemon's name. That is shorter and works for most, but not for Burmy, whose cloaks are forms of one Pokemon.
- **Why:** correct data (priority 2). The species is part of the key, so a wrong form name can't link to another species.
- **Trade-offs:** the Pokemon files are read once more.

### A column `Slug` for abilities
- **Chosen:** `Ability.Slug` has PokeAPI's name (`as-one-glastrier`), and the link goes through it. `Name` stays "As One", so no response changes.
- **Alternatives considered:** handing the saved ids from one mapper to the next, without a column; making the English names unique.
- **Why:** mappers find each other's rows in the database (D4), and the rule stays visible in the data.
- **Trade-offs:** existing rows get an empty slug until the next crawl. The API doesn't use it.

### Types are found through PokeAPI's list, not by comparing names
- **Chosen:** moves, Pokemon, evolutions and damage relations use `FindEntityByDtoName`, as `crawler.md` already described. `FindTypeByNameCaseInsensitive` is gone.
- **Why:** the type `unknown` is called "???" in English. The contract says it is saved when a move gets it, but the old lookup would have stopped that crawl. Relations with a left-out type are left out as well, for the same reason.
- **Trade-offs:** `SetUp` of two mappers has one more parameter.

### One small class collects what was skipped
- **Chosen:** `SkippedLinks`, one per crawl. `Add` writes the warning and keeps the line for the list, so nothing can be in one and not in the other.
- After a failed crawl the list appears only when it has something: "none" would be wrong when not every mapper has run.

### The tests use all chains, not only the examples
- **Chosen:** cut-down answers for all 540 chains, 1,025 species and 1,351 Pokemon in `PokemonBasics.Tests/TestData/PokeApi` (450 KB).
- **Why:** AC12 is an automated test, and every example of the contract uses the same real data.
- **Trade-offs:** 450 KB more in the repository. Contract 004 can use them too.

## Assumptions

- **Accepted by the owner, now in R9:** an unknown region doesn't stop a crawl for a generation or a pokedex either. `Generations.Region` is nullable for this.
- A game's main region is the last one listed. If that one is unknown, the game has none, and Kanto isn't taken instead. An unknown region before the last one isn't used, so it isn't reported.
- A form that two Pokemon of a species have, or a species without exactly one default variety, isn't certain either, and is skipped. Neither exists today.
- The `region` of an evolution is stored as text ("Hisui") like `Location`, not as the enum, so an unknown one can't cause a problem.
- `Orre` has the number -3: like Hisui (-4) it belongs to a generation without being its main region.
- `Chance` and `ConditionExpression` are separate columns. The chance is a whole number, as in all of today's data.

## Changes

- **Models:** `Evolution` (12 columns), `Ability.Slug`, `Generation.Region` nullable, `Regions.Orre`.
- **DataAccess:** migration `CurrentEvolutionsAndAbilitySlug`.
- **ExternalApiCrawler:** new `SkippedLinks`, `RegionHelper`, `ConditionExpression`, `TypePokemon`. `EvolutionMapper` mostly rewritten. Changed: the mappers for types, damage multipliers, generations, pokedexes, games, moves, Pokemon and abilities; `Orchestrator`, `EntityFinderHelper`, `EnumHelper`, README. Revision 1: `VersionGroupDetails`, `PokemonMoveMapper`.
- **API, packages, config keys:** none.

## Tests

268 tests, 37 more than before. The new ones cover every criterion except AC23 and AC25, and these failure paths: an unknown form, a form of another species, a form two Pokemon have, no default variety, a Pokemon that wasn't saved, an unknown region (game, generation, pokedex), an unknown ability, a relation with a type that was left out, a move without a method.

- **Rewritten:** `EvolutionMapperTests`. The old ones tested the pairing by position with invented data (both Corsola as default varieties, for example). The same species are now checked with real data.
- **Removed with the methods they tested:** `FindTypeByNameCaseInsensitive` (3), `FindRegionalFormsInSpecies` (2).
- **Changed because the contract changed the behavior:** `EnumHelperTests` (an unknown value is null instead of an exception), and `FailedMapper_RollsBack…`, which used an unknown region to make a mapper fail and now uses an unknown type.

## Quality gates

| Gate | Result |
| --- | --- |
| Build | 0 errors, 13 warnings (baseline was 14, now 13) |
| Tests | 268 passed, 0 failed |
| Migrations | no pending model changes |
| API started and called | yes, on the throwaway database after the crawl (table above); not again in revision 1, which doesn't touch the API |

## How to verify manually

Steps 1 and 2 need no database.

1. **AC1–AC19:** open `EvolutionMapper.Tests.cs`. `LinksTheFormsThatPokeApiNames` lists the expected evolutions per chain as text; compare them with the games.
2. Run `dotnet test PokemonBasics.sln --filter "FullyQualifiedName~EvolutionMapperTests"`.
3. **AC23:** on a database you can lose, apply the migration and run a crawl, both as in the crawler's README. The end of the log has the rows per table (`Pokemons` is the `count` of `https://pokeapi.co/api/v2/pokemon`), then `Skipped links: 1` with Phione into Manaphy, then "The crawl succeeded".
4. **AC9, AC14:** in that database:
   ```sql
   SELECT a."Name", b."Name", e."Trigger", e."Item", g."Name", e."DefaultMethod"
   FROM "Evolutions" e JOIN "Pokemons" a ON a."Id" = e."PokemonId" JOIN "Pokemons" b ON b."Id" = e."IntoId" JOIN "Games" g ON g."Id" = e."GameId"
   WHERE a."Name" IN ('Graveler', 'Graveler Alola', 'Kubfu');
   ```
   Expected: Graveler twice into Golem, Graveler Alola once into Golem Alola, Kubfu four times.
5. **AC26:** in that database, `SELECT "Method", count(*) FROM "PokemonMoves" GROUP BY "Method" ORDER BY 2 DESC;` gives 11 methods and no empty one. The numbers for the data of 2026-12-30 are in revision 1.
6. **AC25:** start the API on it and open `/pokemon/general/pikachu`: no "Stellar".

## Harness updates

`crawler.md` (evolutions, skipped links, types, abilities, regions, how a move is learned), `conventions.md` (`SkippedLinks`, test data, DTO fields tested from JSON), `features.md`, `map.md` (migration), `quality.md` (baselines, K8 without evolutions, K12). The crawler's README explains the list at the end.

## Risks and follow-ups

- **After the merge:** apply the migration, then crawl. The new crawler doesn't work on the old tables; the API of this version needs the new ones too (`Abilities.Slug`).
- `AlternateFormMapper` still stops the crawl when a species' default variety was skipped (K8). No Pokemon is without a type today; it belongs to 004.
- A Pokemon in a condition (`PartySpecies`, `TradeSpecies`) that isn't in the database is stored as null without a warning, as before. Today all three are found.
- Contradictory data still stops a crawl, for example a move with a type PokeAPI doesn't list.

## Revisions

### Revision 1 (2026-12-31)

Feedback: "nullable generation region is fine, fix PokemonMoves.Method too".

- **Region of a generation:** no code change. R9, AC21 and the data notes of the contract now say it, also for pokedexes, whose region was already nullable.
- **`PokemonMoves.Method`** (new R12 and AC26, K16 removed): the DTO's field was `move_learned_method`, but PokeAPI sends `move_learn_method`, so it was always null. The field has the right name now. The column already existed, so the migration is unchanged.
- **Values** are written like other names from PokeAPI ("Level Up"), as the mapper always intended.
- **Tests:** the old test filled the DTO itself and couldn't notice. The new one reads JSON, and fails when the DTO reads the old name (tried).
- **Checked on the unedited files of 2026-12-30** with the crawler's own DTOs, without a database: all 665,810 rows have a method.

  | Method | Rows | Method | Rows |
  | --- | --- | --- | --- |
  | Machine | 389,115 | Xd Purification | 332 |
  | Level Up | 169,169 | Form Change | 82 |
  | Tutor | 53,143 | Zygarde Cube | 50 |
  | Egg | 33,598 | Light Ball Egg | 13 |
  | Train | 19,810 | Stadium Surfing Pikachu | 4 |
  | Reminder | 494 | | |

- **Same mistake elsewhere:** none. Each of the 147 fields of the DTOs for PokeAPI occurs in at least one real answer.
- **Not done:** the crawl on the throwaway database wasn't repeated, so its results above are from before this change. Docker wasn't running, and the change only fills a text column that already exists.
- **Gates run again:** build 0 errors, 13 warnings; 268 tests passed; no pending model changes.
