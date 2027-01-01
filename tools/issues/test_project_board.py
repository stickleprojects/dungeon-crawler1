import json
import subprocess
import unittest
from unittest import mock

from project_board import ProjectBoard, send_graphql_request


class ProjectBoardTests(unittest.TestCase):
    def make_with_columns(self, *names, field=True):
        """A board whose Status field has these columns, and the (query, variables) of each request it sends."""
        requests = []

        def reply(query, variables, token):
            requests.append((query, variables))
            if "addProjectV2ItemById" in query:
                return {"addProjectV2ItemById": {"item": {"id": f"item-of-{variables['content']}"}}}
            if "updateProjectV2ItemFieldValue" in query:
                return {}
            options = [{"id": f"option-of-{name}", "name": name} for name in names]
            status = {"id": "field-id", "options": options} if field else None
            return {"user": {"projectV2": {"id": "project-id", "field": status}}}

        patch = mock.patch("project_board.send_graphql_request", reply)
        patch.start()
        self.addCleanup(patch.stop)
        return ProjectBoard("any-token", ("Ready",)), requests

    # Breaks if the item is not added, or the update names the wrong item, field or option.
    def test_placing_an_issue_adds_it_and_sets_the_option_of_that_name(self):
        board, requests = self.make_with_columns("Todo", "Ready")
        board.place_issue_in_column("issue-id", "Ready")
        (_, added), (_, updated) = requests[1:]
        self.assertEqual(added, {"project": "project-id", "content": "issue-id"})
        self.assertEqual(updated, {"project": "project-id", "item": "item-of-issue-id", "field": "field-id",
                                   "option": "option-of-Ready"})

    # Breaks if a renamed column goes unnoticed, or the owner cannot tell what to rename it to.
    def test_a_missing_column_is_an_error_naming_it_and_the_real_columns(self):
        with self.assertRaises(ValueError) as raised:
            self.make_with_columns("Todo", "Done")
        for name in ("'Ready'", "'Todo'", "'Done'"):
            self.assertIn(name, str(raised.exception))

    # Breaks if a board without the field fails with no word of which field.
    def test_a_missing_status_field_is_an_error_naming_it(self):
        with self.assertRaisesRegex(ValueError, "Status"):
            self.make_with_columns(field=False)

    # Breaks if the token is put where `ps` shows it, or is not the one gh uses.
    def test_the_token_goes_to_gh_in_the_environment_only(self):
        done = subprocess.CompletedProcess([], 0, stdout=json.dumps({"data": {}}), stderr="")
        with mock.patch("subprocess.run", return_value=done) as run:
            send_graphql_request("query", {}, "the-token")
        self.assertEqual(run.call_args.kwargs["env"]["GH_TOKEN"], "the-token")
        self.assertNotIn("the-token", " ".join(run.call_args.args[0]))

    # Breaks if a refused request passes for a done one.
    def test_a_failed_request_raises(self):
        failed = subprocess.CompletedProcess([], 1, stdout="", stderr="no access")
        with mock.patch("subprocess.run", return_value=failed), self.assertRaisesRegex(RuntimeError, "no access"):
            send_graphql_request("query", {}, "any-token")


if __name__ == "__main__":
    unittest.main()
