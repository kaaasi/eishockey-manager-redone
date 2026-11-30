# Review PR #1091: Abschluss Runde 27 (Archiv, Kopf Runde 28)

Prüfer: Claude Sonnet 5.5, frische Sitzung ohne Mitarbeit am PR. Base `a9a40a6`, Head `b138104` (`git rev-parse pr1091` = Head,
Arbeitsbaum sauber). Nur Doku, `tools/pruefen.sh` entfällt (kein Build, keine Tests, keine Originaldaten).

## 1. Merge-Empfehlung

**Ja** für `b138104`. Kein P0–P2. Archiv wörtlich, Kopf Runde 28 vollständig, beide P3-Korrekturen richtig, GitHub-Angaben stimmen.

## 2. Befunde

Keine P0–P2. Zwei Hinweise (P3, kein Merge-Hindernis):

- **P3-1 (Hinweis):** Aus Review #1087 bleiben P3-2 (`abgleich-dosbox-22b.md` Z. 74, 84: „Aufstellung 0x426BC für alle 25 Plätze“)
  und P3-3 (Z. 102: „Listenwechsel im Modus 1 aus 25 Plätzen“) unverändert. Der PR nennt nur P3-1 als behoben, Behauptung stimmt.
  Beide gehören zu #1084/#1085 (Runde 28); beim Anlegen der Fixes mitnehmen. Beleg: `grep -n "0x426BC" docs/analyse/abgleich-dosbox-22b.md`.
- **P3-2 (Hinweis, nicht im Diff):** Die ältere Summentabelle `docs/analyse/restliste-v1.md` Z. 51–61 zeigt V 0 / D 26 / Summe 620;
  der generierte Block (Z. 196–206) V 3 / D 15. Der Kopf Runde 28 stützt sich richtig auf den generierten Block.

## 3. Geprüft

**Gegenbeispiel (Skript, `python3`):** Rundenabschnitt aus `git show a9a40a6:docs/arbeitspakete.md` (Z. „## Aktuelle Runde: Runde 27“
bis vor „### Zurückgestellt“, 228 Zeilen) gegen `docs/archiv/runde-27.md` ab Zeile 26 (nach 25 Zeilen Kopf): `difflib` zeigt genau einen
Unterschied, die Überschrift („(archiviert)“). Archiv = 25 + 228 = 253 Zeilen. **Bestätigt.**

**Weitere Prüfungen:**
- Abschnitte ab „### Zurückgestellt“ in `arbeitspakete.md`: gleich bis auf zwei Vormerkungen (DOSBox-Aufnahme, „Letzter Schritt“),
  beide inhaltlich richtig. Dateikopf bis „## Aktuelle“ unverändert.
- **GitHub:** PRs #1056–#1091 per `gh api`: alle genannten (#1056–#1090) geschlossen und gemergt, #1091 offen; Zahlen ohne PR sind
  Issues (#1063, #1066, #1075, #1078, #1081, #1084–#1086, #1088). Zuordnung Spur → PR → Review stimmt mit den Branchnamen/Titeln.
  Plan-Review #1057 „Nein für `e53d7dd`“ (`reviews/2026-11-27-plan-runde-27.md`) ✓, Nachprüfung #1058 „ja“ (Titel) ✓.
- Erwartet offen bestätigt: #1081, #1084, #1085, #1086, #1088 offen. #936 offen (Abschlussprüfung folgt).
- **Referenz-PRs:** #43 gemergt 29.11. (FILE92, FILE92A, FILE93) ✓; #44 **offen** (FILE84, FILE84A, FILE84B, FILE85, Commit 30.11. 08:15 UTC)
  ✓ zu „aufgenommen 30.11.2026“. Das Archiv nennt #44 nicht als gemergt. Merge von #44 ist Sache des Nutzers.
- V 3 / D 15: generierter Block in `restliste-v1.md` ✓ (V 3, D 15, E 274, K 194, X 2).
- **P3 #1087:** A923 → A427 ✓: `archiv/analyse/abgleich-dosbox-22.md` enthält A427 und FILE75, `grep -c A923` dort 0; A923 steht als eigene E-Zeile in der CSV.
- **P3 #1090:** Satz in `dosbox-aufnahme.md` Sitzung 5 entspricht dem Vorschlag des Reviews („gleiche Satzwirkung … für Manager 0“); `grep "derselbe Zustand"` außerhalb der Reviews: kein Treffer mehr.
- Nicht geprüft: „Konto nach einem Jahr 119.200 DM“ (Zahl steht in keiner `docs/**/*.md`, Quelle vermutlich Aufnahme-README im Referenz-Repo; Annahme).

Akzeptierte `[APPROX]`: keine (kein Code).
