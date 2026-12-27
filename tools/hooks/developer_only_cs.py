#!/usr/bin/env python3
"""PreToolUse hook: only the developer agent edits C# files.

Claude Code passes the tool call as JSON on stdin; agent_type is set inside a subagent and in a
session started with --agent. Exit 2 blocks the call and shows stderr to Claude; exit 0 with no
output leaves the normal permission flow in charge.
"""
import json
import sys

DEVELOPER = "developer"  # the agent's name in .claude/agents/developer.md
BLOCK = 2  # any other non-zero exit code would let the call through
PATH_KEYS = ("file_path", "notebook_path")  # Edit and Write; NotebookEdit


def edited_path(call):
    tool_input = call["tool_input"]
    for key in PATH_KEYS:
        if key in tool_input:
            path = tool_input[key]
            if not isinstance(path, str):
                raise ValueError(f"tool_input.{key} is not a string: {path!r}")
            return path
    raise ValueError(f"tool_input has none of {PATH_KEYS}")


def main():
    try:
        call = json.load(sys.stdin)
        path = edited_path(call)
        agent = call.get("agent_type")
    except (ValueError, KeyError, TypeError, AttributeError) as error:
        print(f"Blocked: the C# edit hook cannot read its input ({type(error).__name__}: {error})", file=sys.stderr)
        return BLOCK
    if not path.lower().endswith(".cs") or agent == DEVELOPER:
        return 0
    print(f"Blocked: only developer agents edit C# files. Hand this change to a developer agent "
          f"(Agent tool, subagent_type {DEVELOPER}). Do not rewrite the file with a shell command either: {path}",
          file=sys.stderr)
    return BLOCK


if __name__ == "__main__":
    sys.exit(main())
