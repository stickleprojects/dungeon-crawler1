import unittest
from unittest import mock

import label_rules
from github_rest import APPROVED_SPEC_COMMENT_MARKER, APPROVER_GITHUB_LOGIN
from samples import work_item_description_markdown


class WorkItemLabelAddingTests(unittest.TestCase):
    def add(self, label, sender=APPROVER_GITHUB_LOGIN, description=None, present=()):
        """The requests made when `label` is added to issue 7, which then carries `present` and `label`."""
        requests = []

        def reply(method, path, body=None):
            requests.append((method, path.removeprefix("repos/{owner}/{repo}/issues/7/"), body))
            return [{"name": name} for name in (*present, label)] if method == "GET" else None

        description = work_item_description_markdown() if description is None else description
        with mock.patch("github_rest.send_rest_request", reply):
            label_rules.main({"label": {"name": label}, "sender": {"login": sender},
                              "issue": {"number": 7, "body": description}})
        return requests

    def removed(self, requests):
        return [path for method, path, _ in requests if method == "DELETE"]

    # Breaks if an item ends up in two states, or `blocked` is taken for one.
    def test_a_stage_label_replaces_the_others_and_keeps_blocked(self):
        requests = self.add("building", present=("approved", "blocked"))
        self.assertEqual(self.removed(requests), ["labels/approved"])

    # Breaks if anyone but the owner can approve.
    def test_approval_by_anyone_else_is_removed(self):
        requests = self.add("approved", sender="someone", present=("ready",))
        self.assertEqual(self.removed(requests), ["labels/approved"])

    # Breaks if a rejected approval leaves a copy that the PR check would trust.
    def test_approval_by_anyone_else_copies_no_specification(self):
        requests = self.add("approved", sender="someone")
        comments = [body["body"] for method, path, body in requests if method == "POST"]
        self.assertFalse(any(comment.startswith(APPROVED_SPEC_COMMENT_MARKER) for comment in comments))

    # Breaks if what was approved is not recorded.
    def test_the_owner_approving_copies_the_specification(self):
        description = work_item_description_markdown(problem="The exact problem.")
        requests = self.add("approved", description=description)
        comment = next(body["body"] for method, path, body in requests if method == "POST" and path == "comments")
        self.assertTrue(comment.startswith(APPROVED_SPEC_COMMENT_MARKER) and comment.endswith(description))

    # Breaks if an unrefined item can be ready.
    def test_ready_with_a_section_missing_is_removed_and_the_section_named(self):
        requests = self.add("ready", description=work_item_description_markdown(criteria=""), present=("refine",))
        self.assertEqual(self.removed(requests), ["labels/ready"])
        self.assertIn("Acceptance criteria", requests[-1][2]["body"])

    # Breaks if an unrelated label clears an item's state.
    def test_another_label_changes_nothing(self):
        self.assertEqual(self.add("bug", present=("ready",)), [])


if __name__ == "__main__":
    unittest.main()
