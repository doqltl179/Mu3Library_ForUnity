#!/usr/bin/env python3
"""agentkit: render, check, install, and update the agent kit.

Stdlib only; requires Python 3.11+ (tomllib).
Usage: python <kit-root>/tools/agentkit.py <command> [options]
Kit root is `.ai/kit/` in an installed project and the repository root in the kit's own repository.
The rules this tool enforces are owned by the wiki under core/wiki/; this file owns only the mechanics
and the adapter table (which files each AI tool reads).
"""
from __future__ import annotations

import argparse
import datetime as dt
import difflib
import fnmatch
import hashlib
import json
import os
import re
import shutil
import subprocess
import sys
import tempfile
import unicodedata
from collections.abc import Iterable
from dataclasses import dataclass, field
from pathlib import Path

if sys.version_info < (3, 11):
    sys.exit("agentkit requires Python 3.11 or newer (tomllib).")
import tomllib  # noqa: E402

KIT_ROOT = Path(__file__).resolve().parent.parent
CORE = KIT_ROOT / "core"
RADAR = CORE / "wiki" / "evolution" / "tech-radar.md"
GEN_MARK = "agentkit:generated"
PAYLOAD = ["core", "tools/agentkit.py", "VERSION", "CHANGELOG.md", "LICENSE"]
# Files that Python, an operating system, or an editor leaves in any folder; nobody wrote them. Only `__pycache__` counts
# as a folder: others may hold real files, such as `Samples~/` in a Unity package.
LEFTOVER_RE = re.compile(r"(?:^|/)(?:__pycache__/.*|\.DS_Store|\._[^/]*|Thumbs\.db|desktop\.ini|\.directory|[^/]*~|\.[^/]*\.sw[a-p])$",
                         re.I)
NAME_RE = re.compile(r"^[a-z0-9]+(?:-[a-z0-9]+)*$")
DATE_RE = re.compile(r"^\d{4}-\d{2}-\d{2}$")
TOOL_NAME_RE = re.compile(r"[A-Za-z0-9_*./-]+")   # A `tools.<tool>` entry in a binding: safe in a comma list and in YAML
LINK_RE = re.compile(r"(!?\[[^\]\n]*\]\()([^)\s]+)((?:\s+\"[^\"]*\")?\))")
REGION_RE = re.compile(r"(<!-- agentkit:begin (?P<name>[\w-]+) -->\n)(?P<body>.*?)(<!-- agentkit:end (?P=name) -->)", re.S)
CONDITION_RE = re.compile(r"\{\{([a-z][a-z-]*)\|([^|{}\n]*)(?:\|([^|{}\n]*))?\}\}")
FRONTMATTER_KEY_RE = re.compile(r"""^([A-Za-z_][\w-]*(?=:)|[^\s#"'\[{-][^:]*?(?=\s*:(?:\s|$)))\s*:\s*(.*)$""")
# The frontmatter fields each kind of doc has, by the shape of their value; the specs in core/wiki/authoring/ own their
# meaning. Any other field is the project's own, in whatever shape it likes.
FRONTMATTER_TEXTS = {
    "agent": {"name", "description", "department", "tier", "access", "volatility", "reviewed", "extends"},
    "skill": {"name", "description", "category", "volatility", "reviewed", "scope"},
    "stack": {"id", "title", "kind", "volatility", "reviewed"},
    "page": {"owns", "volatility", "reviewed"},
}
FRONTMATTER_LISTS = {"agent": set(), "skill": {"targets"}, "stack": {"applies_to", "related", "sources"},
                     "page": {"applies_to", "sources"}}
SKILL_SCOPES = ["kit-repo", "opt-in"]  # Values of the optional skill field `scope`; skill-spec.md «Frontmatter» owns their meaning.
PROFILE_CHOICES = {  # Profile keys that take only these values; the template's comment on each key owns their meaning.
    "hosting.platform": ["github", "none"],
    "policy.commit_convention": ["conventional", "none"],
    "policy.review_gate": ["all", "non-trivial", "none"],
}
# What the profile template shows only in comments, because the project names the entries ("*" is any name) or repeats them.
PROFILE_OPEN = {
    "commands": {"*": str},
    "release": {"packages": [{"name": str, "version_file": str, "changelog": str, "tag_pattern": str}]},
    "stack_paths": {"*": list},
    "bindings": {"*": {"paths": list, "stacks": list, "commands": list, "notes": str, "tools": {"*": list}}},
    "models": {"*": {"*": str}},
}
TYPE_TEXT = {str: "a string", bool: "true or false, without quotes", int: "a whole number, without quotes",
             list: "a list of strings"}

# Adapter table: the single owner of which files each AI tool reads. Rendered into tool-adapters.md.
# `agent_context`: the entry file a rendered agent of the tool starts with in its context, when the tool documents one;
# the agent file's «Protocol» then says that AGENTS.md is already loaded.
ADAPTERS: dict[str, dict[str, str | None]] = {
    "claude": {
        "entry": "CLAUDE.md (imports AGENTS.md)",
        "agents": ".claude/agents/{name}.md",
        "agent_context": "CLAUDE.md",
        "skills": ".claude/skills/{name}/",
        "rules": ".claude/rules/stack-{id}.md (paths frontmatter; plus excludeAgent when copilot is also a target)",
    },
    "codex": {
        "entry": "AGENTS.md (read natively)",
        "agents": ".codex/agents/{name}.toml",
        "agent_context": None,
        "skills": ".agents/skills/{name}/",
        "rules": None,
    },
    "copilot": {
        "entry": ".github/copilot-instructions.md (points to AGENTS.md)",
        "agents": ".github/agents/{name}.agent.md",
        "agent_context": None,
        "skills": ".github/skills/{name}/ (only a skill that goes to neither .claude/skills/ nor .agents/skills/, which Copilot "
                  "also reads)",
        "rules": ".github/instructions/stack-{id}.instructions.md (applyTo)",
    },
    "grok": {
        "entry": "AGENTS.md (read natively)",
        "agents": ".cursor/agents/{name}.md",
        "agent_context": None,
        "skills": None,
        "rules": ".cursor/rules/stack-{id}.mdc (globs)",
    },
    "gemini": {
        "entry": "GEMINI.md (imports AGENTS.md)",
        "agents": None,
        "agent_context": None,
        "skills": None,
        "rules": None,
    },
    "antigravity": {
        "entry": "AGENTS.md (read natively)",
        "agents": ".agents/agents/{name}.md",
        "agent_context": None,
        "skills": ".agents/skills/{name}/",
        "rules": ".agents/rules/stack-{id}.md (trigger: glob, with globs)",
    },
}
SKILL_TARGETS = [t for t, adapter in ADAPTERS.items() if adapter["skills"]]  # Values of the optional skill field `targets`.
# Targets whose tool got a new name: a profile with the old one is told the new one.
RENAMED_TARGETS = {"cursor": "grok"}
# Paths where AI tools look for instruction files. Files here that agentkit did not generate are reported,
# because tools load them alongside the kit's files. Rendered into tool-adapters.md.
INSTRUCTION_SURFACES = [
    "**/AGENTS.md", "**/AGENTS.override.md", "**/CLAUDE.md", "**/GEMINI.md", ".cursorrules", ".windsurfrules",
    ".claude/agents/**", ".claude/commands/**", ".claude/rules/**", ".claude/skills/**",
    ".codex/agents/**", ".codex/skills/**",
    # Antigravity also reads the three other spellings of `.agents/`.
    *(f"{root}/{kind}/**" for root in (".agents", ".agent", "_agents", "_agent") for kind in ("agents", "rules", "skills", "workflows")),
    ".copilot/skills/**", ".github/copilot-instructions.md", ".github/agents/**", ".github/instructions/**",
    ".github/prompts/**", ".github/skills/**",
    ".cursor/agents/**", ".cursor/rules/**", ".cursor/skills/**",
    ".gemini/agents/**", ".gemini/skills/**", ".grok/agents/**", ".grok/rules/**", ".grok/skills/**",
]
# Kit, overlay, and generated agent files: the paths «Editor Settings» and «Line Endings» in installation.md cover.
AGENT_FILE_GLOBS = [".ai/**", "AGENTS.md", "CLAUDE.md", "GEMINI.md", ".claude/**", ".codex/**", ".agents/**", ".cursor/**",
                    ".github/agents/**", ".github/instructions/**", ".github/skills/**", ".github/copilot-instructions.md"]
EDITORCONFIG_SECTION = (
    "\n# agentkit: kit, overlay, and generated agent files stay UTF-8 without a byte-order mark,\n"
    "# because frontmatter parsers misread a BOM before the opening ---.\n"
    "[{" + ",".join(AGENT_FILE_GLOBS) + "}]\n"
    "charset = utf-8\n"
)
GITATTRIBUTES_COMMENT = ("agentkit: kit, overlay, and generated agent files check out with LF, the line endings "
                         "agentkit.py writes, so a converting checkout does not list them as modified")
GITATTRIBUTES_LINES = [f"{glob} text=auto eol=lf" for glob in AGENT_FILE_GLOBS]
# Profile sections that hold the project's own policy: values there stay explicit even when they equal a kit default,
# so a changed default never changes a project's branches, hosting, or doc paths («Profile» in project-overlay.md).
EXPLICIT_SECTIONS = ("policy", "hosting", "docs")
GLOSSARY_TEMPLATE = "wiki/glossary.md"   # Under core/templates/project/; install never copies it (see overlay_templates).
# `tools`: the only ones a read-only agent gets. Claude's list also leaves out MCP and app-injected tools, `Skill`, and
# `ToolSearch`, whose definitions an inheriting agent carries into every dispatch; the role opens a skill's `SKILL.md`
# from the catalog instead. A listed tool the session does not have, such as `PowerShell` where it is not turned on,
# is not granted («Tool Notes» in tool-adapters.md). Antigravity's names are the ones its guide for users of Claude Code
# maps these tools to, plus `send_message`, with which a subagent answers its caller; a wrong name there can hang the agent.
# `Kit.tool_allowlist` builds a card's list from these, its dispatch tool, and `tools.<tool>` in its binding.
READ_ONLY_TOOLS = {
    "claude": ["Read", "Grep", "Glob", "Bash", "PowerShell", "WebFetch", "WebSearch"],
    "copilot": ["read", "search", "execute", "web"],
    "antigravity": ["read_file", "run_command", "manage_task", "search_web", "send_message"],
}
# A read-only agent also goes without its tool's dispatch tool, so it dispatches no subagent (step 7 of «Role Protocol»
# in delegation.md): the allowlists leave it out. `orchestrator`, and a card that extends it, keeps it:
# a session started from an agent file, or a custom agent picked as the main chat agent, takes that file's tool limits
# for the main conversation, where the orchestrator dispatches («Tool Notes» in tool-adapters.md). Copilot and Antigravity
# add the tool below to their list; Claude denies only the edit tools instead of listing allowed ones, so the main
# conversation keeps `Agent` and its other tools.
DISPATCH_TOOLS = {"copilot": "agent", "antigravity": "invoke_subagent"}
DISPATCHER = "orchestrator"
DISPATCHER_DENIED = {"claude": ["Edit", "Write", "NotebookEdit"]}   # `disallowedTools` of a Claude `orchestrator` file
# Tools that `tools.<tool>` in a read-only role's binding may not add, by the names the tool's docs give them: the edit
# tools always, and the dispatch tools unless the role dispatches. `check` reads a binding entry, and the tool set before
# its first `/` (`edit/editFiles`), as a glob and compares case-insensitively, so `*` counts too («Tool Notes» in
# tool-adapters.md).
BINDING_DENIED = {
    "claude": {"edit": ["Edit", "Write", "NotebookEdit"], "dispatch": ["Agent", "Task", "Workflow"]},
    "copilot": {"edit": ["edit", "MultiEdit", "Write", "NotebookEdit"],
                "dispatch": ["agent", "custom-agent", "Task", "runSubagent"]},
    "antigravity": {"edit": ["edit_file", "write_file", "replace_file_content", "write_to_file"],
                    "dispatch": ["invoke_subagent", "define_subagent", "run_workflow"]},
}
# Codex has no per-agent read-only setting: `sandbox_mode` in an agent file does not override the parent session, so a
# read-only card asks for it in `developer_instructions` instead («Tool Notes» in tool-adapters.md).
READ_ONLY_INSTRUCTIONS = {
    "codex": "## Access\n\nThis role is read-only: read, search, and run read-only commands, checks and tests included, "
             "but do not change the project's files, whether with an edit tool or a shell command. Report the change you "
             "would make instead.",
}


# --------------------------------------------------------------------------- utilities

def read_text(path: Path) -> str:
    # utf-8-sig drops a byte-order mark that editors add under `charset = utf-8-bom`.
    return path.read_text(encoding="utf-8-sig").replace("\r\n", "\n")


def write_text(path: Path, text: str) -> None:
    path.parent.mkdir(parents=True, exist_ok=True)
    with open(path, "w", encoding="utf-8", newline="\n") as fh:
        fh.write(text)


def posix(path: str | Path) -> str:
    return str(path).replace("\\", "/")


def rel(path: Path, base: Path) -> str:
    """The path from `base`, or the full path when none leads there, as from one Windows drive to another."""
    try:
        return posix(os.path.relpath(path, base))
    except ValueError:
        return posix(os.path.abspath(path))


def plain(data: bytes) -> bytes:
    """Text without what a checkout or an editor adds to it: a byte-order mark and CRLF line endings."""
    try:
        return data.decode("utf-8-sig").replace("\r\n", "\n").encode("utf-8")
    except UnicodeDecodeError:
        return data


def file_hash(path: Path) -> str:
    return hashlib.sha256(plain(path.read_bytes())).hexdigest()


def expand_braces(pattern: str) -> list[str]:
    """The patterns a glob with `{a,b}` groups stands for, for a tool that splits a list of globs at every comma."""
    group = re.search(r"\{([^{}]*,[^{}]*)\}", pattern)
    if not group:
        return [pattern]
    return [glob for part in group[1].split(",") for glob in expand_braces(pattern[:group.start()] + part + pattern[group.end():])]


def glob_re(pattern: str) -> re.Pattern[str]:
    out, i = "", 0
    while i < len(pattern):
        if pattern.startswith("**/", i):
            out, i = out + "(?:.*/)?", i + 3
        elif pattern.startswith("**", i):
            out, i = out + ".*", i + 2
        elif pattern[i] == "*":
            out, i = out + "[^/]*", i + 1
        elif pattern[i] == "?":
            out, i = out + "[^/]", i + 1
        else:
            out, i = out + re.escape(pattern[i]), i + 1
    return re.compile("^" + out + "$")


def today() -> dt.date:
    return dt.date.today()


def parse_date(value: object) -> dt.date | None:
    """A `YYYY-MM-DD` value as a date; None when it is missing, malformed, or impossible (2020-02-30)."""
    if value is None or not DATE_RE.match(str(value)):
        return None
    try:
        return dt.date.fromisoformat(str(value))
    except ValueError:
        return None


# --------------------------------------------------------------------------- frontmatter

def _scalar(value: str) -> str:
    value = value.strip()
    if len(value) >= 2 and value[0] == value[-1] == '"':
        try:
            return json.loads(value)
        except json.JSONDecodeError:
            return value[1:-1]
    if len(value) >= 2 and value[0] == value[-1] == "'":
        return value[1:-1].replace("''", "'")
    return value


def _inline_list(value: str) -> list[str]:
    inner = value.strip()[1:-1]
    items, buf, quote = [], "", ""
    for ch in inner:
        if quote:
            buf += ch
            if ch == quote:
                quote = ""
        elif ch in "\"'":
            quote, buf = ch, buf + ch
        elif ch == ",":
            items.append(buf)
            buf = ""
        else:
            buf += ch
    if buf.strip():
        items.append(buf)
    return [_scalar(item) for item in items if item.strip()]


