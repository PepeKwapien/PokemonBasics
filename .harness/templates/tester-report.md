# Tester report: <NNN> <Title>

**Verdict:** PASS | PASS WITH NOTES | FAIL
**Date:** YYYY-MM-DD
**Diff reviewed:** `<merge-base sha>..working tree`, N files

## Summary

<!-- 2–4 sentences: is the contract met, is it safe to merge, the most important finding. -->

## Quality gates (run by the tester)

| Gate | Result |
| --- | --- |
| Build | |
| Tests | |
| Migrations | |
| API started and called | |

## Acceptance criteria

| AC | Result | Evidence |
| --- | --- | --- |
| AC1 | ✅ met / ❌ not met / ⚠️ unverifiable | test name, `file:line`, or command output |

## Findings

<!-- By severity. Only real problems introduced or exposed by this change.
     high: wrong data or behavior, data loss, secret exposed, AC unmet, consumer broken without the contract saying so.
     medium: likely bug in an edge case, missing required test, a crawl that can fail on real data.
     low: convention break, naming. -->

### F1 (high): <title>
- **Where:** 
- **What happens:** 
- **Reproduce:** 
- **Suggested fix:** 

## Test coverage

<!-- Covered / not covered. Tests the tester added.
     A test that fails because of a bug is not left in the tree: paste it under its finding. -->

## Safety and compatibility checklist

<!-- The checklist from quality.md: each item ticked, failed, or n/a with a note. -->

## Harness docs

<!-- Accurate after this change? What is missing? -->

## Notes and follow-ups

<!-- Non-blocking observations; existing issues with their K-number from quality.md. -->
