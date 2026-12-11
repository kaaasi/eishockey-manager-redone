# Review PR #1250: Abschluss Runde 30

Base `7c3b145`, Head `ad93440683985f2010777f7dd0c9bb5d8c12fc55` (geprüft als `git rev-parse pr1250`; Checkout sauber). Nur Doku
(6 Dateien, kein Code). Prüfung: nur Codelesen/Doku-Diff, kein Build und kein `tools/pruefen.sh` (kein Code im Diff,
Umgebung ohne SDK-Zugang); Originaldaten nicht geprüft.

## 1. Merge-Empfehlung

**Ja** für genau diesen Head. Keine P0–P2. Zwei P3 (Doku-Widerspruch zur neuen Regel, uneinheitliche Pixelsumme) können als
Nachtrag oder in Runde 31 erledigt werden.

## 2. Befunde

- **P3-1 – Alte Regel in `docs/vorlagen/dosbox-aufnahme.md:9`.** Der Satz „(AGENTS.md §3: ablegen nur Leitstelle und Nutzer per
  PR); gemergt wird vom Nutzer“ widerspricht der neuen Zeile in `AGENTS.md` §3 („lokale Sessions … legen selbst ab und mergen“)
  und zitiert §3 mit altem Wortlaut. Beleg: `grep -rn 'ablegen nur' docs AGENTS.md CLAUDE.md` liefert am Head genau diese Zeile
  (`docs/vorlagen/dosbox-aufnahme.md:9`) sowie `docs/vorlagen/spur-start.md:22` („… Nutzer oder lokale Sessions“, korrekt). Die
  Vorlage beschreibt eine geführte Aufnahme mit dem Nutzer; ob die lokale Ausnahme dort gelten soll, ist zu entscheiden –
  mindestens den Verweis auf §3 anpassen.
- **P3-2 – Pixelsumme uneinheitlich in `docs/analyse/dosbox-pixel.md`.** Zeile 84 nennt „160 853 → 58 895“ (stimmt mit Abschluss
  und Review #1246 überein), die Tabelle am Ende (Zeile 219) zeigt weiter `160863 … 58889`. Zeile 85 erklärt die Schwankung nur
  teilweise („Laden/Sichern, y 188–193“); die Tabellenzeile wird nicht als Stand des PR #1245-Berichts gekennzeichnet. Beleg:
  `grep -n '160 85\|160863\|58889' docs/analyse/dosbox-pixel.md`. Reines Lesbarkeitsproblem, Zahlen selbst belegt (siehe 3).
- **Bestätigt, nicht neu:** Offene Issues wie erwartet (siehe 3). Keine weiteren Funde.

## 3. Ausgeführte Prüfungen

| Prüfung | Befehl / Quelle | Ergebnis |
|---|---|---|
| (1) Archiv = Abschnitt Base | `git show 7c3b145:docs/arbeitspakete.md \| sed -n 11,340p` gegen `docs/archiv/runde-30.md` ab Zeile 5, `diff` | Unterschiede nur: Überschrift (in „(archiviert)“ umbenannt), eingefügte Blöcke Ergebnis/Abschluss/Entscheidungen/Erfahrungen (33 Zeilen), entfernt „Zurückgestellt“/„Vormerkungen“ (22 Zeilen, stehen unverändert in `arbeitspakete.md` Z. 23–50, Vormerkung `runde-22` und Runde 35 aktualisiert). Entspricht dem Kopftext des Archivs. |
| (1) PRs/Reviews | `gh api repos/…/pulls/<nr>` für #1181–#1246 (41 PRs der Ergebnisliste) | alle `merged=true`; Branchnamen passen zu den genannten Spuren; Referenz-Repo #49–#53 nicht geprüft (kein Zugriff nötig) |
| (1) Issues | `gh api repos/…/issues/<nr>` | offen: #1219, #1235–#1240, #1198, #1196, #1247, #1248, #1176, #1187, #1189, #1203, #1221, #1249; geschlossen: #1191, #1194, #1195, #1215–#1218 – deckt sich mit „Abschluss“ |
| (1) Zahlen | `docs/reviews/2026-12-11-pixel-darstellung.md` Z. 8/62 | 5 → 20 pixelgleich, 160 853 → 58 895 nachgerechnet im Review #1246; Marker A625 `[ORIGINAL]` nicht erneut geprüft |
| (2) Kopf Runde 31 | `docs/arbeitspakete.md` Z. 11–23 gegen `docs/analyse/openem-uebernahme.md` (Tabelle Wellen: B = P1, P3, P9-Ausbau; D = P8, P5; P2 braucht P1) und Kommentar #1181 | Inhalt R31 = Welle B, Ausblick R32 P2, R33 P8, R34 P5, R35 P7 stimmig; D1 = C, D2 = A, D4 = A, D5 = A, D6 wie in #1181 (D3 = B, D7 = D nur im Archiv genannt, kein Widerspruch) |
| (3) Neue Regeln | Diff `AGENTS.md`, `spur-start.md`, `anhang.md` F | `AGENTS.md` §3 und `spur-start.md` (Absatz „Lokale Sessions sind die Ausnahme …“) widerspruchsfrei; `anhang.md` F Namensregel deckt Spuren und lokale Sessions, passt zu `spur-start.md` Z. 34; offene Stelle nur P3-1 |

**Akzeptierte `[APPROX]`:** keine betroffen (kein Code).
**Annahmen (nicht geprüft):** Inhalte der Referenz-Repo-PRs #49–#53, Marker A625 im Original, Windows-Fensterprobe des Nutzers.
