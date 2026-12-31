"""Source gate: enforces .claude/rules/workflow.md Rule 6 (source order for docs and examples).

PreToolUse (`source-gate.py pre`), each check denies the call:
  A. Web lookup of a topic in source-topics.json before that topic's sources were tried.
     Covers WebSearch, WebFetch, the web-fetch agent, and playwright-cli / curl-like shell calls.
     Trying is enough: a failed or empty call unlocks the next source.
  B. An edit under MyVocaList/UI/ that adds a pattern used to work around a control. Unlocked by a line
     `allow-pattern: <pattern> in <file name>` in .claude/exception-registry.md.
  C. A .xaml edit with no source opened first; a new shared component with no Syncfusion lookup.
PostToolUse (`source-gate.py post`): logs the sources opened, and reports a source that failed.

The log is one file per agent (a subagent starts with an empty context, so it looks things up itself) in
the system temp folder. Fail-open: an internal error never blocks work.
"""
import json
import os
import re
import sys
import tempfile
import time

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import hook_out  # noqa: E402

HERE = os.path.dirname(os.path.abspath(__file__))
LOG_DIR = os.path.join(tempfile.gettempdir(), "myvocalist-source-gate")
WINDOW_SECONDS = 20 * 60
EDIT_TOOLS = ("Write", "Edit", "MultiEdit")
SHELL_TOOLS = ("Bash", "PowerShell")
LOOKUPS = ("sf-maui-mcp", "context7", "microsoft-learn", "m3-site", "package-docs")

MCP_SOURCE = re.compile(r"^mcp__(?:plugin_\w+?_)?(sf-maui-mcp|context7|microsoft-learn)__")
FAILED = re.compile(r'"error"\s*:\s*[{"]|Error code: \d{3}|quota exceeded', re.I)
FAILED_SCAN_CHARS = 600  # an outage is at the start of the answer; later matches are doc samples
EMPTY = re.compile(r"no documentation|no results|matched this query|not found", re.I)  # answered, nothing there
SF_NAME = re.compile(r"\bSf([A-Z]\w+)")
URL = re.compile(r"https?://[^\s\"'`)]+")
FETCHER = re.compile(r"(?:^|[;&|(\n]\s*)(?:curl|wget|iwr|irm|Invoke-WebRequest|Invoke-RestMethod)\b[^\n;|]*", re.I)
PACKAGE_DOCS = re.compile(r"syncfusion\.maui[^\n]*\.xml|\.nuget[^\n]*syncfusion\.maui", re.I)
XAML_FILE = re.compile(r"[\w.-]+\.xaml\b(?!\.cs)")
UI_GUIDE = re.compile(r"\.claude/library/(?:m3-|crud-|syncfusion-|dialogs-|ux-|theme-)[\w-]*\.md$")

PATTERNS = {
    "GetVisualTreeDescendants": re.compile(r"\bGetVisualTreeDescendants\s*\("),
    "ToHandler": re.compile(r"\bToHandler\s*\("),
    "HandlerMapper": re.compile(r"\.Mapper\s*\.\s*(?:AppendToMapping|PrependToMapping|ModifyMapping)\b"),
    "DispatchDelayed": re.compile(r"\bDispatchDelayed\s*\("),
}


def norm(path):
    return (path or "").replace("\\", "/")


def topics_config():
    with open(os.path.join(HERE, "source-topics.json"), encoding="utf-8") as f:
        return json.load(f)


# ── log ──────────────────────────────────────────────────────────────────────

def log_path(data):
    key = "{0}-{1}".format(data.get("session_id") or "none", data.get("agent_id") or "main")
    return os.path.join(LOG_DIR, re.sub(r"[^\w-]", "_", key) + ".jsonl")


def record(data, source, text, ok):
    os.makedirs(LOG_DIR, exist_ok=True)
    with open(log_path(data), "a", encoding="utf-8") as f:
        f.write(json.dumps({"t": time.time(), "source": source, "text": text[:2000], "ok": ok}) + "\n")


def entries(data):
    try:
        with open(log_path(data), encoding="utf-8") as f:
            return [json.loads(line) for line in f if line.strip()]
    except OSError:
        return []


# ── A. sources before the web ────────────────────────────────────────────────

