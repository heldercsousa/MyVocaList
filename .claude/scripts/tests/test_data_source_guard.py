import importlib.util
import json
import os
import subprocess
import sys
import tempfile
import unittest

SCRIPT = os.path.join(os.path.dirname(__file__), "..", "data-source-guard.py")


def _load():
    spec = importlib.util.spec_from_file_location("data_source_guard", SCRIPT)
    mod = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(mod)
    return mod


class DataSourceGuardTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.m = _load()

    def setUp(self):
        self.tmp = tempfile.TemporaryDirectory()
        self.root = self.tmp.name
        os.makedirs(os.path.join(self.root, ".git"))
        self.write("Docs/Management/data-sources/provider-names.txt", "Deezer\nWikimedia Commons\n")

    def tearDown(self):
        self.tmp.cleanup()

    def write(self, rel, text):
        path = os.path.join(self.root, *rel.split("/"))
        os.makedirs(os.path.dirname(path), exist_ok=True)
        with open(path, "w", encoding="utf-8") as f:
            f.write(text)
        return path

    def edit(self, rel, old, new):
        path = self.write(rel, new)
        return self.m.warning_for(
            {"tool_name": "Edit", "tool_input": {"file_path": path, "old_string": old, "new_string": new}})

    def test_warns_when_an_edit_adds_a_name(self):
        for rel in ["Docs/Management/BusinessFeatures/x/design.md", ".claude/library/ux.md",
                    "CLAUDE.md", ".claude/worktrees/wt/Docs/Management/x/design.md"]:
            if "worktrees" in rel:
                os.makedirs(os.path.join(self.root, ".claude", "worktrees", "wt", ".git"), exist_ok=True)
                self.write(".claude/worktrees/wt/Docs/Management/data-sources/provider-names.txt", "Deezer\n")
            self.assertIn("Deezer", self.edit(rel, "a search", "a Deezer search") or "", rel)

    def test_warns_on_a_name_of_two_words(self):
        self.assertIn("Wikimedia Commons", self.edit("README.md", "", "photos from Wikimedia Commons") or "")

    def test_silent_when_the_name_was_already_there(self):
        self.assertIsNone(self.edit("README.md", "Deezer search", "Deezer song search"))

    def test_silent_inside_paths_links_and_identifiers(self):
        new = ("[spec](../2026-11-11-deezer/README.md) `changes/x-deezer/` https://deezer.com/a "
               "backfill-deezer-images DeezerProvider")
        self.assertIsNone(self.edit("README.md", "", new))

    def test_silent_on_history_generated_files_and_code(self):
        for rel in ["Docs/Management/data-sources/songs.md",
                    "Docs/Management/BACKLOG.md",
                    "Docs/Management/BACKLOG-POST-MVP.md",
                    "Docs/Management/LEDGER-archive.md",
                    "Docs/Management/backlog-archive/a.md",
                    "Docs/Management/x/archive/plan.md",
                    "Docs/Management/x/task-log.md",
                    "Docs/Management/x/findings-search.md",
                    "Docs/Management/x/bugs/y/README.md",
                    "Docs/DevEnv/device-debug-log.md",
                    "MyVocaList.Services/Search.cs"]:
            self.assertIsNone(self.edit(rel, "", "Deezer"), rel)

    def test_silent_on_shipped_and_superseded_items(self):
        for status in ["✅ Done", "\U0001F535 Superseded"]:
            self.write("Docs/Management/x/changes/a/README.md", "---\nstatus: %s\n---\n" % status)
            self.assertIsNone(self.edit("Docs/Management/x/changes/a/design.md", "", "Deezer"), status)

    def test_full_rewrite_is_compared_with_the_committed_file(self):
        root = self.root
        os.rmdir(os.path.join(root, ".git"))
        path = self.write("README.md", "Deezer search\n")
        run = lambda *a: subprocess.run(["git", "-C", root, *a], check=True, capture_output=True)
        run("init", "-q")
        run("add", "README.md")
        run("-c", "user.name=t", "-c", "user.email=t@t", "-c", "core.hooksPath=none", "commit", "-qm", "t")
        data = lambda text: {"tool_name": "Write", "tool_input": {"file_path": path, "content": text}}
        self.assertIsNone(self.m.warning_for(data("Deezer search, reworded\n")))
        self.assertIn("Deezer", self.m.warning_for(data("Deezer search\nDeezer art\n")) or "")

    def test_script_emits_hook_json_and_never_fails(self):
        path = self.write("README.md", "Deezer")
        payload = {"tool_name": "Edit",
                   "tool_input": {"file_path": path, "old_string": "", "new_string": "Deezer"}}
        for stdin, expects_output in [(json.dumps(payload), True), ("not json", False)]:
            r = subprocess.run([sys.executable, SCRIPT], input=stdin, capture_output=True, text=True)
            self.assertEqual(0, r.returncode)
            self.assertEqual(expects_output, "additionalContext" in r.stdout)


if __name__ == "__main__":
    unittest.main()
