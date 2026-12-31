import importlib.util
import json
import os
import subprocess
import sys
import tempfile
import time
import unittest

SCRIPT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "source-gate.py")
SF_403 = 'Documentation Search Results for "x"\n\n**results:** {"error":{"error_message":"Error code: 403 - denied"}}'


def _load():
    spec = importlib.util.spec_from_file_location("source_gate", SCRIPT)
    mod = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(mod)
    return mod


class Base(unittest.TestCase):
    def setUp(self):
        self.m = _load()
        self.tmp = tempfile.TemporaryDirectory()
        self.addCleanup(self.tmp.cleanup)
        self.m.LOG_DIR = os.path.join(self.tmp.name, "log")
        self.root = os.path.join(self.tmp.name, "repo")
        os.makedirs(os.path.join(self.root, ".git"))
        os.makedirs(os.path.join(self.root, ".claude"))

    def call(self, tool, agent=None, **tool_input):
        data = {"session_id": "s", "tool_name": tool, "tool_input": tool_input}
        return {**data, "agent_id": agent} if agent else data

    def post(self, tool, response="ok", agent=None, **tool_input):
        self.m.hook_out.additional_context = lambda event, text: self.notices.append(text)
        self.notices = []
        self.m.post({**self.call(tool, agent, **tool_input), "tool_response": response,
                     "hook_event_name": "PostToolUse"})

    def file(self, rel, text=""):
        path = os.path.join(self.root, rel)
        os.makedirs(os.path.dirname(path), exist_ok=True)
        with open(path, "w", encoding="utf-8") as f:
            f.write(text)
        return path


class WebTests(Base):
    QUERY = "Syncfusion MAUI SfAutocomplete TextSearchMode"

    def search(self, query=None, agent=None):
        return self.m.web_denial(self.call("WebSearch", agent, query=query or self.QUERY))

    def try_both(self, name="SfAutocomplete", agent=None):
        self.post("mcp__sf-maui-mcp__search_docs", SF_403, agent, query=name)
        self.post("mcp__context7__query-docs", "ok", agent, libraryId="/syncfusion/maui-toolkit", query=name)

    def test_blocked_with_no_attempt_and_names_the_tools(self):
        reason = self.search()
        self.assertIn("mcp__sf-maui-mcp__search_docs", reason)
        self.assertIn("mcp__context7__query-docs", reason)

    def test_failed_attempt_unlocks_and_reports_the_outage(self):
        self.post("mcp__sf-maui-mcp__search_docs", SF_403, query="SfAutocomplete")
        self.assertIn("SOURCE DOWN", self.notices[0])
        self.assertNotIn("mcp__sf-maui-mcp", self.search())
        self.try_both()
        self.assertIsNone(self.search())

    def test_attempt_for_another_control_does_not_count(self):
        self.try_both("SfToolbar")
        self.assertIsNotNone(self.search())

    def test_old_attempt_does_not_count(self):
        self.try_both()
        data = self.call("WebSearch", query=self.QUERY)
        self.assertIsNotNone(self.m.web_denial(data, now=time.time() + self.m.WINDOW_SECONDS + 1))

    def test_subagent_needs_its_own_attempt(self):
        self.try_both()
        self.assertIsNotNone(self.search(agent="a1"))
        self.try_both(agent="a1")
        self.assertIsNone(self.search(agent="a1"))

    def test_missing_tool_is_unlocked_by_toolsearch(self):
        self.post("ToolSearch", query="select:mcp__sf-maui-mcp__search_docs")
        self.post("ToolSearch", query="context7 docs")
        self.assertIsNone(self.search())

    def test_every_topic_is_recognised(self):
        config = self.m.topics_config()
        for text, name in [("SfListView swipe", "Syncfusion"), ("Material Design 3 lists", "MD3"),
                           ("https://m3.material.io/components", "MD3"), (".NET MAUI shell", "MAUI / EF Core / SQLite / test libraries"),
                           ("EF Core collation", "MAUI / EF Core / SQLite / test libraries"), ("C# records", "C# / .NET"),
                           (".NET 10 breaking changes", "C# / .NET"), ("github spec-kit templates", "SDD")]:
            self.assertEqual(self.m.topic_of(text, config)["name"], name, text)

    def test_other_topics_pass(self):
        for query in ["best karaoke apps 2026", "Claude Code design skills", "Google Stitch pricing", "asp.net-free hosting"]:
            self.assertIsNone(self.search(query), query)

    def test_web_fetch_and_the_fetch_agent_are_covered(self):
        self.assertIsNotNone(self.m.web_denial(self.call("WebFetch", url="https://help.syncfusion.com/maui", prompt="read")))
        self.assertIsNotNone(self.m.web_denial(self.call("Agent", subagent_type="web-fetch", prompt="read the SfToolbar page")))
        self.assertIsNone(self.m.web_denial(self.call("Agent", subagent_type="implementor", prompt="use SfToolbar")))

    def test_shell_lookups(self):
        crawl = self.call("Bash", command="playwright-cli open https://m3.material.io/components/lists/specs")
        self.assertIn("context7", self.m.web_denial(crawl))
        self.post("mcp__context7__query-docs", libraryId="/websites/m3_material_io", query="Material Design 3 lists")
        self.post("mcp__context7__query-docs", libraryId="/websites/m3_material_io", query="md3 lists")
        self.assertIsNone(self.m.web_denial(crawl))
        self.assertIsNotNone(self.m.web_denial(self.call("Bash", command="curl -s https://help.syncfusion.com/maui")))
        for command in ["git commit -m 'see https://help.syncfusion.com'", "dotnet test Tests", "curl https://api.github.com/x"]:
            self.assertIsNone(self.m.web_denial(self.call("Bash", command=command)), command)

    def test_empty_answer_counts_as_tried_but_is_not_an_outage(self):
        self.post("mcp__sf-maui-mcp__search_docs", SF_403, query="SfAutocomplete")
        self.notices = []
        self.m.post({**self.call("mcp__context7__query-docs", query="SfAutocomplete"),
                     "hook_event_name": "PostToolUseFailure", "error": "No documentation matched this query."})
        self.assertEqual(self.notices, [])
        self.assertIsNone(self.search())

    def test_failure_event_is_an_outage(self):
        self.notices = []
        self.m.hook_out.additional_context = lambda event, text: self.notices.append(text)
        self.m.post({**self.call("mcp__context7__query-docs", query="x"),
                     "hook_event_name": "PostToolUseFailure", "error": "Connection closed"})
        self.assertIn("SOURCE DOWN", self.notices[0])

    def test_docs_that_mention_errors_are_not_an_outage(self):
        self.post("mcp__context7__query-docs", "How to return a problem. " * 40 + '{"error": {"code": 1}}', query="EF Core")
        self.assertEqual(self.notices, [])


