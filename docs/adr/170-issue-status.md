# 170. Set GitHub's issue status from the stage label

## Status

Accepted, 2 Jan 2027. Supersedes [167](167-project-board-token.md).

## Context

The "Backlog" Kieron sees on an issue is GitHub's native issue status ([public preview](https://blog.github.com/changelog/2026-11-23-issue-statuses-and-repository-boards-are-in-public-preview/)), not a column of the Project board. It belongs to the repository, so the workflow's own token should be enough.

## Decision

Kieron: set the issue status from the stage label with `GITHUB_TOKEN` and `issues: write`, with no personal token. `refine` and `ready` are Backlog, `approved` is Todo, `building` is In progress; the furthest stage wins, no stage label (or `blocked` alone) changes nothing, and closed issues are left alone.

GitHub moves statuses too (an assignee, a linked pull request), so the agent chose: `In review`, `Done`, `Not planned` and `Duplicate` are never overwritten, and a status moves back only when the label that changed is a stage label.

Issue labels and Refine set the status of their own issue as their last step, because a label they add with `GITHUB_TOKEN` starts no run. `issue-status.yml` covers a removed label, a reopened issue and the backfill: `gh workflow run issue-status.yml --repo stickleprojects/dungeon-crawler1`.

## Consequences

- Not verified: that `GITHUB_TOKEN` may set the status; the first run shows it. If it may not, ask Kieron before adding any other token.
- The feature is in preview, so its API may change. A renamed or new status fails the run, naming it.
- A backfill does not move a status back, so one that is too far along is corrected by hand or by changing the label.
- Nothing writes the Project board any more. GitHub says a project status with the same name as an issue status follows it; not checked here.
- The `project-board` environment, its `PROJECT_TOKEN` secret, the token itself and the copy in Kieron's keyring are no longer used; Kieron can delete them.