def web_request(tool, tool_input):
    """(text, own source or None) of a web lookup, or None when the call is not one."""
    if tool == "WebSearch":
        domains = " ".join(tool_input.get("allowed_domains") or [])
        return tool_input.get("query", "") + " " + domains, None
    if tool == "WebFetch":
        return tool_input.get("url", "") + " " + tool_input.get("prompt", ""), None
    if tool in ("Agent", "Task") and tool_input.get("subagent_type") == "web-fetch":
        return tool_input.get("prompt", ""), None
    if tool in SHELL_TOOLS:
        command = tool_input.get("command", "")
        scope = command if re.search(r"\bplaywright-cli\b", command) else " ".join(FETCHER.findall(command))
        urls = " ".join(URL.findall(scope))
        if urls:
            return urls, "m3-site" if "m3.material.io" in urls else None
    return None


def topic_of(text, config):
    return next((t for t in config["topics"] if re.search(t["pattern"], text)), None)


def was_tried(source, topic, text, log, now):
    names = [n.lower() for n in SF_NAME.findall(text)]
    for e in log:
        if e["source"] != source or now - e["t"] > WINDOW_SECONDS:
            continue
        if e["text"].startswith("toolsearch:"):
            return True  # the server is down or not loaded: looking for its tool is the attempt
        if source != "sf-maui-mcp" and not re.search(topic["pattern"], e["text"]):
            continue
        if not names or any(n in e["text"].lower() for n in names):
            return True
    return False


def web_denial(data, now=None):
    request = web_request(data.get("tool_name"), data.get("tool_input") or {})
    if not request:
        return None
    text, own_source = request
    config = topics_config()
    topic = topic_of(text, config)
    if not topic:
        return None
    needed = topic["sources"]
    if own_source in needed:
        needed = needed[:needed.index(own_source)]
    log = entries(data)
    missing = [s for s in needed if not was_tried(s, topic, text, log, now or time.time())]
    if not missing:
        return None
    steps = "\n".join("- " + config["hints"].get(s, s) for s in missing)
    extra = ("\nThe installed package XML docs (~/.nuget/packages/syncfusion.maui.*) also match our exact version."
             if topic["name"] == "Syncfusion" else "")
    return (f"SOURCE ORDER (workflow.md Rule 6): the web is the last option for {topic['name']}. "
            f"First try, for this same question:\n{steps}{extra}\n"
            "An attempt that fails counts. If the tool is not loaded, search for it with ToolSearch; that counts too.")


# ── B. workaround patterns ───────────────────────────────────────────────────

def repo_root(path):
    folder = os.path.dirname(os.path.abspath(path))
    while not os.path.exists(os.path.join(folder, ".git")):
        parent = os.path.dirname(folder)
        if parent == folder:
            return None
        folder = parent
    return folder


def read_text(path):
    try:
        with open(path, encoding="utf-8", errors="ignore") as f:
            return f.read()
    except OSError:
        return ""


def old_and_new(tool, tool_input):
    if tool == "Write":
        return read_text(tool_input.get("file_path", "")), tool_input.get("content") or ""
    edits = tool_input.get("edits") or [tool_input]
    return ("\n".join(e.get("old_string") or "" for e in edits),
            "\n".join(e.get("new_string") or "" for e in edits))


def pattern_denial(data):
    tool_input = data.get("tool_input") or {}
    path = norm(tool_input.get("file_path"))
    if data.get("tool_name") not in EDIT_TOOLS or "/MyVocaList/UI/" not in path or not path.endswith(".cs"):
        return None
    old, new = old_and_new(data["tool_name"], tool_input)
    added = [n for n, p in PATTERNS.items() if len(p.findall(new)) > len(p.findall(old))]
    if not added:
        return None
    name = os.path.basename(path)
    registry = read_text(os.path.join(repo_root(path) or "", ".claude", "exception-registry.md"))
    added = [n for n in added if f"allow-pattern: {n} in {name}" not in registry]
    if not added:
        return None
    return (f"WORKAROUND PATTERN: this edit adds {', '.join(added)} to {name}. Do not work around a control: look for "
            "the built-in option first (workflow.md Rule 6, CLAUDE.md Syncfusion gate). If a written comparison of gain "
            "against effort was approved, add this line to .claude/exception-registry.md with the reason: "
            + "; ".join(f"`allow-pattern: {n} in {name}`" for n in added))


