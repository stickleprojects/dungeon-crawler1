"""Gives issues the GitHub status their stage label implies (docs/ways-of-working.md section 4).

With ISSUE_NUMBER it does that issue; without, every open issue (the backfill). A status never moves back unless
CHANGED_LABEL, the label whose change started the run, is a stage label: GitHub and people move statuses on by
themselves (an assignee, a linked pull request), and only a change of stage is a reason to undo that.

Usage: set_issue_status_from_stage_label.py, with GH_TOKEN and GH_REPO, and optionally ISSUE_NUMBER and CHANGED_LABEL."""
import os
from enum import StrEnum

import github_graphql
import github_rest
from github_rest import WorkItemStageLabels


class IssueStatus(StrEnum):
    """GitHub's names, in order of progress."""
    DRAFT = "Draft"
    BACKLOG = "Backlog"
    TODO = "Todo"
    IN_PROGRESS = "In progress"
    IN_REVIEW = "In review"
    DONE = "Done"
    NOT_PLANNED = "Not planned"
    DUPLICATE = "Duplicate"


# Furthest stage first: of several labels, the first one here decides. `blocked` is no stage, so it changes nothing.
STATUS_BY_STAGE_LABEL = {
    WorkItemStageLabels.BUILDING: IssueStatus.IN_PROGRESS,
    WorkItemStageLabels.APPROVED: IssueStatus.TODO,
    WorkItemStageLabels.READY: IssueStatus.BACKLOG,
    WorkItemStageLabels.REFINE: IssueStatus.BACKLOG,
}
# No label stands for these, so no label overrides them.
PROTECTED_STATUSES = frozenset(
    {IssueStatus.IN_REVIEW, IssueStatus.DONE, IssueStatus.NOT_PLANNED, IssueStatus.DUPLICATE})


def status_from_labels(label_names):
    """None when no label is a stage: the issue is then left as it is."""
    return next((status for label, status in STATUS_BY_STAGE_LABEL.items() if label in label_names), None)


def should_replace_status(current, target, may_move_back):
    """`current` is None for an issue with no status."""
    if current is None:
        return True
    if current == target or current in PROTECTED_STATUSES:
        return False
    progress = tuple(IssueStatus)
    return may_move_back or progress.index(target) > progress.index(current)


def get_status_ids_by_name():
    """The repository's ids. Every status a stage label implies must be among them."""
    owner, name = os.environ["GH_REPO"].split("/")
    nodes = github_graphql.send_graphql_request(
        """query($owner: String!, $name: String!) {
          repository(owner: $owner, name: $name) { planningStatuses(first: 100) { nodes { id name } } } }""",
        {"owner": owner, "name": name},
    )["repository"]["planningStatuses"]["nodes"]
    ids = {node["name"]: node["id"] for node in nodes}
    if missing := sorted({str(status) for status in STATUS_BY_STAGE_LABEL.values()} - ids.keys()):
        raise ValueError(f"the repository has no issue status {', '.join(map(repr, missing))}; "
                         f"its statuses are {', '.join(map(repr, ids))}")
    return ids


def set_issue_status_from_stage(issue, status_ids, may_move_back):
    """`issue` is as the REST API returns it."""
    target = status_from_labels({label["name"] for label in issue["labels"]})
    # The issues list holds pull requests too. A closed issue's status is GitHub's.
    if target is None or "pull_request" in issue or issue["state"] != "open":
        return
    current = IssueStatus(issue["status"]["name"]) if issue["status"] else None
    if not should_replace_status(current, target, may_move_back):
        return
    github_graphql.send_graphql_request(
        """mutation($issue: ID!, $status: ID!) {
          setIssueStatus(input: {issueId: $issue, statusId: $status}) { issue { id } } }""",
        {"issue": issue["node_id"], "status": status_ids[target]},
    )
    print(f"#{issue['number']}: {target}")


def main(issue_number, changed_label):
    """Both are the workflow's text, empty when the run has none."""
    if issue_number:
        issues = [github_rest.send_rest_request("GET", f"repos/{{owner}}/{{repo}}/issues/{int(issue_number)}")]
    else:
        issues = github_rest.send_rest_request("GET", "repos/{owner}/{repo}/issues?state=open&per_page=100")
    status_ids = get_status_ids_by_name()
    may_move_back = changed_label in tuple(WorkItemStageLabels)
    for issue in issues or []:
        set_issue_status_from_stage(issue, status_ids, may_move_back)


if __name__ == "__main__":
    main(os.environ.get("ISSUE_NUMBER", ""), os.environ.get("CHANGED_LABEL", ""))
