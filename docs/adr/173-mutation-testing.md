# 173. Mutation testing of Core, informing and not blocking

## Status

Accepted, 2 Jan 2027.

## Context

A test can pass without proving what its name says; Kieron found several in the review of #168, and only reading and the odd planted fault checked for it. Issue #173.

## Decision

Kieron: Stryker.NET on `src/Game.Core`, and on the changed code of a PR in CI, without slowing the required checks. He chooses later whether a score blocks a PR.

The agent chose, and Kieron may change:

- Stryker.NET 5.3.0 (Apache-2.0), a local tool pinned in `dotnet-tools.json`. It is used to build and test only.
- The default `vstest` runner, which works with the repo's xunit 2 tests; the other, `mtp`, is marked preview.
- One command, `tools/run-mutation-tests.sh`; its settings are in `tests/Game.Core.Tests/stryker-config.json`.
- A workflow of its own, `mutation.yml`, outside `CI gate`, with no score that fails it.
- Only the Core tests judge the mutants.

## Consequences

- The first score is 81.4%; see the [report](173-mutation-testing/report.md) and the [faults no test noticed](173-mutation-testing/core-survivors.txt). That list is a record of one day, not a file to keep up to date.
- "Changed code" means every mutant in a changed file, not only in changed lines. A changed test file re-runs the mutants its tests cover, and a changed file in the test project that is not C# (the Stryker settings, `pinned-balance.cfg`) re-runs all of them.
- A fault that only the bot, client or playtester tests would notice is listed as unnoticed.
- The build's CPU guard covers `dotnet test`, not Stryker: on the shared laptop, run the script through `heavy` by hand.