# ── C. a source before UI edits ──────────────────────────────────────────────

def xaml_denial(data):
    path = norm((data.get("tool_input") or {}).get("file_path"))
    if data.get("tool_name") not in EDIT_TOOLS or "/MyVocaList/" not in path or not path.endswith(".xaml"):
        return None
    name = os.path.basename(path)
    log = [e for e in entries(data) if e["ok"]]
    if "/UI/Components/" in path and not os.path.exists(path):
        syncfusion = next(t for t in topics_config()["topics"] if t["name"] == "Syncfusion")["pattern"]
        if any(e["source"] in ("sf-maui-mcp", "package-docs") or
               (e["source"] in LOOKUPS and re.search(syncfusion, e["text"])) for e in log):
            return None
        return (f"NEW COMPONENT: {name} is a new shared component and no Syncfusion lookup succeeded yet. Check for a "
                "built-in first: sf-maui-mcp, Context7 /syncfusion/maui-toolkit, or the package XML docs "
                "(~/.nuget/packages/syncfusion.maui.*).")
    if any(e["source"] in LOOKUPS or e["source"] == "ui-guide" or
           (e["source"] == "xaml" and e["text"] != name) for e in log):
        return None
    return (f"SOURCE BEFORE UI EDIT (workflow.md Rule 6): open one source before editing {name}: a similar screen or "
            "component in the app (another .xaml), the matching UI guide in .claude/library, or a docs lookup.")


# ── post: log what was opened ────────────────────────────────────────────────

def opened(data):
    """(source, text) pairs for this call."""
    tool, tool_input = data.get("tool_name") or "", data.get("tool_input") or {}
    match = MCP_SOURCE.match(tool)
    if match:
        return [(match.group(1), json.dumps(tool_input, ensure_ascii=False))]
    if tool == "ToolSearch":
        query = tool_input.get("query", "")
        return [(s, "toolsearch:" + query) for s in ("sf-maui-mcp", "context7", "microsoft-learn") if s in query]
    if tool in ("Read", "Grep"):
        text = norm(tool_input.get("file_path") or tool_input.get("path"))
        if text.endswith(".xaml"):
            return [("xaml", os.path.basename(text))]
        if UI_GUIDE.search(text):
            return [("ui-guide", text)]
        return [("package-docs", text)] if PACKAGE_DOCS.search(text) else []
    if tool in SHELL_TOOLS:
        command = norm(tool_input.get("command", ""))
        found = [("xaml", n) for n in sorted(set(XAML_FILE.findall(command)))]
        if PACKAGE_DOCS.search(command):
            found.append(("package-docs", command))
        request = web_request(tool, tool_input)
        if request and request[1]:
            found.append((request[1], request[0]))
        return found
    return []


def post(data):
    response = data.get("tool_response") or data.get("error")
    response = response if isinstance(response, str) else json.dumps(response or "", ensure_ascii=False)
    event = data.get("hook_event_name") or "PostToolUse"
    is_mcp = bool(MCP_SOURCE.match(data.get("tool_name") or ""))
    failed = event == "PostToolUseFailure" or (is_mcp and bool(FAILED.search(response[:FAILED_SCAN_CHARS].replace("\\", ""))))
    for source, text in opened(data):
        # A ToolSearch only proves an attempt, never that a doc was read.
        record(data, source, text, ok=not failed and not text.startswith("toolsearch:"))
    if failed and is_mcp and not EMPTY.search(response[:FAILED_SCAN_CHARS]):
        hook_out.additional_context(event, f"SOURCE DOWN: {data['tool_name']} returned an error. Tell Helder in your "
                                           "reply, then use the next source in workflow.md Rule 6.")


def main():
    try:
        data = json.load(sys.stdin)
        if sys.argv[1:] == ["post"]:
            post(data)
            return
        reason = web_denial(data) or pattern_denial(data) or xaml_denial(data)
        if reason:
            hook_out.deny(reason)
    except Exception:
        pass


if __name__ == "__main__":
    main()