def _unread_form(value: str) -> str | None:
    """How a one-line frontmatter value is written when agentkit does not read that form, else None."""
    if value.startswith(("|", ">")):
        return "starts a block scalar (`|` or `>`)"
    closing = {"[": "]", '"': '"', "'": "'"}.get(value[:1])
    if closing and (len(value) < 2 or not value.endswith(closing)):
        return f"opens with `{value[0]}` but the line does not end with `{closing}`"
    return None


def parse_frontmatter(text: str, problems: list[str] | None = None) -> tuple[dict | None, str]:
    """Parse the flat YAML subset the kit uses: one-line scalars, inline lists, and dash lists.

    `problems` collects a message for each key whose value has another form and for each other line that fits nowhere.
    The result is wrong or incomplete there, so `validate` reports the messages as errors.
    """
    if not text.startswith("---\n"):
        return None, text
    end = text.find("\n---\n", 3)
    if end == -1:
        if text.endswith("\n---"):
            end = len(text) - 4
        else:
            return None, text
    block, body = text[4:end], text[end + 5:]
    meta: dict = {}
    problems = [] if problems is None else problems
    key = None
    open_list = False   # Nothing follows `key:` on its line, so dash items belong to it.
    reported = False    # `key` has a message already; its other lines need none.
    for number, line in enumerate(block.split("\n"), 2):
        line = line.rstrip()
        if not line or line.lstrip().startswith("#"):
            continue
        item = re.match(r"^(?:\s+-\s*|-\s+)(.*)$", line)
        pair = FRONTMATTER_KEY_RE.match(line)
        if item and open_list:
            form = _unread_form(item.group(1))
            meta[key].append(_scalar(item.group(1)))
        elif pair:
            key, value = pair.groups()
            if key in meta:
                problems.append(f"frontmatter line {number}: '{key}' appears a second time; keep one of the two")
            open_list, reported = not value or value.startswith("#"), False
            form = _unread_form(value)
            meta[key] = [] if open_list else _inline_list(value) if value.startswith("[") else _scalar(value)
        elif key is None or not line[0].isspace():
            problems.append(f"frontmatter line {number}: {json.dumps(line, ensure_ascii=False)} is not `key: value`, "
                            "with a space after the colon and no quotes around the key")
            continue
        else:
            form = "continues on this line"
        if form and not reported:
            problems.append(f"frontmatter line {number}: '{key}' {form}, which agentkit does not read; write the value on "
                            "one line, in double quotes when it holds special characters, or a list as `- item` lines")
            reported = True
    return meta, body


def yaml_str(value: str) -> str:
    return json.dumps(value, ensure_ascii=False)


# --------------------------------------------------------------------------- model

@dataclass
class Doc:
    path: Path
    meta: dict
    body: str
    origin: str  # "core" or "project"
    problems: list[str] = field(default_factory=list)  # From parse_frontmatter

    @property
    def name(self) -> str:
        return (self.meta.get("name") or self.meta.get("id")
                or (self.path.parent.name if self.path.name == "SKILL.md" else self.path.stem))


@dataclass
class Report:
    errors: list[str] = field(default_factory=list)
    warnings: list[str] = field(default_factory=list)

    def error(self, msg: str) -> None:
        self.errors.append(msg)

    def warn(self, msg: str) -> None:
        self.warnings.append(msg)

    def emit(self) -> int:
        for msg in self.warnings:
            print(f"warning: {msg}")
        for msg in self.errors:
            print(f"error: {msg}")
        print(f"{len(self.errors)} error(s), {len(self.warnings)} warning(s)")
        return 1 if self.errors else 0


def parse_table(path: Path, name: str) -> list[list[str]]:
    """The rows below the header of a marked table.

    A break in the table stops the command, because the rows after it would go missing unnoticed.
    """
    lines = read_text(path).split("\n")
    marker = f"<!-- agentkit:table {name} -->"
    try:
        start = next(i for i, line in enumerate(lines) if line.strip() == marker)
    except StopIteration:
        raise SystemExit(f"agentkit: table '{name}' not found in {path}")
    rows: list[list[str]] = []
    ended = False
    for number, line in enumerate(lines[start + 1:], start + 2):
        if not line.strip():
            ended = bool(rows)
            continue
        if line.startswith("|") == ended:   # Text where a row belongs, or a row after the table ended.
            raise SystemExit(f"agentkit: table '{name}' in {path} breaks at line {number}: start every row with '|', and "
                             "leave no blank line or text between the marker and the last row; in an installed "
                             "project, restore the file from git")
        if ended:
            break
        cells = [c.strip().strip("`").strip() for c in line.strip().strip("|").split("|")]
        if all(set(c) <= set("-: ") for c in cells):
            continue
        rows.append(cells)
    if len(rows) < 2:
        raise SystemExit(f"agentkit: table '{name}' in {path} has no rows; in an installed project, restore the file from git")
    return rows[1:]  # drop header


class Kit:
    """Everything loaded from the kit and one project overlay."""

    def __init__(self, project: Path):
        self.project = project
        self.kit_repo = project.resolve() == KIT_ROOT.resolve()
        self.overlay = project / ".ai" / "project"
        self.generated = project / ".ai" / "generated"
        self.kit_rel = "." if self.kit_repo else rel(KIT_ROOT, project)
        self.cli = f"python {posix(Path(self.kit_rel) / 'tools' / 'agentkit.py')}"
        self.version = read_text(KIT_ROOT / "VERSION").strip() if (KIT_ROOT / "VERSION").exists() else "0.0.0"
        spec = CORE / "wiki" / "authoring"
        self.departments = {r[0]: r[1] for r in parse_table(spec / "agent-spec.md", "departments")}
        self.tiers = [r[0] for r in parse_table(spec / "agent-spec.md", "tiers")]
        self.access = [r[0] for r in parse_table(spec / "agent-spec.md", "access")]
        self.categories = [r[0] for r in parse_table(spec / "skill-spec.md", "skill-categories")]
        self.kinds = {r[0]: r[1].rstrip("/").split("/")[-1] for r in parse_table(spec / "stack-spec.md", "stack-kinds")}
        self.cadence = {r[0]: int(r[1]) for r in parse_table(CORE / "wiki" / "evolution" / "freshness-policy.md", "cadence")}
        self.budgets = [(glob_re(r[0]), r[0], int(r[1]))
                        for r in parse_table(CORE / "wiki" / "operating-model" / "context-budget.md", "budgets")]
        self.profile = self._load_profile()
        self.duplicates: list[tuple[str, Doc, Doc]] = []  # The kind, the doc left out, the doc that has the name
        self.agents = self._load_named("agent", (CORE / "agents").glob("*/*.md"), (self.overlay / "agents").glob("*.md"))
        self.skills = self._load_named("skill", (CORE / "skills").glob("*/SKILL.md"), (self.overlay / "skills").glob("*/SKILL.md"))
        self.stacks = self._load_named("stack", (CORE / "stacks").glob("*/*.md"))
        self.pages = [self._doc("page", p, "core") for p in [CORE / "START.md", *sorted((CORE / "wiki").rglob("*.md"))]] \
            + [self._doc("page", p, "project") for p in sorted((self.overlay / "wiki").rglob("*.md"))]

    # loading -------------------------------------------------------------
    @staticmethod
    def _doc(kind: str, path: Path, origin: str) -> Doc:
        problems: list[str] = []
        meta, body = parse_frontmatter(read_text(path), problems)
        meta = meta or {}
        for key, value in meta.items():   # Give each field its shape, so that its readers can rely on it.
            if value and key in FRONTMATTER_LISTS[kind] and isinstance(value, str):
                problems.append(f"frontmatter '{key}' must be a list, such as `[a, b]`")
                meta[key] = [value]
            elif value and key in FRONTMATTER_TEXTS[kind] and isinstance(value, list):
                problems.append(f"frontmatter '{key}' must be one value, not a list")
                meta[key] = ", ".join(value)
        return Doc(path, meta, body, origin, problems)

    def _load_named(self, kind: str, core: Iterable[Path], project: Iterable[Path] = ()) -> dict[str, Doc]:
        """The docs by name. A name belongs to the first doc that has it; the others go to `duplicates`, for `validate`."""
        docs: dict[str, Doc] = {}
        for path, origin in [*((p, "core") for p in sorted(core)), *((p, "project") for p in sorted(project))]:
            if path.name == "CATALOG.md":
                continue
            doc = self._doc(kind, path, origin)
            if doc.name in docs:
                self.duplicates.append((kind, doc, docs[doc.name]))
            else:
                docs[doc.name] = doc
        return docs

    def _load_profile(self) -> dict:
        defaults = tomllib.loads(read_text(CORE / "templates" / "project" / "profile.toml"))
        path = self.overlay / "profile.toml"
        user = tomllib.loads(read_text(path)) if path.exists() else {}
        self.user_profile = user
        self.default_profile = defaults

        def merge(base: dict, over: dict) -> dict:
            out = dict(base)
            for key, value in over.items():
                out[key] = merge(out[key], value) if isinstance(value, dict) and isinstance(out.get(key), dict) else value
            return out

        return merge(defaults, user)

    # selection -----------------------------------------------------------
    def _select(self, items: dict[str, Doc], section: str, group_key: str, report: Report | None) -> list[str]:
        conf = self.profile.get(section, {})
        chosen: set[str] = set()
        core_names = {n for n, d in items.items() if d.origin == "core"}
        for token in conf.get("enabled", []):
            if token == "*":
                chosen |= core_names
            elif token.startswith("@"):
                group = {n for n in core_names if items[n].meta.get(group_key) == token[1:]}
                if not group and report:
                    report.error(f"profile [{section}].enabled: no core item in group '{token}'")
                chosen |= group
            elif token in items:
                chosen.add(token)
            elif report:
                report.error(f"profile [{section}].enabled: unknown name '{token}'")
        for token in conf.get("disabled", []):
            if token not in items and report:
                report.error(f"profile [{section}].disabled: unknown name '{token}'")
            chosen.discard(token)
        chosen |= {n for n, d in items.items() if d.origin == "project"}
        return sorted(chosen)

    def active_agents(self, report: Report | None = None) -> list[str]:
        return self._select(self.agents, "agents", "department", report)

    def active_skills(self, report: Report | None = None) -> list[str]:
        return [n for n in self._select(self.skills, "skills", "category", report) if self.skill_applies(n)]

    def skill_applies(self, name: str) -> bool:
        """Whether the skill is active once "*" or its category selects it."""
        return self.skill_exclusion(name) is None

    def skill_exclusion(self, name: str) -> str | None:
        """Why the skill stays inactive although "*" or its category selects it, or None when it does not."""
        meta = self.skills[name].meta
        if meta.get("scope") == "kit-repo" and not self.kit_repo:
            return "its scope is kit-repo, so it is active only in the kit repository"
        if meta.get("scope") == "opt-in" and name not in self.profile.get("skills", {}).get("enabled", []):
            return "its scope is opt-in and [skills].enabled does not name it"
        if meta.get("category") == "github" and not profile_conditions(self.profile)["platform"]:
            return 'its category is github and hosting.platform is "none"'
        if meta.get("targets") and not self.skill_tools(name):
            return f"it is only for {', '.join(meta['targets'])}, which [tools].targets does not hold"
        return None

    def skill_tools(self, name: str) -> list[str]:
        """The project's targets the skill is for."""
        only = self.skills[name].meta.get("targets")
        return [t for t in self.targets() if not only or t in only]

    def bindings(self) -> dict[str, dict]:
        return self.profile.get("bindings", {})

    def tool_allowlist(self, name: str, tool: str) -> list[str] | None:
        """The tools `name`'s agent file for `tool` allows, or None when that file lists no allowed tools.

        Only an `access: read-only` card gets a list (READ_ONLY_TOOLS), and on Claude only when it does not dispatch;
        `tools.<tool>` in the card's binding appends tools the project needs, such as an MCP server's.
        """
        meta = self.agents[name].meta
        base = self.agents[meta["extends"]].meta if meta.get("extends") in self.agents else {}
        if meta.get("access", base.get("access")) != "read-only" or tool not in READ_ONLY_TOOLS:
            return None
        dispatches = DISPATCHER in (name, meta.get("extends"))
        if dispatches and tool in DISPATCHER_DENIED:
            return None
        extra = self.bindings().get(name, {}).get("tools", {}).get(tool, [])
        return list(dict.fromkeys(READ_ONLY_TOOLS[tool] + ([DISPATCH_TOOLS[tool]] if dispatches else []) + extra))

    def denied_binding_tools(self, name: str, tool: str, entries: list[str]) -> list[str]:
        """The `entries` of `tools.<tool>` in `name`'s binding that name or match a tool a read-only role never gets."""
        dispatches = DISPATCHER in (name, self.agents[name].meta.get("extends"))
        denied = [d.lower() for kind, names in BINDING_DENIED.get(tool, {}).items()
                  if kind != "dispatch" or not dispatches for d in names]
        return [e for e in entries
                if any(fnmatch.fnmatchcase(d, part) for part in {e.lower(), e.lower().split("/")[0]} for d in denied)]

    def active_stacks(self) -> list[str]:
        ids = set(self.profile.get("stacks", {}).get("active", []))
        for binding in self.bindings().values():
            ids |= set(binding.get("stacks", []))
        return sorted(i for i in ids if i in self.stacks)

    def stack_paths(self, stack_id: str) -> list[str]:
        override = self.profile.get("stack_paths", {}).get(stack_id)
        return list(override) if override is not None else list(self.stacks[stack_id].meta.get("applies_to") or [])

    def targets(self) -> list[str]:
        return [t for t in self.profile.get("tools", {}).get("targets", []) if t in ADAPTERS]


# --------------------------------------------------------------------------- rendering helpers

def rewrite_links(text: str, src_dir: Path, project: Path, dest_dir: Path | None = None,
                  keep_within: Path | None = None) -> str:
    """Rewrite relative links for a copy of `text` placed elsewhere.

    Links into `keep_within` (a folder copied as a whole) stay unchanged; every other link becomes
    project-root-relative, which is how agents resolve paths. `dest_dir` is accepted for call symmetry.
    """
    def repl(match: re.Match[str]) -> str:
        target = match.group(2)
        if target.startswith(("#", "/", "<")) or re.match(r"^[a-zA-Z][a-zA-Z0-9+.-]*:", target):
            return match.group(0)
        path_part, hash_, anchor = target.partition("#")
        absolute = Path(os.path.normpath(src_dir / path_part))
        if keep_within is not None and _within(absolute, keep_within):
            return match.group(0)  # the folder is copied as a whole, so in-folder links stay valid
        new = rel(absolute, project)
        return f"{match.group(1)}{new}{hash_}{anchor}{match.group(3)}"

    out, fence = [], False
    for line in text.split("\n"):
        if line.lstrip().startswith("```"):
            fence = not fence
        out.append(line if fence else LINK_RE.sub(repl, line))
    return "\n".join(out)


def _within(path: Path, root: Path) -> bool:
    try:
        Path(os.path.normpath(path)).relative_to(Path(os.path.normpath(root)))
        return True
    except ValueError:
        return False


def md_marker(kit: Kit, sources: list[str]) -> str:
    return (f"<!-- {GEN_MARK} from {', '.join(sources)}. Do not edit: change the source, then run "
            f"`{kit.cli} sync`. Paths are relative to the project root. -->")


def strip_h1(body: str) -> tuple[str, str]:
    lines = body.lstrip("\n").split("\n")
    if lines and lines[0].startswith("# "):
        return lines[0][2:].strip(), "\n".join(lines[1:]).lstrip("\n")
    return "", "\n".join(lines)