class PatternTests(Base):
    def edit(self, old, new, rel="MyVocaList/UI/Components/Foo.xaml.cs"):
        return self.m.pattern_denial(self.call("Edit", file_path=os.path.join(self.root, rel), old_string=old, new_string=new))

    def test_blocks_each_added_pattern(self):
        for code in ["x.GetVisualTreeDescendants()", "row.ToHandler(ctx)", "ToHandler(row, context)",
                     "EntryHandler.Mapper.AppendToMapping(", "Dispatcher.DispatchDelayed(t, a)"]:
            self.assertIsNotNone(self.edit("", code), code)

    def test_allows_existing_removed_and_other_folders(self):
        self.assertIsNone(self.edit("x.ToHandler(a);", "x.ToHandler(b);"))
        self.assertIsNone(self.edit("x.ToHandler(a);", ""))
        self.assertIsNone(self.edit("", "x.ToHandler(a)", "Tests/FooTests.cs"))

    def test_write_compares_with_the_file_on_disk(self):
        path = self.file("MyVocaList/UI/Foo.cs", "a.ToHandler(b);")
        self.assertIsNone(self.m.pattern_denial(self.call("Write", file_path=path, content="a.ToHandler(b); //")))
        self.assertIsNotNone(self.m.pattern_denial(self.call("Write", file_path=path, content="a.ToHandler(b); a.ToHandler(c);")))

    def test_registry_entry_unlocks_only_that_pattern_and_file(self):
        self.file(".claude/exception-registry.md", "allow-pattern: ToHandler in Foo.xaml.cs — reason")
        self.assertIsNone(self.edit("", "x.ToHandler(a)"))
        self.assertIsNotNone(self.edit("", "x.DispatchDelayed(a)"))
        self.assertIsNotNone(self.edit("", "x.ToHandler(a)", "MyVocaList/UI/Bar.cs"))


class XamlTests(Base):
    def edit(self, rel="MyVocaList/UI/Pages/A.xaml"):
        path = self.file(rel, "<x/>")
        return self.m.xaml_denial(self.call("Edit", file_path=path, old_string="a", new_string="b"))

    def test_blocked_until_a_source_is_opened(self):
        self.assertIsNotNone(self.edit())
        self.post("Read", file_path="C:\\r\\MyVocaList\\UI\\Pages\\A.xaml")
        self.assertIsNotNone(self.edit(), "the edited file itself is not a source")
        self.post("mcp__sf-maui-mcp__search_docs", SF_403, query="SfButton")
        self.assertIsNotNone(self.edit(), "a failed lookup is not a source")
        self.post("Read", file_path="C:\\r\\MyVocaList\\UI\\Pages\\B.xaml")
        self.assertIsNone(self.edit())

    def test_guide_and_lookup_count(self):
        self.post("Read", file_path="C:\\r\\.claude\\library\\crud-form-page.md")
        self.assertIsNone(self.edit())

    def test_new_component_needs_a_syncfusion_lookup(self):
        path = os.path.join(self.root, "MyVocaList/UI/Components/New.xaml")
        new = self.call("Write", file_path=path, content="<x/>")
        self.post("Read", file_path="B.xaml")
        self.assertIn("NEW COMPONENT", self.m.xaml_denial(new))
        self.post("Bash", command="grep SfToolbar ~/.nuget/packages/syncfusion.maui.core/35.2.12/lib/net10.0/Syncfusion.Maui.Core.xml")
        self.assertIsNone(self.m.xaml_denial(new))


class ScriptTests(unittest.TestCase):
    def run_script(self, mode, payload):
        return subprocess.run([sys.executable, SCRIPT, mode], input=payload, capture_output=True, text=True)

    def test_emits_deny_json_and_never_fails(self):
        session = "test-" + str(time.time())
        out = self.run_script("pre", json.dumps({"session_id": session, "tool_name": "WebSearch",
                                                 "tool_input": {"query": "SfAutocomplete"}}))
        self.assertEqual(json.loads(out.stdout)["hookSpecificOutput"]["permissionDecision"], "deny")
        for mode in ("pre", "post"):
            broken = self.run_script(mode, "not json")
            self.assertEqual((broken.returncode, broken.stdout), (0, ""))


if __name__ == "__main__":
    unittest.main()
