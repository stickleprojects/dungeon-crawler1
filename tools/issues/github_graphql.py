"""The GitHub GraphQL API through gh, which reads GH_TOKEN."""
import json
import subprocess


def send_graphql_request(query, variables):
    """Returns the reply's data. A failed request, including one with GraphQL errors, raises."""
    reply = subprocess.run(["gh", "api", "graphql", "--input", "-"],
                           input=json.dumps({"query": query, "variables": variables}), capture_output=True, text=True)
    if reply.returncode != 0:
        raise RuntimeError(f"GraphQL request failed: {reply.stderr.strip()}")
    return json.loads(reply.stdout)["data"]
