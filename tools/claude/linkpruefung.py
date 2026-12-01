#!/usr/bin/env python3
"""Link check for docs/** (Markdown): relative file links and #anchors.

Usage:
    python3 tools/claude/linkpruefung.py [--repo .] [--anchors] [--quiet]

Checks every inline Markdown link `[text](target)` in docs/**/*.md (code blocks and inline code
are skipped). External links (http, https, mailto) are not fetched, only counted. A relative
target must exist (file or directory, relative to the file containing the link); with --anchors
a `#fragment` must also match a heading of the target Markdown file (GitHub slug rules).
Exit code 0 = no broken link, 1 = broken links found.
"""
import argparse
import re
import sys
from pathlib import Path
from urllib.parse import unquote

LINK = re.compile(r"(?<!\!)\[[^\]]*\]\(([^)\s]+)(?:\s+\"[^\"]*\")?\)")
IMG = re.compile(r"!\[[^\]]*\]\(([^)\s]+)(?:\s+\"[^\"]*\")?\)")
HEAD = re.compile(r"^\s{0,3}#{1,6}\s+(.*?)\s*#*\s*$")


def strip_code(text: str, inline: bool = True) -> str:
    out, fence = [], False
    for line in text.splitlines():
        if re.match(r"^\s*(```|~~~)", line):
            fence = not fence
            out.append("")
            continue
        out.append("" if fence else (re.sub(r"`[^`]*`", "", line) if inline else line))
    return "\n".join(out)


def slug(h: str) -> str:
    h = re.sub(r"<[^>]*>", "", h)
    h = re.sub(r"[*_`]|\[([^\]]*)\]\([^)]*\)", lambda m: m.group(1) or "", h)
    h = h.strip().lower()
    h = re.sub(r"[^\w\- ]", "", h, flags=re.UNICODE)
    return h.replace(" ", "-")


def anchors_of(path: Path, cache: dict) -> set:
    if path not in cache:
        seen, res = {}, set()
        for line in strip_code(path.read_text(encoding="utf-8", errors="replace"), inline=False).splitlines():
            m = HEAD.match(line)
            if m:
                s = slug(m.group(1))
                n = seen.get(s, 0)
                seen[s] = n + 1
                res.add(s if n == 0 else f"{s}-{n}")
        cache[path] = res
    return cache[path]


def main() -> int:
    ap = argparse.ArgumentParser()
    ap.add_argument("--repo", default=".")
    ap.add_argument("--anchors", action="store_true")
    ap.add_argument("--quiet", action="store_true")
    a = ap.parse_args()
    root = Path(a.repo).resolve()
    files = sorted((root / "docs").rglob("*.md"))
    cache, bad, total, ext = {}, [], 0, 0
    for f in files:
        text = strip_code(f.read_text(encoding="utf-8", errors="replace"))
        for ln, line in enumerate(text.splitlines(), 1):
            for m in list(LINK.finditer(line)) + list(IMG.finditer(line)):
                t = m.group(1).strip("<>")
                if re.match(r"^[a-z][a-z0-9+.-]*:", t, re.I):
                    ext += 1
                    continue
                total += 1
                path, _, frag = t.partition("#")
                path = unquote(path)
                target = f if path == "" else (root / path.lstrip("/") if path.startswith("/") else f.parent / path)
                if not target.exists():
                    bad.append((f.relative_to(root), ln, t, "Ziel fehlt"))
                elif a.anchors and frag and target.suffix == ".md" and target.is_file():
                    if unquote(frag).lower() not in anchors_of(target, cache):
                        bad.append((f.relative_to(root), ln, t, "Anker fehlt"))
    for f, ln, t, why in bad:
        print(f"{f}:{ln}: {why}: {t}")
    if not a.quiet or bad:
        print(f"linkpruefung: {len(files)} Dateien, {total} relative Links, {ext} externe (nicht geprüft), {len(bad)} defekt")
    return 1 if bad else 0


if __name__ == "__main__":
    sys.exit(main())
