# Nachprüfung PR #1213 – Spur `dosbox-d-reste`

Nachprüfung von `docs/reviews/2026-12-09-dosbox-d-reste.md` (PR #1222). Bisher geprüfter Head `545fddab…`, neuer Head
`0ed392c3b9fed11b846d9074c233276c310eb6ff`, Base `fd98dcc` (nach Rebase; Delta inhaltlich gegen den alten Head verglichen).
Checkout des Heads, `git status --porcelain` leer, SDK 10.0.402, Linux. Reviewer: Claude (Sonnet 5.5), geplanter Lauf, nicht an
#1213 beteiligt.

## 1. Merge-Empfehlung

**Ja – für genau diesen Head.** P1 und P3 (BOM) sind behoben, die fehlenden Ausgangsstände stehen im Bericht, sonst ändert sich
nichts Inhaltliches. Einschränkung: Das Skript wurde hier nicht ausgeführt (kein Windows); die Prüfung des `param`-Blocks ist
Codelesen.

## 2. Befunde

Keine neuen. Gegenbeispiele erneut geprüft:

- **P1 behoben.** `git show 0ed392c:tools/dosbox/ablauf.ps1 | grep -n SaveGame` → Z. 18 `[string]$SaveGame = '',` im
  `param`-Block; Verwendungen Z. 36, 37, 151, 156 binden daran. Default `''` passt zu `-OhneLaden` (Z. 36 wirft sonst
  „-SaveGame fehlt“). Ausführung unter PowerShell nicht möglich → nicht belegt, nur Quelltext.
- **P3 BOM behoben.** `git show 0ed392c:tools/dosbox/ablauf.ps1 | head -c3 | od -An -tx1` → `ef bb bf`.
- **P3 Ausgangsstände behoben.** Bericht `docs/analyse/dosbox-d-reste.md`: A1050/A128/A131/A132/A630 nennen `A706.HOK` →
  `A706N.HOK`, A629 verweist auf denselben Lauf (`emtool abgleich A706 A706N`), A095 und H-A15 „keiner, kein eigener Lauf“. Die
  Aussage „im Rahmen der Zufallsprüfung“ ist ehrlich als zahlenlos vermerkt (Klasse E bleibt Wertung des Nutzers).

**Delta ohne Rebase-Effekt** (`git diff 545fddab 0ed392c` auf den Dateien des PR): `ablauf.ps1` +3/−1 (BOM, `$SaveGame`),
Bericht +10/−1, `arbeitspakete.md` nur Status-Zeilen anderer Spuren aus dem Rebase. `git diff origin/main...HEAD --name-only`
→ genau 7 Dateien, wie zuvor; keine Originaldateien, Bilder oder Spielstände.

## 3. Erwartet offen, bestätigt

- A095 nicht herstellbar; H-A4/H-A13/H-A18 nicht bearbeitet (Bericht, Übergabe).
- Hinweis `..\` in `$Name` bei `sichern` unverändert (Ablaufdateien vom Nutzer gewählt) – nur Hinweis.
- Skriptläufe nur auf Windows; Belege im Übergabekommentar: 4291/12/1 (die 12 bekannten Fehler aus #1191). Hier nicht nachgestellt.

## 4. Ausgeführte Prüfungen

`tools/claude/setup-workspace.sh`, `tools/pruefen.sh --schnell` (Build, Kommentarprüfung ok) → Ergebnis „bestanden“.

| Lauf | bestanden | fehlgeschlagen | übersprungen |
|---|---:|---:|---:|
| Mit Originaldaten | – | – | – (nicht vorhanden) |
| Ohne Originaldaten (`EM_SKIP_GAMEDATA=1`) | 2965 | 0 | 725 |

Kein C#-Code im Diff. Keine neuen `[APPROX]`.
