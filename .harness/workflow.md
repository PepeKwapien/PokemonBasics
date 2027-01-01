# Workflow

Work is driven by **contracts**. The owner describes the requirements and the expected feature, the developer agent implements it against the acceptance criteria, and the tester agent verifies it independently. The flow is taken from the owner's Encore project.

## Hard rules

They apply to every agent and to the main session.

1. **Never commit without the owner's permission.** The same goes for pushing, creating or switching branches, and rewriting history. Permission covers the commit it was given for, not later ones.
2. **Never write to a real database.** Don't run the crawler (it empties every table), `dotnet ef database update` or `database drop`, unless the owner asks for exactly that and names the target database.
3. **Never put a secret in a file git tracks.**

## Roles

| Role | Who | Owns |
| --- | --- | --- |
| Owner | the human | Vision, contracts, decisions, manual review, git, crawls and databases |
| Developer | [`developer` agent](../.claude/agents/developer.md) | Implementing a contract with tests and docs, and arguing the approach |
| Tester | [`tester` agent](../.claude/agents/tester.md) | Checking independently that the contract is met and nothing regressed |

## Files per contract

```
.harness/contracts/<NNN>-<slug>/
    contract.md            the owner's, from templates/contract.md
    developer-report.md    the developer's, from templates/developer-report.md
    tester-report.md       the tester's, from templates/tester-report.md
```

`<NNN>` is the next free three-digit number, `<slug>` is short kebab-case (`001-evolutions-endpoint`). The contract is the source of truth: a change of scope is written into its **Changes** section, so the tester checks what was actually agreed.

Status: `draft` → `ready` → `in-development` → `in-review` → `in-testing` → `done`. Also `blocked` (waiting for the owner's answers).

## When a contract isn't needed

Small fixes (one outdated test, a typo, a config value) are done directly when the owner asks. The hard rules, the gates and the harness updates still apply.

## Steps

### 1. Contract (owner): `/new-contract <idea>`
Creates the folder from the template and fills it in by asking questions. The owner sets `status: ready`. Good acceptance criteria can be checked without guessing: "Given a Pokemon with no evolutions, when I request them, then I get an empty list and status 200".

### 2. Development (developer): `/develop <NNN>`
1. Checks the contract against the harness and the code. A contradiction or a missing rule that would change the data or the responses is a **blocking question**: it stops before writing code. Smaller gaps get a default, recorded as an **assumption**.
2. Plans, implements with tests, runs all gates, updates the harness.
3. Writes `developer-report.md` and sets `status: in-review`.

`/develop <NNN> plan only` agrees on the approach before any code is written.

### 3. Review (owner)
Read the summary, decisions and assumptions, and follow **How to verify manually**. For changes: `/develop <NNN> <feedback>`.

### 4. Testing (tester): `/test-feature <NNN>`
Runs all gates again, checks every acceptance criterion with evidence, reviews the diff, fills gaps in the tests (test files only), brings the facts in the harness up to date (such as the number of tests) and writes `tester-report.md`:

- `PASS`: status `done`.
- `PASS WITH NOTES`: only minor notes; status `done`.
- `FAIL`: a criterion is unmet, a gate fails, or there is a high or medium finding; status `in-development`. Run `/develop <NNN>` to fix it, then test again.

### 5. Merge (owner)
Commit the change together with its contract folder. If the report says so, apply the migration and run a new crawl.

## Keeping the harness alive

- After each contract the harness is up to date without the owner asking: baselines, contract index, features, map. The developer updates it with the change, the tester corrects what its own tests changed or what was missed.
- Something non-obvious an agent learns (a PokeAPI quirk, a new pattern) goes into the matching file in the same change.
- A correction from the owner that should always apply goes into [conventions.md](conventions.md), not only into the chat.
- Keep files short and current; delete what no longer applies.
