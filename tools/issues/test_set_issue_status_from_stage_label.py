import contextlib
import io
import json
import subprocess
import unittest
from unittest import mock

import set_issue_status_from_stage_label
from github_graphql import send_graphql_request

STATUS_NAMES = ("Draft", "Backlog", "Todo", "In progress", "In review", "Done", "Not planned", "Duplicate")


class IssueStatusByStageLabelTests(unittest.TestCase):
    def run_script_and_get_status_writes(self, *issues, status_names=STATUS_NAMES, issue_number="", changed_label=""):
        """Issues are (labels, status name) or (labels, status name, extra fields), numbered 1, 2, ...
        Returns (issue number, status name) for each write."""
        listed = [{"number": number, "node_id": number, "state": "open",
                   "labels": [{"name": name} for name in labels],
                   "status": None if status is None else {"name": status}, **(extra[0] if extra else {})}
                  for number, (labels, status, *extra) in enumerate(issues, start=1)]
        writes = []

        def graphql(query, variables):
            if "setIssueStatus" in query:
                writes.append((variables["issue"], variables["status"].removeprefix("id-of-")))
                return {}
            nodes = [{"id": f"id-of-{name}", "name": name} for name in status_names]
            return {"repository": {"planningStatuses": {"nodes": nodes}}}

        def rest(method, path):
            return listed if "?" in path else listed[int(path.rsplit("/", 1)[1]) - 1]

        with mock.patch("github_rest.send_rest_request", rest), \
                mock.patch("github_graphql.send_graphql_request", graphql), \
                mock.patch.dict("os.environ", {"GH_REPO": "owner/repo"}), contextlib.redirect_stdout(io.StringIO()):
            set_issue_status_from_stage_label.main(issue_number, changed_label)
        return writes

    # Breaks if a stage goes to another status than the owner chose.
    def test_each_stage_label_has_its_status(self):
        writes = self.run_script_and_get_status_writes(
            (["refine"], None), (["ready"], None), (["approved"], None), (["building"], None))
        self.assertEqual(writes, [(1, "Backlog"), (2, "Backlog"), (3, "Todo"), (4, "In progress")])

    # Breaks if an earlier stage left on an item wins over a later one.
    def test_the_furthest_of_several_stages_wins(self):
        writes = self.run_script_and_get_status_writes((["refine", "building", "approved"], "Backlog"))
        self.assertEqual(writes, [(1, "In progress")])

    # Breaks if `blocked`, a kind label or no label changes a status.
    def test_an_issue_with_no_stage_label_is_left_alone(self):
        writes = self.run_script_and_get_status_writes((["blocked"], "Todo"), (["bug"], "Backlog"), ([], None))
        self.assertEqual(writes, [])

    # Breaks if `blocked` hides the stage beside it.
    def test_blocked_beside_a_stage_does_not_hide_it(self):
        writes = self.run_script_and_get_status_writes((["blocked", "building"], "Todo"))
        self.assertEqual(writes, [(1, "In progress")])

    # Breaks if an unchanged status is written again.
    def test_a_status_that_already_matches_is_not_written(self):
        writes = self.run_script_and_get_status_writes(
            (["approved"], "Todo"), issue_number="1", changed_label="approved")
        self.assertEqual(writes, [])

    # Breaks if a run with no stage change pulls back what GitHub moved on (a draft PR, an assignee).
    def test_without_a_stage_label_change_a_status_never_moves_back(self):
        for changed_label in ("", "blocked"):
            with self.subTest(changed_label=changed_label):
                writes = self.run_script_and_get_status_writes(
                    (["approved", "blocked"], "In progress"), issue_number="1", changed_label=changed_label)
                self.assertEqual(writes, [])

    # Breaks if an item sent back to an earlier stage keeps the later status.
    def test_a_stage_label_change_may_move_a_status_back(self):
        writes = self.run_script_and_get_status_writes(
            (["refine"], "Todo"), issue_number="1", changed_label="refine")
        self.assertEqual(writes, [(1, "Backlog")])

    # Breaks if a label overrides a status only GitHub or a person sets.
    def test_review_and_closing_statuses_are_never_overwritten(self):
        for status in ("In review", "Done", "Not planned", "Duplicate"):
            with self.subTest(status=status):
                writes = self.run_script_and_get_status_writes(
                    (["building"], status), issue_number="1", changed_label="building")
                self.assertEqual(writes, [])

    # Breaks if one labelled issue's run changes other issues.
    def test_a_run_for_one_issue_writes_only_that_issue(self):
        writes = self.run_script_and_get_status_writes(
            (["building"], "Backlog"), (["building"], "Backlog"), issue_number="2")
        self.assertEqual(writes, [(2, "In progress")])

    # Breaks if a closed issue is given an open status.
    def test_a_closed_issue_is_left_alone(self):
        writes = self.run_script_and_get_status_writes(
            (["building"], "Backlog", {"state": "closed"}), issue_number="1", changed_label="building")
        self.assertEqual(writes, [])

    # Breaks if the backfill writes to pull requests, which the issues list holds too.
    def test_a_pull_request_in_the_list_is_left_alone(self):
        writes = self.run_script_and_get_status_writes((["building"], "Backlog", {"pull_request": {}}))
        self.assertEqual(writes, [])

    # Breaks if a renamed status goes unnoticed, or the owner cannot tell what the real ones are.
    def test_a_missing_status_is_an_error_naming_it_and_the_real_ones(self):
        with self.assertRaises(ValueError) as raised:
            self.run_script_and_get_status_writes(status_names=("Backlog", "In progress", "Doing"))
        for name in ("'Todo'", "'Doing'"):
            self.assertIn(name, str(raised.exception))

    # Breaks if a status GitHub adds later is silently ranked or overwritten.
    def test_an_unknown_current_status_is_an_error_naming_it(self):
        with self.assertRaisesRegex(ValueError, "Paused"):
            self.run_script_and_get_status_writes((["building"], "Paused"))

    # Breaks if an issue number that is not one passes for "all issues".
    def test_a_bad_issue_number_is_an_error_naming_it(self):
        with self.assertRaisesRegex(ValueError, "abc"):
            self.run_script_and_get_status_writes(issue_number="abc")


class GraphqlRequestTests(unittest.TestCase):
    # Breaks if a refused request passes for a done one.
    def test_a_failed_request_raises(self):
        failed = subprocess.CompletedProcess([], 1, stdout="", stderr="no access")
        with mock.patch("subprocess.run", return_value=failed), self.assertRaisesRegex(RuntimeError, "no access"):
            send_graphql_request("query", {})

    # Breaks if the query or variables do not reach gh, or the data is not unwrapped.
    def test_sends_the_query_and_variables_and_returns_the_data(self):
        done = subprocess.CompletedProcess([], 0, stdout=json.dumps({"data": {"answer": 1}}), stderr="")
        with mock.patch("subprocess.run", return_value=done) as run:
            data = send_graphql_request("the-query", {"name": "value"})
        self.assertEqual(data, {"answer": 1})
        self.assertEqual(json.loads(run.call_args.kwargs["input"]),
                         {"query": "the-query", "variables": {"name": "value"}})


if __name__ == "__main__":
    unittest.main()