def demote_headings(body: str) -> str:
    out, fence = [], False
    for line in body.split("\n"):
        if line.lstrip().startswith("```"):
            fence = not fence
        out.append("#" + line if not fence and re.match(r"^#{1,5} ", line) else line)
    return "\n".join(out)


def without_skills(body: str, names: set[str]) -> str:
    """Drop `names` from the «Skills» bullets of an agent card body; a bullet or section left empty goes too."""
    match = re.search(r"^## Skills\n(.*?)(?=^## |\Z)", body, re.S | re.M)
    if not match or not names:
        return body
    lines = []
    for line in match.group(1).split("\n"):
        if line.startswith("- "):
            items = [item for item in line[2:].split(", ") if item.strip().strip("`") not in names]
            if not items:
                continue
            line = "- " + ", ".join(items)
        lines.append(line)
    if not "".join(lines).strip():
        return body[:match.start()] + body[match.end():]
    return body[:match.start(1)] + "\n".join(lines) + body[match.end(1):]


def without_arrows(body: str, names: set[str]) -> str:
    """Drop each «Do Not Use When» bullet of a skill body whose one arrow leads only to skills in `names`."""
    match = re.search(r"^## Do Not Use When\n(.*?)(?=^## |\Z)", body, re.S | re.M)
    if not match or not names:
        return body

    def leads_away(line: str) -> bool:
        ends = line.split("→")[1:]
        found = {n for n in re.findall(r"`([^`]+)`", ends[0]) if NAME_RE.match(n)} if len(ends) == 1 else set()
        return bool(found) and found <= names

    kept = "\n".join(line for line in match.group(1).split("\n") if not leads_away(line))
    return body[:match.start(1)] + kept + body[match.end(1):]


def skill_roots(tools: list[str]) -> list[str]:
    """The folders to write a skill to so that each of `tools` finds it once."""
    roots = []
    if "claude" in tools:
        roots.append(".claude/skills")
    if "codex" in tools or "antigravity" in tools:
        roots.append(".agents/skills")
    if "copilot" in tools and not roots:
        roots.append(".github/skills")
    return roots


def skill_row(doc: Doc, base: Path, scope: bool = False) -> str:
    """A catalog row, which marks a skill that not every tool, or with `scope` not every project, has."""
    marks = ["opt-in"] if scope and doc.meta.get("scope") == "opt-in" else []
    if doc.meta.get("targets"):
        marks.append(f"only for {', '.join(doc.meta['targets'])}")
    mark = f" ({', '.join(marks)})" if marks else ""
    return f"| [`{doc.path.parent.name}`]({rel(doc.path, base)}){mark} | {table_cell(doc.meta.get('description', ''))} |"


def param_text(value: object) -> str:
    """Show a profile value in one table cell."""
    if isinstance(value, bool):
        return "true" if value else "false"
    if isinstance(value, dict):
        return "; ".join(f"{k} → {param_text(v)}" for k, v in value.items())
    if isinstance(value, list):
        return ", ".join(str(v.get("name", v)) if isinstance(v, dict) else str(v) for v in value)
    return str(value)


def table_cell(text: str) -> str:
    return " ".join(str(text).split()).replace("|", "\\|")


def profile_conditions(profile: dict) -> dict[str, bool]:
    """The profile switches that `{{condition|text|other text}}` segments in START.md test."""
    policy, hosting = profile.get("policy", {}), profile.get("hosting", {})
    platform = str(hosting.get("platform", "")) != "none"
    return {
        "platform": platform,
        "issue-first": bool(policy.get("issue_first")) and platform,
        "worktrees": bool(policy.get("worktrees")),
    }


def apply_conditions(text: str, conditions: dict[str, bool]) -> str:
    return CONDITION_RE.sub(lambda m: m.group(2) if conditions[m.group(1)] else (m.group(3) or ""), text)


def condition_problems(text: str, conditions: dict[str, bool]) -> list[str]:
    problems = [f"unknown condition '{name}' (known: {', '.join(conditions)})"
                for name in sorted({m.group(1) for m in CONDITION_RE.finditer(text)} - set(conditions))]
    if "{{" in CONDITION_RE.sub("", text):
        problems.append("malformed segment; write {{condition|text|other text}}")
    return problems


# --------------------------------------------------------------------------- rendering

class Renderer:
    def __init__(self, kit: Kit):
        self.kit = kit
        self.p = kit.project
        self.files: dict[str, str | bytes] = {}
        self.regions: dict[Path, dict[str, str]] = {}

    def src(self, path: Path) -> str:
        return rel(path, self.p)

    def add(self, relpath: str, content: str | bytes) -> None:
        self.files[posix(relpath)] = content

    def render(self) -> "Renderer":
        kit = self.kit
        self.add("AGENTS.md", self.agents_md())
        targets = kit.targets()
        if "claude" in targets:
            self.add("CLAUDE.md", f"{md_marker(kit, ['AGENTS.md'])}\n\n@AGENTS.md\n")
        if "gemini" in targets:
            self.add("GEMINI.md", f"{md_marker(kit, ['AGENTS.md'])}\n\n@./AGENTS.md\n")
        if "copilot" in targets:
            self.add(".github/copilot-instructions.md",
                     f"{md_marker(kit, ['AGENTS.md'])}\n\nRead `AGENTS.md` at the repository root before any other "
                     "action. It is the single entry point for this repository's agent instructions; this file "
                     "only points to it.\n")
        for name in kit.active_agents():
            self.render_agent(name, targets)
        active_skills = kit.active_skills()
        roots = {n: skill_roots(kit.skill_tools(n)) for n in kit.skills}
        limited = {n for n, d in kit.skills.items() if d.meta.get("scope") == "opt-in" or d.meta.get("targets")}
        for name in active_skills:
            for root in roots[name]:
                # A skill must not send the reader to an opt-in or tool-limited skill that this folder does not hold.
                self.render_skill(name, root, {n for n in limited if n not in active_skills or root not in roots[n]})
        for stack_id in kit.active_stacks():
            self.render_stack_rules(stack_id, targets)
        for page in kit.pages:
            if page.origin == "project" and page.meta.get("applies_to"):
                slug = page.path.stem.lower()
                self.render_path_rule(f"project-{slug}", page.meta.get("owns", slug), page, list(page.meta["applies_to"]),
                                      targets)
        self.add(".ai/generated/catalog.md", self.catalog_md())
        self.add(".ai/generated/manifest.json", "")  # placeholder; filled after all files are known
        self.index_regions()
        if kit.kit_repo:
            self.kit_catalogs()
            adapters_page = CORE / "wiki" / "integration" / "tool-adapters.md"
            self.regions.setdefault(adapters_page, {})["adapters"] = self.adapter_table()
            self.regions[adapters_page]["surfaces"] = "".join(f"- `{p}`\n" for p in INSTRUCTION_SURFACES)
        manifest = {"_generated": f"{GEN_MARK}; do not edit", "kit_version": kit.version,
                    "files": sorted(k for k in self.files if k != ".ai/generated/manifest.json")}
        self.files[".ai/generated/manifest.json"] = json.dumps(manifest, indent=2) + "\n"
        return self

    # entry --------------------------------------------------------------
    def agents_md(self) -> str:
        kit = self.kit
        start = CORE / "START.md"
        _, body = parse_frontmatter(read_text(start))
        prof = kit.profile
        body = rewrite_links(apply_conditions(body.strip("\n"), profile_conditions(prof)), start.parent, self.p)
        project = prof.get("project", {})
        lines = [md_marker(kit, [self.src(start), ".ai/project/profile.toml"]), "", body, "", "## This Project", ""]
        title = project.get("name") or self.p.name
        summary = project.get("summary") or "(no summary in `.ai/project/profile.toml`)"
        kit_where = ("this repository is the kit itself; kit root is the repository root" if kit.kit_repo
                     else f"`{kit.kit_rel}/` (read-only here)")
        lines += [
            f"- Project: **{title}** — {summary}",
            f"- Kit: version {kit.version}, {kit_where}. CLI: `{kit.cli} <{'|'.join(project_commands())}>`",
            "- Overlay: `.ai/project/` · Owners and skills: `.ai/generated/catalog.md` · "
            "Project wiki: `.ai/project/wiki/README.md` · Lessons: `.ai/project/lessons.md`",
            f"- Human-facing language: `{project.get('language', 'en')}`",
            "",
        ]
        guardrails = [g for g in project.get("guardrails", []) if str(g).strip()]
        if guardrails:
            ssot = rel(CORE / "wiki" / "principles" / "ssot.md", self.p)
            lines += ["### Project Rules", "", "An entry that starts with `Replaces «<Section>» in <page>.md:` replaces, in this "
                      "project, the rules of that core section it contradicts, including their summary lines in «Stop First», "
                      f"per «Layers and Precedence» in [ssot.md]({ssot}).", "", *[f"- {g}" for g in guardrails], ""]
        lines += ["### Commands", ""]
        commands = prof.get("commands", {})
        present = {k: v for k, v in commands.items() if v}
        missing = [k for k, v in commands.items() if not v]
        if present:
            lines += ["| Key | Command |", "|---|---|"]
            lines += [f"| `commands.{k}` | `{table_cell(v)}` |" for k, v in present.items()]
        if missing:
            lines += ["", f"Not available (report the gap, do not guess): {', '.join(f'`{k}`' for k in missing)}"]
        lines += ["", "### Parameters", "", "| Key | Value |", "|---|---|"]
        for section in ("policy", "hosting", "docs", "release", "evolution"):
            for key, value in prof.get(section, {}).items():
                lines.append(f"| `{section}.{key}` | {table_cell(param_text(value)) or '—'} |")
        return "\n".join(lines).rstrip() + "\n"

    # agents -------------------------------------------------------------
    def protocol(self, tool: str) -> str:
        """The «Protocol» section of an agent file: the full text of the sections every owner follows, so a dispatched
        agent does not open their pages for them (issue #189)."""
        wiki = CORE / "wiki" / "operating-model"
        sections = [(wiki / "delegation.md", "Role Protocol"), (wiki / "handoff-contract.md", "Packet")]
        links = " and ".join(f"«{heading}» in [{page.name}]({rel(page, self.p)})" for page, heading in sections)
        parts = ["## Protocol", f"Generated from {links} with their full text: do not open those pages for these sections."]
        guardrails = [str(g) for g in self.kit.profile.get("project", {}).get("guardrails", [])]
        for page, heading in sections:
            text = demote_headings(rewrite_links(section_text(page, heading), page.parent, self.p))
            # A project rule that replaces this section («Layers and Precedence» in ssot.md) travels with its text.
            replaced = [g for g in guardrails if g.startswith(f"Replaces «{heading}» in {page.name}:")]
            if replaced:
                text += ("\n\nIn this project, «Project Rules» in `AGENTS.md` replaces rules of this section:\n\n"
                         + "\n".join(f"- {g}" for g in replaced))
            parts.append(f"### {heading}\n\n{text}")
        loaded = ADAPTERS[tool].get("agent_context")
        parts.append("Project facts, commands, and parameters are in `AGENTS.md` «This Project»"
                     + (f", which this tool loads into your context through `{loaded}`." if loaded else "."))
        return "\n\n".join(parts)

    def agent_body(self, name: str, tool: str, read_only: bool = False) -> str:
        kit = self.kit
        doc = kit.agents[name]
        parts = []
        # A card must not point to a skill this project never renders (platform, scope).
        excluded = {n for n in kit.skills if not kit.skill_applies(n)}
        base_name = doc.meta.get("extends")
        if base_name and base_name in kit.agents:
            base = kit.agents[base_name]
            title, local = strip_h1(without_skills(doc.body, excluded))
            parts.append(f"# {title or name}\n\n" + rewrite_links(local.strip("\n"), doc.path.parent, self.p))
            parts.append("## Scope\n\n"
                         f"This role narrows `{base_name}`. It owns only what «Owns» above lists; the base role below "
                         "still supplies the boundaries («Does Not Own»), «Domain Checks», and «Skills».")
            base_title, base_body = strip_h1(without_skills(base.body, excluded))
            parts.append(f"## Base Role: {base_title or base_name}\n\n"
                         + demote_headings(rewrite_links(base_body.strip("\n"), base.path.parent, self.p)))
        else:
            parts.append(rewrite_links(without_skills(doc.body, excluded).strip("\n"), doc.path.parent, self.p))
        if read_only and tool in READ_ONLY_INSTRUCTIONS:
            parts.append(READ_ONLY_INSTRUCTIONS[tool])
        parts.append(self.protocol(tool))
        binding = kit.bindings().get(name, {})
        lines = ["## Project Binding", ""]
        paths = binding.get("paths", [])
        lines.append("- Paths: " + (", ".join(f"`{p}`" for p in paths) if paths
                                     else "none bound in `.ai/project/profile.toml`; confirm the scope with the caller."))
        stacks = [s for s in binding.get("stacks", []) if s in kit.stacks]
        if stacks:
            lines.append("- Stack packs (read before editing): "
                         + ", ".join(f"[{s}]({rel(kit.stacks[s].path, self.p)})" for s in stacks))
        commands = kit.profile.get("commands", {})
        bound = [c for c in binding.get("commands", []) if commands.get(c)]
        if bound:
            lines.append("- Commands for this role: " + ", ".join(f"`commands.{c}` (`{commands[c]}`)" for c in bound))
        if binding.get("notes"):
            lines.append(f"- Notes: {binding['notes']}")
        parts.append("\n".join(lines))
        return "\n\n".join(parts) + "\n"

    def render_agent(self, name: str, targets: list[str]) -> None:
        kit = self.kit
        doc = kit.agents[name]
        meta = dict(doc.meta)
        if meta.get("extends") in kit.agents:
            base_meta = kit.agents[meta["extends"]].meta
            for key in ("tier", "access"):
                meta.setdefault(key, base_meta.get(key))
        sources = [self.src(doc.path)]
        if meta.get("extends") in kit.agents:
            sources.insert(0, self.src(kit.agents[meta["extends"]].path))
        wiki = CORE / "wiki" / "operating-model"
        sources += [self.src(wiki / "delegation.md"), self.src(wiki / "handoff-contract.md"), ".ai/project/profile.toml"]
        marker = md_marker(kit, sources)
        desc = meta.get("description", "")
        read_only = meta.get("access") == "read-only"
        dispatches = DISPATCHER in (name, meta.get("extends"))
        tier = meta.get("tier", "")
        models = kit.profile.get("models", {})
        if "claude" in targets:
            fm = ["---", f"name: {name}", f"description: {yaml_str(desc)}"]
            if models.get("claude", {}).get(tier):
                fm.append(f"model: {models['claude'][tier]}")
            allowed = kit.tool_allowlist(name, "claude")
            if allowed:
                fm.append(f"tools: {', '.join(allowed)}")
            elif read_only and dispatches:
                fm.append(f"disallowedTools: {', '.join(DISPATCHER_DENIED['claude'])}")
            self.add(f".claude/agents/{name}.md", "\n".join(fm + ["---", marker, "", self.agent_body(name, "claude")]))
        for tool in [t for t in ("copilot", "grok", "antigravity") if t in targets]:
            fm = ["---", f"name: {name}", f"description: {yaml_str(desc)}"]
            allowed = kit.tool_allowlist(name, tool)
            if allowed:
                fm.append(f"tools: {json.dumps(allowed)}")
            if read_only and tool == "grok":
                fm.append("readonly: true")   # Grok Build documents no tool list, only this key («Tool Notes»).
            if models.get(tool, {}).get(tier):
                fm.append(f"model: {yaml_str(models[tool][tier])}")
            self.add(ADAPTERS[tool]["agents"].format(name=name),
                     "\n".join(fm + ["---", marker, "", self.agent_body(name, tool)]))
        if "codex" in targets:
            body = self.agent_body(name, "codex", read_only)
            lines = [f"# {GEN_MARK} from {', '.join(sources)}. Do not edit: change the source, then run `{kit.cli} sync`.",
                     f"name = {json.dumps(name)}", f"description = {json.dumps(desc, ensure_ascii=False)}"]
            if models.get("codex", {}).get(tier):
                lines.append(f"model = {json.dumps(models['codex'][tier])}")
            if "'''" in body:
                escaped = body.replace("\\", "\\\\").replace('"""', '\\"\\"\\"')
                lines.append(f'developer_instructions = """\n{escaped}"""')
            else:
                lines.append(f"developer_instructions = '''\n{body}'''")
            self.add(f".codex/agents/{name}.toml", "\n".join(lines) + "\n")

    # skills -------------------------------------------------------------
    def render_skill(self, name: str, root: str, absent: set[str]) -> None:
        doc = self.kit.skills[name]
        src_dir = doc.path.parent
        dest_dir = self.p / root / name
        for path in sorted(src_dir.rglob("*")):
            if not path.is_file() or LEFTOVER_RE.search(rel(path, src_dir)):
                continue
            relpath = f"{root}/{name}/{rel(path, src_dir)}"
            if path.name == "SKILL.md":
                fm = ["---", f"name: {name}", f"description: {yaml_str(doc.meta.get('description', ''))}", "---"]
                body = rewrite_links(without_arrows(doc.body, absent).strip("\n"), src_dir, self.p, dest_dir, src_dir)
                self.add(relpath, "\n".join(fm + [md_marker(self.kit, [self.src(doc.path)]), "", body]) + "\n")
            elif path.suffix == ".md":
                text = rewrite_links(read_text(path), path.parent, self.p, dest_dir / rel(path.parent, src_dir), src_dir)
                self.add(relpath, text)
            else:
                self.add(relpath, path.read_bytes())

    # stacks -------------------------------------------------------------
    def render_stack_rules(self, stack_id: str, targets: list[str]) -> None:
        doc = self.kit.stacks[stack_id]
        paths = self.kit.stack_paths(stack_id)
        if paths:
            self.render_path_rule(f"stack-{stack_id}", doc.meta.get("title", stack_id) + " conventions", doc, paths,
                                  targets)

    def render_path_rule(self, rule_id: str, description: str, doc: Doc, paths: list[str], targets: list[str]) -> None:
        sources = [self.src(doc.path)] + ([".ai/project/profile.toml"] if doc.origin == "core" else [])
        marker = md_marker(self.kit, sources)
        body = rewrite_links(doc.body.strip("\n"), doc.path.parent, self.p) + "\n"
        if "claude" in targets:
            fm = ["---", "paths:"] + [f"  - {yaml_str(p)}" for p in paths]
            if "copilot" in targets:
                # Copilot CLI reads `.claude/rules/` too, so without this key it loads the rule a second time next to
                # its own `.github/instructions/` copy; Claude Code ignores the key («Tool Notes» in tool-adapters.md).
                fm.append('excludeAgent: "cloud-agent"')
            fm.append("---")
            self.add(f".claude/rules/{rule_id}.md", "\n".join(fm + [marker, "", body]))
        if "copilot" in targets:
            fm = ["---", f"applyTo: {yaml_str(','.join(paths))}", "---"]
            self.add(f".github/instructions/{rule_id}.instructions.md", "\n".join(fm + [marker, "", body]))
        if "grok" in targets:
            fm = ["---", f"description: {yaml_str(description)}", f"globs: {','.join(paths)}", "alwaysApply: false", "---"]
            self.add(f".cursor/rules/{rule_id}.mdc", "\n".join(fm + [marker, "", body]))
        if "antigravity" in targets:
            # Antigravity drops a rule file without a valid `trigger`, and does not say so.
            globs = ", ".join(dict.fromkeys(glob for path in paths for glob in expand_braces(path)))
            fm = ["---", "trigger: glob", f"globs: {yaml_str(globs)}", f"description: {yaml_str(description)}", "---"]
            self.add(f".agents/rules/{rule_id}.md", "\n".join(fm + [marker, "", body]))

    # catalogs -----------------------------------------------------------
    def catalog_md(self) -> str:
        kit = self.kit
        active = kit.active_agents()
        lines = [md_marker(kit, ["core/", ".ai/project/"]), "", "# Project Catalog", "",
                 "Active owners, skills, and stack packs for this project. Choose an owner with "
                 f"[routing.md]({rel(CORE / 'wiki' / 'operating-model' / 'routing.md', self.p)}).", "", "## Owners", ""]
        for dept, plane in kit.departments.items():
            names = [n for n in active if kit.agents[n].meta.get("department") == dept]
            if not names:
                continue
            lines += [f"### {dept} ({plane})", "", "| Owner | Use when | Binding |", "|---|---|---|"]
            for n in names:
                doc = kit.agents[n]
                b = kit.bindings().get(n, {})
                bound = "; ".join(x for x in [", ".join(f"`{p}`" for p in b.get("paths", [])),
                                              ", ".join(b.get("stacks", []))] if x) or "—"
                tag = f" (extends `{doc.meta['extends']}`)" if doc.meta.get("extends") else ""
                lines.append(f"| [`{n}`]({rel(doc.path, self.p)}){tag} | {table_cell(doc.meta.get('description', ''))} | {table_cell(bound)} |")
            lines.append("")
        inactive = sorted(n for n in kit.agents if n not in active)
        if inactive:
            lines += ["Inactive core owners (enable in `.ai/project/profile.toml` when work needs them): "
                      + ", ".join(f"`{n}`" for n in inactive), ""]
        lines += ["## Skills", ""]
        skills = kit.active_skills()
        for cat in kit.categories:
            names = [n for n in skills if kit.skills[n].meta.get("category") == cat]
            if not names:
                continue
            lines += [f"### {cat}", "", "| Skill | Use when |", "|---|---|"]
            lines += [skill_row(kit.skills[n], self.p) for n in names]
            lines.append("")
        lines += ["## Stack Packs", ""]
        stacks = kit.active_stacks()
        if stacks:
            lines += ["| Pack | Kind | Paths | Bound to |", "|---|---|---|---|"]
            for s in stacks:
                owners = [n for n, b in kit.bindings().items() if s in b.get("stacks", [])]
                lines.append(f"| [`{s}`]({rel(kit.stacks[s].path, self.p)}) | {kit.stacks[s].meta.get('kind', '')} | "
                             f"{table_cell(', '.join(f'`{p}`' for p in kit.stack_paths(s))) or '—'} | {', '.join(owners) or '—'} |")
        else:
            lines.append("No stack packs active. Bind them in `.ai/project/profile.toml`.")
        return "\n".join(lines).rstrip() + "\n"

    def kit_catalogs(self) -> None:
        kit = self.kit
        out = [md_marker(kit, ["core/agents/"]), "", "# Agent Catalog", "",
               "Every core agent card. Projects activate a subset in `.ai/project/profile.toml`.", ""]
        for dept, plane in kit.departments.items():
            names = sorted(n for n, d in kit.agents.items() if d.origin == "core" and d.meta.get("department") == dept)
            if not names:
                continue
            out += [f"## {dept} ({plane})", "", "| Agent | Tier | Access | Use when |", "|---|---|---|---|"]
            out += [f"| [`{n}`]({rel(kit.agents[n].path, CORE / 'agents')}) | {kit.agents[n].meta.get('tier', '')} | "
                    f"{kit.agents[n].meta.get('access', '')} | {table_cell(kit.agents[n].meta.get('description', ''))} |" for n in names]
            out.append("")
        self.add("core/agents/CATALOG.md", "\n".join(out).rstrip() + "\n")
        out = [md_marker(kit, ["core/skills/"]), "", "# Skill Catalog", "", "Every core skill, by category.", ""]
        for cat in kit.categories:
            names = sorted(n for n, d in kit.skills.items() if d.origin == "core" and d.meta.get("category") == cat)
            if not names:
                continue
            out += [f"## {cat}", "", "| Skill | Use when |", "|---|---|"]
            out += [skill_row(kit.skills[n], CORE / "skills", scope=True) for n in names]
            out.append("")
        self.add("core/skills/CATALOG.md", "\n".join(out).rstrip() + "\n")
        out = [md_marker(kit, ["core/stacks/"]), "", "# Stack Pack Catalog", "", "Every core stack pack, by kind.", ""]
        for kind in kit.kinds:
            ids = sorted(i for i, d in kit.stacks.items() if d.meta.get("kind") == kind)
            if not ids:
                continue
            out += [f"## {kind}", "", "| Pack | Default paths | Related |", "|---|---|---|"]
            for i in ids:
                d = kit.stacks[i]
                out.append(f"| [`{i}`]({rel(d.path, CORE / 'stacks')}) {table_cell(d.meta.get('title', ''))} | "
                           f"{table_cell(', '.join(f'`{p}`' for p in d.meta.get('applies_to') or [])) or '—'} | "
                           f"{', '.join(d.meta.get('related') or []) or '—'} |")
            out.append("")
        self.add("core/stacks/CATALOG.md", "\n".join(out).rstrip() + "\n")

    def index_regions(self) -> None:
        roots = [self.kit.overlay / "wiki"]
        if self.kit.kit_repo:
            roots.insert(0, CORE / "wiki")
        for root in roots:
            for readme in sorted(root.rglob("README.md")):
                if "<!-- agentkit:begin index -->" not in read_text(readme):
                    continue
                rows = []
                for sub in sorted(p for p in readme.parent.iterdir() if p.is_dir()):
                    sub_readme = sub / "README.md"
                    if sub_readme.exists():
                        meta, _ = parse_frontmatter(read_text(sub_readme))
                        rows.append((f"{sub.name}/README.md", f"**{sub.name}/** — {(meta or {}).get('owns', '')}"))
                    else:
                        for page in sorted(sub.glob("*.md")):
                            meta, _ = parse_frontmatter(read_text(page))
                            rows.append((f"{sub.name}/{page.name}", (meta or {}).get("owns", "")))
                for page in sorted(readme.parent.glob("*.md")):
                    if page.name == "README.md":
                        continue
                    meta, _ = parse_frontmatter(read_text(page))
                    rows.append((page.name, (meta or {}).get("owns", "")))
                body = "| Page | Owns |\n|---|---|\n" + "".join(f"| [{p}]({p}) | {table_cell(o)} |\n" for p, o in rows)
                self.regions.setdefault(readme, {})["index"] = body

    def adapter_table(self) -> str:
        lines = ["| Tool | Entry | Agents | Loaded into agents | Skills | Path-scoped stack rules |",
                 "|---|---|---|---|---|---|"]
        for tool, spec in ADAPTERS.items():
            keys = ("entry", "agents", "agent_context", "skills", "rules")
            cells = [f"`{spec[k]}`" if spec[k] else "—" for k in keys]
            lines.append(f"| `{tool}` | " + " | ".join(table_cell(c) for c in cells) + " |")
        return "\n".join(lines) + "\n"


