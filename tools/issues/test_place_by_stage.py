import contextlib
import io
import unittest
from unittest import mock

import place_by_stage


class BoardColumnByLabelTests(unittest.TestCase):
    def sync_issues(self, *labels_of_each_issue, pull_request=False):
        """The (issue node id, column) placements for open issues 0, 1, ... carrying these labels."""
        issues = [{"number": number, "node_id": number, "labels": [{"name": name} for name in names],
                   **({"pull_request": {}} if pull_request else {})}
                  for number, names in enumerate(labels_of_each_issue)]
        with mock.patch("github_rest.send_rest_request", return_value=issues), \
                mock.patch("place_by_stage.ProjectBoard") as board, contextlib.redirect_stdout(io.StringIO()):
            place_by_stage.main("any-token")
        return [call.args for call in board.return_value.place_issue_in_column.call_args_list]

    # Breaks if a stage goes to another column than the owner chose.
    def test_each_stage_label_has_its_column(self):
        placements = self.sync_issues(["refine"], ["ready"], ["approved"], ["building"])
        self.assertEqual([column for _, column in placements], ["Backlog", "Backlog", "Ready", "In progress"])

    # Breaks if an earlier stage left on an item pulls it back.
    def test_the_furthest_of_several_stages_wins(self):
        self.assertEqual(self.sync_issues(["refine", "building", "approved"]), [(0, "In progress")])

    # Breaks if `blocked` or a kind label moves an item.
    def test_an_issue_with_no_stage_label_is_left_alone(self):
        self.assertEqual(self.sync_issues(["blocked"], ["bug"], []), [])

    # Breaks if `blocked` hides the stage beside it.
    def test_blocked_beside_a_stage_does_not_hide_it(self):
        self.assertEqual(self.sync_issues(["blocked", "building"]), [(0, "In progress")])

    # Breaks if pull requests are put on the board.
    def test_a_pull_request_is_not_placed(self):
        self.assertEqual(self.sync_issues(["building"], pull_request=True), [])

    # Breaks if a repository without the secret gets a failed run, or talks to GitHub.
    def test_without_the_token_a_notice_is_printed_and_nothing_is_sent(self):
        output = io.StringIO()
        with mock.patch("github_rest.send_rest_request") as rest, mock.patch("place_by_stage.ProjectBoard") as board, \
                contextlib.redirect_stdout(output):
            place_by_stage.main("")
        self.assertTrue(output.getvalue().startswith("::notice::"))
        rest.assert_not_called()
        board.assert_not_called()


if __name__ == "__main__":
    unittest.main()
