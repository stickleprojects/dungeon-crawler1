"""The GitHub REST API through gh, which reads GH_TOKEN and fills {owner}/{repo} from GH_REPO."""
import json
import subprocess
from enum import StrEnum

# Only this login's approval and comments count (docs/ways-of-working.md sections 2 and 6).
APPROVER_GITHUB_LOGIN = "stickleprojects"
# Who the workflows comment as (GITHUB_TOKEN).
WORKFLOW_GITHUB_LOGIN = "github-actions[bot]"
# Marks the comment holding the spec as approved. Comments already posted carry it, so do not change it.
APPROVED_SPEC_COMMENT_MARKER = "<!-- approved-spec -->"


class WorkItemStageLabels(StrEnum):
    """An item carries at most one of these (docs/ways-of-working.md section 2); `blocked` is not a stage."""
    REFINE = "refine"
    READY = "ready"
    APPROVED = "approved"
    BUILDING = "building"


def send_rest_request(method, path, body=None):
    """Returns the parsed reply; a GET of a list returns every page. A failed request raises."""
    command = ["gh", "api", "--method", method, path]
    if method == "GET":
        command.append("--paginate")
    if body is not None:
        command += ["--input", "-"]
    reply = subprocess.run(command, input=None if body is None else json.dumps(body), capture_output=True, text=True)
    if reply.returncode != 0:
        raise RuntimeError(f"{method} {path} failed: {reply.stderr.strip()}")
    # A paginated list comes back as one JSON array for each page, written one after another.
    values, text, decoder = [], reply.stdout.strip(), json.JSONDecoder()
    while text:
        value, end = decoder.raw_decode(text)
        values.append(value)
        text = text[end:].lstrip()
    if not values:
        return None
    return [entry for page in values for entry in page] if isinstance(values[0], list) else values[0]
