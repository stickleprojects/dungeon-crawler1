# 167. A classic token with the `project` scope, to set the board's Status

## Status

Superseded by [170](170-issue-status.md), 2 Jan 2027.

## Context

The board ([project 5](https://github.com/users/stickleprojects/projects/5)) belongs to a user account, and its Status column should follow the item's stage label. The other ways in do not work:

- `GITHUB_TOKEN` is scoped to the repository and [cannot access projects](https://docs.github.com/en/issues/planning-and-tracking-with-projects/automating-your-project/automating-projects-using-actions).
- A GitHub App (the agent's identity) has a permission for organization projects, none for a user's.
- Fine-grained tokens [cannot access projects owned by a user account](https://docs.github.com/en/authentication/keeping-your-account-and-data-secure/managing-your-personal-access-tokens).
- The board's built-in automations do not react to labels.

## Decision

Kieron allows one classic personal access token with the `project` scope only, and an expiry date. It is the secret `PROJECT_TOKEN` of the environment `project-board`, which only runs on `main` may use, and only the job that writes the board names that environment. Kieron sets both up by running `project-token.sh set stickleprojects/dungeon-crawler1` from an [agent-identity](https://github.com/stickleprojects/agent-identity) checkout. Once the workflow is on `main`, `gh workflow run board-status.yml --repo stickleprojects/dungeon-crawler1` places the open issues.

`refine` and `ready` are Backlog, `approved` is Ready, `building` is In progress; the furthest stage wins and `blocked` moves nothing. Closed to Done stays GitHub's built-in automation.

## Consequences

- Risk: the scope is not limited to one board. Whoever holds the token can read and change every project Kieron can, organizations' included. It gives no access to code, issues or settings. Anything merged to `main` can use it, so a change to a workflow that names the environment needs the same care as the token.
- Not verified: that `project` alone is enough; the first run shows it. GitHub's Actions guide asks for `project` and `repo`; this repository is public, so `repo` should not be needed. If the first run fails on permissions, ask Kieron before adding `repo`, which would give write access to every repository.
- The board follows the labels, so a card dragged to another column is put back on the next run. Order within a column stays Kieron's.
- When the token expires the runs fail until the command is run again.
- Agents are not given the token and do not see the board. But the command keeps a copy in Kieron's keyring, and agent sessions run as the same Linux user, so one could read it from there.