def apply_regions(text: str, regions: dict[str, str]) -> str:
    def repl(match: re.Match[str]) -> str:
        name = match.group("name")
        if name not in regions:
            return match.group(0)
        return f"{match.group(1)}{regions[name]}{match.group(4)}"
    return REGION_RE.sub(repl, text)


# --------------------------------------------------------------------------- validation

def validate(kit: Kit, report: Report) -> None:
    load_manifest(kit, report)
    for kind, doc, first in kit.duplicates:
        what = "stack pack id" if kind == "stack" else f"{kind} name"
        report.error(f"{rel(doc.path, kit.project)}: duplicate {what} '{doc.name}' (also {rel(first.path, kit.project)}); "
                     f"rename {'this one' if doc.origin == 'project' else 'one of them'}")
        for problem in doc.problems:   # The checks below see only the doc that has the name.
            report.error(f"{rel(doc.path, kit.project)}: {problem}")
    for doc in kit.agents.values():
        m = doc.meta
        where = rel(doc.path, kit.project)
        for key in ("name", "description", "department", "tier", "access", *freshness_keys(doc)):
            if not m.get(key) and not (doc.meta.get("extends") and key in ("tier", "access")):
                report.error(f"{where}: missing frontmatter '{key}'")
        if m.get("name") != doc.path.stem:
            report.error(f"{where}: name must equal the file name")
        if m.get("department") and m["department"] not in kit.departments:
            report.error(f"{where}: unknown department '{m['department']}'")
        if doc.origin == "core" and m.get("department") and doc.path.parent.name != m["department"]:
            report.error(f"{where}: card must live in core/agents/{m['department']}/")
        if m.get("tier") and m["tier"] not in kit.tiers:
            report.error(f"{where}: unknown tier '{m['tier']}'")
        if m.get("access") and m["access"] not in kit.access:
            report.error(f"{where}: unknown access '{m['access']}'")
        if len(m.get("description", "")) > 400:
            report.error(f"{where}: description longer than 400 characters")
        if m.get("extends") and (m["extends"] not in kit.agents or kit.agents[m["extends"]].origin != "core"):
            report.error(f"{where}: extends unknown core agent '{m['extends']}'")
        if m.get("extends") and doc.origin == "core":
            report.error(f"{where}: only project cards may use 'extends'")
        for target in section_names(doc.body, "Does Not Own", arrow=True):
            if target not in kit.agents:
                report.error(f"{where}: 'Does Not Own' names unknown agent '{target}'")
        for skill in section_names(doc.body, "Skills"):
            if skill not in kit.skills:
                report.error(f"{where}: 'Skills' names unknown skill '{skill}'")
            elif kit.skills[skill].meta.get("targets"):
                report.error(f"{where}: 'Skills' names '{skill}', which has 'targets'; a card is the same for every tool")
        _check_name(doc, report, kit)
    for doc in kit.skills.values():
        m = doc.meta
        where = rel(doc.path, kit.project)
        for key in ("name", "description", "category", *freshness_keys(doc)):
            if not m.get(key):
                report.error(f"{where}: missing frontmatter '{key}'")
        if m.get("name") != doc.path.parent.name:
            report.error(f"{where}: name must equal the folder name")
        if m.get("category") and m["category"] not in kit.categories:
            report.error(f"{where}: unknown category '{m['category']}'")
        if "scope" in m and m["scope"] not in SKILL_SCOPES:
            report.error(f"{where}: unknown scope '{m['scope']}' (allowed: {', '.join(SKILL_SCOPES)})")
        if m.get("scope") == "opt-in" and doc.origin == "project":
            report.error(f"{where}: scope 'opt-in' is for core skills; a project skill is always active")
        if "targets" in m and (not m["targets"] or not set(m["targets"]) <= set(SKILL_TARGETS)):
            report.error(f"{where}: targets must list one or more of {', '.join(SKILL_TARGETS)}")
        if len(m.get("description", "")) > 600:
            report.error(f"{where}: description longer than 600 characters")
        _check_name(doc, report, kit)
    for doc in kit.stacks.values():
        m = doc.meta
        where = rel(doc.path, kit.project)
        for key in ("id", "title", "kind", "volatility", "reviewed", "sources"):
            if not m.get(key):
                report.error(f"{where}: missing frontmatter '{key}'")
        if "applies_to" not in m:
            report.error(f"{where}: missing frontmatter 'applies_to' (use [] when paths cannot identify the stack)")
        if m.get("id") != doc.path.stem:
            report.error(f"{where}: id must equal the file name")
        if m.get("kind") not in kit.kinds:
            report.error(f"{where}: unknown kind '{m.get('kind')}'")
        elif doc.path.parent.name != kit.kinds[m["kind"]]:
            report.error(f"{where}: a '{m['kind']}' pack must live in core/stacks/{kit.kinds[m['kind']]}/")
        for other in m.get("related") or []:
            if other not in kit.stacks:
                report.error(f"{where}: related names unknown stack '{other}'")
    for doc in kit.pages:
        where = rel(doc.path, kit.project)
        if not doc.meta:
            report.error(f"{where}: missing frontmatter")
            continue
        for key in ("owns", *freshness_keys(doc)):
            if not doc.meta.get(key):
                report.error(f"{where}: missing frontmatter '{key}'")
        if doc.meta.get("volatility") == "volatile" and not doc.meta.get("sources"):
            report.error(f"{where}: volatile pages must list 'sources'")
        if doc.meta.get("applies_to") and doc.origin == "core":
            report.error(f"{where}: only project wiki pages take 'applies_to'; core path knowledge belongs in stack packs")
        if doc.meta.get("applies_to") and doc.origin == "project" and doc.path.parent != kit.overlay / "wiki" / "rules":
            report.error(f"{where}: pages with 'applies_to' load automatically and live in .ai/project/wiki/rules/")
    for doc in [*kit.agents.values(), *kit.skills.values(), *kit.stacks.values(), *kit.pages]:
        where = rel(doc.path, kit.project)
        for problem in doc.problems:
            report.error(f"{where}: {problem}")
        vol, rev = doc.meta.get("volatility"), doc.meta.get("reviewed", "")
        if vol and vol not in kit.cadence:
            report.error(f"{where}: unknown volatility '{vol}'")
        if rev and not parse_date(rev):
            report.error(f"{where}: reviewed must be a real date in YYYY-MM-DD")
        if doc.origin == "project" and bool(vol) != bool(rev):
            report.warn(f"{where}: freshness tracks an overlay file only with both 'volatility' and 'reviewed'; add the "
                        f"missing one or remove '{'volatility' if vol else 'reviewed'}'")
    for problem in radar_items(kit)[1]:
        report.error(problem)
    known = len(report.errors)
    check_profile_shape(report, kit.user_profile, profile_schema(kit.default_profile))
    if len(report.errors) > known:
        return   # The checks below read the profile and rely on its types.
    active_skills = set(kit.active_skills())
    disabled = set(kit.profile.get("skills", {}).get("disabled", []))
    for name in kit.active_agents():
        # A skill the profile disables by name or rules out (platform, scope) is a choice, not an oversight.
        missing = [s for s in section_names(kit.agents[name].body, "Skills")
                   if s in kit.skills and s not in active_skills and s not in disabled and kit.skill_applies(s)]
        if missing:
            report.warn(f"active agent '{name}' lists inactive skill(s) {', '.join(missing)}; enable them in "
                        "[skills] or accept that the role runs without them")
    start = CORE / "START.md"
    for problem in condition_problems(parse_frontmatter(read_text(start))[1], profile_conditions(kit.profile)):
        report.error(f"{rel(start, kit.project)}: {problem}")
    validate_profile(kit, report)


