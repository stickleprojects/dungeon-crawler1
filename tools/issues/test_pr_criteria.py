import unittest
from unittest import mock

import pr_criteria
from github_rest import APPROVED_SPEC_COMMENT_MARKER
from samples import work_item_description_markdown


class PullRequestAnswersIssueCriteria(unittest.TestCase):
    def check(self, pull_request, comments=(), description=None):
        description = work_item_description_markdown() if description is None else description
        with mock.patch("github_rest.send_rest_request",
                        lambda method, path: list(comments) if path.endswith("comments") else {"body": description}):
            return pr_criteria.main({"pull_request": {"body": pull_request}})

    # Breaks if an unanswered criterion goes unreported.
    def test_a_criterion_never_mentioned_is_reported(self):
        self.assertEqual(self.check("Closes #7\nAC1: done."), ["#7: the description does not mention AC2"])

    # Breaks if a complete PR is reported.
    def test_every_criterion_mentioned_passes(self):
        self.assertEqual(self.check("Closes #7\nAC1: done. AC2: not done, because."), [])

    # Breaks if AC1 is taken as answered by AC12.
    def test_a_longer_number_does_not_answer_a_shorter_one(self):
        self.assertEqual(pr_criteria.find_unmentioned_criterion_numbers("## Acceptance criteria\nAC1: a", "AC12"), [1])

    # Breaks if the template's commented example closes an issue.
    def test_closing_words_in_a_comment_close_nothing(self):
        self.assertEqual(pr_criteria.issue_numbers_closed_by("<!-- Closes #1 -->\nfixes #2, Resolved: #3"), [2, 3])

    # Breaks if a later edit of the issue changes what an approved item is checked against.
    def test_the_bots_approved_copy_wins_over_the_issue_text(self):
        copy = f"{APPROVED_SPEC_COMMENT_MARKER}\n## Acceptance criteria\nAC3: c"
        lines = self.check("Closes #7", comments=[{"user": {"type": "Bot"}, "body": copy}])
        self.assertEqual(lines, ["#7: the description does not mention AC3"])

    # Breaks if anyone can replace the spec by writing the marker.
    def test_a_persons_copy_is_ignored(self):
        copy = f"{APPROVED_SPEC_COMMENT_MARKER}\n## Acceptance criteria\nAC3: c"
        lines = self.check("Closes #7\nAC1 AC2", comments=[{"user": {"type": "User"}, "body": copy}])
        self.assertEqual(lines, [])

    # Breaks if a fix for an issue without criteria fails the check.
    def test_an_issue_without_criteria_passes(self):
        self.assertEqual(self.check("Fixes #7", description="it crashes"), [])


if __name__ == "__main__":
    unittest.main()
