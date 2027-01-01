---
id: 005
title: The alternate forms of a Pokemon in the general information
status: done # draft | ready | in-development | in-review | in-testing | done | blocked
---

# The alternate forms of a Pokemon in the general information

## Goal

`GET /pokemon/general/{name}` also says which forms the Pokemon can be switched to. PokeWeakness shows them as a strip on the Pokemon page, so a player who faces a Mega Charizard X gets from Charizard to the right form with one tap. Forms that change nothing in a fight, such as Pikachu's caps, are left out.

PokeWeakness needs it for its contract `../PokeWeakness/.harness/contracts/002-alternate-forms/contract.md`, which waits for this one. Its rules A1 to A5 are R2 to R6 here, with one correction in R3.

## Scope

**In scope**

- One new field, `forms`, in the answer of `GET /pokemon/general/{name}`.

**Out of scope**

- Any other change to `general`, `search` or `random`.
- Serving the kind of a form, its region, or the Pokemon it changes from.
- Evolutions.
- Minor forms, which aren't Pokemon of their own (idea I2).
- Changes to the crawler or the database.

## Requirements

- **R1.** The answer has a field `forms`: a list of `{ name, image }`. `image` is the form's sprite, or null when it has none. No other field changes.
- **R2.** The list is made from the default Pokemon of the species and all its alternate forms. This holds whichever of them is requested, and the requested one is in the list too.
- **R3.** A form is left out when its types, its abilities and its six base stats all equal those of a Pokemon before it in the order of R5. A Gigantamax form never causes another one to be left out.
- **R4.** Gigantamax forms and the requested Pokemon are never left out.
- **R5.** Order: the default Pokemon, then Mega, Gigantamax, Regional, Other, Totem. By name within a kind.
- **R6.** When only the requested Pokemon is left, or its species has no alternate forms, the list is empty. It is never null.

## Acceptance criteria

**The list**

- **AC1** (R1, R2, R5). Given Charizard, when its general information is requested, then `forms` is Charizard, Charizard Mega X, Charizard Mega Y, Charizard Gmax, in this order, each with its image, as in the example below.
- **AC2** (R2). Given Charizard Mega X, when it is requested, then `forms` is the same list as in AC1.
- **AC3** (R5). Given a species with a form of every kind, and two forms of one kind, then the order is default, Mega, Gigantamax, Regional, Other, Totem, and the two are sorted by name, whatever the order of the rows in the database.
- **AC4** (R1). Given Koraidon Limited Build, which has no sprite, when it is requested, then `forms` is Koraidon and Koraidon Limited Build, and the image of the second is null.

**What is left out**

- **AC5** (R3, R4). Given Pikachu, then `forms` is Pikachu, Pikachu Gmax, Pikachu Starter. Pikachu Gmax is listed although it equals Pikachu.
- **AC6** (R4). Given Pikachu Libre, when it is requested, then `forms` is Pikachu, Pikachu Gmax, Pikachu Libre, Pikachu Starter.
- **AC7** (R3). Given Urshifu Single Strike, then `forms` is Urshifu Single Strike, Urshifu Rapid Strike Gmax, Urshifu Single Strike Gmax, Urshifu Rapid Strike. The last one is listed although its Gmax form comes before it and is equal.
- **AC8** (R3). Given two forms with the same types and abilities saved in a different order, and equal stats, then the second is left out. An ability that is hidden for only one of them makes no difference.
- **AC9** (R3). Given two forms that differ only in one type, in one ability, or in any single one of the six stats, then both are listed.
- **AC10** (R3). Given a form with one type and a form with that type and a second one, then both are listed, whichever comes first. The same goes for a form that has only some of the other's abilities.
- **AC11** (R3). Given two forms without any ability and otherwise equal, then the second is left out. Given that only one of them has no abilities, then both are listed.

**Empty and not found**

- **AC12** (R6). Given Spiritomb, which has no alternate forms, then `forms` is `[]`.
- **AC13** (R6). Given Koraidon, whose four alternate forms all equal it, then `forms` is `[]`.
- **AC14** (R1). Given an unknown name, then the answer is 404, as today.

**Nothing else changes**

- **AC15** (R1). Given a Pokemon with and one without alternate forms, when `general` is requested, then all fields other than `forms` are the same as before the change. The answers of `search` and `random` are the same as before, also without a new field.
- **AC16** (R2). Given a name in other letter case (`CHARIZARD mega x`), then the answer is the same as for the normal spelling.

**Real data**

- **AC17** (R1–R6). Given the development database, when `general` is requested for the Pokemon of the table below, then the lists are those of the table.
- **AC18** (R3–R6). Given the development database, when `general` is requested for the default Pokemon of all 224 species with alternate forms, then 207 lists aren't empty, 17 are, none is longer than 6, and 63 alternate forms are missing from their species' list.

