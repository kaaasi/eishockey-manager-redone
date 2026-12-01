# Review PR #1137 – Abschluss Runde 28: Archiv, Kopf Runde 29

Geprüft: Base `feb2fdd`, Head `d71426f` (`git rev-parse HEAD` = Head, `git status --porcelain` leer). Nur Doku, kein Build,
kein `tools/pruefen.sh` (Auftrag: kein Build nötig). Reviewer: Claude Sonnet 5.5, frische Sitzung ohne Mitarbeit am PR.

## 1. Merge-Empfehlung

**Ja für `d71426f`.** Der Archivabschnitt ist wörtlich der Rundenabschnitt der Base, Ergebnis und Abschluss stimmen mit den
PRs und Reviews überein, der Kopf Runde 29 enthält alle offenen Befunde. Nur ein P3 (Links im Archiv, bekannte Konvention).

## 2. Befunde

- **P3 · Relative Links in `docs/archiv/runde-28.md` Z. 27–28** (`archiv/runde-27.md`, `analyse/restliste-v1.md`) sind von
  `docs/archiv/` aus gesehen tot. Der Kopf der Datei sagt „Relative Links beziehen sich auf `docs/`“; `runde-27.md` hat dieselbe
  Konvention (4 Links `](analyse/…)`). Beleg: Linkprüfung mit Python (`os.path.exists` relativ zum Dateiordner): genau diese
  zwei Ziele fehlen, beide Dateien existieren unter `docs/`. Kein Blocker, kein Fix nötig, solange die Konvention gilt.

## 3. Ausgeführte Prüfungen

| Prüfung | Befehl / Vorgehen | Ergebnis |
|---|---|---|
| Diff | `git diff --stat feb2fdd d71426f` | 2 Dateien: `arbeitspakete.md` (−162/+14), neu `archiv/runde-28.md` (+181) |
| Archiv wörtlich | Python `difflib`: Base-`arbeitspakete.md` ab „## Aktuelle Runde: Runde 28“ bis vor „### Zurückgestellt“ gegen Archivabschnitt ab „## Aktuelle Runde (archiviert)“ | 157 = 157 Zeilen, **kein Unterschied** (nur die Überschrift ist geändert) |
| Zurückgestellt/Vormerkungen | Diff der Base gegen Head | bleiben in `arbeitspakete.md`; geändert nur zwei Zeilen (Abschluss-/Aufräumen-Satz, R28-D3-Verweis), inhaltlich passend |
| PRs der Runde | `gh api …/pulls/<nr>` | #1093–#1098, #1104, #1107, #1109, #1110, #1112–#1117, #1119, #1122 gemergt, Branchnamen passen zu den Spuren; #1099, #1101–#1103, #1118 sind geschlossene Issues, wie im Archiv genannt |
| Merge-Empfehlungen der Prüfteile | Kopf der Dateien `reviews/2026-12-01-abschluss-*.md`, Merge-Commits auf `main` | Laden/Speichern #1125 Nein, Tag/Saison #1123 Nein, Finanzen #1131 Ja, Wettbewerbe #1132 Nein, Kader/Transfer #1133 Nein, Live #1126 Ja, Bedienung #1124 Ja – **stimmt** (Kader/Laden/Tag: „Nein“ im Dateikopf; Zuordnung PR↔Teil über die Merge-Commits) |
| Befunde ↔ Kopf Runde 29 | Befundüberschriften der sieben Teile gegen Issues | P2: #1127 (Tag/Saison), #1128 und #1129 (Laden/Speichern), #1134 (Kader), #1135 (Wettbewerbe AW-01), #1120; P3: #1130 (Bedienung), #1136 (Finanzen FIN-01), #1100, #1121. Live: keine Befunde. **Vollständig**, keine fehlende ID |
| Issues offen | `gh api …/issues/<nr>` | #1100, #1120, #1121, #1127, #1128, #1129, #1130, #1134, #1135, #1136 alle `open`, Rang (P2/P3) wie im Kopf |
| Checkliste-P3 | Fixlauf #1122 | P2-1 (#1121) offen als erwartet; P3-1 deckt #1120 |
| Links | Python-Linkprüfung beider Dateien | `arbeitspakete.md` ohne tote Links; Archiv siehe P3; Ziele `analyse/abweichungen-v1-stand-r28.md`, `analyse/abschluss-checkliste.md`, `vorlagen/leitstelle-start.md`, `archiv/runde-27.md` vorhanden |

**Erwartet offen, bestätigt:** #1100, #1120, #1121, #1127, #1128, #1129, #1130, #1134, #1135, #1136 (Runde 29); D „offen nach
v1.0“ (R28-D3 = B) steht in den Vormerkungen und in `restliste-v1.md`.

**Hinweis (kein Befund):** Das Archiv vermerkt R28-E3 (#1121) als zurückgezogen, der Kopf Runde 29 führt #1121 weiter als P3 (nur
Doku veraltet) – das ist konsistent.

**Akzeptierte `[APPROX]`:** keine berührt (nur Doku). **Annahmen:** Inhalt der Review-Urteile der PRs #1094–#1117 nur über Titel und
Merge-Status geprüft, nicht neu bewertet; Restliste V = 0 aus dem Archivtext und Bericht `pruefung-karte` übernommen, nicht neu
gerechnet. Kein Build, keine Tests (nicht verlangt).
