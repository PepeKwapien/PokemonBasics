---
id: 006
title: The evolution family of a Pokemon in the general information
status: done # draft | ready | in-development | in-review | in-testing | done | blocked
---

# The evolution family of a Pokemon in the general information

## Goal

`GET /pokemon/general/{name}` also says which Pokemon the requested one evolves from and into, as one tree of the whole family. PokeWeakness shows it on the Pokemon page, so a player who faces a Charmeleon can look ahead to Charizard with one tap. Regional forms have their own family: Meowth Galar leads to Perrserker, not to Persian.

PokeWeakness needs it for its contract `../PokeWeakness/.harness/contracts/003-evolution-family/contract.md`, which waits for this one. Its rules E1 to E6 are R2 to R7 here, without a difference in meaning.

## Scope

**In scope**

- One new field, `evolutionFamily`, in the answer of `GET /pokemon/general/{name}`.

**Out of scope**

- How a Pokemon evolves: methods, levels, items, conditions, games.
- Any other change to `general`, and any change to `search` or `random`.
- Mega, Gigantamax and other forms as members because they are forms. The field `forms` has them.
- Changes to the crawler or the database.
- Families that aren't trees (a Pokemon that evolves from two others, or a circle). The owner knows of none in the games, and there is none in the data, so the code needs no handling for them.

## Requirements

- **R1.** The answer has a field `evolutionFamily`: null, or a tree of `{ name, image, evolvesInto }` that starts with the family's first Pokemon. `image` is the sprite, or null when there is none. `evolvesInto` is a list of the same shape, empty for a Pokemon that doesn't evolve further, never null. No other field changes.
- **R2.** The family is every Pokemon linked with the requested one by evolutions, directly or through others, before and after it, other branches included. The tree is the same whichever member is requested.
- **R3.** Links are between Pokemon, not species. Forms of one species can be in different families.
- **R4.** Two Pokemon are linked once, however many methods or games there are.
- **R5.** A Mega or Gigantamax form gets the family of the Pokemon it changes from (`ChangesFrom`), which isn't always the default one. The form isn't in the tree itself.
- **R6.** `evolutionFamily` is null when there is no evolution to show. This includes:
  - any other form without an evolution of its own: it doesn't get the family of its default form;
  - a Mega or Gigantamax form whose Pokemon to change from is unknown or doesn't evolve.
- **R7.** The Pokemon in `evolvesInto` are ordered by national number, then the default Pokemon of a species before its alternate forms, then by name.

## Acceptance criteria

**The tree**

- **AC1** (R1, R2, R7). Given Silcoon, when its general information is requested, then `evolutionFamily` is exactly the example below: Wurmple with two branches, Silcoon to Beautifly and Cascoon to Dustox.
- **AC2** (R2). Given any other member of that family (Wurmple, Beautifly, Cascoon, Dustox), when it is requested, then `evolutionFamily` is the same as in AC1.
- **AC3** (R2). Given Applin, whose branches have different lengths, then it evolves into Flapple, Appletun and Dipplin, and only Dipplin evolves further, into Hydrapple.
- **AC4** (R1). Given a member without a sprite, then its `image` is null, and it is in the tree like any other.

**Links**

- **AC5** (R3). Given Meowth, then the family is Meowth → Persian. Given Meowth Galar, then it is Meowth Galar → Perrserker. Given Perrserker, then it is the same as for Meowth Galar.
- **AC6** (R3). Given Mr Mime Galar, then the family is Mime Jr → Mr Mime and Mr Mime Galar, and only Mr Mime Galar evolves further, into Mr Rime.
- **AC7** (R4). Given several evolution rows for one pair, equal ones and ones with different methods or games, then the Pokemon is in `evolvesInto` once, and so is everything after it.

**Forms**

- **AC8** (R5). Given Charizard Mega X or Charizard Gmax, then the family is Charmander → Charmeleon → Charizard, the same as for Charizard, and the form isn't in it.
- **AC9** (R5). Given a Mega or Gigantamax form that changes from an alternate form, and the default Pokemon has a different family, then it gets the family of the Pokemon it changes from.
- **AC10** (R6). Given Floette Mega, which changes from Floette Eternal, then `evolutionFamily` is null, although Floette evolves.
- **AC11** (R6). Given a Mega or Gigantamax form without `ChangesFrom`, then `evolutionFamily` is null and the status is 200.
- **AC12** (R6). Given Pikachu Libre, Aegislash Blade or Raticate Totem Alola, then `evolutionFamily` is null.

**Order**

- **AC13** (R7). Given Eevee, then `evolvesInto` is Vaporeon, Jolteon, Flareon, Espeon, Umbreon, Leafeon, Glaceon, Sylveon, whatever the order of the rows in the database.
- **AC14** (R7). Given Burmy, then it is Wormadam Plant, Wormadam Sandy, Wormadam Trash, Mothim. Given Dunsparce, then it is Dudunsparce Two Segment, Dudunsparce Three Segment: the default one comes first, although its name comes later.

**Empty and not found**

- **AC15** (R1, R6). Given Spiritomb, which has no evolution, then the field is in the answer with the value `null`; it isn't left out.
- **AC16** (R1). Given an unknown name, then the answer is 404, as today.

**Nothing else changes**

- **AC17** (R1). Given a Pokemon with and one without a family, when `general` is requested, then all fields other than `evolutionFamily` are the same as before the change. The answers of `search` and `random` are the same as before, also without a new field.
- **AC18** (R2). Given a name in other letter case (`CHARIZARD mega x`), then the answer is the same as for the normal spelling.

**Real data**