## Business rules and edge cases

- **Why the correction in R3:** with PokeWeakness' rule A2 taken literally, Urshifu Rapid Strike and Toxtricity Low Key disappear, because their own Gmax form comes earlier and is equal. They are the only two in the data. The number 63 in PokeWeakness' contract already counts them as listed.
- **"The same"** compares types and abilities as sets, without their order, slot or the hidden flag. Differences in moves don't count (Morpeko's Hangry mode).
- **Forms without abilities:** PokeAPI has none yet for Darkrai Mega, Magearna Mega, Magearna Original Mega, Zeraora Mega and Zygarde Mega. They are compared like any other, with an empty set.
- **Names are sorted** the same way on every computer, independent of its language and of the database's collation.

Lists to check, measured in the development database on 2027-01-01:

| Requested                                    | `forms`                                                                                                        |
| -------------------------------------------- | -------------------------------------------------------------------------------------------------------------- |
| Raticate                                     | Raticate, Raticate Alola                                                                                       |
| Raticate Totem Alola                         | Raticate, Raticate Alola, Raticate Totem Alola                                                                 |
| Darmanitan Standard                          | Darmanitan Standard, Darmanitan Galar Standard, Darmanitan Galar Zen, Darmanitan Zen                           |
| Meowth                                       | Meowth, Meowth Gmax, Meowth Alola, Meowth Galar                                                                |
| Tatsugiri Curly                              | Tatsugiri Curly, Tatsugiri Curly Mega                                                                          |
| Tatsugiri Droopy Mega                        | Tatsugiri Curly, Tatsugiri Curly Mega, Tatsugiri Droopy Mega                                                   |
| Minior Red Meteor                            | Minior Red Meteor, Minior Blue                                                                                 |
| Toxtricity Amped                             | Toxtricity Amped, Toxtricity Amped Gmax, Toxtricity Low Key Gmax, Toxtricity Low Key                           |
| Rotom Wash                                   | Rotom, Rotom Fan, Rotom Frost, Rotom Heat, Rotom Mow, Rotom Wash                                               |
| Zygarde 50                                   | Zygarde 50, Zygarde Mega, Zygarde 10, Zygarde 10 Power Construct, Zygarde 50 Power Construct, Zygarde Complete |
| Mimikyu Disguised, Keldeo Ordinary, Miraidon | empty                                                                                                          |

## Testing with the development database

The owner allows the developer and the tester to **read** from the development database: the container `pokemon-dev-db` on `localhost:5433`.

- Allowed: running the API against it and sending `GET` requests, and `SELECT` in a read-only transaction.
- Not allowed: the crawler, `dotnet ef database update`, any other write, and stopping, recreating or removing the container or its volume.
- Before a run, check that the connection string points to `localhost:5433`. It never goes into a tracked file.
- If the container isn't running or has no data, AC17 and AC18 are reported as not checked.

Automated tests still use no database, so the gates run without it.

## API notes

`GET /pokemon/general/Charizard` adds:

```json
"forms": [
    { "name": "Charizard", "image": "https://raw.githubusercontent.com/PokeAPI/sprites/master/sprites/pokemon/6.png" },
    { "name": "Charizard Mega X", "image": "https://raw.githubusercontent.com/PokeAPI/sprites/master/sprites/pokemon/10034.png" },
    { "name": "Charizard Mega Y", "image": "https://raw.githubusercontent.com/PokeAPI/sprites/master/sprites/pokemon/10035.png" },
    { "name": "Charizard Gmax", "image": "https://raw.githubusercontent.com/PokeAPI/sprites/master/sprites/pokemon/10196.png" }
]
```

Route and status codes stay as they are.

## Data notes

- No crawler change and no migration. Everything is in `AlternateForms`, `Pokemons` and `PokemonAbilities`.
- The database behind the API must have the migration of contract 004 **and a crawl made after it**. Without the crawl, old rows have an empty kind, so the lists would be wrong or the request would fail. So before deploying: migration, crawl, then this version of the API.

## Effect on consumers

PokeWeakness gets one new field and can ignore it until its contract 002 is done. Nothing it uses today changes. This API is deployed before that version of PokeWeakness.

## Preferences

- The rules are in a service, and only the repository reads the database (`conventions.md`).
- `random` returns the `Pokemon` entity itself, so a new property on that entity would show up in its answer (AC15).
- Load only the forms of the requested species, not the whole table (K10 is about the existing queries and stays as it is).
- The example above is used in a test, the same one as in PokeWeakness.
- Update the harness: `features.md` (general information, and the list of what the API doesn't serve), `map.md` (endpoint table) and idea I3 in `ideas.md`, which keeps only evolutions.

## Open questions

None.

## Changes
