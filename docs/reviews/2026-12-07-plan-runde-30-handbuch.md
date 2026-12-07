# Review PR #1188 – Plan Runde 30, Spur `handbuch`

Base `bdc14de`, Head `03657bbe4dab8e6a4d5cf78d548bc77779c0d3e2`. Nur Codelesen und GitHub-API; nur Doku, Build und `tools/pruefen.sh` entfallen.

## 1. Merge-Empfehlung

**Ja** für diesen Head. Der Diff ändert nur `docs/arbeitspakete.md` (eine Tabellenzeile, ein Spurabschnitt). Die Spur ist übernahmefähig, die Quellen liegen vor, Regel 2.1 wird eingehalten. Offene Punkte sind P3.

## 2. Befunde

- **P3 – Label `handbuch` fehlt im Code-Repo.** Teil 3 verlangt „Je belegte Abweichung ein Issue (Label `handbuch`)“.
  `gh api repos/kaaasi/eishockey-manager-redone/labels` listet das Label nicht (vorhanden u. a. `befund`, `documentation`, `nach-v1.0`).
  Folge: Die Spur muss es anlegen oder auf `befund` ausweichen. Vorschlag: Label vor Spurstart anlegen oder im Abschnitt ändern.
- **P3 – Branch und Base-SHA stehen nicht im Abschnitt.** Sie ergeben sich aus der Planregel (`arbeitspakete.md` Zeile 39: Base = aktueller `main`
  beim Start, Branch `paket/<spur>`), also `paket/handbuch`. Das genügt für §2. Eine ausdrückliche Zeile wäre klarer.
- **P3 – Stichprobe gegen das PDF setzt Leserechte auf das Referenz-Repo voraus.** Der Abschnitt nennt das nicht. Für den Reviewer
  und den Spurstart (`add_repo` auf das Referenz-Repo) reicht der Hinweis in `CLAUDE.md`.

Kein P0–P2.

## 3. Geprüft

**Übernahmefähigkeit nach `zusammenarbeit.md` §2:**

| Kriterium | Stand |
|---|---|
| Ziel | Teile 1–3 und Anlass benannt |
| Abnahme | Dateien mit Fundstelle, Stichprobe von fünf Aussagen, keine wörtlichen Abschnitte. Ein Regressionstest entfällt, weil es nur Doku ist. |
| Dateien | `docs/analyse/handbuch-abgleich.md` (neu), keine Code- oder Teständerung |
| Modell | Opus 5.5, Review Sonnet 5.5 (Tabelle) |
| Abhängigkeiten | Unabhängig von `dosbox-probe` und `kommentare` |
| Testanforderung | `--schnell` entfällt (nur Doku) |
| Stand | „Go Nutzer 07.12.2026“. Draft-PR und Bearbeiter entstehen beim Spurstart. |

**Regel 2.1:** Der Abschnitt „Urheberrecht“ erlaubt das Handbuch nur sinngemäß mit Seitenangabe und Wendungen unter 15 Wörtern. Abschnitte, Tabellen und Bilder sind ausgeschlossen. Das passt zu AGENTS.md §2 Nr. 1 und `arbeitspakete.md` Zeile 46. Der Bericht liegt im Code-Repo, das PDF bleibt im Referenz-Repo.

**Quellen im Referenz-Repo (`kaaasi/eishockey-manager-referenz`):**
- `git ls-remote https://github.com/kaaasi/eishockey-manager-referenz main` → `2bd8325b…`
- `gh api repos/kaaasi/eishockey-manager-referenz/contents/original/handbuch?ref=main` → `eishockey-manager-handbuch.pdf` (5.079.713 Bytes), `handbuch-ocr.txt` (78.097 Bytes)
- Referenz-PR #49 ist gemergt (`merged: true`).
- Nicht geprüft: Seitenzahl (60) und Inhalt des PDFs.

**Verweise:** `docs/analyse/restliste-v1.md` und das Ausblick-Raster (R30-D5 = A) existieren.
**`[APPROX]`:** keine. **Nicht ausgeführt:** Build, `tools/pruefen.sh`, Originaldaten-Läufe.
