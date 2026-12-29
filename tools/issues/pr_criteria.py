"""Run on a pull request: says which acceptance criteria of the issues it closes its description never mentions
(docs/ways-of-working.md section 3). Not part of CI gate."""
import json
import os
import re
import sys

import github_rest
from github_rest import APPROVED_SPEC_COMMENT_MARKER
from item_description import acceptance_criterion_numbers


def issue_numbers_closed_by(description):
    # GitHub's closing keywords. A commented-out line of the PR template closes nothing here.
    text = re.sub(r"<!--.*?-->", "", description, flags=re.DOTALL)
    found = re.findall(r"\b(?:close[sd]?|fix(?:es|ed)?|resolve[sd]?):?\s+#(\d+)", text, flags=re.IGNORECASE)
    return sorted({int(number) for number in found})


def find_unmentioned_criterion_numbers(specification, description):
    text = re.sub(r"<!--.*?-->", "", description, flags=re.DOTALL)
    return [number for number in acceptance_criterion_numbers(specification) if not re.search(rf"\bAC{number}\b", text)]


def specification_to_judge_against(issue_number):
    issue = f"repos/{{owner}}/{{repo}}/issues/{issue_number}"
    # Only a bot's copy counts: anyone can write the marker into a comment on a public issue.
    approved = [comment["body"] for comment in github_rest.send_rest_request("GET", f"{issue}/comments")
                if comment["user"]["type"] == "Bot" and comment["body"].startswith(APPROVED_SPEC_COMMENT_MARKER)]
    return approved[-1] if approved else github_rest.send_rest_request("GET", issue)["body"] or ""


def main(event):
    """Returns the lines that say what is unanswered; none when every criterion is mentioned."""
    description = event["pull_request"]["body"] or ""
    unanswered = []
    for number in issue_numbers_closed_by(description):
        missing = find_unmentioned_criterion_numbers(specification_to_judge_against(number), description)
        if missing:
            criteria = ", ".join(f"AC{criterion}" for criterion in missing)
            unanswered.append(f"#{number}: the description does not mention {criteria}")
    return unanswered


if __name__ == "__main__":
    with open(os.environ["GITHUB_EVENT_PATH"], encoding="utf-8") as event_file:
        lines = main(json.load(event_file))
    for line in lines:
        print(f"::error::{line}")
    sys.exit(1 if lines else 0)
