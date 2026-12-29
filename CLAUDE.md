# Project guidance for Claude

This repo is PUBLIC on purpose: it uses GitHub's public build agents. A second, PRIVATE repo (`dungeon-crawler1-private`) is cloned into `private/` inside this folder; this repo ignores that folder. Manage both from here: commit to this repo with plain `git`, to the private one with `git -C private ...`.

## What goes where

Put it in `private/` (never in the public repo) if it is:
- copyrighted or from a commercial game: screenshots, art, sounds, text, extracted assets, HUD or UI captures (for example the Dungeon Madness material);
- art or code whose licence is unclear or not confirmed (no licence file means private only);
- personal, secret or sensitive: tokens, keys, account details, device identifiers, private notes about people;
- design notes the owner has asked to keep private.

Safe for the public repo: our own code, tests, tools and DECISIONS/README; assets whose licence allows redistribution and ships a licence file (KayKit is CC0; keep the licence files next to them); anything we generated ourselves from those.

If unsure, put it in `private/` and ask. A written description of a copyrighted thing is fine in public; the thing itself is not. Git history is permanent: never commit something private and rely on deleting it later.

## Rules for working with two repos

- Before every public commit, check that nothing from `private/` is staged (`git status` should show no `private` path) and that no file you are adding is on the private list above.
- The public repo must build, test and run without `private/`. CI runs on public build agents that never see it. Private content is optional: code that reads it must cope with it being absent. No public file may require, import or link to a path under `private/`.
- Do not name private files, their contents or the private repo's secrets in public commit messages, issues or PRs.
- Reference screenshots for the look stay in `private/reference/`; the public repo has only our own screenshots (`screenshots/`) and the lighting target GIF in `reference/`.

## Project basics

- The brief is `PROMPT.md`; dated reports are in `docs/`; the overview is `README.md`.
- **How we work is on trial: `docs/ways-of-working.md`.** Follow it for the trial items. New decisions are ADRs in `docs/adr/`; `DECISIONS.md` and `docs/archive/` are the older record and take no new entries.
- Units: 1 world unit = one floor tile. Use units, not feet or metres, when talking about sizes.
- Core (`src/Game.Core`) has no MonoGame and no wall-clock; run its tests after every change to it.
- On the shared laptop, run tests through `~/.local/bin/heavy` (`heavy --exclusive` for `tests/Game.Client.Tests` or the whole solution); the build refuses otherwise in a Claude session.
- Turn auto-merge on for every PR you open: `gh pr merge <n> --auto --merge`. The owner's approval is still required: never approve a PR, and never merge one directly. Leave auto-merge off for stacked PRs and PRs that must merge in an order, and say on the PR what they wait for.
- Only developer agents edit C#: a hook denies `Edit`/`Write` on `*.cs` to everyone else; it does not catch a shell-command rewrite, so do not do that either.
## Guidance (loaded below; do not copy its rules here)

The coding and game rules are imported so they are always in context. Before you write or change a test, read `docs/testing-guidance.md`.

@docs/coding-guidance.md
@docs/game-guidance.md
