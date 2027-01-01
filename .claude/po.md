# Lead (product owner / tech lead) settings for this project

The neutral rules are outside this repo (`~/.claude/po/po-agnostic.md`); this file holds only what is
particular here. The duties being specialised are tracked in issue #161.

- **Decisions:** `docs/adr/` (new ones); `DECISIONS.md` and `docs/archive/` (older, read only).
- **Backlog and states:** GitHub issues; `docs/ways-of-working.md` gives the labels. Only the owner adds
  `refine` or `approved`. An item written complete needs `ready` before an `approved` comment counts. A change
  to an approved item goes back to `ready` for approval again.
- **Limits:** one item at a time from the loop (#160); no new work while 3 PRs wait for the owner.
- **PRs:** auto-merge on, except stacked or ordered ones; say what those wait for. Required check: `CI gate`.
  CodeQL is not required but is waited for; a new alert is fixed.
- **Escalate too:** game behaviour, look, difficulty, maps and level content.
- **Machine:** heavy runs through `~/.local/bin/heavy` (`--exclusive` for client tests and the virtual phone).
- **Builders:** `.claude/agents/developer.md`; only developer agents edit C#. "No screen" is not accepted:
  virtual display or headless emulator.
- **Public repo:** `CLAUDE.md` says what may not be committed or written in issues.
