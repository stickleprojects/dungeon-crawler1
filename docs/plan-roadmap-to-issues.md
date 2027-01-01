# Plan: move the roadmap into GitHub issues

Draft, 1 Jan 2027. Nothing here is decided. It extends `docs/ways-of-working.md` (issues, state labels, ADRs); anything it does not mention stays as that document says.

## Why

`ROADMAP.md` is 109 lines but about 6,300 words: each item is a paragraph. `Next` holds 71 of them, mixing features, bugs, debt, finished work and standing warnings, with no priority or milestone. Every PR is asked to edit it.

## What lives where

| Thing | Home |
|---|---|
| A piece of work: need, benefit, acceptance criteria | Issue |
| Where it is up to | State label (`refine`, `ready`, `approved`, `building`, `blocked`) |
| What release it is in | GitHub milestone |
| How soon | Priority label |
| A large feature | Parent issue with one sub-issue per buildable step |
| Direction: the goals, in order | `ROADMAP.md`, about one screen |
| Long design (`docs/plan-*.md`, `docs/bestiary.md`) | Stays in `docs/`, linked from issues |
| Decisions | `docs/adr/` |
| How the game behaves now | `README.md` (a closed issue is history, not a specification) |

## Labels

Existing state labels are unchanged.

| Group | Labels | Rule |
|---|---|---|
| Kind | `bug`, `enhancement`, `debt` (new), `idea` (new) | exactly one |
| Priority | `P1` next up, `P2` this milestone, `P3` some day (all new) | exactly one |

Area labels (rendering, Android and so on) are left out until a search needs them.

## Milestones

A milestone is an outcome you can play, with one sentence saying when it is met. No milestone means backlog. The first two (Kieron agreed, 1 Jan 2027; created):

- **v0.2, Level 1:** the nine-room maze, level order and save slots, played on the phone.
- **v0.3, Cinder Halls:** the second themed level and its monsters.

## Order within a milestone

Priority is only the coarse sort. Each milestone has one **tracking issue**, titled after it, with the milestone's items as its sub-issues. **The order of the sub-issues is the order of work:** drag to change it. Agents can read the list through GitHub's API, which they cannot do with the project board's order.

The next item is the first open sub-issue of the earliest open milestone that is `approved` and not `blocked`. Priority then says what may drop out of the milestone (`P2`) and what waits (`P3`).

Not yet checked: whether sub-issues can be dragged in the phone app, or only in a browser.

## The issue template

This replaces `.github/ISSUE_TEMPLATE/item.yml`. New: **Benefit**, **Links**, and a check method on each criterion. Milestone and priority are not form fields: GitHub's own fields hold them, so there is one copy, editable from the phone.

```yaml
name: Item
description: One piece of work (docs/ways-of-working.md). Rough notes under Problem are fine; add the refine label to shape them.
body:
  - type: markdown
    attributes:
      value: This repository is public. Put nothing private or copyrighted here.
  - type: textarea
    id: problem
    attributes:
      label: Problem
      description: What is wrong or wanted. For a bug - what you saw, what you expected, the version and device.
    validations:
      required: true
  - type: textarea
    id: benefit
    attributes:
      label: Benefit
      description: Who gains and how, in a sentence or two. This is what priority is judged on.
  - type: textarea
    id: acceptance-criteria
    attributes:
      label: Acceptance criteria
      description: "One a line, each with how it is checked: test, screenshot, virtual phone, real phone, or playtest (yours)."
      placeholder: |
        - AC1: ... (check: test)
        - AC2: ... (check: real phone)
  - type: textarea
    id: out-of-scope
    attributes:
      label: Out of scope
      description: What this item does not do.
  - type: textarea
    id: links
    attributes:
      label: Links
      description: Design doc and step, parent issue, ADRs. "None" if none.
  - type: textarea
    id: open-questions
    attributes:
      label: Open questions
      description: Anything only the owner can answer. Write "None" when there are none.
```

## Rules

- `ready` needs Problem, Benefit, Acceptance criteria, Out of scope and Open questions filled in. Links is optional.
- `approved` also needs a kind, a priority, and a milestone unless the priority is `P3`. Kieron sets them when he approves.
- A PR lists every AC and its check (already the rule). An AC checked by playtest or real phone may merge as "not yet checked"; the issue for that check stays open.

## What replaces `ROADMAP.md`

```markdown
# Roadmap
Work is tracked in issues; order is milestone, then the tracking issue's sub-issue order.

1. [v0.2, Level 1](<milestone link>): <one sentence>
2. [v0.3, Cinder Halls](<milestone link>): <one sentence>

Later, not scheduled: theme packs, iOS, ...
```

## Moving the existing items

| Kind of item | Goes to |
|---|---|
| Finished | Deleted (git history and merged PRs keep it); any "still open" part becomes an issue |
| Bugs and debt | Issues labelled `bug` or `debt`, related small ones grouped |
| Agreed features | Issues with a milestone |
| Undecided ideas | Issues labelled `idea`, `P3`, each ending in the question to answer |
| Standing warnings (for example unused shader slots) | `docs/game-guidance.md`: they are rules, not work |

Before any issue is created, an agent lists every current item with its proposed destination, title and labels, and Kieron corrects that table. Migrated issues get no state label, so nothing is built until he adds one. The old file stays in git history.

## Changes needed

1. Labels and milestones created.
2. `item.yml`, `tools/issues/item_description.py` (add Benefit) and `label_rules.py` (the `approved` rule), with their tests.
3. `docs/ways-of-working.md`: ends the trial; section 4 no longer uses the project board.
4. `CLAUDE.md`, `docs/game-guidance.md`, the PR template and the `/summary` skill: stop asking for `ROADMAP.md` updates and read milestones and priorities.
5. The item table, then the issues and the short `ROADMAP.md`.

Steps 1 to 4 are one PR; step 5 is a second.

## Decisions for Kieron

| Question | Recommendation |
|---|---|
| End the three-item trial and move everything? | Yes. Refinement first ran on a real issue, #137, on 1 Jan 2027. |
| Tracking issue with ordered sub-issues instead of the project board? | Yes: agents cannot read the board's order. The board can stay as a view. |
| `DECISIONS.md` | Leave as is; new decisions are already ADRs. |
