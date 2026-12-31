---
id: 003
title: Current Pokemon data with correct evolutions
status: done # draft | ready | in-development | in-review | in-testing | done | blocked
---

# Current Pokemon data with correct evolutions

Second of three contracts that renew the crawler. Needs [002](../002-lightweight-safe-crawl/contract.md) done first; [004](../004-alternate-form-links/contract.md) (alternate forms) follows.

## Goal

A crawl works with everything PokeAPI has today, including the newest games, Pokemon and megas, and every evolution links exactly the Pokemon that evolve into each other. It is for the owner now, and for any later project that shows evolutions.

Today `EvolutionMapper` guesses which variety evolves into which by their position in the lists, with six species handled by name. PokeAPI now states it: an evolution detail can name the form that evolves (`required_pokemon_form`) and the form it becomes (`evolved_pokemon_form`). That makes the guessing and the exceptions unnecessary.

## Scope

**In scope**

- Evolutions linked by PokeAPI's form data. The pairing by position and the species exceptions are removed.
- All evolution conditions PokeAPI has, and the game each one belongs to.
- What stops a crawl of today's data: the unknown region "orre".
- Skipping what can't be linked, with a list at the end of the crawl.
- Abilities that share an English name.
- Types that nothing uses, such as Stellar.
- How a Pokemon learns a move, which is empty in every row today.

**Out of scope**

- Serving evolutions through the API.
- The links between a Pokemon and its megas or other forms (004).
- Forms that aren't Pokemon of their own: Unown letters, Vivillon patterns, Alcremie creams, Arceus and Silvally per type (236 today). A possible later contract.
- Correcting PokeAPI's data by hand.

## Requirements

**Linking evolutions**

- **R1.** An evolution starts from the Pokemon that has the detail's `required_pokemon_form`. When the detail names none, it starts from the species' default variety.
- **R2.** It leads to the Pokemon that has the detail's `evolved_pokemon_form`. When the detail names none, it leads to the species' default variety.
- **R3.** Each evolution detail becomes one `Evolution` row, so two methods for the same pair are two rows.
- **R4.** The code names no species: a new Pokemon needs no code change to get its evolutions.

**Conditions**

- **R5.** The existing conditions are stored as now.
- **R6.** Also stored: the game the method belongs to and whether PokeAPI marks it as the default method, region, used move, minimum number of times the move is used, steps, damage taken, near a special rock, needs multiplayer, allowed natures, the chance in percent, and PokeAPI's condition expression as text.

**Data that can't be linked**

- **R7.** A link that can't be made with certainty is skipped and the crawl continues. It never falls back to another Pokemon. This covers: a named form that no Pokemon of that species has, an evolution without details, and a source or target that isn't in the database.
- **R8.** Each skipped link is logged as a warning with the species and the reason. The crawl ends with their number and a list, or with a line saying there are none.
- **R9.** An unknown region no longer stops a crawl: the game, generation or pokedex is saved without a region, and the region is in the list from R8. "Orre" is added as a known region.

**Abilities**

- **R10.** A Pokemon is linked to the ability PokeAPI gives it, also when two abilities have the same English name.

**Types**

- **R11.** A type is saved only when PokeAPI lists at least one Pokemon or move with it. The code names no type for this. A type that is left out is logged as Information; it isn't in the list from R8, because nothing is missing.

**Moves**

- **R12.** `PokemonMoves.Method` has the way PokeAPI says the Pokemon learns the move in that game (level up, machine, egg, tutor and so on). It is null only when PokeAPI gives none.

## Acceptance criteria

The tests use real PokeAPI answers, cut down to the needed fields.

**Linking evolutions**

