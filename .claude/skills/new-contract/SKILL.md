---
name: new-contract
description: Create a new Pokemon Basics feature contract in .harness/contracts/ from the template and help the owner fill it in with clarifying questions.
argument-hint: <short description of the feature>
disable-model-invocation: true
---

The owner wants to write a new feature contract: $ARGUMENTS

0. The description is the owner's free-form idea, from one line to several paragraphs. If it is empty, ask them to describe the feature in their own words (what should become possible, for which project, and why) and wait.
1. Read `.harness/workflow.md`, `project.md`, `features.md`, `conventions.md` (its decisions) and `templates/contract.md`; also `crawler.md` when new data is needed.
2. Pick the next free number from the folders in `.harness/contracts/` (start at `001`) and a short kebab-case slug. Create `.harness/contracts/<NNN>-<slug>/contract.md` from the template.
3. Draft what the description already tells you, using the glossary terms. Check whether the data is already in the database or needs a change to the crawler, and whether an existing response changes for PokeWeakness.
4. Ask the owner the questions that most change the outcome, in one round with AskUserQuestion (at most 4): rules, limits, what's out of scope, not found and empty behavior, whether a new crawl is acceptable. Put a recommended option first. Don't ask about implementation details the developer can decide.
5. Fill in the answers. Every acceptance criterion is observable ("Given / When / Then"), includes failure and empty cases, and is tied to a requirement. What is still undecided goes under Open questions.
6. Leave `status: draft`, add a row to the contract index in `.harness/features.md`, and show the owner the path with a short summary. Tell them to set `status: ready` and run `/develop <NNN>` when they're happy with it.

Don't write any code, and don't commit.
