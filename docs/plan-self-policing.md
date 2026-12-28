# Plan: a repo that checks itself

29 Dec 2026. Kieron asked how to make this self-policing: scripts do the checking where they can, and anything that takes developers ages, or could be better, gets voted on and then fixed. He should not be the check, and should not see the same mistake twice. Nothing here is built yet. [Four questions](#questions-for-kieron) are at the end.

## In short

1. **Turn on the checks we already have.** `.editorconfig` lists rules, but no build applies its style rules and no warning fails CI.
2. **Add one small script** for our own rules. It runs after each edit, before a PR and in CI.
3. **A mistake is fixed once, together with a check that catches it next time.**
4. **An improvement queue in GitHub issues.** Developers add and vote; three votes start the work.
5. **Stop the reviews that a script can replace,** and stop second rounds.

## What we have, and what the numbers say

Measured on 29 Dec.

| Finding | Why it matters |
|---|---|
| `.editorconfig` marks unused assignments as a warning, but main has one (`WindUpBehaviour.cs`, line 15). It shows only with `EnforceCodeStyleInBuild` on, which is set nowhere | The rule exists and nothing runs it |
| `World.cs` grew from 393 to 1010 lines in four days before a review caught it. Splitting it then took a 2,253-line PR (#100) | A size limit would have stopped it on day one |
| The guidance says each test states how it would break. There are 1,586 tests and 720 "Breaks if" comments | Written rules drift when nothing checks them |
| 112 PRs merged in about six days. 13 had an approval dismissed, so he had to approve again | Pushing after his approval costs him a second go on the phone |
| The bans on `partial`, `is { }` and `Assert.Throws<FormatException>` have no breaches today | They can become checks now, with nothing to clean up |

Working well, and kept: the 90% coverage gate, `PlatformMathGuardTests`, the reference-map hash, the "only developers edit C#" hook, the CPU guard on tests, the map checks, and the single `CI gate` job.

## 1. Which rules a script can check

**Where checks run.** The same rules run in all three places, so nobody learns two sets.

| When | What runs | Aim |
|---|---|---|
| At edit | A hook runs `tools/check_rules.py` on the one file just changed and tells the agent straight away | Under 1 second |
| Before a PR | `tools/pre-pr.sh`: the rules on all changed files, a build with warnings as errors, then `tools/test-changed.sh` | A few minutes |
| In CI | The rules in the `Detect changes` job, which runs on every PR; the build and tests as now | Cannot be skipped |

CI is the real gate. The first two only make the answer come sooner.

**Can be checked**

| Rule | Check | State |
|---|---|---|
| Unused code and usings, `readonly` fields, name style (`_field`, `IThing`) | Built-in .NET analyzers | Listed in `.editorconfig`; needs turning on |
| No compiler warnings | Warnings fail the CI build | New setting |
| Core has no MonoGame, clock or file access; tests never touch the real disk | Microsoft's banned-API analyzer: a list of forbidden calls per project | New package, build only |
| Same maths on every platform | `PlatformMathGuardTests` | Exists |
| No `partial`, no `is { }` | `check_rules.py` | New |
| A class with too many jobs | Size limit of 300 lines a file in `src/`. A file already over it may shrink, not grow (today only `PlayController`, just over) | New; a hint, not proof |
| Each new test says how it would break | A "Breaks if" comment on tests the PR adds; old tests are left alone | New |
| A bad-input test names the wrong value | Ban bare `Assert.Throws<FormatException>` | New |
| Nothing public needs `private/` | Search code, project files and scripts for the path; refuse a tracked file under `private/` | New |
| Package versions live in one place | Refuse a version number inside a single project file | New; the 8 MonoGame lines in 5 project files move first |
| Units, not feet or metres | Word search in comments | New; 27 lines to look at first |
| Maps are valid | `MapCheck` and the shipped-map tests | Exists |
| 90% of lines tested | Coverage gate | Exists |

**Cannot be checked well by a script.** These are what a review is for:

- Does the class really have one reason to change?
- Does the test prove what its name says? (Coverage cannot tell.)
- Is the name right? The **naming skill**, being built separately, covers this: a fresh agent picks a name from a description of the purpose. This plan only points to it.
- Is bad input dropped silently?
- Is a number "magic", or a formula written twice? Tools exist but raise many false alarms, so not at first.
- Is it the right behaviour for the game? That one is Kieron's.

**Known gap.** The C# hook cannot see a file rewritten by a shell command. CI still checks the result, so the gap is about who edited, not about quality. Leave it.

## 2. From mistake to check

When a mistake is found, by anyone:

1. Fix it, and search for the same mistake elsewhere.
2. Pick the strongest check that fits, in this order:
   1. make it impossible (a type, a required value);
   2. turn on an existing analyzer rule;
   3. add a line to `check_rules.py`, or a test;
   4. only if none fits, one line in the guidance and in the review questions.
3. Prove the check: it must fail on the old mistake.
4. When a check covers a rule, shorten the guidance to one line that names the check. The guidance should get shorter over time, not longer.

**When:** the first time if Kieron found it, the second time if an AI review did. If the check is quick, it goes in the same PR as the fix. If not, it goes in the queue.

**Bad checks go too.** A check that is wrong twice is fixed or removed. An exception needs its reason written at the line.

## 3. The improvement queue

### Where it lives

| | One file in the repo | GitHub issues |
|---|---|---|
| Adding or voting | A commit and a PR each time, with his approval | One command |
| Several agents at once | Merge conflicts | Fine |
| On his phone | Hard to read | Easy, and he can react |

**Pick: issues, with the label `improve`.** One catch: every agent here posts as the same GitHub user, so agents' 👍 reactions would count once in total. **An agent votes with a comment; Kieron votes with a reaction.**

### How it works

A small script, `tools/improve.py`, does the bookkeeping:

- **Add:** what happened, minutes lost, a suggestion if there is one.
- **Vote:** the PR or task it happened in, and minutes lost. A vote means "this cost me time too", not "nice idea". Each task counts once.
- **Next:** prints the item to work on, or says why nothing may start.

The developer agent's instructions get one line: at the end of a task, look at the list, then vote for or add what slowed you down (at most two).

**An item starts when** it has 3 votes from different tasks (the first report counts as one), or 2 votes and 60 minutes lost in total. Kieron's 👍 starts it at once; his 👎 closes it.

**Safety:** the repo is public, so anyone can open an issue or comment. The script reads only what our own agents and Kieron wrote. Nothing from `private/` goes in an issue.

### Who does the work

There is no separate ticket role. A stronger model designs only what needs a design; the cheaper developer agent builds everything.

**Straight to the developer (Sonnet) if all three are true:**

1. the fix can be said in one sentence;
2. it stays in one place (one script, one check, one doc, or one class and its tests);
3. we know which check or test will show that it works.

**Otherwise a stronger model (Opus) designs it first.** Always for a new package, a change to CI or to a check others rely on, or a choice between ways to do it. It writes the design as a comment of about one screen: what to change, what not to, how we know it worked. It may also say "not worth it" and close the item. Then the developer builds it.

If a developer gets stuck on a "simple" item, it stops and the item goes to design. It does not try a second time.

**Cost.** From this project's past agent runs, at today's API list prices. These are estimates; on a subscription they count as usage, not a bill.

| Part | Typical cost | Based on |
|---|---|---|
| Build, Sonnet | $1.15 and about 30 minutes | Middle of 120 runs; the dearest was $8.10 |
| Design, Opus | $1.20 to $3.40 | 7 planning runs |
| Design, Fable | About $2.40 to $6.80 | Not measured: twice Opus's price, same amount of work |
| One review, Opus | About $1 | 19 runs, $0.50 to $2.75 |

So a simple item costs about **$2**, one with an Opus design about **$3.50 to $5.50**, and one with a Fable design about **$4.50 to $9**.

### Limits

- **One item at a time,** and at most **3 started in any 7 days**. The script refuses more.
- **No new start once the last 7 days' items have cost $15.**
- **A run stops at 90 minutes** and reports what is left.
- **At most 20 open items.** When full, an agent can only vote. An item with no vote for 30 days closes.
- **Game work goes first.** The queue is used when no approved game work is waiting.
- **No breeding:** work on an item cannot add new items. It may note one in its report.
- **No self-approval:** the agent that built it does not review it, and no agent approves a PR or changes its own limits.

**What needs Kieron:** anything a player would see or feel, a new package, CI and release changes, weakening or removing a check, changes to these limits, and spending over them. A PR that touches a check says so in its first line.

### Is it helping?

A script writes these once a week, into one pinned issue:

| Measure | Now | Want |
|---|---|---|
| Mistakes found in review that a check could have caught | Not counted yet | Falling to zero |
| PRs where he had to approve again | 13 of 112 | Under 3 in 100 |
| Review rounds per PR | Not counted yet | 1 |
| Developer run: middle time and cost | 32 minutes, $1.13 | Lower, for similar work |
| Queue spend against minutes lost in the votes | None yet | Saves more than it costs |

After four weeks, or ten finished items: if the measures have not moved, stop the queue and keep the checks.

## 4. Reviews to stop doing

| Stop | Instead |
|---|---|
| AI reviews that go through the whole guidance | The checks do it. The review asks only the questions in [section 1](#1-which-rules-a-script-can-check) that a script cannot answer |
| Second and third full rounds | One round. After the fixes, look only at the fixes |
| Reviewing PRs that only move or rename code | The build, the tests and the before-and-after picture comparison (`tools/verify/lookgame-artefacts.sh`) |
| An AI review of a docs-only PR | None. A plan gets Kieron's answers |
| Big "assess everything" reviews | The size limit and checks on every PR. Do one only if the measures get worse |
| Asking Kieron before the work is finished | Ask when CI is green and the review is done, then do not push again |
| Kieron reading code | The PR starts with what changes for the player, a picture if it shows, and any choice for him. His click means "I want this", not "I checked the code" |
| Ticking the guidance boxes in the PR template | Remove each box that a check covers. Keep "Not verified, and why" |

## 5. Build steps

Each is one PR by a developer agent. **S** is about one typical run (30 minutes, $1 to $2); **M** is about two. His approval time is extra.

| # | Step | Size |
|---|---|---|
| 1 | Turn on the analyzers we already list, make warnings fail CI, fix what appears. Core and the bots show one breach. Unused usings, and the client, tests and tools, are **not measured**, so this could grow | M |
| 2 | `tools/check_rules.py` with its own tests, in CI: `partial`, `is { }`, size limit, `private/`, package versions, "Breaks if", bare `Assert.Throws` | M |
| 3 | The edit hook and `tools/pre-pr.sh` | S |
| 4 | The queue: label, `tools/improve.py` with tests, the line in the developer's instructions | M |
| 5 | Review changes: shorter PR template, the review questions, shorter guidance | S |
| 6 | The banned-API list for Core and the tests | S |
| 7 | The weekly numbers, including cost per run | S |

Steps 1 to 3 help on their own, even if the queue is never built. Step 4 does not depend on them. Step 5 waits for 1 and 2, so that no review stops before its check exists.

**Later, through the queue:** try mutation testing on Core. It breaks the code on purpose and sees whether a test notices, which is the only automatic way to find tests that cannot fail. It is slow, so perhaps weekly.

## Questions for Kieron

1. **May docs-only PRs merge without your approval once CI is green?** That was 18 of the 112. *Recommended: yes,* except plans, `DECISIONS.md`, `CLAUDE.md` and the guidance files, which steer the agents. Everything else still waits for you. It needs a change to `CODEOWNERS` and your word that agents may turn on auto-merge for these; we would try it on one PR first.
2. **May a voted item start without asking you?** *Recommended: yes* for scripts, checks, tests and docs. Anything under "What needs Kieron" still asks first.
3. **Which model designs?** *Recommended: Opus,* and Fable only when an Opus design has failed once. Fable costs about twice as much.
4. **Is the limit right: 3 items and $15 in any 7 days?** *Recommended: yes* for the first four weeks, then set it from the numbers.
