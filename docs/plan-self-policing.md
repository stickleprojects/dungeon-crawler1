# Plan: a repo that checks itself

29 Dec 2026. Kieron asked how to make this self-policing: scripts do the checking where they can, and anything that takes developers ages, or could be better, gets voted on and then fixed. He should not be the check, and should not see the same mistake twice. Nothing here is built yet. He answered three of the four questions the same day; [one is still open](#still-open-which-docs-may-merge-without-his-approval).

## In short

1. **Turn on the checks we already have.** `.editorconfig` lists rules, but no build applies its style rules and no warning fails CI.
2. **Add one small script** for our own rules. It runs after each edit, before a PR and in CI.
3. **A mistake is fixed once, together with a check that catches it next time.**
4. **An improvement queue in GitHub issues.** Developers add and vote; enough votes get an item assessed. **No work starts, and no tokens are spent on it, until Kieron approves its cost.** Costs are in thousands of tokens (k).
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
- Is the name right? The **naming skill** (`.claude/skills/naming`) covers this: a fresh agent picks a name from a description of the purpose.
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
- **Request, approve and ledger:** posts the list for Kieron, reads his answer, and keeps the [cost ledger](#the-cost-ledger).
- **Next:** prints the approved item to work on, or says why nothing may start.

The developer agent's instructions get one line: at the end of a task, look at the list, then vote for or add what slowed you down (at most two).

**An item is assessed when** it has 3 votes from different tasks (the first report counts as one), or 2 votes and 60 minutes lost in total. Kieron's 👍 on an item gets it assessed at once; his 👎 closes it. Votes never start the work itself.

**Safety:** the repo is public, so anyone can open an issue or comment. The script reads only what our own agents and Kieron wrote. Nothing from `private/` goes in an issue.

### From votes to finished

| Step | Who | Spends |
|---|---|---|
| 1. File and vote | The agent whose task was slowed | Next to nothing |
| 2. Assess: which level, why, and what it should cost | Haiku, the cheapest model | About 50k, at most 100k ([why](#where-the-figures-come-from)) |
| 3. **Approve** | **Kieron** | Nothing |
| 4. Design, if the level needs it | Opus | Within the approved amount |
| 5. Build | Developer agent (Sonnet) | Within the approved amount |
| 6. Review, then the PR as usual | Opus, then Kieron | Within the approved amount |

Step 2 is the only paid work before his approval: it is what he asked for, so that the expensive models are not used at the wrong level. It reads the issue and the files it names, nothing more. It runs once for each request, and its cost goes in the ledger.

### The levels

The assessment picks one level by three tests:

1. the fix can be said in one sentence;
2. it stays in one place (one script, one check, one doc, or one class and its tests);
3. we know which check or test will show that it works.

| Level | When | Estimate, new tokens | Stops at |
|---|---|---|---|
| **Simple:** the developer builds it | All three are true | 340k | 550k |
| **Opus design,** then the developer builds it | Any is false or in doubt. Always for a new package, a change to CI or to a check others rely on, or a choice between ways to do it | 610k | 870k |
| **Fable design,** then the developer builds it | Only after an Opus design has failed: the developer could not build from it, or it was built and did not solve the problem | 610k | 870k |

The design is a comment of about one screen: what to change, what not to, how we know it worked. It may also say "not worth it" and close the item.

Fable's tokens cost twice Opus's at list price, so its 610k is dearer than Opus's 610k. The request says so.

### What a "k" counts

**The headline figure is new tokens:** everything the model reads for the first time, plus everything it writes.

| Kind | What it is | In the headline? |
|---|---|---|
| Input | Text sent without being stored for reuse; almost nothing here | Yes |
| Cache write | Text read for the first time and stored: the task, files, test output | Yes; most of the figure |
| Output | What the model writes, its thinking included | Yes |
| Cache read ("re-read") | The same conversation, read again at every step | **No, shown beside it** |

**Re-reads are left out because they swamp everything:** 95% of all tokens in the build runs. A small task with many short steps looks huge. But they are not free: at list price they are about a third of what the builds cost. So the ledger always shows them in their own column.

New tokens are still a fair measure to stop on: across the build runs they rise and fall almost exactly with the list price (correlation 0.95).

### Where the figures come from

Claude Code's own records of this project's agent runs, 22 to 29 Dec. New tokens per run:

| Part | Runs | Middle run | 3 in 4 were under | Largest |
|---|---|---|---|---|
| Build, Sonnet | 121 | **196k** | 352k | 1,385k |
| Design, Opus | 9 planning runs | **277k** | 327k | 656k (the run that wrote this plan) |
| One review, Opus | 24 | **140k** | 192k | 470k |
| Design, Fable | None yet | Assumed the same as Opus | | |

What the middle run is made of (each column has its own middle, so they do not add up exactly):

| Part | Input | Cache write | Output | Re-read, not in the headline | List price |
|---|---|---|---|---|---|
| Build, Sonnet | 0.1k | 162k | 31k | 3,580k | $1.16 |
| Design, Opus | Under 0.1k | 224k | 39k | 1,900k | $2.33 |
| One review, Opus | Under 0.1k | 128k | 15k | 696k | $1.07 |

- **Estimate** = the middle runs added up. Simple: build and review, 196 + 140, about 340k. With a design: 277k more, about 610k.
- **Stops at** = the "3 in 4" figures added up: 352 + 192, about 550k; with a design 327k more, about 870k. So a normal item fits, and an unusually large one stops and asks.
- **Re-reads to expect on top:** about 4,300k for a simple item and 6,200k with a design.
- **List price, for comparison only:** about $2.20 simple, $4.60 with an Opus design, $6.90 with a Fable design. On a subscription this is usage, not a bill.
- **The assessment is a guess,** as none has been run. Haiku's 48 naming runs here took 25k in the middle and 41k at most, without opening a file; reading the issue and a few files should about double that. It costs about one cent.

These runs were full-size game work and plans, so queue items may turn out smaller. Once ten items are done, the ledger replaces these figures.

### Approving from a phone

One pinned issue, **"Improvements: approve and costs"**, holds both the requests and the ledger. At most once a day, between 07:00 and 22:00, and only if something is waiting, the script adds one comment:

> **A.** Test script reruns everything after a one-line change (#131). 4 votes, 95 minutes lost.
> Simple: one script, and its own test shows it works. **About 340k, stops at 550k.**
>
> **B.** Two sessions fight over the emulator (#127). 3 votes, 70 minutes lost.
> Opus design: there are several ways to do it. **About 610k, stops at 870k.**
>
> Both: about 950k, 1,420k at most. Approved so far: 4,200k. Used so far: 2,900k. *New tokens; re-reads are in the ledger.*

*(The items and figures are made up.)*

- **👍 on the comment** approves everything in it.
- **A reply such as "A"** approves only that one. "No B" closes B.
- **No answer means no.** The items wait and are not chased.

One approval covers design, build and review, up to the "stops at" amount. The script accepts only Kieron's own GitHub account. A list is never edited after it is posted, so what he approved cannot change; a new amount is a new request.

### When it goes wrong

Work stops, and what is left is written on the issue, when any of these is true:

- **Wrong level:** a "simple" item turns out to need a design. The developer stops at once and does not try to design it.
- **Over the estimate:** the item reaches its "stops at" amount. The agent checks the running count of new tokens at each commit. We will also try a hook that blocks further work at the limit; until that is proven, a run can go slightly over.
- **An Opus design has failed.** Fable is a new request, never automatic.

To go on, it needs a **new request** showing what was already spent, what was learned, the new level and the new amount. An item may come back once. After a second stop it closes, unless Kieron asks for it.

If an "Opus design" item turns out to be simple, the designer says so and the developer builds it under the same approval, for less.

### The cost ledger

It is the text of the pinned issue, and the script rebuilds it from the items each time, so two agents cannot overwrite each other.

| Item | Level | Approved, at most | Estimate | Actual, new tokens | Re-read | State |
|---|---|---|---|---|---|---|
| #131 (made up) | Simple | 4 Jan, 550k | 340k | 290k | 3,900k | Done |
| #127 (made up) | Opus design | 4 Jan, 870k | 610k | Not measured | Not measured | Done |
| Assessments (2) | | | 100k | 95k | 20k | |
| **Total** | | **1,420k** | **1,050k** | **385k, and 1 item not measured** | **3,920k** | |

Opening an item shows its split: input, cache write, output and re-read, for each model used. The list price is there as a note.

**How the actual is measured:** Claude Code keeps a record of each agent run on this laptop, with the model and the four token counts for every reply. The script finds the runs started for an item by its number and adds them up, counting each reply once.

**What it cannot measure:**

- the real effect on a subscription's limits: Anthropic's own weighting of models and re-reads is not in the records;
- the share of the main session that started the agent and read its report;
- runs on another machine, or whose record has been deleted;
- Kieron's time.

A missing figure is shown as "not measured", never as zero. GitHub's build machines cost nothing here, because the repo is public.

### Limits

- **Nothing is spent without approval,** apart from the assessment. There is no weekly allowance.
- **One item at a time.** Approved items wait their turn, and approved game work goes first.
- **At most 20 open items.** When full, an agent can only vote. An item with no vote for 30 days closes.
- **No breeding:** work on an item cannot add new items. It may note one in its report.
- **No self-approval:** the agent that built it does not review it, and no agent approves a PR, a cost, or a change to these limits. Agents never react or reply as Kieron.
- **A cost approval is not a PR approval.** The finished PR still needs his click, and it says in its first line if it touches a check.

### Is it helping?

A script writes these once a week, into the same pinned issue. It uses no model, so it costs nothing:

| Measure | Now | Want |
|---|---|---|
| Mistakes found in review that a check could have caught | Not counted yet | Falling to zero |
| PRs where he had to approve again | 13 of 112 | Under 3 in 100 |
| Review rounds per PR | Not counted yet | 1 |
| Developer run: middle time and new tokens | 33 minutes, 196k | Lower, for similar work |
| Actual cost against the estimate, from the ledger | None yet | Within the estimate for most items |
| Items assessed at the wrong level | None yet | At most 1 in 10 |
| Ledger total against minutes lost in the votes | None yet | Saves more than it costs |

After four weeks, or ten finished items: if the measures have not moved, stop the queue and keep the checks.

## 4. Reviews to stop doing

| Stop | Instead |
|---|---|
| AI reviews that go through the whole guidance | The checks do it. The review asks only the questions in [section 1](#1-which-rules-a-script-can-check) that a script cannot answer |
| Second and third full rounds | One round. After the fixes, look only at the fixes |
| Reviewing PRs that only move or rename code | The build, the tests and the before-and-after picture comparison (`tools/verify/lookgame-artefacts.sh`) |
| An AI review of a docs-only PR | None. Kieron still approves it, unless the [open question](#still-open-which-docs-may-merge-without-his-approval) changes that |
| Big "assess everything" reviews | The size limit and checks on every PR. Do one only if the measures get worse |
| Asking Kieron before the work is finished | Ask when CI is green and the review is done, then do not push again |
| Kieron reading code | The PR starts with what changes for the player, a picture if it shows, and any choice for him. His click means "I want this", not "I checked the code" |
| Ticking the guidance boxes in the PR template | Remove each box that a check covers. Keep "Not verified, and why" |

## 5. Build steps

Each is one PR by a developer agent. **S** (small) is one typical build and its review, about **340k** new tokens; **M** (medium) is two, about **680k**. All eight together are about **3,700k** (roughly $25 at list price). Kieron's rule covers these too: **no step starts until he approves it**, and each goes in the ledger.

| # | Step | Size |
|---|---|---|
| 1 | Turn on the analyzers we already list, make warnings fail CI, fix what appears. Core and the bots show one breach. Unused usings, and the client, tests and tools, are **not measured**, so this could grow | M |
| 2 | `tools/check_rules.py` with its own tests, in CI: `partial`, `is { }`, size limit, `private/`, package versions, "Breaks if", bare `Assert.Throws` | M |
| 3 | The edit hook and `tools/pre-pr.sh` | S |
| 4 | The queue: label, `tools/improve.py` with tests (add, vote, request, approve, next), the assessment, the pinned issue, the line in the developer's instructions | M |
| 5 | Measuring what a run cost, and the ledger; try the hook that stops at the limit | S |
| 6 | Review changes: shorter PR template, the review questions, shorter guidance | S |
| 7 | The banned-API list for Core and the tests | S |
| 8 | The weekly numbers | S |

Steps 1 to 3 help on their own, even if the queue is never built. Step 4 does not depend on them, but no item may start before step 5, because its cost could not be tracked. Step 6 waits for 1 and 2, so that no review stops before its check exists.

**Later, through the queue:** try mutation testing on Core. It breaks the code on purpose and sees whether a test notices, which is the only automatic way to find tests that cannot fail. It is slow, so perhaps weekly.

## Still open: which docs may merge without his approval?

Kieron asked: "What docs are covered by this?" **Until he decides, every PR waits for him, as now.** This is the list we suggest.

| Could merge once CI is green | Always waits for Kieron |
|---|---|
| `README.md`, `tools/tiled/README.md`, `tools/ci/fxccs/README.md` | `CLAUDE.md`, `PROMPT.md` and everything in `.claude/` and `.github/`: they steer the agents and the checks |
| `ROADMAP.md` | `DECISIONS.md` and `docs/archive/`: the record of what he decided |
| How-to: `docs/testing-shaders.md` | Guidance: `docs/coding-guidance.md`, `docs/game-guidance.md`, `docs/testing-guidance.md` |
| Finished reports and measurements: `docs/report-*.md`, `docs/performance-*.md`, `docs/map-size-cost-*.md`, `docs/playtest-*.md`, `docs/spike-*.md`, `docs/pr1-new-throws.md` | Every plan: `docs/plan-*.md` |
| The pictures those reports use: `docs/spike-evidence/`, `docs/shader-loops-before-after.png`, `docs/wall-shadows-before-after.png` | Game design: `docs/bestiary.md`, `docs/bestiary/`, `docs/enemy-designs.md`, `docs/enemy-designs/`, `docs/to-check-next-playtest.md` |
| | Licence files, all code, and **any file not in the left column**, new ones included |

If a PR touches even one file on the right, all of it waits.

**How much it saves:** 18 of 112 merged PRs were docs-only. With this list 7 of them could have merged alone, and 6 of those changed only `ROADMAP.md`. Without `ROADMAP.md` it is just 1.

**Recommended: yes, with `ROADMAP.md` in the list.** A line in the roadmap starts no work and spends nothing, because he approves both separately. If he would rather keep the roadmap, drop the whole idea: one PR is not worth a new rule.

It needs a change to `CODEOWNERS`, and his word that agents may turn on auto-merge for these files. We would try it on one PR first.

## What Kieron decided (29 Dec)

| Question | His answer | In the plan |
|---|---|---|
| May a voted item start without asking? | "No expenditure without approval" | Votes only get an item assessed. Design, build and review wait for his approval |
| Which model designs? | "Agreed, but can we get an assessment before all the tokens are used in the wrong level?" | Opus designs, Fable only after an Opus design has failed. A cheap assessment comes first, and work stops if the level was wrong |
| Is 3 items and $15 a week the right limit? | Read as "Everything gets approval, keep track of costs approved so far" | No allowance. Approval per item, and a ledger |
| How should costs be shown? | "Tokens in k, given you are producing an estimate in usd it must be based on something" | Every figure is in k of new tokens, with [what is counted](#what-a-k-counts) and [the runs behind it](#where-the-figures-come-from) |