def freshness_keys(doc: Doc) -> tuple[str, ...]:
    """Freshness fields a file must have: required in the kit, optional in the overlay (freshness-policy.md «Metadata»)."""
    return ("volatility", "reviewed") if doc.origin == "core" else ()


def _check_name(doc: Doc, report: Report, kit: Kit) -> None:
    name = doc.meta.get("name", "")
    if name and (not NAME_RE.match(name) or len(name) > 64):
        report.error(f"{rel(doc.path, kit.project)}: name must be lowercase kebab-case, at most 64 characters")


def section_names(body: str, heading: str, arrow: bool = False) -> list[str]:
    match = re.search(rf"^## {re.escape(heading)}\n(.*?)(?=^## |\Z)", body, re.S | re.M)
    if not match:
        return []
    names = []
    for line in match.group(1).split("\n"):
        if arrow:
            if "→" not in line:
                continue
            line = line.split("→", 1)[1]
        names += [n for n in re.findall(r"`([^`]+)`", line) if NAME_RE.match(n)]
    return names


def profile_schema(defaults: dict) -> dict:
    """The type of every profile key: a type, a table of keys, or a one-item list for a list of such tables."""
    schema = {section: {key: type(value) for key, value in values.items()} for section, values in defaults.items()}
    return schema | {section: schema.get(section, {}) | keys for section, keys in PROFILE_OPEN.items()}


def check_profile_shape(report: Report, values: dict, schema: dict, path: str = "") -> None:
    """Report profile keys and sections the schema lacks as warnings, and values of another type as errors."""
    for key, value in values.items():
        name = f"{path}{key}"
        expected = schema.get(key, schema.get("*"))
        if expected is None:
            section = not path and isinstance(value, dict)
            near = difflib.get_close_matches(key, schema, n=1, cutoff=0.75)
            report.warn(f"profile {f'[{name}]' if section else name}: the kit does not read this "
                        + ("section" if section else "key") + (f"; did you mean '{near[0]}'?" if near else ""))
        elif isinstance(expected, dict):
            if isinstance(value, dict):
                check_profile_shape(report, value, expected, f"{name}.")
            else:
                report.error(f"profile {name}: must be a table, not {toml_value(value)}")
        elif isinstance(expected, list):
            if isinstance(value, list) and all(isinstance(entry, dict) for entry in value):
                for index, entry in enumerate(value):
                    check_profile_shape(report, entry, expected[0], f"{name}[{index}].")
            else:
                report.error(f"profile {name}: must be a list of tables, each under its own [[{name}]]")
        elif type(value) is not expected or (expected is list and not all(isinstance(entry, str) for entry in value)):
            report.error(f"profile {name}: must be {TYPE_TEXT[expected]}, not {toml_value(value)}")


def unknown_tool(tool: str) -> str:
    """Why `tool` is no target the kit renders for: the message of every profile key that names one."""
    if tool in RENAMED_TARGETS:
        return f"the target '{tool}' was renamed; write '{RENAMED_TARGETS[tool]}' instead"
    return f"unknown tool '{tool}' (supported: {', '.join(ADAPTERS)})"


def validate_profile(kit: Kit, report: Report) -> None:
    prof = kit.profile
    release = prof.get("release", {})
    if "{version}" not in str(release.get("tag_pattern", "{version}")):
        report.error("profile release.tag_pattern: must contain {version}")
    names = set()
    for index, package in enumerate(release.get("packages", [])):
        where = f"profile release.packages[{index}]"
        for field in ("name", "version_file", "tag_pattern"):
            if not package.get(field):
                report.error(f"{where}: missing '{field}'")
        if package.get("tag_pattern") and "{version}" not in package["tag_pattern"]:
            report.error(f"{where}: tag_pattern must contain {{version}}")
        if package.get("name") in names:
            report.error(f"{where}: duplicate package name '{package['name']}'")
        names.add(package.get("name"))
    for tool in prof.get("tools", {}).get("targets", []):
        if tool not in ADAPTERS:
            report.error(f"profile [tools].targets: {unknown_tool(tool)}")
    for name, choices in PROFILE_CHOICES.items():
        section, key = name.split(".")
        value = prof.get(section, {}).get(key)
        if value not in choices:
            report.error(f"profile {name}: {json.dumps(value)} is not one of {', '.join(json.dumps(c) for c in choices)}")
    active = kit.active_agents(report)
    kit.active_skills(report)
    # A skill the project asks for by name, or writes itself, is not dropped silently.
    for name in sorted({t for t in prof.get("skills", {}).get("enabled", []) if t in kit.skills}
                       | {n for n, d in kit.skills.items() if d.origin == "project"}):
        reason = kit.skill_exclusion(name)
        if reason and kit.skills[name].origin == "project":
            report.warn(f"{rel(kit.skills[name].path, kit.project)}: not rendered, since {reason}")
        elif reason:
            report.warn(f"profile [skills].enabled: '{name}' is not rendered, since {reason}; remove it from the list")
    for agent, binding in kit.bindings().items():
        if agent not in kit.agents:
            report.error(f"profile [bindings.{agent}]: unknown agent")
        elif agent not in active:
            report.warn(f"profile [bindings.{agent}]: agent is not active")
        for stack in binding.get("stacks", []):
            if stack not in kit.stacks:
                report.error(f"profile [bindings.{agent}].stacks: unknown stack '{stack}'")
        for command in binding.get("commands", []):
            if command not in prof.get("commands", {}):
                report.error(f"profile [bindings.{agent}].commands: unknown command '{command}' (define it under [commands])")
            elif not prof["commands"][command]:
                report.warn(f"profile [bindings.{agent}].commands: '{command}' is empty")
        for tool, names in binding.get("tools", {}).items():
            where = f"profile [bindings.{agent}].tools.{tool}"
            if tool not in ADAPTERS:
                report.error(f"{where}: {unknown_tool(tool)}")
            elif not all(TOOL_NAME_RE.fullmatch(n) for n in names):
                report.error(f"{where}: must be a list of tool names made of letters, digits, and _ * . / -")
            elif tool not in READ_ONLY_TOOLS:
                report.warn(f"{where}: has no effect, since agentkit writes no per-agent tool list for {tool}")
            elif agent in kit.agents and kit.tool_allowlist(agent, tool) is None:
                report.warn(f"{where}: has no effect, since the {tool} file of {agent} lists no allowed tools: only "
                            "read-only roles get a list, and on claude not orchestrator or a card that extends it")
            elif agent in kit.agents and (denied := kit.denied_binding_tools(agent, tool, names)):
                report.error(f"{where}: {', '.join(denied)}: a read-only role gets no edit tool, and no dispatch tool "
                             f"unless it is {DISPATCHER} or extends it")
    for stack in [*prof.get("stacks", {}).get("active", []), *prof.get("stack_paths", {})]:
        if stack not in kit.stacks:
            report.error(f"profile: unknown stack '{stack}'")
    for tool, mapping in prof.get("models", {}).items():
        if tool not in ADAPTERS:
            report.error(f"profile [models.{tool}]: {unknown_tool(tool)}")
        for tier in mapping:
            if tier not in kit.tiers:
                report.error(f"profile [models.{tool}]: unknown tier '{tier}'")


def authored_markdown(kit: Kit) -> list[Path]:
    files = [p for p in CORE.rglob("*.md") if p.name != "CATALOG.md"]
    if kit.overlay.exists():
        files += list(kit.overlay.rglob("*.md"))
    if kit.kit_repo:
        files += [p for p in (KIT_ROOT / "README.md", KIT_ROOT / "CHANGELOG.md") if p.exists()]
        files += list((KIT_ROOT / "docs").rglob("*.md"))
    return sorted(set(files))


def check_links(kit: Kit, report: Report) -> None:
    for path in authored_markdown(kit):
        fence = False
        for number, line in enumerate(read_text(path).split("\n"), 1):
            if line.lstrip().startswith("```"):
                fence = not fence
            if fence:
                continue
            for match in LINK_RE.finditer(line):
                target = match.group(2)
                if target.startswith(("#", "/", "<")) or re.match(r"^[a-zA-Z][a-zA-Z0-9+.-]*:", target):
                    continue
                if not (path.parent / target.split("#", 1)[0]).exists():
                    report.error(f"{rel(path, kit.project)}:{number}: broken link '{target}'")


def check_budgets(kit: Kit, report: Report, rendered: dict[str, str | bytes]) -> None:
    # Overruns are errors in kit files and warnings in the overlay and AGENTS.md («Line Budgets» in context-budget.md).
    candidates: list[tuple[str, int, bool]] = []
    if kit.kit_repo:
        candidates += [(rel(p, KIT_ROOT), len(read_text(p).split("\n")), True)
                       for p in CORE.rglob("*.md") if p.name != "CATALOG.md"]
    if kit.overlay.exists():
        candidates += [(rel(p, kit.project), len(read_text(p).split("\n")), False) for p in kit.overlay.rglob("*.md")]
    agents_md = rendered.get("AGENTS.md")
    if isinstance(agents_md, str):
        candidates.append(("AGENTS.md", len(agents_md.split("\n")), False))
    for path, count, strict in candidates:
        for regex, pattern, limit in kit.budgets:
            if regex.match(path):
                if count > limit:
                    (report.error if strict else report.warn)(f"{path}: {count} lines exceeds budget {limit} ({pattern})")
                break


def check_duplicates(kit: Kit, report: Report) -> None:
    seen: dict[str, str] = {}
    for path in authored_markdown(kit):
        if _within(path, CORE / "templates"):
            continue
        meta, body = parse_frontmatter(read_text(path))
        text = REGION_RE.sub("", body)
        fence = False
        for line in text.split("\n"):
            if line.lstrip().startswith("```"):
                fence = not fence
            if fence or line.lstrip().startswith(("|", "#", "<!--")):
                continue
            # Routing pointers ("concern → `owner`") and name lists are navigation, not restated rules.
            if "→" in line or not re.sub(r"`[^`]*`|[\s,\-*.]", "", line):
                continue
            if LINK_RE.search(line) and len(re.sub(r"\[[^\]]*\]\([^)]*\)|[^\w]", "", line)) < 40:
                continue
            norm = re.sub(r"^\s*(?:[-*]|\d+\.)\s+", "", line).strip().lower()
            norm = " ".join(norm.split())
            if len(norm) < 60:
                continue
            where = rel(path, kit.project)
            if norm in seen and seen[norm] != where:
                report.warn(f"possible SSOT duplicate in {where} and {seen[norm]}: \"{norm[:70]}…\"")
            seen.setdefault(norm, where)


def project_files(kit: Kit) -> list[str]:
    """Tracked and untracked, not ignored files of the project, as posix paths."""
    # -z: otherwise git quotes a path with a non-ASCII or special character and writes the character as an octal escape.
    listed = subprocess.run(["git", "ls-files", "-z", "-co", "--exclude-standard"], cwd=kit.project, capture_output=True)
    if listed.returncode == 0:
        return [name for name in listed.stdout.decode("utf-8", "surrogateescape").split("\0") if name]
    # Without git, only the folders and root files that hold instructions: walking the whole project could take long.
    surfaces = [p.removeprefix("**/") for p in INSTRUCTION_SURFACES]
    roots = [kit.project / d for d in sorted({p.split("/")[0] for p in surfaces if "/" in p})]
    files = [rel(f, kit.project) for r in roots if r.exists() for f in r.rglob("*") if f.is_file()]
    return files + [n for n in surfaces if "/" not in n and (kit.project / n).exists()]


def unmanaged_instruction_files(kit: Kit, managed: set[str]) -> list[str]:
    def composed(path: str) -> str:   # macOS may store a name in decomposed form; git then lists the composed one.
        return unicodedata.normalize("NFC", path)

    managed = {composed(path) for path in managed}
    patterns = [glob_re(p) for p in INSTRUCTION_SURFACES]
    keep = [glob_re(composed(p)) for p in kit.profile.get("tools", {}).get("keep_unmanaged", [])]
    worktrees = str(kit.profile.get("policy", {}).get("worktree_root", "")).strip("/")
    found = []
    for relpath in project_files(kit):
        if relpath.startswith(".ai/") or (worktrees and relpath.startswith(worktrees + "/")):
            continue
        name = composed(relpath)
        if name in managed or not any(p.match(name) for p in patterns) or any(k.match(name) for k in keep) \
                or LEFTOVER_RE.search(name):
            continue
        path = kit.project / relpath
        # Tracked but deleted in the working tree, or a name this system cannot hold: Path.is_file() may raise for that.
        if not os.path.isfile(path):
            continue
        try:
            if GEN_MARK in read_text(path):
                continue
        except UnicodeDecodeError:
            pass
        found.append(relpath)
    return sorted(found)