- **AC1** (R1, R2). Given Rattata and Alolan Rattata, when evolutions are mapped, then Rattata evolves only into Raticate, and Rattata Alola only into Raticate Alola.
- **AC2** (R1). Given Qwilfish and Overqwil, then only Qwilfish Hisui evolves into Overqwil, and Qwilfish has no evolution.
- **AC3** (R1). Given Yamask, then Yamask evolves into Cofagrigus and Yamask Galar into Runerigus, not the other way round.
- **AC4** (R2). Given Pikachu, then Pikachu evolves into both Raichu and Raichu Alola, and none of its caps and costumes evolves.
- **AC5** (R1, R2). Given Darumaka, then Darumaka evolves into Darmanitan Standard and Darumaka Galar into Darmanitan Galar Standard. No Zen form is the result of an evolution.
- **AC6** (R1, R2). Given Rockruff, then Rockruff evolves into Lycanroc Midday and Midnight, and Rockruff Own Tempo into Lycanroc Dusk.
- **AC7** (R1). Given Basculin, then only Basculin White Striped evolves, into both Basculegion Male and Female.
- **AC8** (R1). Given Burmy, whose cloaks are forms of a single Pokemon, then Burmy evolves into Wormadam Plant, Sandy and Trash.
- **AC9** (R3). Given Graveler, then Graveler has two rows into Golem (trade, and Linking Cord in Legends: Arceus), and Graveler Alola has one into Golem Alola.
- **AC10** (R1, R2). Given a Pokemon without other forms (Bulbasaur), then it evolves into the next one as before, with the same conditions.
- **AC11** (R4). Given an invented species with two varieties and details that name their forms, when it is mapped, then both links are right. When I search the crawler's evolution code, then no species name is in it.
- **AC12** (R1–R3). Given all evolution chains and species of PokeAPI, when they are mapped without a database, then every detail gives one row and only the evolutions without details are skipped. _On 2026-12-29: 702 rows, 1 skipped._

**Conditions**

- **AC13** (R6). Given Toxel, then the rows into Toxtricity Amped and Low Key have different allowed natures.
- **AC14** (R6). Given Kubfu, then both the tower method and the scroll method are stored for each Urshifu, each with its game, and only the scroll methods are marked as default.
- **AC15** (R6). Given Dunsparce, then the rows show a chance of 99 % for Dudunsparce Two Segment and 1 % for Three Segment.
- **AC16** (R5, R6). Given a detail that has none of the new conditions, then they are null or false, and the existing ones have the same values as before.

**Data that can't be linked**

- **AC17** (R7, R8). Given a detail that names a form no Pokemon of the species has, when it is mapped, then no row is saved for it, a warning names the species and the form, and all other evolutions are saved.
- **AC18** (R7, R8). Given an evolution without details (Phione into Manaphy), then no row is saved and it is in the list.
- **AC19** (R7). Given the source or the target wasn't saved as a Pokemon, then the link is skipped in the same way, without an exception.
- **AC20** (R8). Given a crawl that skipped links, when it ends, then the log has their number and every one of them. Given it skipped none, then it says so.
- **AC21** (R9). Given the games Colosseum and XD, then they are saved with the main region Orre. Given a region nobody has heard of, then its game, generation or pokedex is saved without a region and the region is in the list.

**Abilities**

- **AC22** (R10). Given Calyrex Ice and Calyrex Shadow, whose abilities are both called "As One", then each is linked to its own, with its own effect text.

**Types**

- **AC24** (R11). Given all types of PokeAPI, when they are mapped, then Stellar and "???" aren't saved, and Shadow is, because 18 moves have it. Given an invented type with one Pokemon or one move, then it is saved.
- **AC25** (R11). Given a crawl of current data, when I call `GET /pokemon/general/pikachu`, then no list of types contains Stellar.

**Moves**

- **AC26** (R12). Given Bulbasaur's answer from PokeAPI, when its moves are mapped, then in Red and Blue it learns Swords Dance by "Machine" and Razor Leaf by "Level Up" at level 27. Given a move without a method, then its row is saved with null.

**The whole crawl** (on the throwaway database)

