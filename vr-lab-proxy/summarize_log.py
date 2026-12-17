"""
Count a day's question log: questions, answer rounds and empty Talk recordings, overall and per headset.

The question log is off unless LOG_QUESTIONS=1 is in .env (see questionlog.py). Run from vr-lab-proxy:
    .venv\\Scripts\\python summarize_log.py                   # today's log
    .venv\\Scripts\\python summarize_log.py 2026-12-15        # another day
    .venv\\Scripts\\python summarize_log.py logs\\2026-12-15.jsonl

Prints counts only, never the students' questions, so it's safe to show on the classroom screen.
"""

import json
import sys
from collections import Counter
from datetime import date
from pathlib import Path

LOG_DIR = Path(__file__).parent / "logs"
SHORT_SECONDS = 0.3  # recordings under this are skipped before Whisper (speech.transcribe's "too short")


def summarize(lines) -> dict:
    """Counts from the log's JSON lines. Unreadable lines are counted, not fatal."""
    totals = Counter()
    per_headset: dict[str, Counter] = {}
    for line in lines:
        line = line.strip()
        if not line:
            continue
        try:
            entry = json.loads(line)
        except json.JSONDecodeError:
            totals["unreadable lines"] += 1
            continue
        if "empty_recording" in entry:
            kind = "empty recordings"
        elif "question" in entry:
            kind = "questions"
        elif "reply" in entry:
            kind = "answer rounds"
        else:
            kind = "other lines"
        totals[kind] += 1
        if kind == "empty recordings":
            seconds = entry.get("seconds") or 0
            totals["  too short to transcribe" if seconds < SHORT_SECONDS else "  long enough, but no words heard"] += 1
        per_headset.setdefault(entry.get("headset", "?"), Counter())[kind] += 1
    return {"totals": totals, "per_headset": per_headset}


def format_summary(summary: dict, title: str) -> str:
    totals, per_headset = summary["totals"], summary["per_headset"]
    out = [title]
    if not totals:
        return title + "\n  (no entries)"
    for key in ("questions", "answer rounds", "empty recordings", "  too short to transcribe",
                "  long enough, but no words heard", "other lines", "unreadable lines"):
        if totals[key]:
            out.append(f"  {key}: {totals[key]}")
    if totals["questions"] or totals["empty recordings"]:
        talk_attempts = totals["questions"] + totals["empty recordings"]
        out.append(f"  empty recordings as a share of questions + empty recordings: "
                   f"{totals['empty recordings'] / talk_attempts:.0%} (typed or preset questions count too)")
    out.append("  per headset (questions / empty recordings):")
    for headset in sorted(per_headset):
        c = per_headset[headset]
        out.append(f"    {headset}: {c['questions']} / {c['empty recordings']}")
    return "\n".join(out)


def main(argv: list[str]) -> int:
    if len(argv) > 1:
        arg = argv[1]
        path = Path(arg) if arg.endswith(".jsonl") else LOG_DIR / f"{arg}.jsonl"
    else:
        path = LOG_DIR / f"{date.today():%Y-%m-%d}.jsonl"
    if not path.exists():
        print(f"No log at {path}. Is LOG_QUESTIONS=1 in .env, and was the proxy used that day?")
        return 1
    print(format_summary(summarize(path.read_text(encoding="utf-8").splitlines()), f"Question log: {path.name}"))
    return 0


if __name__ == "__main__":
    sys.exit(main(sys.argv))
