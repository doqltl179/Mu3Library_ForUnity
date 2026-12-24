"""Build the issue board page from a grouping of open issues.

    python build_board.py <board.json> <issues.json> <board.html>

issues.json is the output of `gh issue list --json number,title,author,url,updatedAt` (more fields do no harm). board.json
holds what github-issue-triage worked out, as plain text without markup:

    {
      "repo": "owner/name",
      "language": "en",
      "decide":   [{"issue": 12, "question": "...", "why": "why option 1", "recommend": 1,
                    "opener_can_write": true,
                    "options": [{"label": "...", "effect": "its trade-off"}, {"label": "...", "effect": "..."}]}],
      "confirm":  [{"issue": 7, "check": "...", "who": "...", "where": "..."}],
      "act":      [{"issue": 9, "step": "...", "who": "...", "reason": "why at this place in the order"}],
      "wait":     [{"issue": 5, "for": "...", "again": "when to look again"}],
      "left_out": [{"issue": 3, "reason": "duplicate of #4"}],
      "labels":   {"title": "..."}
    }

`act` is in work order. `opener_can_write` says whether whoever opened the issue can write to the repository. An entry of
any group may add `"withhold": true` to keep the issue's title off the page. `labels` translates the page's own words and
may be left out or partial; LABELS below lists them.
The script writes nothing and names every problem when a field is missing, when an issue of issues.json is not in exactly
one place, or when it belongs to another repository. Standard library only.
"""
from __future__ import annotations

import hashlib
import html
import json
import re
import sys
from datetime import datetime, timezone
from pathlib import Path

LABELS = {
    "title": "Open issues",
    "as_of": "As of",
    "decide": "Decide", "decide_hint": "Cannot go on until you choose",
    "act": "Act", "act_hint": "Someone can take the next step now, in this order",
    "confirm": "Confirm", "confirm_hint": "Merged; only a check outside the repository is left",
    "wait": "Wait", "wait_hint": "Nothing to do before a time, an event, or another issue",
    "none": "None",
    "opener": "Opened by",
    "outsider": "Whoever opened this issue cannot write to this repository. Check its claims before you choose.",
    "withheld": "Title withheld",
    "recommended": "Recommended",
    "why": "Why",
    "note": "Another answer, or a condition",
    "clear": "Clear answer",
    "earlier": "An earlier answer that does not fit the question as it is now:",
    "check": "Check", "who": "Who", "where": "Where", "step": "Step", "reason": "Why here",
    "for": "Waits for", "again": "Look again",
    "left_out": "Not on this board",
    "answered": "answered",
    "connecting": "Loading saved answers…",
    "saving": "Saving…",
    "saved": "Answers are saved as you pick them. Tell Claude in the chat when you are done.",
    "unsaved": "Answers cannot be saved here. Copy them and paste them into the chat.",
    "copy": "Copy answers",
    "copied": "Copied",
    "copy_failed": "Select this text and copy it:",
}
FIELDS = {
    "decide": ("question", "why", "recommend", "opener_can_write", "options"),
    "confirm": ("check", "who", "where"),
    "act": ("step", "who", "reason"),
    "wait": ("for", "again"),
    "left_out": ("reason",),
}
LANGUAGE = re.compile(r"[a-z]{2,3}(-[a-z]{4})?(-([a-z]{2}|\d{3}))?", re.ASCII | re.IGNORECASE)
RIGHT_TO_LEFT = {"ar", "ckb", "dv", "fa", "he", "ps", "sd", "ug", "ur", "yi"}
TEMPLATE = Path(__file__).with_name("board.html")


def read_json(path: Path) -> object:
    """Parse a JSON file, also one that Windows PowerShell saved as UTF-16 or with a byte order mark."""
    data = path.read_bytes()
    try:
        return json.loads(data.decode("utf-16" if data[:2] in (b"\xff\xfe", b"\xfe\xff") else "utf-8-sig"))
    except ValueError as err:
        raise ValueError(f"{path}: {err}") from err


def is_text(value: object) -> bool:
    return isinstance(value, str) and bool(value.strip())


def entry_problems(group: str, entry: dict) -> list[str]:
    """What is wrong with the fields of one entry of `group`."""
    problems = [f"unknown field '{key}'" for key in entry if key not in ("issue", "withhold", *FIELDS[group])]
    problems += [f"'{key}' must be a non-empty text" for key in FIELDS[group]
                 if key not in ("options", "recommend", "opener_can_write") and not is_text(entry.get(key))]
    if type(entry.get("withhold", False)) is not bool:
        problems.append("'withhold' must be true or false")
    if group != "decide":
        return problems
    if type(entry.get("opener_can_write")) is not bool:
        problems.append("'opener_can_write' must be true or false")
    options = entry.get("options")
    if not isinstance(options, list) or len(options) < 2 or not all(
            isinstance(o, dict) and set(o) == {"label", "effect"} and all(map(is_text, o.values())) for o in options):
        return problems + ["'options' must list at least two {label, effect} objects with non-empty texts"]
    if len({o["label"] for o in options}) != len(options):
        problems.append("two options have the same label")
    if any(len(o["label"].splitlines()) > 1 for o in options):   # A copied answer is one line.
        problems.append("an option's label must be one line")
    recommend = entry.get("recommend")
    if type(recommend) is not int or not 1 <= recommend <= len(options):
        problems.append(f"'recommend' must be the number of an option, 1 to {len(options)}")
    return problems


