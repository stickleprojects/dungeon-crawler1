"""Run: python3 -m unittest discover -s tools/hooks -p 'test_*.py'"""
import json
import pathlib
import subprocess
import sys
import unittest

SCRIPT = pathlib.Path(__file__).with_name("developer_only_cs.py")


def run(stdin):
    return subprocess.run([sys.executable, str(SCRIPT)], input=stdin, capture_output=True, text=True)


def call(path="/repo/src/A.cs", tool="Edit", key="file_path", **agent):
    return json.dumps({"hook_event_name": "PreToolUse", "tool_name": tool, "tool_input": {key: path}, **agent})


class DeveloperOnlyCsTests(unittest.TestCase):
    def assert_blocked(self, result, names):
        self.assertEqual(result.returncode, 2, result.stderr)  # 2 is the only code that blocks
        self.assertIn(names, result.stderr)

    def assert_passed(self, result):
        self.assertEqual((result.returncode, result.stdout, result.stderr), (0, "", ""))

    # Breaks if the main session, which sends no agent_type, can edit C#.
    def test_main_session_is_blocked_from_every_edit_tool(self):
        for tool, key, path in (("Edit", "file_path", "/repo/A.cs"), ("Write", "file_path", "/repo/A.CS"),
                                ("NotebookEdit", "notebook_path", "/repo/A.cs")):
            with self.subTest(tool):
                self.assert_blocked(run(call(path, tool, key)), "subagent_type developer")

    # Breaks if being in any subagent, not the developer one, is enough.
    def test_other_agent_types_are_blocked(self):
        for agent in ("general-purpose", "Explore", "po", "developer-helper"):
            with self.subTest(agent):
                self.assert_blocked(run(call(agent_id="a1", agent_type=agent)), "subagent_type developer")

    # Breaks if the developer is locked out, as a subagent or as a session's own agent (no agent_id).
    def test_developer_is_allowed(self):
        self.assert_passed(run(call(agent_id="a1", agent_type="developer")))
        self.assert_passed(run(call(agent_type="developer")))

    # Breaks if the hook gets in the way of files that are not C#.
    def test_other_files_are_allowed(self):
        for path in ("/repo/README.md", "/repo/Game.csproj", "/repo/notes.cs.md"):
            with self.subTest(path):
                self.assert_passed(run(call(path)))

    # Breaks if input the hook cannot understand lets the edit through.
    def test_unreadable_input_is_blocked(self):
        for stdin, names in (("", "JSONDecodeError"), ("not json", "JSONDecodeError"), ("[]", "TypeError"),
                             ("{}", "tool_input"), ('{"tool_input": {}}', "file_path"),
                             ('{"tool_input": {"file_path": 7}}', "tool_input.file_path")):
            with self.subTest(stdin=stdin):
                self.assert_blocked(run(stdin), names)


if __name__ == "__main__":
    unittest.main()
