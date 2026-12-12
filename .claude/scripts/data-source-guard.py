"""PostToolUse guard: warn when an edit adds a data source name to a live doc.

Live docs, guides and backlog items link to Docs/Management/data-sources/ by need, so
replacing a provider does not take a search across the repository. The names to watch
are in data-source-names.txt, beside this script. Shipped and superseded items, history and
generated files keep their names. Warn-only; never blocks.
"""
import json
import os
import re
import subprocess
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import hook_out  # noqa: E402

SOURCES_DIR = "Docs/Management/data-sources/"
NAMES_FILE = ".claude/scripts/data-source-names.txt"
SCOPE_DIRS = ("Docs/Management/", ".claude/library/", ".claude/rules/",
              ".claude/agents/", ".claude/commands/")
SCOPE_FILES = ("CLAUDE.md", "README.md")
HISTORY_FILES = ("BACKLOG", "LEDGER-archive", "task-log", "findings")
CLOSED = ("\u2705", "\U0001F535")  # done, superseded

# Link targets, URLs and file paths name files or addresses, not a choice of provider.
NOT_PROSE = re.compile(
    r"\]\([^)]*\)"
    r"|https?://[^\s)>\]`\"']+"
    r"|[^\s`()\[\]]*(?:/[^\s`()\[\]]*[-_.]\w|[-_.]\w[^\s`()\[\]]*/)[^\s`()\[\]]*"
)


def _repo_root(path):
    """Nearest folder holding .git, so a worktree file resolves inside its worktree."""
    folder = os.path.dirname(path)
    while not os.path.exists(os.path.join(folder, ".git")):
        parent = os.path.dirname(folder)
        if parent == folder:
            return None
        folder = parent
    return folder


def _read(path):
    try:
        with open(path, encoding="utf-8", errors="ignore") as f:
            return f.read()
    except OSError:
        return ""


def _in_scope(rel):
    if not rel.endswith(".md") or rel.startswith(SOURCES_DIR):
        return False
    if rel not in SCOPE_FILES and not rel.startswith(SCOPE_DIRS):
        return False
    *folders, name = rel.split("/")
    if "bugs" in folders or any("archive" in f for f in folders):
        return False
    return not name.startswith(HISTORY_FILES)


def _item_closed(root, rel):
    """True when the nearest README with a status is done or superseded."""
    folder = os.path.dirname(rel)
    while folder:
        match = re.search(r"^status:\s*[\"']?(\S+)", _read(os.path.join(root, folder, "README.md")), re.M)
        if match:
            return match.group(1).startswith(CLOSED)
        folder = os.path.dirname(folder)
    return False


def _count(name, text):
    pattern = r"(?<![\w-])" + re.escape(name) + r"(?![\w-])"
    return len(re.findall(pattern, NOT_PROSE.sub(" ", text), re.I))


def _before_and_after(tool, tool_input, root, rel):
    if tool == "Write":
        committed = subprocess.run(["git", "-C", root, "show", "HEAD:" + rel],
                                   capture_output=True, encoding="utf-8", errors="ignore")
        old = committed.stdout if committed.returncode == 0 else ""
        return old, tool_input.get("content", "")
    edits = tool_input.get("edits") or [tool_input]
    return ("\n".join(e.get("old_string", "") for e in edits),
            "\n".join(e.get("new_string", "") for e in edits))


def warning_for(data):
    tool_input = data.get("tool_input", {})
    path = tool_input.get("file_path", "")
    if not path:
        return None
    path = os.path.abspath(path)
    root = _repo_root(path)
    if root is None:
        return None
    rel = os.path.relpath(path, root).replace(os.sep, "/")
    if not _in_scope(rel) or _item_closed(root, rel):
        return None
    names = [n.strip() for n in _read(os.path.join(root, NAMES_FILE)).splitlines() if n.strip()]
    old, new = _before_and_after(data.get("tool_name"), tool_input, root, rel)
    added = [n for n in names if _count(n, new) > _count(n, old)]
    if not added:
        return None
    return (f"DATA SOURCE NAME WARNING: this edit adds {', '.join(added)} to {rel}. In live docs, "
            f"guides and backlog items, link to the document for that need in {SOURCES_DIR} "
            "instead of naming the provider. Keep the name only if the item is about that provider.")


if __name__ == "__main__":
    try:
        warning = warning_for(json.load(sys.stdin))
        if warning:
            hook_out.additional_context("PostToolUse", warning)
    except Exception:
        pass