def find_problems(board: object, issues: object) -> list[str]:
    if not isinstance(issues, list) or not all(
            isinstance(i, dict) and type(i.get("number")) is int and isinstance(i.get("author"), dict)
            and all(is_text(i.get(key)) for key in ("title", "url", "updatedAt")) for i in issues):
        return ["issues.json: must be a list of issues with number, title, author, url, and updatedAt"]
    if not isinstance(board, dict):
        return ["board.json: must be an object"]
    problems = [f"board.json: unknown field '{key}'" for key in board if key not in (*FIELDS, "repo", "language", "labels")]
    problems += [f"board.json: '{key}' must be a non-empty text" for key in ("repo", "language") if not is_text(board.get(key))]
    if is_text(board.get("language")) and not LANGUAGE.fullmatch(board["language"]):
        problems.append("board.json: 'language' must be a language tag such as en, ko, or zh-Hant")
    labels = board.get("labels", {})
    if not isinstance(labels, dict) or not all(key in LABELS and is_text(value) for key, value in labels.items()):
        problems.append(f"board.json: 'labels' may hold non-empty texts for {', '.join(LABELS)}")
    if is_text(board.get("repo")):
        problems += [f"#{i['number']}: {i['url']} is not an issue of {board['repo']}" for i in issues
                     if not i["url"].lower().endswith(f"/{board['repo']}/issues/{i['number']}".lower())]
    places: dict[int, list[str]] = {issue["number"]: [] for issue in issues}
    for group in FIELDS:
        entries = board.get(group)
        if not isinstance(entries, list):
            problems.append(f"board.json: '{group}' must be a list, empty when it has no issue")
            continue
        for index, entry in enumerate(entries):
            number = entry.get("issue") if isinstance(entry, dict) else None
            if type(number) is not int:
                problems.append(f"{group}[{index}]: needs 'issue', the issue's number")
                continue
            problems += [f"{group} #{number}: {problem}" for problem in entry_problems(group, entry)]
            if number in places:
                places[number].append(group)
            else:
                problems.append(f"{group} #{number}: not in issues.json")
    for number, groups in places.items():
        if len(groups) != 1:
            problems.append(f"#{number}: must be in exactly one place, is in {', '.join(groups) or 'none'}")
    return problems


def asked(entry: dict) -> str:
    """A fingerprint of the question as asked, so an answer to an earlier wording is not taken for one to this."""
    text = json.dumps([entry["question"], [[o["label"], o["effect"]] for o in entry["options"]]])
    return hashlib.sha256(text.encode("utf-8")).hexdigest()[:12]


def page(board: dict, issues: list[dict], now: datetime) -> str:
    known = {issue["number"]: issue for issue in issues}
    data = {"repo": board["repo"], "labels": {**LABELS, **board.get("labels", {})}, "built": now.isoformat(timespec="seconds")}
    for group in FIELDS:
        data[group] = []
        for entry in board[group]:
            issue = known[entry["issue"]]
            data[group].append({**entry, "title": "" if entry.get("withhold") else issue["title"], "url": issue["url"],
                                "updatedAt": issue["updatedAt"], "opener": issue["author"].get("login") or "ghost"})
    for entry in data["decide"]:
        entry["asked"] = asked(entry)
    # Issue text comes from anyone who can open an issue: no character of it may end the script element or start markup.
    # Everything outside ASCII is escaped too, because claude.ai refuses a page that holds a U+FFFD.
    embedded = json.dumps(data)
    for char in "<>&":
        embedded = embedded.replace(char, f"\\u{ord(char):04x}")
    parts = {"@@LANG@@": board["language"], "@@DIR@@": "rtl" if board["language"].lower().split("-")[0] in RIGHT_TO_LEFT else "ltr",
             "@@TITLE@@": html.escape(f"{data['labels']['title']} · {board['repo']}"), "@@DATA@@": embedded}
    text = TEMPLATE.read_text(encoding="utf-8")
    for name, value in parts.items():   # The data goes in last, so nothing in it is taken for a placeholder.
        text = text.replace(name, value)
    return text


def main(argv: list[str]) -> int:
    if len(argv) != 3:
        print(__doc__, file=sys.stderr)
        return 2
    for stream in (sys.stdout, sys.stderr):
        stream.reconfigure(errors="backslashreplace")   # A Windows console code page lacks some characters.
    board_file, issues_file, out = map(Path, argv)
    try:
        board, issues = read_json(board_file), read_json(issues_file)
    except (OSError, ValueError) as err:
        print(f"error: {err}", file=sys.stderr)
        return 1
    problems = find_problems(board, issues)
    if problems:
        print("\n".join(f"error: {problem}" for problem in problems), file=sys.stderr)
        return 1
    try:
        out.write_bytes(page(board, issues, datetime.now(timezone.utc)).encode("utf-8"))
    except (OSError, ValueError) as err:
        print(f"error: {out}: {err}", file=sys.stderr)
        return 1
    print(f"{out}: " + ", ".join(f"{len(board[group])} {group}" for group in FIELDS))
    for entry in board["decide"]:
        print(f"#{entry['issue']} asked {asked(entry)}")
    return 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
