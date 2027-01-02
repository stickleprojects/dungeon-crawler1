"""The owner's user-owned GitHub Project, through the GraphQL API (docs/adr/167-project-board-token.md)."""
import json
import os
import subprocess

PROJECT_OWNER_LOGIN = "stickleprojects"
PROJECT_NUMBER = 5  # https://github.com/users/stickleprojects/projects/5
STATUS_FIELD_NAME = "Status"


def send_graphql_request(query, variables, token):
    """Returns the reply's data. A failed request, including one with GraphQL errors, raises."""
    # The token goes in the environment, never in the arguments.
    reply = subprocess.run(["gh", "api", "graphql", "--input", "-"],
                           input=json.dumps({"query": query, "variables": variables}),
                           env={**os.environ, "GH_TOKEN": token}, capture_output=True, text=True)
    if reply.returncode != 0:
        raise RuntimeError(f"GraphQL request failed: {reply.stderr.strip()}")
    return json.loads(reply.stdout)["data"]


class ProjectBoard:
    def __init__(self, token, column_names):
        """Looks the ids up by name. Every one of `column_names` must be a column of the board."""
        self._token = token
        project = send_graphql_request(
            """query($login: String!, $number: Int!, $field: String!) {
              user(login: $login) { projectV2(number: $number) {
                id field(name: $field) { ... on ProjectV2SingleSelectField { id options { id name } } } } } }""",
            {"login": PROJECT_OWNER_LOGIN, "number": PROJECT_NUMBER, "field": STATUS_FIELD_NAME}, token,
        )["user"]["projectV2"]
        field = project["field"]
        if not field:
            raise ValueError(f"the board has no single-select field '{STATUS_FIELD_NAME}'")
        self._project_id = project["id"]
        self._status_field_id = field["id"]
        self._status_option_ids = {option["name"]: option["id"] for option in field["options"]}
        if missing := [name for name in column_names if name not in self._status_option_ids]:
            raise ValueError(f"the board has no column {', '.join(repr(str(name)) for name in missing)}; "
                             f"its columns are {', '.join(repr(name) for name in self._status_option_ids)}")

    def place_issue_in_column(self, issue_node_id, column_name):
        # Safe for an issue already on the board: GitHub returns the item it has.
        item = send_graphql_request(
            """mutation($project: ID!, $content: ID!) {
              addProjectV2ItemById(input: {projectId: $project, contentId: $content}) { item { id } } }""",
            {"project": self._project_id, "content": issue_node_id}, self._token,
        )["addProjectV2ItemById"]["item"]
        send_graphql_request(
            """mutation($project: ID!, $item: ID!, $field: ID!, $option: String!) {
              updateProjectV2ItemFieldValue(input: {projectId: $project, itemId: $item, fieldId: $field,
                value: {singleSelectOptionId: $option}}) { projectV2Item { id } } }""",
            {"project": self._project_id, "item": item["id"], "field": self._status_field_id,
             "option": self._status_option_ids[column_name]}, self._token,
        )