- **AC23** (all). Given PokeAPI's data of that day, when a crawl runs on the unedited files, then it succeeds, and the number of Pokemon is the number in `https://pokeapi.co/api/v2/pokemon` minus those logged as skipped. _On 2026-12-29: 1351, none without a type._

## Business rules and edge cases

- **PokeAPI names forms, not Pokemon.** Several forms can belong to one Pokemon (`burmy-plant`, `burmy-sandy` and `burmy-trash` are all Burmy). Each Pokemon's answer lists its forms.
- **No named form means the default variety.** Compared with all 540 chains on 2026-12-29, this is right in every case, also for Meowth, Slowpoke and Corsola.
- **Equal-looking rows:** Alcremie has 63 ways to evolve, all from Milcery into the same Pokemon. They stay separate, told apart by held item, time of day and condition expression.
- **Pokemon that rightly have no evolution:** normal Farfetch'd, Corsola, Mr. Mime, Linoone and Qwilfish, Basculin Red and Blue Striped, Ursaluna Bloodmoon (nothing evolves into it), and starter Eevee.
- **Phione into Manaphy** isn't an evolution in the games: breeding a Manaphy gives a Phione, which never evolves. PokeAPI lists it without details, so R7 skips it.
- **Types without a use on 2026-12-29:** Stellar and "???". If a Pokemon or move gets one of them later, the next crawl saves it.
- **Missing abilities:** five new megas (Zygarde, Darkrai, Zeraora and both Magearna) have no abilities in PokeAPI yet. They are saved without any.

## Testing with a throwaway database

The owner allows the developer and the tester to run the crawler and `dotnet ef database update` for this contract, against **one database only: a Postgres they start themselves in a local Docker container named `pokemon-basics-test-003`**. This is the permission the hard rules in `workflow.md` ask for.

- The container is new, has no volume, uses a free port other than 5432 and a made-up password, and is removed when the work is done. No other container or database is touched.
- Before each run, check that the connection string points to that container. It never goes into a tracked file: `Config/appsettings.json` keeps its placeholders.
- PokeAPI is downloaded in full at most once. Later runs reuse the files.
- AC23 and AC25 are shown there, with unedited files. The edited copies used for 002 aren't needed any more.

Automated tests still use no database and don't call PokeAPI, so the gates run without Docker.

## API notes

No new or changed endpoints.

## Data notes

- One migration: new columns on `Evolutions`, the link to `Games`, whatever R10 needs, and `Generations.Region` nullable (R9). New text columns are long enough for the longest value in PokeAPI.
- Evolutions now need the games saved before them; in today's order they are.
- After the merge the owner applies the migration and runs a crawl.

## Effect on consumers

No route or field changes. After the new crawl PokeWeakness finds more Pokemon, such as the megas of Legends: Z-A, and some values may be newer. The five megas above have an empty ability list. The type Stellar doesn't appear in any response. It doesn't have to change anything.

## Preferences

- Rules that follow from PokeAPI's data, no list of species.
- Update the evolution section of `crawler.md`, and remove K8 from `quality.md` as far as it concerns evolutions.

## Open questions

None. The owner answered both on 2026-12-30, see Changes.

## Changes

- 2026-12-30: Phione into Manaphy is dropped. Why: the owner wants the data to follow the games, and there Phione doesn't evolve.
- 2026-12-30: added R11, AC24 and AC25: types that no Pokemon and no move has are left out. Why: the owner wants Stellar skipped unless Pokemon data uses it. Moves count too, because a move can't be saved without its type.
- 2026-12-30: the owner allowed a throwaway Postgres in Docker for the agents. AC23 is checked there instead of by the owner.
- 2026-12-31: R9 and AC21 also cover generations and pokedexes, so `Generations.Region` is nullable. Why: a new region arrives with a new generation, which is saved before the games. The owner accepted it in the review.
- 2026-12-31: added R12 and AC26: `PokemonMoves.Method` is filled. Why: the crawler read a field PokeAPI doesn't have, and the owner wants it fixed here, before the next real crawl.
