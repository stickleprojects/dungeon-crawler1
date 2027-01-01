"""Run on an issue's `labeled` event: the label rules of docs/ways-of-working.md section 2."""
import json
import os

import github_rest
from github_rest import APPROVED_SPEC_COMMENT_MARKER, APPROVER_GITHUB_LOGIN, WorkItemStageLabels
from item_description import missing_or_blank_required_sections


def revert_disallowed_label(issue_number, label, reason):
    issue = f"repos/{{owner}}/{{repo}}/issues/{issue_number}"
    github_rest.send_rest_request("DELETE", f"{issue}/labels/{label}")
    github_rest.send_rest_request("POST", f"{issue}/comments", {"body": f"Removed the `{label}` label: {reason}."})


def record_approved_specification(issue_number, description):
    comment = f"{APPROVED_SPEC_COMMENT_MARKER}\n**Approved specification.** The work is checked against this copy.\n\n{description}"
    github_rest.send_rest_request("POST", f"repos/{{owner}}/{{repo}}/issues/{issue_number}/comments", {"body": comment})


def approve(issue_number, description):
    """The owner's approval given by comment. A label added by the workflow starts no rules run, so all is done here."""
    labels = f"repos/{{owner}}/{{repo}}/issues/{issue_number}/labels"
    github_rest.send_rest_request("POST", labels, {"labels": [WorkItemStageLabels.APPROVED]})
    record_approved_specification(issue_number, description)
    keep_single_stage_label(issue_number, WorkItemStageLabels.APPROVED)


def keep_single_stage_label(issue_number, kept):
    """Removes every stage label but `kept`; with None, removes them all."""
    labels = f"repos/{{owner}}/{{repo}}/issues/{issue_number}/labels"
    for label in github_rest.send_rest_request("GET", labels):
        if label["name"] != kept and label["name"] in tuple(WorkItemStageLabels):
            github_rest.send_rest_request("DELETE", f"{labels}/{label['name']}")


def main(event):
    label = event["label"]["name"]
    if label not in tuple(WorkItemStageLabels):
        return
    number = event["issue"]["number"]
    # As it was when the label was added: a later edit cannot change what was approved.
    description = event["issue"]["body"] or ""
    if label == WorkItemStageLabels.APPROVED and event["sender"]["login"] != APPROVER_GITHUB_LOGIN:
        revert_disallowed_label(number, label, f"only {APPROVER_GITHUB_LOGIN} adds it")
        return
    if label == WorkItemStageLabels.READY and (missing := missing_or_blank_required_sections(description)):
        revert_disallowed_label(number, label, f"these sections are missing or empty: {', '.join(missing)}")
        return
    if label == WorkItemStageLabels.APPROVED:
        record_approved_specification(number, description)
    keep_single_stage_label(number, label)


if __name__ == "__main__":
    with open(os.environ["GITHUB_EVENT_PATH"], encoding="utf-8") as event_file:
        main(json.load(event_file))
