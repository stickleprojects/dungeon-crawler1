# Report: a review persona, and how to run it

2 Jan 2027, for [#172](https://github.com/stickleprojects/dungeon-crawler1/issues/172). The persona is [`review-persona.md`](review-persona.md). Nothing runs it yet: the owner chooses first.

## In short

- **It helps, but it does not replace the owner's review.** On two earlier PRs it was not written from, the first version found 4 of his 26 comments. The same agent without it found none.
- **Recommended: one review in a fresh context with the persona, before the PR opens.** It hands back findings only, and the PR opens once each one is fixed or answered.
- **The built-in code review is the wrong way to run it.** It found none of his 26 comments on #168 and #18, with or without the persona. It looks for bugs, and did find real ones.
- **A script caught 4 of the 16 on #168 for no tokens,** two of which the first version missed. It is worth having as well, for the mechanical rules.
- **One run per case is weak evidence.** A difference of one or two comments means nothing.

## Results

Comments found, of those the owner made on that version. Each cell is my score / a blind scorer's score.

| Way of running it | #168, 16 comments | #18, 10 comments, held out | #10, 16 comments, held out |
|---|---|---|---|
| Fresh agent, no persona | 1 / 1 | 0 / 0 | 0 / 0 |
| **Fresh agent, persona 1** | 5 / 4 | **0 / 1** | **4 / 3** |
| Built-in code review, no persona | 0 / 0 | 0 / 0 | not run |
| Built-in code review, persona 1 | 0 / 0 | 0 / 0 | not run |
| Developer (approximated), no persona | 0 / 0 | 2 / 1 | not run |
| Developer (approximated), persona 1 | 4 / 3 | 0 / 1 | not run |
| Script, mechanical rules | 4 / 4 | 0 / 0 | 2 / 1 |
| Fresh agent, persona 2 | 8 / 6, **fitted** | 1 / 1 | 5 / 5 |

**How to read it**

- **#168 is optimistic for both versions:** the persona was written from those 16 comments.
- **The held-out columns are the fair test.** #10 flatters the persona: `testing-guidance.md` was written from that review, and the persona's author had read the guidance.
- **Persona 2 is the file delivered.** It was revised once, from the #168 misses only, and committed before the held-out reviews were read. It scored at least as well on every PR, but one run cannot show that it is better.

### What was found on #168

My score. P1 and P2 are the fresh agent with persona 1 and 2.

| # | Owner's comment | P1 | P2 | Developer, P1 | Script |
|---|---|---|---|---|---|
| 1 | "Word" in the test needs a better name | yes | yes | yes | |
| 2 | why throw if `stepFails` is false? | | yes | | |
| 3 | step name should be a constant | | | | yes |
| 4 | settings parsed inline in the test | | yes | | yes |
| 5 | what is a "swallowing" game? | | | | |
| 6 | list of journeys is magic strings | yes | yes | yes | yes |
| 7 | test only checks that something came back | yes | yes | | yes |
| 8 | what does this test measure? | | | | |
| 9 | this is an id, not a "Word" | yes | yes | yes | |
| 10 | check that a potion dropped | yes | yes | yes | |
| 11 | check that a monster is what hurt him | | | | |
| 12 | check the count was 1 before | | | | |
| 13 | why two ways to wait or check? | | | | |
| 14 | folder may already exist | | yes | | |
| 15 | combined path is not kept | | | | |
| 16 | is this tied to the desktop? | | | | |

The fresh agent without the persona found only 6. The other three model setups found none. The blind scorer did not count 1 for anyone, nor 14 for P2.

### What it misses

- **Design and "where should this live".** On #18 he said weapon colours belong on the weapon and sizes with the model, asked for LINQ, and noted work that could be cached. No setup raised any of these. The persona has no question about them.
- **Small things beside big ones.** Persona 1 reported deeper faults in the same test or step and dropped his point. Persona 2 makes the reviewer write a line for every item, which helped, but it still marked comments 8 and 11 "clear".

## What else the reviews reported

| Way of running it | Other reports on #168, #18, #10 | Most serious ones checked |
|---|---|---|
| Fresh agent, no persona | 13, 14, 13 | 15 of 15 real |
| Fresh agent, persona 1 | 22, 34, 16 | 15 of 15 real |
| Fresh agent, persona 2 | 38, 67, 31 | 15 of 15 real |
| Built-in code review, no persona | 7, 12 | 10 of 10 real |
| Built-in code review, persona 1 | 8, 11 | 10 of 10 real |
| Developer, no persona | 11, 20 | 7 real, 3 unclear |
| Developer, persona 1 | 19, 31 | 10 of 10 real |
| Script | 7, 2, 35 | 11 real, 1 unclear |

The blind scorer counted these, and checked up to five per review against the code. "Real" means the code does what the report says, not that it is worth fixing. The scorer is the same model as the reviewers, so it may share their blind spots. The rest were not checked.

**One to act on:** every model setup found that on #168 a journey that cannot open stops `journey all`, with no result for it or for the ones after it. The catch still covers only step failures at 5377734.

## Cost

One run on #168. New tokens are counted as in [`plan-self-policing.md`](plan-self-policing.md). Prices are list price; on the subscription this is usage, not a bill.

| Way of running it | New tokens | Price | Minutes |
|---|---|---|---|
| Fresh agent, no persona | 152k | $1.53 | 2.2 |
| Fresh agent, persona 1 | 208k | $2.05 | 2.9 |
| Fresh agent, persona 2 | 255k | $2.61 | 4.0 |
| Built-in code review, no persona | 295k | $2.16 | 3.5 |
| Built-in code review, persona 1 | 305k | $2.24 | 3.4 |
| Developer, no persona, on top of its own work | 29k | $0.39 | 1.1 |
| Developer, persona 1, on top of its own work | 66k | $0.86 | 2.3 |
| Script | 0 | 0 | under a second |

On the smaller PRs, persona 2 took 159k to 193k and $1.65 to $1.96. The time and tokens to fix or answer the findings were not measured. With 30 to 70 items a review, that may cost more than the review.

## Recommendation

The owner's requirement: it need not be a dedicated agent, but the review must not share the developer's context. Sharing fills that context, and a full context becomes another excuse for skipping rules.

| Way of running it | Separate context | Finds his kind of comment | Verdict |
|---|---|---|---|
| Developer applies it | **No** | Some | Ruled out by the requirement, though cheapest |
| Built-in code review | Yes | None | Not for this |
| Fresh context with the persona | Yes | Some | **Use this** |
| Script | Needs none | The mechanical ones | **Use as well** |

**How it would work**

1. The script runs first, so the review does not spend tokens on what it can catch.
2. The change is given to a fresh context with the persona, the diff and the repository. It gets nothing from the developer: no notes, no reasons, no expectations.
3. Only the findings, the reader stops and "not checked" come back. The line-by-line record goes to a file, not into the developer's context.
4. The developer fixes each item or answers it in a line. A reader stop is usually fixed in the code itself, by a better name or a comment.
5. The PR opens when none is left unanswered. One round: after the fixes, look only at the fixes.

**No dedicated agent is needed.** These runs were a plain headless Claude with the persona as its prompt. Take care with subagents: the one that wrote this report was handed copies of the owner's recent messages when it started, and a reviewer given those is not independent.

**It should be the review stage of #160, not one more AI review.** Skip it for changes to documents only, as `plan-self-policing.md` already says.

**Before relying on it,** use it on the next five PRs and count what the owner still finds. If that does not fall, drop it.

## How his later comments add to it

After each of his reviews, sort every comment:

| The comment is | Then |
|---|---|
| Something a script can catch | Propose a check, not a question |
| Covered by a question, but missed | Count it. Change the wording only if it is missed again |
| A new kind of problem | Propose a general question, with his comment as the example |
| About this change only | Nothing |

- **A proposal is a change to `review-persona.md` in a PR,** so his approval of the PR approves it. Nothing else changes the persona. Proposals wait in the improvement queue, as #160 says (AC17).
- **The file stays at about 65 lines.** A new question replaces or joins an old one.
- **Names go to the vocabulary (#171),** not here.
- **Keep some reviews back.** Once a comment has shaped the persona, it can no longer test it. His next reviews are the next fair test.

First candidates, from #18: does this data live with the thing it describes, and is a fixed answer worked out again each time? They are not in the persona.

## How it was tested

- **Isolation.** Each reviewer was a new headless Claude Opus 5.6 in an exported copy of the repository with two commits: the base and the change. It had no later history, no GitHub access, no personal settings or memory, and no word of the owner's comments. The session logs show no reviewer opened anything outside its copy and its own output.
- **Versions.** #168 at 2946c7e, #18 at 37eba5f, #10 at b5209bd (the version with the most comments). #10 has 10 more comments on two other versions, which were not tested. #19 and #20 have one comment each, too few to use.
- **Who wrote the persona.** I had read the held-out comments before writing began. So a fresh agent wrote both versions, from the #168 comments, #171 and the written guidance. I changed one sentence of the first and none of the second.
- **Developer, approximated.** The real author's context could not be reproduced. A fresh agent was told it wrote the change, given `developer.md`, and made to study the code and write a hand-over first. It has none of the author's real history or assumptions, so its score is probably too good.
- **Code review.** `/code-review high --include-nits`. For the persona, the project's `CLAUDE.md` imported it and said every review applies it.
- **Script.** Throwaway, C# only, and not kept. Five rules fired: a repeated text literal, a bare number, a test that only checks something came back, a test that parses text itself, and a bare `Assert.Throws`. It was written after reading the comments, and on #10 it flagged 94 places, so a real one needs tuning.
- **Scoring.** A hit is the same problem at the same place, or expressly the same class. I scored first, knowing the setups. The blind scorer did not know them. We differ by at most two on any cell.

**Not tested:** other models, repeated runs, persona 2 with the other runners, and whether developers act on the findings.

The reviews, persona 1 and the blind scorer's reasons are in [`report-2027-01-02-review-persona/`](report-2027-01-02-review-persona/).
