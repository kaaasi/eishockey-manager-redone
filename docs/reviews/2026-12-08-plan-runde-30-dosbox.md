# Review Plan Runde 30 Nachtrag 3 (PR #1207)
- **Reviewer:** Claude Code (Sonnet 5.5, geplanter Lauf), frische Sitzung ohne Mitarbeit am PR.
- **Geprüft:** Base `4442179`, Head `85600f73ca9619ddff52479c7d14a791bba1c807` (`git rev-parse HEAD` gleich, `git status --porcelain` leer).
- **Umfang:** nur Doku (`git diff --stat 4442179 HEAD`: `docs/arbeitspakete.md`, +42). Kein Build, kein `tools/pruefen.sh`, kein Testnachweis.

## 1. Merge-Empfehlung

**Ja** für Head `85600f7`, mit Nachträgen im Merge-Kommentar. Beide Spuren haben Ziel, Dateien, Abnahme, Modell und Status
(`zusammenarbeit.md` §2); die Handbuch-IDs stimmen. Kein P0/P1; ein P2 (Dateigrenze `tools/dosbox/`) ist als Satz im Plan zu klären.

## 2. Befunde

- **ID-Abgleich (ohne Befund außer P3-1):** Die acht D aus `restliste-v1.md` Z. 185–186 (A095, A128, A131, A132, A625, A629, A630,
  A706) stehen vollständig im Plan. Handbuch 1.3 (`handbuch-abgleich.md` Z. 43–48): H-A9, H-A15, H-B15/H-D18, H-C1, H-D17 und die
  optionalen H-A4/H-A13/H-A18 stimmen mit Tabelle und Zusatz „nur wenn ohne Zusatzaufwand“.
- **P2-1 – Dateigrenze `tools/dosbox/` gegen `dosbox-belege` (#1206, noch offen).** #1206 ändert `EmDosBox.psm1`, `README.md`,
  `ablauf.ps1`, `ablaeufe/*` (`gh api …/pulls/1206/files`). `dosbox-d-reste` nennt dieselbe Ablage („Ablaufdateien, ggf. Erweiterungen“) und
  setzt `tools/dosbox/ablauf.ps1` voraus, das auf `main` fehlt (`ls tools/dosbox` → nur `EmDosBox.psm1`, `README.md`, `pflichtprobe.ps1`).
  Die Tabelle gibt `dosbox-d-reste` nur „Nachtrag 3“, nicht „nach `dosbox-belege`“. Fix: Reihenfolge eintragen
  (`dosbox-belege` → `dosbox-d-reste` → `dosbox-pixel`), eigene Unterordner `tools/dosbox/ablaeufe/` neu benennen.
- **Dateigrenze zu `statistik-tabelle`:** dessen Dateien (`UI/Screens/Statistics/`, Seitenfolge nach Spieltag, `GameOptions.cs`) sind
  zu beiden Spuren disjunkt. Inhaltlich überlappt `dosbox-pixel` Teil 2 („Spieltag mit Ergebnissen und Tabelle“): erst nach dessen
  Merge vergleichen, sonst melden die Bilder die dort behobenen Abweichungen (#1194/#1195) erneut. Als Startbedingung eintragen.
- **P3-1 – A1050 steht nicht in der D-Liste.** Plan führt A1050 unter „offen nach v1.0“; `restliste-v1.md` Z. 185 nennt acht D ohne
  A1050, die CSV führt A1050 als Klasse X (Spalte Verdacht: „offen nach v1.0 (D)“); ebenso A629 (X, „Export-Teil erledigt“) und
  A128/A131/A132/A630 (E). Der Plan sagt zwar „Vorschlag Klasse (X/V/K/E)“, nennt aber nicht, dass die Klassen schon differieren.
  Ein Satz „Klasse laut CSV, Abweichung zur Restliste im Bericht vermerken“ genügt.
- **P3-2 – Referenz-Repo selbst mergen widerspricht `AGENTS.md` §3** („ablegen nur Leitstelle und Nutzer per PR“). Der Plan
  stützt sich auf die Entscheidung des Nutzers (08.12.); `AGENTS.md`/`CLAUDE.md` nennen die Ausnahme nicht. Ausnahme dort oder im PR
  vermerken, auf Spur und Branch `daten/dosbox-*` begrenzt.
- **P3-3 – Pixelabgleich Teil 2 machbar, aber Lücken.** Vorhanden: `emtool hok import` (`Program.cs` Z. 12/53), `emtool screens`,
  Szenario `hok-import` (`Scenarios/HokImportAblauf.cs`, Laden-Dialog), `Palette.DacToRgb` (6 Bit, `Formats/Palette.cs:30`).
  Fehlt (`git ls-tree -r origin/main tools docs/analyse | grep -iE "pixel|vergleich"` → leer): Vergleichsskript, Zuordnung
  DOSBox-Bild ↔ Szenario (nur Namensliste im Plan). Zufallsabhängige Bilder (Spieltagsergebnisse, Saisonende) sind aus einem Stand nicht
  pixelgleich herstellbar, wenn das Original würfelt; Plan sollte „Stand nach dem Spieltag aus dem Original speichern und
  importieren“ statt „Remake spielt nach“ festlegen und Zufallsfelder als „nicht vergleichbar“ führen. Pixelmaß und Toleranz
  (Videoverschiebung entfällt) im Bericht festhalten.
- **P3-4 – Abnahme nicht review-prüfbar.** Laufbelege und Bilder liegen nur lokal bzw. im Referenz-Repo. Wie bei `dosbox-belege`:
  Reviewer prüft Vollständigkeit der Berichte, Issues (Label `dosbox` existiert) und Regel 2.1 (keine Bilder im PR); im Plan sagen.
  Teil 2 `dosbox-pixel` neu mit Mehrsaisonprobe „nicht erforderlich“ vermerken (kein Saisonwechsel/Geld).

## 3. Ausgeführte Prüfungen

- `git diff 4442179 HEAD` vollständig gelesen; `gh api …/pulls/1206/files`, `…/labels`; `grep`-Proben wie oben auf
  `restliste-v1.md`, `restliste-v1-klassen.csv`, `handbuch-abgleich.md`.
- `tools/pruefen.sh` und Build nicht ausgeführt (nur Doku). Keine `[APPROX]` betroffen.
- Nicht geprüft: em.exe-Adressen, ob das Original die Stände wirklich herstellen lässt (Annahme der Spur); Erwartet offen: Umsetzung
  belegter Abweichungen erst nach Nutzerentscheidung – bestätigt.