def report_unmanaged(kit: Kit, managed: set[str], report: Report) -> None:
    for relpath in unmanaged_instruction_files(kit, managed):
        effect = "tools load it alongside the kit's files"
        if relpath == "AGENTS.override.md":
            effect = "Codex reads it instead of the kit's AGENTS.md"
        elif relpath.endswith("/AGENTS.override.md"):
            effect = "Codex loads it alongside the kit's files, and instead of an AGENTS.md in the same folder"
        report.warn(f"unmanaged instruction file {relpath}: {effect}; adopt it per "
                    "«Adopt Existing Instructions» in installation.md, or list it in tools.keep_unmanaged")


def editorconfig_forces_bom(project: Path) -> bool:
    path = project / ".editorconfig"
    if not path.exists():
        return False
    text = read_text(path)
    return bool(re.search(r"^\s*charset\s*=\s*utf-8-bom\s*$", text, re.M | re.I)) and "# agentkit:" not in text


def check_profile_defaults(kit: Kit, report: Report) -> None:
    redundant = []
    for section, values in kit.user_profile.items():
        defaults = kit.default_profile.get(section)
        if section in ("project", *EXPLICIT_SECTIONS) or not isinstance(values, dict) or not isinstance(defaults, dict):
            continue
        redundant += [f"{section}.{key}" for key, value in values.items() if key in defaults and defaults[key] == value]
    if redundant:
        report.warn(f"profile repeats {len(redundant)} kit default(s): {', '.join(redundant)}; remove them so "
                    "changed defaults in kit updates apply")


PLACEHOLDER_RE = re.compile(r"<[A-Za-z][^<>\n]*>")


def prose_only(text: str) -> str:
    """Text without fenced code blocks and code spans, where placeholders are shown on purpose."""
    out, fence = [], False
    for line in text.split("\n"):
        if line.lstrip().startswith("```"):
            fence = not fence
            continue
        if not fence:
            out.append(re.sub(r"`[^`]*`", "", line))
    return "\n".join(out)


def check_scaffolds(kit: Kit, report: Report) -> None:
    templates = CORE / "templates"
    tokens = set()
    for path in templates.rglob("*.md"):
        tokens |= set(PLACEHOLDER_RE.findall(prose_only(read_text(path))))
    docs = [*kit.agents.values(), *kit.skills.values(), *kit.stacks.values(), *kit.pages]
    for doc in docs:
        if _within(doc.path, templates):
            continue
        prose = prose_only(read_text(doc.path))
        hits = sorted(token for token in tokens if token in prose)
        if hits:
            report.warn(f"{rel(doc.path, kit.project)}: unfilled scaffold placeholder(s) {', '.join(hits[:3])}"
                        + (" …" if len(hits) > 3 else ""))
        if doc in kit.pages and doc.origin == "project" and doc.path.parent == kit.overlay / "wiki" / "rules" \
                and not doc.meta.get("applies_to"):
            report.warn(f"{rel(doc.path, kit.project)}: rules page without 'applies_to' globs never loads; add the "
                        "paths it governs or move it out of wiki/rules/")


def check_integrity(kit: Kit, report: Report) -> None:
    manifest_path = KIT_ROOT / "MANIFEST.json"
    if kit.kit_repo:
        return
    if not manifest_path.exists():
        report.warn("kit has no MANIFEST.json; local edits to the kit cannot be detected")
        return
    manifest = json.loads(read_text(manifest_path))
    for relpath, digest in manifest.get("files", {}).items():
        path = KIT_ROOT / relpath
        if not path.exists():
            report.error(f"kit file missing: {rel(path, kit.project)} (restore it from git, or delete .ai/kit/ and "
                         f"install version {manifest.get('version', kit.version)} again)")
        elif file_hash(path) != digest:
            report.error(f"kit file edited locally: {rel(path, kit.project)} (kit files are read-only; carry the "
                         "change into .ai/project/ or propose it upstream with kit-upstream-propose, then restore the "
                         "original from git)")
    known = {"MANIFEST.json", *manifest.get("files", {})}
    for path in sorted(p for p in KIT_ROOT.rglob("*") if p.is_file()):
        relpath = rel(path, KIT_ROOT)
        if relpath not in known and not LEFTOVER_RE.search(relpath):
            report.error(f"kit file added locally: {rel(path, kit.project)} (kit files are read-only; move it into "
                         ".ai/project/, and propose it upstream with kit-upstream-propose when every project needs it)")


def check_drift(kit: Kit, renderer: Renderer, report: Report) -> None:
    old = load_manifest(kit)
    for relpath, content in renderer.files.items():
        path = kit.project / relpath
        if not path.exists():
            report.error(f"generated file missing: {relpath} (run sync)")
            continue
        if hand_written(kit, relpath, relpath in old, content):
            report.error(f"hand-written file at a generated path: {relpath} (sync refuses to overwrite it; move its "
                         "unique content into .ai/project/, delete it, and run sync)" + manifest_note(kit, relpath))
            continue
        current = path.read_bytes() if isinstance(content, bytes) else read_text(path)
        if current != content:
            report.error(f"generated file out of date: {relpath} (run sync)")
    for relpath in old:
        if relpath not in renderer.files and (kit.project / relpath).exists():
            if kept_when_stale(kit, relpath):
                report.error(f"hand-written file still listed as generated: {relpath} (run sync; it keeps the file)")
            else:
                report.error(f"stale generated file: {relpath} (run sync)")
    for path, regions in renderer.regions.items():
        text = read_text(path)
        if apply_regions(text, regions) != text:
            report.error(f"generated region out of date in {rel(path, kit.project)} (run sync)")


def review_due(kit: Kit, meta: dict) -> tuple[str, dt.date] | None:
    """The volatility and review due date of a file's frontmatter, or None when it is not tracked."""
    vol, reviewed = meta.get("volatility"), parse_date(meta.get("reviewed"))
    if not isinstance(vol, str) or vol not in kit.cadence or not reviewed:
        return None
    return vol, reviewed + dt.timedelta(days=kit.cadence[vol])


def overdue(kit: Kit, include_core: bool) -> list[tuple[dt.date, str, str]]:
    rows = []
    docs = [*kit.agents.values(), *kit.skills.values(), *kit.stacks.values(), *kit.pages]
    for doc in docs:
        if doc.origin == "core" and not include_core:
            continue
        tracked = review_due(kit, doc.meta)
        if tracked:
            rows.append((tracked[1], tracked[0], rel(doc.path, kit.project)))
    return sorted(rows)


def radar_items(kit: Kit) -> tuple[list[tuple[dt.date, str, str]], list[str]]:
    """The due date, interval, and name of each tech radar item, and a problem for each row that cannot be read.

    Empty in an installed project: its radar is read-only, and scanning is the kit repository's work.
    """
    items, problems = [], []
    for cells in parse_table(RADAR, "watchlist") if kit.kit_repo else []:
        checked = parse_date(cells[-2]) if len(cells) > 2 else None
        if checked and cells[-1].isdecimal():
            items.append((checked + dt.timedelta(days=int(cells[-1])), f"{cells[-1]} days", f"tech radar: {cells[0]}"))
        else:
            problems.append(f"{rel(RADAR, kit.project)}: watchlist item '{cells[0]}' must end with the date of its last "
                            "check in YYYY-MM-DD and a number of days")
    return sorted(items), problems


# --------------------------------------------------------------------------- excerpts and stamps

STAMP_LEN = 12           # Hex digits of file_hash in a stamp; MANIFEST.json holds the full digest of the same hash.
EXCERPT_MAX_LINES = 80   # A longer excerpt is refused, so a packet carries the path and stamp instead of a long paste.
STAMP_RE = re.compile(r"^(?P<path>.+)@(?P<hash>[0-9a-f]{6,64})$")
SPAN_RE = re.compile(r"^(?P<path>.+):(?P<start>\d+)-(?P<end>\d+)$")
HEADING_RE = re.compile(r"^(#{1,6})[ \t]+(.*?)(?:[ \t]+#+)?[ \t]*$")
FENCE_RE = re.compile(r"^[ \t]*(`{3,}|~{3,})")


def project_file(kit: Kit, raw: str) -> tuple[Path, str] | None:
    """The file and its project-relative path; stamps use that path so they compare across checkouts and worktrees."""
    path = Path(raw) if Path(raw).is_absolute() else kit.project / raw
    try:
        relpath = posix(path.resolve().relative_to(kit.project.resolve()))
        return (path, relpath) if path.is_file() else None
    except (ValueError, OSError):  # outside the project, or a name the file system rejects
        return None


def parse_ref(kit: Kit, ref: str) -> tuple[str, str | None, tuple[int, int] | None]:
    """Split `<path>`, `<path>#<Section>`, or `<path>:<start>-<end>` into the path, section, and line span.
    A file name may contain `#`, so the reference splits at the first `#` whose left part is a file."""
    if project_file(kit, ref):
        return ref, None, None
    span = SPAN_RE.match(ref)
    if span and project_file(kit, span["path"]):
        return span["path"], None, (int(span["start"]), int(span["end"]))
    for mark in re.finditer("#", ref):
        if project_file(kit, ref[:mark.start()]):
            return ref[:mark.start()], ref[mark.end():].strip(), None
    if span:
        return span["path"], None, (int(span["start"]), int(span["end"]))
    path, sep, section = ref.partition("#")
    return path, (section.strip() if sep else None), None


def stamp_of(path: Path, relpath: str) -> str:
    return f"{relpath}@{file_hash(path)[:STAMP_LEN]}"


def markdown_headings(lines: list[str]) -> list[tuple[int, str, int]]:
    """(line index, heading text, level) of each heading outside frontmatter and fenced code blocks."""
    start = 0
    if lines and lines[0] == "---":
        start = next((i + 1 for i in range(1, len(lines)) if lines[i] == "---"), 0)
    headings, fence = [], ""
    for i in range(start, len(lines)):
        marker = FENCE_RE.match(lines[i])
        run, rest = (marker.group(1), lines[i][marker.end():]) if marker else ("", "")
        if fence:
            if run[:1] == fence[0] and len(run) >= len(fence) and not rest.strip():
                fence = ""
            continue
        if run and not (run[0] == "`" and "`" in rest):  # a backtick in the info string makes it inline code
            fence = run
            continue
        heading = HEADING_RE.match(lines[i])
        if heading:
            headings.append((i, heading.group(2), len(heading.group(1))))
    return headings


def section_span(lines: list[str], heading: str) -> tuple[int, int, int] | None:
    """The first and end line indexes of the first section named `heading`, which runs to the next heading of the same
    or a higher level, and how many sections have that name; None when none does."""
    headings = markdown_headings(lines)
    matches = [h for h in headings if h[1] == heading]
    if not matches:
        return None
    first, _, level = matches[0]
    end = next((i for i, _, lv in headings if i > first and lv <= level), len(lines))
    return first, end, len(matches)


def section_text(path: Path, heading: str) -> str:
    """The body of the first Markdown section named `heading` in a kit file, without its heading line."""
    lines = read_text(path).split("\n")
    span = section_span(lines, heading)
    if not span:
        raise SystemExit(f"agentkit: section «{heading}» not found in {path}; agent files render it")
    return "\n".join(lines[span[0] + 1:span[1]]).strip("\n")


def excerpt_lines(kit: Kit, ref: str) -> tuple[bool, list[str]]:
    """The excerpt block for one reference, and whether it succeeded."""
    raw, section, span = parse_ref(kit, ref)
    found = project_file(kit, raw)
    if not found:
        return False, [f"error: {raw}: no such file inside the project"]
    path, relpath = found
    try:
        text = read_text(path)
    except UnicodeDecodeError:
        return False, [f"error: {relpath}: not a UTF-8 text file"]
    lines = text.split("\n")[:-1] if text.endswith("\n") else text.split("\n")
    label, body, notes = relpath, lines, []
    if section is not None:
        found_span = section_span(lines, section)
        if not found_span:
            names = ", ".join(f"«{h[1]}»" for h in markdown_headings(lines)) or "none"
            return False, [f"error: {relpath}: no section «{section}»; its sections: {names}"]
        first, end, count = found_span
        label, body = f"{relpath}#{section}", lines[first:end]
        if count > 1:
            notes.append(f"note: {count} sections are named «{section}»; this is the first")
    elif span:
        first, last = span
        if first < 1 or last < first or first > len(lines):
            return False, [f"error: {relpath}: lines {first}-{last} are outside its {len(lines)} lines"]
        last = min(last, len(lines))
        label, body = f"{relpath}:{first}-{last}", lines[first - 1:last]
    body = list(body)
    while body and not body[-1].strip():
        body.pop()
    out = [f"excerpt: {label}", f"stamp: {stamp_of(path, relpath)}"]
    meta, _ = parse_frontmatter(text)
    tracked = review_due(kit, meta or {})
    if tracked:
        vol, due = tracked
        state = "overdue" if due < today() else "current"
        out.append(f"freshness: {vol}, reviewed {meta['reviewed']}, review due {due.isoformat()} ({state})")
    out += notes
    if len(body) > EXCERPT_MAX_LINES:
        out.append(f"not excerpted: {len(body)} lines, over the limit of {EXCERPT_MAX_LINES}; "
                   "pass the path and stamp and name the part to read, or excerpt smaller sections")
    else:
        fence = "`" * max(3, max((len(run) for run in re.findall(r"`+", "\n".join(body))), default=0) + 1)
        out += [fence, *body, fence]
    return True, out


def cmd_excerpt(kit: Kit, refs: list[str]) -> int:
    status = 0
    for ref in refs:
        ok, lines = excerpt_lines(kit, ref)
        status = status if ok else 1
        print("\n".join(lines) + "\n")
    return status


def cmd_stamp(kit: Kit, items: list[str], check: bool) -> int:
    status = 0
    for item in items:
        if not check:
            found = project_file(kit, parse_ref(kit, item)[0])
            print(stamp_of(*found) if found else f"error: {item}: no such file inside the project")
            status = status if found else 1
            continue
        stamp = STAMP_RE.match(item)
        if not stamp:
            print(f"error: {item}: not a stamp (<path>@<hash>)")
            status = 1
            continue
        found = project_file(kit, stamp["path"])
        if not found:
            print(f"missing {item}")
            status = 1
        elif file_hash(found[0]).startswith(stamp["hash"]):
            print(f"ok      {item}")
        else:
            print(f"changed {item} (now {stamp_of(*found)})")
            status = 1
    return status


def load_manifest(kit: Kit, report: Report | None = None) -> list[str]:
    """The paths the last sync generated; none before the first one. `validate` reports a manifest that cannot be read,
    so that sync and check stop there instead of taking every file for one they never generated."""
    path = kit.generated / "manifest.json"
    if not path.exists():
        return []
    try:
        files = json.loads(read_text(path))["files"]
        if isinstance(files, list) and all(isinstance(relpath, str) for relpath in files):
            return files
        problem = "'files' is not a list of paths"
    except (KeyError, TypeError):
        problem = "it has no 'files' list"
    except ValueError as exc:   # Not JSON, or not UTF-8
        problem = str(exc)
    if report:
        report.error(f"{rel(path, kit.project)} cannot be read ({problem}), so sync cannot tell the files it generated from "
                     "hand-written ones. After a merge conflict, delete the marker lines and keep the entries of both "
                     "sides as valid JSON; otherwise restore the file from git, or delete it when git has no copy: sync "
                     "then leaves the files it no longer generates for you to delete. Then run sync")
    return []


MARKED_SUFFIXES = (".md", ".toml", ".mdc", ".json")
SKILL_ROOTS = (".claude/skills", ".agents/skills", ".github/skills")


def carries_mark(relpath: str) -> bool:
    """Whether the renderer writes GEN_MARK into this file: a skill's files other than SKILL.md are copied without it."""
    path = Path(relpath)
    in_skill = relpath.startswith(tuple(f"{root}/" for root in SKILL_ROOTS))
    return path.suffix in MARKED_SUFFIXES and (path.name == "SKILL.md" or not in_skill)


