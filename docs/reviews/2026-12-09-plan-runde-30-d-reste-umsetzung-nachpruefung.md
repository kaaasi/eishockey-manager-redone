# Nachprüfung PR #1224 – Plan Runde 30, Nachtrag 5 `d-reste-umsetzung`

Base `fd98dcc` · Head `36051efd8d96099928893b2d7a52ed10ebcbcba0` (geprüft: `git rev-parse HEAD` gleich, `git status --porcelain` leer) ·
Reviewer: Claude Code (Sonnet 5.5), frische Sitzung · Nachprüfung von `2026-12-09-plan-runde-30-d-reste-umsetzung.md` (PR #1225),
Delta `ae534b7..36051ef` = nur `docs/arbeitspakete.md`. Nur Codelesen; kein Code im Diff, Build und `pruefen.sh` entfallen.

## 1. Merge-Empfehlung

**Ja** für diesen Head (`review-ja`): alle fünf Befunde aus dem Erstreview sind behoben, keine neuen. Nur Doku.

## 2. Befunde (Gegenbeispiele erneut geprüft)

- **P2 Dateigrenzen – behoben.** „Dateien“ nennt `Core/OriginalImport.cs` ohne Einschränkung auf A625 und
  `Core/OriginalExport.Squads.cs`; Teil 1 sagt „HOK-Import und -Export übernehmen den 30. Kaderplatz“; Abnahme: „HOK-Rundreise mit
  30er-Kader“. Alle genannten Pfade existieren (`ls`).
- **P2 `bildschirme.md` – behoben.** In Teil 3 und in „Dateien“ genannt; Zeile 46 („Rechtsklick aufs Namensfeld = entfernen“)
  ist die zu ändernde Stelle.
- **P3 Teil Marker – behoben.** Jetzt Teil 2, nur A625 (`OriginalImport.cs:648` `[APPROX]` ohne ID, im Code bestätigt); A1050/A629
  „nichts zu tun“; A706 in Teil 1 mitumgestellt; E-Einträge nur bei bestehendem Marker.
- **P3 Abgrenzung Grün – behoben.** Teil 4: „Grün für Guthaben nicht umsetzen (nicht belegt)“, Palettenindex aus Bild bzw.
  em.exe 0x5811F ff.
- **P3 Ablauf – behoben.** Branch `paket/d-reste-umsetzung`, ein PR; Lauf 1 Teile 1+2, Fortsetzung 1 Teile 3–5 (≤ 3 Fortsetzungen);
  Kurzaufruf nach `spur-start.md` mit Zugriffsabsatz.

## 3. Geprüft

- Erwartet offen bestätigt: `docs/analyse/dosbox-d-reste.md` fehlt auf diesem Head; PR #1213 steht `open`.
- Spurtabelle (Zeile 69) und Abschnitt konsistent; keine neuen `[APPROX]`; keine Befehle außer `git diff`, `ls`, `grep`, `gh api`
  (Lesen).
- Nicht geprüft: Tests und Originaldaten (nur Doku, nicht erforderlich).