- **AC19** (R1–R7). Given the development database, when `general` is requested for the Pokemon of the table below, then the families are those of the table.
- **AC20** (R2, R5, R6). Given the development database, when `general` is requested for all 1,351 Pokemon, then 990 families aren't null and 361 are. The 990 answers hold 362 different trees with 889 members in total, and no Pokemon is in two of them or twice in one.

## Business rules and edge cases

- **Measured** on 2027-01-01 with the PokeAPI answers in `TestData/PokeApi`, not with the database: 702 evolution rows are 527 links. 245 families have two stages and 117 have three. 326 don't branch; 32 end in two Pokemon, 2 in three, Wormadam's in four, Eevee's in eight.
- **Every family is a tree today:** no Pokemon evolves from two others, and there is no circle.
- **Mega and Gigantamax forms:** 131, of which 101 get a family. For three of them the Pokemon they change from isn't the default one: Meowstic Female Mega, Toxtricity Low Key Gmax, Urshifu Rapid Strike Gmax. Their families have the default one too, so real data doesn't prove AC9; it needs a made-up example.
- **Null although the default form evolves:** 34 other alternate forms, and Floette Mega. The 34 are 15 Pikachu, 9 Totem forms, Eevee Starter, Aegislash Blade, Darmanitan Zen, Darmanitan Galar Zen, Floette Eternal, Gimmighoul Roaming, Greninja Ash, Greninja Battle Bond, Palafin Hero and Ursaluna Bloodmoon.
- **Names are sorted** the same way on every computer, as in `forms`.
- **A Pokemon without a national number** comes after those with one. There is none today.

Families to check:

| Requested                                                                                                    | `evolutionFamily`                                             |
| ------------------------------------------------------------------------------------------------------------ | ------------------------------------------------------------- |
| Raichu                                                                                                       | Pichu → Pikachu → Raichu, Raichu Alola                        |
| Hitmontop                                                                                                    | Tyrogue → Hitmonlee, Hitmonchan, Hitmontop                    |
| Slowpoke Galar                                                                                               | Slowpoke Galar → Slowbro Galar, Slowking Galar                |
| Slowbro Mega                                                                                                 | Slowpoke → Slowbro, Slowking                                  |
| Lycanroc Dusk                                                                                                | Rockruff Own Tempo → Lycanroc Dusk                            |
| Lycanroc Midday                                                                                              | Rockruff → Lycanroc Midday, Lycanroc Midnight                 |
| Darmanitan Galar Standard                                                                                    | Darumaka Galar → Darmanitan Galar Standard                    |
| Basculegion Female                                                                                           | Basculin White Striped → Basculegion Male, Basculegion Female |
| Urshifu Rapid Strike Gmax                                                                                    | Kubfu → Urshifu Single Strike, Urshifu Rapid Strike           |
| Scatterbug                                                                                                   | Scatterbug → Spewpa → Vivillon                                |
| Farfetchd Galar                                                                                              | Farfetchd Galar → Sirfetchd                                   |
| Farfetchd, Corsola, Basculin Red Striped, Rotom Wash, Phione, Manaphy, Darmanitan Galar Zen, Floette Eternal | null                                                          |

## Testing with the development database

The owner allows the developer and the tester to **read** from the development database: the container `pokemon-dev-db` on `localhost:5433`.

- Allowed: running the API against it and sending `GET` requests, and `SELECT` in a read-only transaction.
- Not allowed: the crawler, `dotnet ef database update`, any other write, and stopping, recreating or removing the container or its volume.
- Before a run, check that the connection string points to `localhost:5433`. It never goes into a tracked file.
- If the container isn't running or has no data, AC19 and AC20 are reported as not checked.

Automated tests still use no database, so the gates run without it.

## API notes

`GET /pokemon/general/Silcoon` adds:

```json
"evolutionFamily": {
    "name": "Wurmple",
    "image": "https://raw.githubusercontent.com/PokeAPI/sprites/master/sprites/pokemon/265.png",
    "evolvesInto": [
        {
            "name": "Silcoon",
            "image": "https://raw.githubusercontent.com/PokeAPI/sprites/master/sprites/pokemon/266.png",
            "evolvesInto": [
                {
                    "name": "Beautifly",
                    "image": "https://raw.githubusercontent.com/PokeAPI/sprites/master/sprites/pokemon/267.png",
                    "evolvesInto": []
                }
            ]
        },
        {
            "name": "Cascoon",
            "image": "https://raw.githubusercontent.com/PokeAPI/sprites/master/sprites/pokemon/268.png",
            "evolvesInto": [
                {
                    "name": "Dustox",
                    "image": "https://raw.githubusercontent.com/PokeAPI/sprites/master/sprites/pokemon/269.png",
                    "evolvesInto": []
                }
            ]
        }
    ]
}
```

Route and status codes stay as they are.

## Data notes

- No crawler change and no migration. Everything is in `Evolutions`, `AlternateForms`, `Pokemons` and `PokemonEntries`.
- The database behind the API needs the migrations of contracts 003 and 004 **and a crawl made after them**, the same as for contract 005. With older rows the families would be wrong.

## Effect on consumers

PokeWeakness gets one new field and can ignore it until its contract 003 is done. Nothing it uses today changes. This API is deployed before that version of PokeWeakness.

## Preferences

- The rules are in a service, and only the repository reads the database (`conventions.md`).
- `random` returns the `Pokemon` entity itself, so a new property on that entity, also a list of its evolutions, would show up in its answer (AC17).
- Don't load the details of an evolution (moves, types, game): they aren't needed.
- The example above is used in a test, the same one as in PokeWeakness.
- Update the harness: `features.md` (general information, and the list of what the API doesn't serve), `map.md` (endpoint table) and idea I3 in `ideas.md`, of which only the methods remain.

## Open questions

None.

## Changes
