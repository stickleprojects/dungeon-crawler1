"""Puts every open issue in the board column its stage label names (.github/workflows/board-status.yml).

All open issues are done on each run, so a run that was cancelled or failed is made good by the next. A closed issue
is left to GitHub's built-in automation, which moves it to Done.

Usage: place_by_stage.py, with PROJECT_TOKEN (to write the board), GH_TOKEN and GH_REPO (to read the issues)."""
import os
from enum import StrEnum

import github_rest
from github_rest import WorkItemStageLabels
from project_board import ProjectBoard


class ProjectStatusColumn(StrEnum):
    BACKLOG = "Backlog"
    READY = "Ready"
    IN_PROGRESS = "In progress"


# Furthest stage first: of several labels, the first one here decides. `blocked` is no stage, so it moves nothing.
STAGE_COLUMNS_BY_LABEL = {
    WorkItemStageLabels.BUILDING: ProjectStatusColumn.IN_PROGRESS,
    WorkItemStageLabels.APPROVED: ProjectStatusColumn.READY,
    WorkItemStageLabels.READY: ProjectStatusColumn.BACKLOG,
    WorkItemStageLabels.REFINE: ProjectStatusColumn.BACKLOG,
}


def column_for_labels(label_names):
    """None when no label is a stage: the issue is then left where it is."""
    return next((column for label, column in STAGE_COLUMNS_BY_LABEL.items() if label in label_names), None)


def main(token):
    if not token:
        print("::notice::The board is not set up: the PROJECT_TOKEN secret is missing "
              "(the owner runs project-token.sh set stickleprojects/dungeon-crawler1 from an agent-identity checkout). "
              "Nothing was moved.")
        return
    board = ProjectBoard(token, tuple(ProjectStatusColumn))
    for issue in github_rest.send_rest_request("GET", "repos/{owner}/{repo}/issues?state=open&per_page=100"):
        if "pull_request" in issue:  # the issues list holds pull requests too
            continue
        if column := column_for_labels({label["name"] for label in issue["labels"]}):
            board.place_issue_in_column(issue["node_id"], column)
            print(f"#{issue['number']}: {column}")


if __name__ == "__main__":
    main(os.environ.get("PROJECT_TOKEN"))
