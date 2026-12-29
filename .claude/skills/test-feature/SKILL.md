---
name: test-feature
description: Run the tester agent on an implemented Pokemon Basics feature contract and report its verdict.
argument-hint: <contract number or folder>
disable-model-invocation: true
---

Arguments: $ARGUMENTS

1. Resolve the contract folder from the argument: a number (`3` or `003`), a slug, or a path under `.harness/contracts/`. If it doesn't match exactly one folder, list the available contracts and stop.
2. If it has no `developer-report.md` with the status `implemented`, tell the owner the contract hasn't been developed yet and stop.
3. Launch the Agent tool with `subagent_type: "tester"`, giving the contract folder. Add nothing about what to check.
4. When it returns, relay the verdict, the high and medium findings (one line each), the tests it added, the gate results, and a link to `tester-report.md`. On `FAIL`, offer to run `/develop <NNN>`. On a pass, remind the owner to commit the change together with the contract folder, and of any migration or new crawl it needs.

Don't fix anything yourself in this session, and don't commit.
