# Schreibt ausgeschriebene Namen „Core.<Typ>“ auf den neuen Namensraum um. Aufruf: qualifizierte.py <repo>
import re, sys, pathlib
r = pathlib.Path(sys.argv[1]); wo = {}
def cs(p): return [f for f in (r/p).rglob("*.cs") if not {"bin","obj"} & set(f.parts)]
for f in cs("src/EishockeyManager.Core"):
    t = f.read_text(encoding="utf-8-sig"); n = re.search(r"^namespace EishockeyManager\.Core\.(\w+);", t, re.M)
    if n:
        for m in re.finditer(r"^(?:public|internal)[a-z ]*? (?:class|struct|record struct|record|interface|enum) (\w+)", t, re.M): wo[m[1]] = n[1]
stellen = dateien = 0
for f in cs("src") + cs("tests"):
    b = f.read_bytes(); t = b.decode("utf-8")
    neu, k = re.subn(r"\bCore\.(" + "|".join(sorted(wo, key=len, reverse=True)) + r")\b(?!;)", lambda m: f"Core.{wo[m[1]]}.{m[1]}", t)
    if k: f.write_bytes(neu.encode("utf-8")); stellen += k; dateien += 1
print(f"{stellen} Stellen in {dateien} Dateien")