def hand_written(kit: Kit, relpath: str, managed: bool, content: str | bytes = b"") -> bool:
    """Whether the file at a generated path was written by someone else, so sync must not overwrite or delete it.

    A file that is rendered with the mark is hand-written when the mark is missing. One that is rendered without it is
    hand-written when the last sync did not generate this path (`managed`) and it differs from `content`, which sync
    would write there. An empty file holds nothing to protect."""
    path = kit.project / relpath
    if not path.is_file() or (managed and not carries_mark(relpath)):
        return False
    current = path.read_bytes()
    if not current.strip():
        return False
    if carries_mark(relpath):
        return GEN_MARK.encode() not in current
    return plain(current) != plain(content if isinstance(content, bytes) else content.encode("utf-8"))


def skill_md(relpath: str) -> str:
    """The SKILL.md of the rendered skill this file is part of."""
    return "/".join([*relpath.split("/")[:3], "SKILL.md"])


def kept_when_stale(kit: Kit, relpath: str) -> bool:
    """Whether sync leaves an existing file it no longer generates: hand-written, or part of a skill whose SKILL.md is."""
    return hand_written(kit, relpath if carries_mark(relpath) else skill_md(relpath), managed=True)


def manifest_note(kit: Kit, relpath: str) -> str:
    """What to add when a file is called hand-written: without a manifest, a skill's file may be one sync wrote before."""
    if (kit.generated / "manifest.json").exists() or carries_mark(relpath) or not (kit.project / skill_md(relpath)).is_file() \
            or hand_written(kit, skill_md(relpath), managed=False):
        return ""
    return ("; .ai/generated/manifest.json is missing and sync wrote this skill's SKILL.md, so this file may be sync's own "
            "too: then only delete it, or restore the manifest from git")


# --------------------------------------------------------------------------- commands

# Why each of these commands needs the project's own copy of the kit.
OWN_KIT_REASONS = {
    "sync": "sync writes links to the kit that runs it, which would break on other computers",
    "update": "update replaces the kit that runs it, not the project's",
}


def kit_outside_project(kit: Kit, command: str) -> str | None:
    """Why `command`, a key of OWN_KIT_REASONS, cannot run: the kit that runs it is not the project's own copy."""
    if kit.kit_repo or kit.kit_rel == ".ai/kit":
        return None
    if (kit.project / ".ai" / "kit" / "tools" / "agentkit.py").is_file():
        wanted = ("run the same command with the project's own kit instead, from the project root: "
                  f"python .ai/kit/tools/agentkit.py {command}")
        if command == "update":
            wanted += f', with --from "{posix(KIT_ROOT)}" to install this kit, or with the --from and --ref you gave'
    else:
        wanted = ("that project has no kit in .ai/kit/; check the path given to --project, or install the kit there: "
                  f'python "{posix(KIT_ROOT / "tools" / "agentkit.py")}" install "{posix(kit.project)}"')
    return (f"this kit, {posix(KIT_ROOT)}, is not the one installed in {posix(kit.project)}, and "
            f"{OWN_KIT_REASONS[command]}; {wanted}")


def cmd_sync(kit: Kit) -> int:
    problem = kit_outside_project(kit, "sync")
    if problem:
        print(f"error: {problem}")
        return 1
    report = Report()
    validate(kit, report)
    if report.errors:
        print("sync aborted: fix these errors first")
        return report.emit()
    renderer = Renderer(kit).render()
    old = set(load_manifest(kit))
    blocked = [relpath for relpath, content in renderer.files.items() if hand_written(kit, relpath, relpath in old, content)]
    if blocked:
        for relpath in blocked:
            print(f"error: refusing to overwrite hand-written file {relpath}; move its unique content into "
                  ".ai/project/ (see the kit-install skill), delete it, and run sync again" + manifest_note(kit, relpath))
        return 2
    written = 0
    for relpath, content in renderer.files.items():
        path = kit.project / relpath
        if isinstance(content, bytes):
            if not path.exists() or path.read_bytes() != content:
                path.parent.mkdir(parents=True, exist_ok=True)
                path.write_bytes(content)
                written += 1
        elif not path.exists() or read_text(path) != content:
            write_text(path, content)
            written += 1
    removed = 0
    for relpath in sorted(old - set(renderer.files)):
        path = kit.project / relpath
        if path.exists() and kept_when_stale(kit, relpath):
            print(f"kept hand-written file {relpath}, which sync no longer generates")
        elif path.exists():
            path.unlink()
            removed += 1
            parent = path.parent
            while parent != kit.project and parent.exists() and not any(parent.iterdir()):
                parent.rmdir()
                parent = parent.parent
    for path, regions in renderer.regions.items():
        text = read_text(path)
        new = apply_regions(text, regions)
        if new != text:
            write_text(path, new)
            written += 1
    print(f"sync: {len(renderer.files)} generated files, {written} written, {removed} removed")
    report_unmanaged(kit, set(renderer.files), report)
    for msg in report.warnings:
        print(f"warning: {msg}")
    return 0


def cmd_check(kit: Kit) -> int:
    report = Report()
    validate(kit, report)
    check_links(kit, report)
    check_integrity(kit, report)
    check_duplicates(kit, report)
    check_scaffolds(kit, report)
    if not report.errors:
        renderer = Renderer(kit).render()
        check_drift(kit, renderer, report)
        check_budgets(kit, report, renderer.files)
        report_unmanaged(kit, set(renderer.files), report)
    if editorconfig_forces_bom(kit.project):
        report.warn(".editorconfig forces utf-8-bom without the agentkit section; add it per «Editor Settings» "
                    "in installation.md so editors keep agent files BOM-free")
    check_profile_defaults(kit, report)
    late = [r for r in overdue(kit, include_core=kit.kit_repo) if r[0] < today()]
    if late:
        report.warn(f"{len(late)} file(s) overdue for review (run freshness)")
    return report.emit()


def cmd_freshness(kit: Kit, show_all: bool, strict: bool, include_kit: bool) -> int:
    rows = overdue(kit, include_core=kit.kit_repo or include_kit)
    items, problems = radar_items(kit)
    if problems:
        raise SystemExit("agentkit: " + "\n".join(problems))
    late = [r for r in [*rows, *items] if r[0] < today()]
    for due, every, name in [*rows, *items] if show_all else late:
        status = "OVERDUE" if due < today() else "ok"
        print(f"{status:8} due {due.isoformat()}  {every:9} {name}")
    late_items = sum(due < today() for due, _, _ in items)
    print(f"{len(late) - late_items} overdue of {len(rows)} tracked file(s)")
    if items:
        print(f"{late_items} overdue of {len(items)} tech radar item(s)" + (" (run kit-trend-scan)" if late_items else ""))
    return 1 if strict and late else 0


def fill(template: str, values: dict[str, str]) -> str:
    for key, value in values.items():
        template = template.replace("{{" + key + "}}", value)
    return template


def cmd_new(kit: Kit, args: argparse.Namespace) -> int:
    kind, name = args.kind, args.name
    if args.core and not kit.kit_repo:
        print("error: --core is only valid in the kit's own repository; kit files are read-only in projects")
        return 1
    values = {"name": name.split("/")[-1], "date": today().isoformat(), "department": args.department or "",
              "category": args.category or "", "kind": args.stack_kind or "", "extends": args.extends or "",
              "title": name.split("/")[-1].replace("-", " ").title()}
    templates = CORE / "templates"
    if kind == "plan":
        stamp = dt.datetime.now(dt.timezone.utc).strftime("%Y-%m-%dT%H-%M-%SZ")
        dest = kit.project / ".ai" / "tasks" / f"{stamp}-{name}.md"
        text = fill(read_text(templates / "plan.md"), values)
    elif kind == "agent":
        if not args.department and not args.extends:
            print("error: --department is required (or --extends for a project card)")
            return 1
        if args.extends and args.extends in kit.agents:
            values["department"] = values["department"] or kit.agents[args.extends].meta.get("department", "")
        dest = (CORE / "agents" / values["department"] / f"{name}.md") if args.core else (kit.overlay / "agents" / f"{name}.md")
        text = fill(read_text(templates / "agent.md"), values)
        if not args.extends:
            text = text.replace("extends: \n", "")
    elif kind == "skill":
        if not args.category:
            print("error: --category is required")
            return 1
        dest = (CORE / "skills" / name / "SKILL.md") if args.core else (kit.overlay / "skills" / name / "SKILL.md")
        text = fill(read_text(templates / "skill" / "SKILL.md"), values)
    elif kind == "stack":
        if not kit.kit_repo:
            print("error: stack packs are kit assets; add project knowledge to .ai/project/wiki/ or propose a pack upstream")
            return 1
        if args.stack_kind not in kit.kinds:
            print(f"error: --kind must be one of {', '.join(kit.kinds)}")
            return 1
        dest = CORE / "stacks" / kit.kinds[args.stack_kind] / f"{name}.md"
        text = fill(read_text(templates / "stack.md"), values)
    elif kind == "page":
        base = (CORE / "wiki") if args.core else (kit.overlay / "wiki")
        dest = base / f"{name}.md"
        text = fill(read_text(templates / "page.md"), values)
        if not args.core and name.startswith("rules/"):
            text = text.replace("\n---\n", "\napplies_to: []\n---\n", 1)
    else:
        print(f"error: unknown kind '{kind}'")
        return 1
    if kind in ("agent", "skill", "page") and not args.core:
        # Overlay files stay untracked by freshness until their author adds both fields («Metadata» in freshness-policy.md).
        head, sep, body = text.partition("\n---\n")
        text = "\n".join(line for line in head.split("\n") if not line.startswith(("volatility:", "reviewed:"))) + sep + body
    if dest.exists():
        print(f"error: {rel(dest, kit.project)} already exists")
        return 1
    write_text(dest, text)
    print(f"created {rel(dest, kit.project)}")
    return 0


def copy_payload(src_root: Path, dest: Path) -> dict[str, str]:
    digests: dict[str, str] = {}
    for item in PAYLOAD:
        src = src_root / item
        if not src.exists():
            continue
        files = [src] if src.is_file() else sorted(p for p in src.rglob("*") if p.is_file() and not LEFTOVER_RE.search(rel(p, src)))
        for path in files:
            relpath = rel(path, src_root)
            target = dest / relpath
            target.parent.mkdir(parents=True, exist_ok=True)
            shutil.copyfile(path, target)
            digests[relpath] = file_hash(target)
    manifest = {"_generated": f"{GEN_MARK}; kit integrity manifest, do not edit",
                "version": read_text(src_root / "VERSION").strip(), "files": dict(sorted(digests.items()))}
    write_text(dest / "MANIFEST.json", json.dumps(manifest, indent=2) + "\n")
    return digests


def missing_lines(path: Path, entries: list[str]) -> list[str]:
    """Return the entries the file lacks as whole lines."""
    present = {line.strip() for line in read_text(path).split("\n")} if path.exists() else set()
    return [entry for entry in entries if entry not in present]


def append_missing_lines(path: Path, comment: str, entries: list[str]) -> list[str]:
    """Append the entries the file lacks under one comment line; return the appended entries."""
    lines = read_text(path).split("\n") if path.exists() else []
    missing = missing_lines(path, entries)
    if missing:
        prefix = "" if not lines or lines[-1] == "" else "\n"
        with open(path, "a", encoding="utf-8", newline="\n") as fh:
            fh.write(f"{prefix}# {comment}\n" + "".join(f"{e}\n" for e in missing))
    return missing


def ensure_gitattributes(project: Path) -> None:
    try:
        added = append_missing_lines(project / ".gitattributes", GITATTRIBUTES_COMMENT, GITATTRIBUTES_LINES)
    except UnicodeDecodeError:
        print("warning: .gitattributes is not UTF-8, so it was left unchanged; add these lines at its end "
              "(«Line Endings» in installation.md):\n" + "\n".join(GITATTRIBUTES_LINES))
        return
    if added:
        print("added an agentkit section to .gitattributes: agent files check out with LF line endings")


def report_gitattributes(project: Path) -> None:
    """On update: name the agentkit .gitattributes lines the project lacks, without writing the file."""
    try:
        missing = missing_lines(project / ".gitattributes", GITATTRIBUTES_LINES)
    except UnicodeDecodeError:
        missing = GITATTRIBUTES_LINES
    if missing:
        print(f"warning: .gitattributes lacks {len(missing)} agentkit line(s); update does not write that file. Without them, "
              "a checkout that converts line endings (for example core.autocrlf=true on Windows) lists every file the "
              "update rewrote as modified while git diff stays empty. To add them, append these lines at the end of "
              ".gitattributes («Line Endings» in installation.md):\n" + "\n".join(missing))


def overlay_templates() -> list[Path]:
    """Templates install copies into a new overlay: all but the profile and the glossary.

    A new profile leaves docs.glossary empty; a project that sets it copies the glossary template itself.
    """
    root = CORE / "templates" / "project"
    return [path for path in sorted(root.rglob("*"))
            if path.is_file() and path.name != "profile.toml" and rel(path, root) != GLOSSARY_TEMPLATE]


def cmd_install(target_arg: str, tools: str | None) -> int:
    target = Path(target_arg).resolve()
    if not target.is_dir():
        print(f"error: {target} is not a directory")
        return 1
    if target == KIT_ROOT.resolve():
        print("error: the kit repository cannot install into itself")
        return 1
    kit_dest = target / ".ai" / "kit"
    if kit_dest.exists():
        print(f"error: {kit_dest} exists; use `update` instead")
        return 1
    copy_payload(KIT_ROOT, kit_dest)
    overlay = target / ".ai" / "project"
    fresh = not overlay.exists()
    if fresh:
        # The profile starts minimal; kit-install then writes the policy, hosting, and docs values the user confirms.
        # A list that equals the default targets in any order stays out: written, it would pin them (check warns).
        tools_block = ""
        if tools:
            targets = [t.strip() for t in tools.split(",") if t.strip()]
            defaults = tomllib.loads(read_text(CORE / "templates" / "project" / "profile.toml"))["tools"]["targets"]
            if sorted(set(targets)) != sorted(defaults):
                tools_block = f"\n[tools]\ntargets = [{', '.join(json.dumps(t) for t in targets)}]\n"
        write_text(overlay / "profile.toml", fill(read_text(CORE / "templates" / "profile.starter.toml"),
                                                  {"name": json.dumps(target.name), "tools": tools_block}))
    profile = Kit(target).profile
    if fresh:
        for path in overlay_templates():
            dest = overlay / rel(path, CORE / "templates" / "project")
            write_text(dest, read_text(path))
    # The worktree root is ignored even with policy.worktrees off: units running at the same time still use it.
    worktree_root = str(profile.get("policy", {}).get("worktree_root", "")).strip("/")
    wanted = [".ai/tasks/"] + ([f"{worktree_root}/"] if worktree_root else [])
    append_missing_lines(target / ".gitignore", "agentkit working records and per-unit worktrees", wanted)
    ensure_gitattributes(target)
    if editorconfig_forces_bom(target):
        with open(target / ".editorconfig", "a", encoding="utf-8", newline="\n") as fh:
            fh.write(EDITORCONFIG_SECTION)
        print("added an agentkit section to .editorconfig: agent files stay UTF-8 without BOM")
    print(f"installed kit {read_text(KIT_ROOT / 'VERSION').strip()} into {kit_dest}", flush=True)
    result = subprocess.run([sys.executable, str(kit_dest / "tools" / "agentkit.py"), "sync"], cwd=target)
    if result.returncode == 2:
        print("installed, adoption needed: hand-written instruction files block generation. Run the kit-install "
              "skill (or move their project facts into .ai/project/ and delete them), then run sync and check.")
        return 2
    print("next: fill in .ai/project/profile.toml (or run the kit-install skill), then run sync and check")
    return result.returncode


