# Ideas

Possible improvements, not agreed work. An idea becomes work through `/new-contract`; delete it here once its contract is done. Numbers were measured on 2026-12-31.

## I1. Look up entities in memory while mapping

**Problem.** Mappers find related rows through `EntityFinderHelper`, and each lookup is a database query. `PokemonMoveMapper` is the worst: one query per row for the game, plus one per Pokemon and move. For 665,810 rows that means asking for the same 32 games and 938 moves hundreds of thousands of times.

The speed of a crawl therefore depends on how fast the database answers one small question:

| Database | Time per answer | Crawl |
| --- | --- | --- |
| Docker on the same PC | not measured | 8–10 minutes |
| Raspberry Pi, direct connection | 2.4 ms | not measured |
| Raspberry Pi through an SSH tunnel | about 31 ms per lookup | about 6 hours for the moves alone (estimate, crawl stopped) |

**Idea.** Load the small tables (types, generations, games, moves, abilities, Pokemon) once and find rows in a dictionary by name or slug. It costs little memory, because these tables are small.

- The rows a crawl produces must stay the same.
- After each part `StopTracking` detaches all entities. Kept ones must not be saved again as new rows: use their ids, or attach them again.
- `PokemonMoveMapper` first; the other mappers have far fewer rows.
- Show progress in the console during the moves (for example rows saved after each part). Now there is no message at Information until all are saved, so the crawl looks stuck.

## I2. Store the minor forms

**Problem.** PokeAPI has 236 forms that aren't Pokemon of their own, and the crawler leaves them out (contracts 003 and 004). Examples: Vivillon's patterns such as the Poké Ball one (`vivillon-poke-ball`), Unown's letters, Alcremie's creams, Burmy's cloaks, and Arceus and Silvally per type.

**Idea.** A table for them, each linked to its Pokemon, with its name and sprites.

- **Evolutions:** 56 evolution rows in 6 groups are equal except for their id, because the forms they are about aren't stored (Scatterbug into Spewpa: 20 rows). With the forms, each row can say which form evolves into which.
- **Types:** 35 of the forms, all of Arceus and Silvally, have types of their own. That changes their weaknesses, so PokeWeakness could use them.
- **Data:** each Pokemon's answer already lists its forms with their addresses (`PokemonDto.forms`). The details are in `pokemon-form`, one more request per form.
- **To decide:** whether such a form appears in the search, and if so, only those with their own types or all of them.

## Smaller ideas

- **I3. Serve how a Pokemon evolves** (methods, levels, items, conditions, games) through the API. `general` has only the family.
- **I4. A form's own generation.** Generation comes from the species, so Raticate Alola has generation 1 instead of 7. `pokemon-form` names the version group that introduced a form.
- **I5. Which games a Pokemon is in.** Use `PokemonMoves`, not the pokedexes: those list species, so Raticate Alola would seem to be in Red & Blue. 34 Pokemon have no moves (such as Charizard Gmax) and need a rule.
