# Pokemon Basics

A relational Pokemon database built by crawling PokeAPI, and a REST API serving it to other projects (PokeWeakness). .NET 10, EF Core, Postgres.

## The harness: read before changing code

`.harness/` is the project's shared knowledge. Read what your task needs before writing code; it overrides general habits.

| File | Read it for |
| --- | --- |
| [project.md](.harness/project.md) | Vision, consumers, **priorities when things conflict**, glossary |
| [map.md](.harness/map.md) | Projects, endpoints, configuration, how to run, migrations |
| [features.md](.harness/features.md) | What exists and how it behaves; contract index |
| [crawler.md](.harness/crawler.md) | How PokeAPI data becomes rows: order, names, evolutions |
| [conventions.md](.harness/conventions.md) | How code is written here, and the decisions already made |
| [quality.md](.harness/quality.md) | Gates (commands), definition of done, known issues |
| [workflow.md](.harness/workflow.md) | Contract → developer → owner review → tester |

## Non-negotiables

- **Never commit, push or switch branches without the owner's permission.**
- **Never run the crawler, `dotnet ef database update` or `database drop`** unless the owner asks for exactly that and names the database. The crawler empties every table.
- No secrets in tracked files.
- Don't break PokeWeakness: existing routes and response fields change only when a contract says so. `../PokeWeakness` is read only.
- New logic gets tests, including failure paths. Never weaken or delete a test to make it pass.
- All gates in `quality.md` pass before handing over; a gate that wasn't run is reported as not run.
- Stay in scope; note other problems as follow-ups.
- When behavior changes, update the matching `.harness` file in the same change.

## Keep output short

- One short line before each step; no narration, no recap of what the tools showed.
- Use the quiet gate commands in `quality.md`; on a failure look only at the failing part.
- Read the section you need of a large file; don't re-read what you just wrote.
- Reports: facts, decisions and evidence (a test name, `file:line`, a one-line excerpt), never pasted logs.

## Commands

- `/new-contract <idea>`: draft a feature contract with the owner.
- `/develop <NNN> [plan only | feedback]`: the developer agent implements, revises or fixes a contract.
- `/test-feature <NNN>`: the tester agent verifies it and gives a verdict.