def parse_version(text: str) -> tuple[int, ...]:
    return tuple(int(x) for x in re.findall(r"\d+", text)[:3]) or (0,)


def changelog_between(path: Path, old: str, new: str) -> str:
    """The changelog sections of the versions after `old` up to `new`, oldest version first,
    the order in which their Migration notes are applied («Migration Notes» in versioning.md)."""
    if not path.exists():
        return ""
    sections: list[tuple[tuple[int, ...], list[str]]] = []
    current: list[str] | None = None
    for line in read_text(path).split("\n"):
        heading = re.match(r"^## \[?(\d+\.\d+\.\d+)\]?", line)
        if heading:
            version = parse_version(heading.group(1))
            current = [] if parse_version(old) < version <= parse_version(new) else None
            if current is not None:
                sections.append((version, current))
        elif line.startswith("## "):
            current = None
        if current is not None:
            current.append(line)
    sections.sort(key=lambda section: section[0])
    return "\n\n".join("\n".join(lines).strip() for _, lines in sections)


def machine_memory() -> tuple[float | None, float | None]:
    """Total and available physical memory in GB, or (None, None) when it cannot be read."""
    gb = 1024 ** 3
    try:
        if sys.platform == "win32":
            import ctypes

            class MemoryStatus(ctypes.Structure):
                _fields_ = [("dwLength", ctypes.c_ulong), ("dwMemoryLoad", ctypes.c_ulong),
                            ("ullTotalPhys", ctypes.c_ulonglong), ("ullAvailPhys", ctypes.c_ulonglong),
                            ("ullTotalPageFile", ctypes.c_ulonglong), ("ullAvailPageFile", ctypes.c_ulonglong),
                            ("ullTotalVirtual", ctypes.c_ulonglong), ("ullAvailVirtual", ctypes.c_ulonglong),
                            ("ullAvailExtendedVirtual", ctypes.c_ulonglong)]

            status = MemoryStatus()
            status.dwLength = ctypes.sizeof(MemoryStatus)
            if ctypes.windll.kernel32.GlobalMemoryStatusEx(ctypes.byref(status)):
                return status.ullTotalPhys / gb, status.ullAvailPhys / gb
        elif sys.platform.startswith("linux"):
            info = {}
            for line in Path("/proc/meminfo").read_text().splitlines():
                key, _, rest = line.partition(":")
                info[key] = int(rest.split()[0]) * 1024
            return info["MemTotal"] / gb, info.get("MemAvailable", info.get("MemFree", 0)) / gb
        elif sys.platform == "darwin":
            total = int(subprocess.run(["sysctl", "-n", "hw.memsize"], capture_output=True, text=True).stdout.strip())
            vm = subprocess.run(["vm_stat"], capture_output=True, text=True).stdout
            page = int(re.search(r"page size of (\d+)", vm).group(1))
            pages = sum(int(m.group(1)) for m in re.finditer(r"Pages (?:free|inactive|speculative):\s+(\d+)", vm))
            return total / gb, pages * page / gb
    except (OSError, ValueError, KeyError, AttributeError):
        pass
    return None, None


def recommend_concurrency(total_gb: float | None, available_gb: float | None, cores: int | None,
                          classes: list[tuple[str, float, float]], reserve_fraction: float,
                          reserve_min_gb: float, cap: int) -> tuple[float | None, dict[str, tuple[int, str, bool]]]:
    """Units per cost class: (units, limiting factor, below_reserve). Rules: concurrency.md «Capacity»."""
    reserve = max(reserve_min_gb, reserve_fraction * total_gb) if total_gb is not None else None
    result: dict[str, tuple[int, str, bool]] = {}
    for name, memory_gb, per_core in classes:
        limits: dict[str, int] = {"CPU": max(1, int((cores or 1) * per_core))}
        if available_gb is not None and reserve is not None:
            limits["memory"] = int(max(available_gb - reserve, 0) // memory_gb)
        if cap > 0:
            limits["policy.max_parallel_units"] = cap
        factor, units = min(limits.items(), key=lambda item: item[1])
        result[name] = (max(1, units), factor, units == 0)
    return reserve, result


def cmd_capacity(kit: Kit) -> int:
    page = CORE / "wiki" / "operating-model" / "concurrency.md"
    classes = [(r[0], float(r[1]), float(r[2])) for r in parse_table(page, "capacity")]
    settings = {r[0]: float(r[1]) for r in parse_table(page, "capacity-reserve")}
    cap = int(kit.profile.get("policy", {}).get("max_parallel_units", 0) or 0)
    total, available = machine_memory()
    cores = os.cpu_count()
    reserve, result = recommend_concurrency(total, available, cores, classes, settings["reserve_fraction"],
                                            settings["reserve_min_gb"], cap)
    memory = (f"{total:.1f} GB memory, {available:.1f} GB available, reserve {reserve:.1f} GB"
              if total is not None and available is not None else "memory unknown")
    try:
        disk = f"{shutil.disk_usage(kit.project).free / 1024 ** 3:.1f} GB free disk"
    except OSError:
        disk = "free disk unknown"
    print(f"capacity: {cores or '?'} CPU cores · {memory} · {disk} · policy.max_parallel_units: {cap or 'not set'}")
    print(f"recommended concurrent units per cost class ({rel(page, kit.project)} «Capacity»):")
    for name, (units, factor, below) in result.items():
        note = "below the reserve: run one at a time and free memory first" if below else f"limited by {factor}"
        print(f"  {name:9} {units:3}   {note}")
    if total is None:
        print("memory could not be read: follow step 5 of «Capacity» for the fallback limits")
    return 0


RELEASE_TAG_RE = re.compile(r"refs/tags/(v\d+\.\d+\.\d+)$")


def latest_release_tag(ls_remote_output: str) -> str | None:
    """Pick the highest `vX.Y.Z` tag from `git ls-remote --tags --refs` output."""
    tags = [m.group(1) for line in ls_remote_output.splitlines() if (m := RELEASE_TAG_RE.search(line.strip()))]
    return max(tags, key=parse_version) if tags else None


def toml_value(value: object) -> str:
    """Write a profile value as a TOML literal, for messages that tell the user what to set."""
    if isinstance(value, bool):
        return "true" if value else "false"
    if isinstance(value, (int, float)):
        return str(value)
    if isinstance(value, list):
        return "[" + ", ".join(toml_value(v) for v in value) + "]"
    if isinstance(value, dict):
        return "{ " + ", ".join(f"{json.dumps(k, ensure_ascii=False)} = {toml_value(v)}" for k, v in value.items()) + " }"
    return json.dumps(str(value), ensure_ascii=False)


def profile_update_notices(user: dict, old_defaults: dict, new_defaults: dict) -> list[str]:
    """Messages about profile keys a kit update affects, in template order.

    A key the profile leaves unset whose default changes; a key the profile sets that the new kit no longer reads;
    a key the profile sets that still holds the old default while the default changes.
    """
    messages = []
    for section, old_section in old_defaults.items():
        if not isinstance(old_section, dict):
            continue
        set_here = user.get(section) if isinstance(user.get(section), dict) else {}
        new_section = new_defaults.get(section) if isinstance(new_defaults.get(section), dict) else {}
        for key, old in old_section.items():
            name = f"{section}.{key}"
            if key not in new_section:
                if key in set_here:
                    messages.append(f"profile: .ai/project/profile.toml sets {name}, which the kit no longer reads; "
                                    "follow the Migration notes in the changelog.")
            elif new_section[key] == old:
                continue
            elif key not in set_here:
                messages.append(f"profile: the default of {name} changes from {toml_value(old)} to "
                                f"{toml_value(new_section[key])}; setting {key} = {toml_value(old)} under [{section}] in "
                                ".ai/project/profile.toml keeps the previous behavior.")
            elif set_here[key] == old:
                # Policy, hosting, and docs values stay explicit («Profile» in project-overlay.md), so adopting means setting.
                adopt = (f"Set {key} = {toml_value(new_section[key])} under [{section}] to adopt it"
                         if section in EXPLICIT_SECTIONS else "Remove the key to adopt it")
                messages.append(f"profile: {name} still holds the old default {toml_value(old)}; the new default is "
                                f"{toml_value(new_section[key])}. {adopt}, or keep it on purpose.")
    return messages


def cmd_update(kit: Kit, source: str | None, ref: str | None) -> int:
    if kit.kit_repo:
        print("error: update runs in an installed project, not in the kit repository")
        return 1
    problem = kit_outside_project(kit, "update")
    if problem:
        print(f"error: {problem}")
        return 1
    source = source or kit.profile.get("evolution", {}).get("upstream", "")
    if not source:
        print("error: no source; pass --from <kit-repo-url-or-path> or set evolution.upstream in the profile")
        return 1
    report = Report()
    check_integrity(kit, report)
    if report.errors:
        report.emit()
        print("update aborted: undo the local changes to the kit first, as each error says")
        return 1
    with tempfile.TemporaryDirectory() as tmp:
        src = Path(source)
        if src.is_dir() and ref:
            print("error: --ref applies to a git URL; check out the wanted ref in the local kit checkout instead")
            return 1
        if not src.is_dir():
            if not ref:
                listed = subprocess.run(["git", "ls-remote", "--tags", "--refs", source],
                                        capture_output=True, text=True)
                ref = latest_release_tag(listed.stdout) if listed.returncode == 0 else None
                if not ref:
                    print(f"error: no release tag (vX.Y.Z) found at {source}; pass --ref <tag-or-branch> explicitly")
                    return 1
                print(f"using the latest release: {ref}")
            cmd = ["git", "clone", "--depth", "1", "--branch", ref, source, tmp]
            if subprocess.run(cmd).returncode != 0:
                print("error: git clone failed")
                return 1
            src = Path(tmp)
        if not (src / "core" / "START.md").exists():
            print(f"error: {source} is not an agentkit repository")
            return 1
        old_version = kit.version
        new_version = read_text(src / "VERSION").strip()
        old_defaults = kit.default_profile
        new_defaults = tomllib.loads(read_text(src / "core" / "templates" / "project" / "profile.toml"))
        manifest = json.loads(read_text(KIT_ROOT / "MANIFEST.json")) if (KIT_ROOT / "MANIFEST.json").exists() else {"files": {}}
        for relpath in manifest.get("files", {}):
            path = KIT_ROOT / relpath
            if path.exists():
                path.unlink()
        for path in sorted(KIT_ROOT.rglob("*"), reverse=True):
            if path.is_dir() and not any(path.iterdir()):
                path.rmdir()
        copy_payload(src, KIT_ROOT)
        notes = changelog_between(src / "CHANGELOG.md", old_version, new_version)
    print(f"kit updated {old_version} -> {new_version}")
    report_gitattributes(kit.project)
    for message in profile_update_notices(kit.user_profile, old_defaults, new_defaults):
        print(message)
    if notes:
        print("\nChangelog since your version, oldest version first "
              "(apply every Migration note in this order):\n")
        print(notes)
    sys.stdout.flush()   # Otherwise the output of sync comes first when stdout is a pipe.
    result = subprocess.run([sys.executable, str(KIT_ROOT / "tools" / "agentkit.py"), "sync"], cwd=kit.project)
    return result.returncode


# --------------------------------------------------------------------------- main

def default_project() -> Path:
    return KIT_ROOT.parent.parent if KIT_ROOT.parent.name == ".ai" else KIT_ROOT


# Subcommands the CLI line in AGENTS.md «This Project» leaves out: `install` runs from a kit checkout against a target
# directory, not inside the project that the line describes.
CLI_LINE_OMITS = frozenset({"install"})


def project_commands() -> list[str]:
    """The subcommands the CLI line in AGENTS.md lists, read from the parser in its order so the two cannot drift."""
    sub = next(a for a in build_parser()._actions if isinstance(a, argparse._SubParsersAction))
    return [name for name in sub.choices if name not in CLI_LINE_OMITS]


def build_parser() -> argparse.ArgumentParser:
    parser = argparse.ArgumentParser(prog="agentkit", description=__doc__.split("\n")[0])
    parser.add_argument("--project", help="project root (default: inferred from the kit location); sync and update "
                                          "take only the project this kit is installed in")
    sub = parser.add_subparsers(dest="command", required=True)
    sub.add_parser("sync", help="render every generated file from the kit and the project overlay")
    sub.add_parser("check", help="validate sources, links, budgets, drift, and kit integrity")
    sub.add_parser("capacity", help="report CPU and memory and the recommended number of concurrent units")
    fresh = sub.add_parser("freshness", help="list files overdue for review and, in the kit repository, tech radar "
                                               "items overdue for a scan")
    fresh.add_argument("--all", action="store_true", help="show everything tracked, not only what is overdue")
    fresh.add_argument("--strict", action="store_true", help="exit 1 when anything is overdue")
    fresh.add_argument("--kit", action="store_true", help="include kit files in an installed project")
    exc = sub.add_parser("excerpt", help="print sections or line ranges of files from the current checkout, "
                                         "each with its stamp and review state, for a handoff packet; a part over "
                                         f"{EXCERPT_MAX_LINES} lines prints its stamp only")
    exc.add_argument("refs", nargs="+", metavar="REF",
                     help="<path>, <path>#<Section> (a Markdown heading), or <path>:<start>-<end>; "
                          "paths are relative to the project root")
    stp = sub.add_parser("stamp", help="print the stamp (<path>@<hash>) of files, or check stamps against the "
                                       "current checkout")
    stp.add_argument("items", nargs="+", metavar="PATH_OR_STAMP")
    stp.add_argument("--check", action="store_true",
                     help="report each stamp as ok, changed, or missing; exit 1 unless every stamp is ok")
    new = sub.add_parser("new", help="scaffold a plan, page, agent, skill, or stack from core/templates")
    new.add_argument("kind", choices=["plan", "page", "agent", "skill", "stack"])
    new.add_argument("name")
    new.add_argument("--core", action="store_true", help="create in core/ (kit repository only)")
    new.add_argument("--department")
    new.add_argument("--category")
    new.add_argument("--kind", dest="stack_kind")
    new.add_argument("--extends")
    inst = sub.add_parser("install", help="install this kit into a project directory")
    inst.add_argument("target")
    inst.add_argument("--tools", help="comma-separated tool targets, e.g. claude,codex,copilot")
    upd = sub.add_parser("update", help="replace the installed kit with a newer version")
    upd.add_argument("--from", dest="source", help="kit repository git URL or local checkout (default: evolution.upstream)")
    upd.add_argument("--ref", help="tag or branch to install from a git URL (default: the latest vX.Y.Z release tag)")
    return parser


def main(argv: list[str] | None = None) -> int:
    for stream in (sys.stdout, sys.stderr):
        if hasattr(stream, "reconfigure"):
            stream.reconfigure(encoding="utf-8", errors="replace")
    args = build_parser().parse_args(argv)

    if args.command == "install":
        return cmd_install(args.target, args.tools)
    project = Path(args.project).resolve() if args.project else default_project()
    kit = Kit(project)
    if args.command == "sync":
        return cmd_sync(kit)
    if args.command == "check":
        return cmd_check(kit)
    if args.command == "capacity":
        return cmd_capacity(kit)
    if args.command == "freshness":
        return cmd_freshness(kit, args.all, args.strict, args.kit)
    if args.command == "excerpt":
        return cmd_excerpt(kit, args.refs)
    if args.command == "stamp":
        return cmd_stamp(kit, args.items, args.check)
    if args.command == "new":
        return cmd_new(kit, args)
    if args.command == "update":
        return cmd_update(kit, args.source, args.ref)
    return 2


if __name__ == "__main__":
    sys.exit(main())
