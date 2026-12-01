# Review PR #1143 – Spur `einzelfixe` (Erstreview)

PR [#1143](https://github.com/kaaasi/eishockey-manager-redone/pull/1143) · Base `76f0407` · Head `d851caf2824d7d664e6b403551c87a9f44a67862` ·
Reviewer: Claude Code (Opus 5.5), geplanter Lauf, frische Sitzung ohne Implementierungskontext.

## 1. Merge-Empfehlung

**Ja** für genau `d851caf`. Alle vier Gegenbeispiele sind auf dem Head behoben und auf der Base rot (Probe und Regressionstest).
Die Annahme „Sieger links wie im Original“ ist am Originalbild belegt. Die Live-Seiten späterer Runden sind über
`WorldCupKnockoutScreen.Of` mitbehoben. Alle drei Läufe von `tools/pruefen.sh` sind grün. Es bleiben zwei P3 ohne Einfluss auf
die Freigabe (Plattformersatz im #1129-Test, vorbestehender 1-Pixel-Versatz am Saisonende).

## 2. Befunde

**P3 · R1143-1 · #1129-Test besteht auf Nicht-Linux ohne Prüfung.**
[SaveLoadScreenTests.cs Z. 74–75](https://github.com/kaaasi/eishockey-manager-redone/blob/d851caf2824d7d664e6b403551c87a9f44a67862/tests/EishockeyManager.UI.Tests/SaveLoadScreenTests.cs#L74-L75)
endet ohne Linux-sysfs mit `return`. Unter Windows/macOS ist der Test damit grün, ohne etwas geprüft zu haben. Das ist dasselbe
Muster, das `AGENTS.md` §5 für fehlende Originaldaten verbietet. Für CI und Arbeitsumgebung (beide Linux) reicht der Nachweis:
`mkdir` unter `/sys/kernel` scheitert auch für root mit EPERM, und der Test wird mit dem Base-Code rot (siehe 3.). Der Fix selbst ist
plattformneutral (`UnauthorizedAccessException` → `IOException` im selben `try`). Vorschlag: eigenes Attribut nach dem Muster von
`GameDataFact` (`Skip` außerhalb von Linux), damit der Lauf „übersprungen“ statt „bestanden“ meldet. Der Test prüft nur
`SaveFiles.WriteAtomic`. Den Dialogweg belegt die Probe unter 3. mit einem echten Benutzer ohne Schreibrecht.

**P3 · R1143-2 · Zwischenüberschriften und Titel am Saisonende um 1 Pixel versetzt (vorbestehend, nicht Teil von #1130).**
Abgleich `saison/06_saisonende.png` (Head) mit `original/spielstaende/bilder/file85_01.png` (Referenz-Repo `7a9dfd37`). Bei gleicher
Palette und Rahmen sowie „RUSSLAND“ (Farbe 1) ohne Versatz pixelgleich gilt Folgendes:
- Wettbewerbsnamen: Masken von Farbe 30 sind erst bei Versatz (+1|+1) gleich (1 von 931 Pixeln abweichend, ohne Versatz 1088).
- Ligaköpfe: bester Versatz (+1|+1), 144 Abweichungen, ohne Versatz 598.
- Titel „Saisonende“ (Farbe 7): bester Versatz (−1|+1), 200 Abweichungen, ohne Versatz 726.

Betroffen sind die Koordinaten in
[SeasonEndScreen.cs Z. 73, 90, 92, 107](https://github.com/kaaasi/eishockey-manager-redone/blob/d851caf2824d7d664e6b403551c87a9f44a67862/src/EishockeyManager.UI/Screens/SeasonEndScreen.cs#L73-L107).
Diese Koordinaten sind nicht als `[ORIGINAL]` belegt. Die Farbe 30 selbst stimmt: 931/931 bzw. 545/545 Pixel, Histogramm aus #1130
136/137. Gehört als P3 an `pruefung-karte` oder in den letzten Lauf der Runde. Probe:

```sh
python3 -I - "$ziel/saison/06_saisonende.png" "$REF/original/spielstaende/bilder/file85_01.png" <<'PY'
import sys; from PIL import Image; import numpy as np
a,b=(np.array(Image.open(f)).astype(int) for f in sys.argv[1:])
for n,c,(x0,y0,x1,y1) in [('Namen',30,(4,40,316,64)),('Ligakoepfe',30,(4,130,316,146)),('Titel',7,(60,2,260,28)),('Russland',1,(4,66,80,76))]:
  m=a[y0:y1,x0:x1]==c
  print(n,m.sum(),min(((m!=(b[y0+dy:y1+dy,x0+dx:x1+dx]==c)).sum(),dx,dy) for dx in range(-2,3) for dy in range(-2,3)))
PY
```

Weitere Befunde: keine.

## 3. Ausgeführte Prüfungen

Checkout `git rev-parse HEAD` = `d851caf…`, `git status --porcelain` leer, SDK 10.0.402, Originaldaten aus `original/gamedata` des
Referenz-Repos (`7a9dfd37`). CI auf dem Head: `build` success.

| Lauf (`tools/pruefen.sh`, alle drei) | bestanden | fehlgeschlagen | übersprungen |
|---|---:|---:|---:|
| Mit Originaldaten (`EM_REQUIRE_GAMEDATA=1`) | 4218 | 0 | 0 |
| Ohne Originaldaten (`EM_SKIP_GAMEDATA=1`) | 2912 | 0 | 697 |
| Pflichtlauf ohne Daten (scheitert wie gewollt) | 2913 | 1305 | 0 |

**Gegenbeispiele erneut ausgeführt:**
- **AW-01 (#1135):** Probe aus `2026-12-01-abschluss-wettbewerbe.md`, erweitert auf die Saaten 1–20.
  - Zusätzlich nach jedem K.-o.-Termin `Of(wm)` geprüft, also den Stand, den die Live-Seite der nächsten Runde für abgeschlossene
    Zeilen zeigt. Dabei wurden Tore je Land und „Sieger links“ geprüft.
  - Head: **0/240 Zeilen falsch, 0 Zwischenstände falsch**, bei 3–10 Auswärtssiegen je Saat.
  - Base-Code: Saat 5 **6/12**, Saat 1 **9/12** falsch, 13 falsche Zwischenstände.
- **Live-Seiten:**
  [LivePageScreens.cs Z. 141–149](https://github.com/kaaasi/eishockey-manager-redone/blob/d851caf2824d7d664e6b403551c87a9f44a67862/src/EishockeyManager.UI/Screens/Live/LivePageScreens.cs#L141-L149)
  übernimmt `Of(wm)`. Sie ersetzt nur Zeilen, die in `day.Matches` laufen, mit Heim/Gast-Ausrichtung (`Score`, Z. 77–95).
  Abgeschlossene Zeilen kommen damit unverändert aus `Of`. Die laufende Runde ist noch unsortiert, also `match is null`.
- **Annahme „Sieger links“:** Originalbild `eisbaeren_f44/eisbaeren_f44_01330.png` (60. Minute).
  - Alle sechs abgeschlossenen Zeilen zeigen links den Sieger mit der größeren Torzahl: VF 4:3, 6:2, 4:3, 5:1; HF 4:2, 4:3.
  - HF2 steht als „RUSSLAND – ITALIEN 4:3“, obwohl Italien (Sieger VF3) nach DGROUP 0x12C auf Platz 11 vor Russland (Platz 12) steht.
    Das Original sortiert also Land *und* Tore um, so wie es der Fix anzeigt.
  - Laufende Spiele (Endspiel 1:2, Spiel um 5. Platz 2:5) stehen noch in Heim-Gast-Ordnung, wie auf der Live-Seite des Remakes.
- **P2-2 (#1129):** Probe aus `2026-12-01-abschluss-laden-speichern.md` (`ScreenDriver`, „Sichern“, `PROBE`, Enter). Ausgeführt als
  Benutzer 65534 (`setpriv --reuid=65534 …`) mit Profilordner `chmod 555`, zusätzlich als root mit `/sys/kernel/Spielstaende`.
  - Head: `MessageOpen=True`, Bildschirm bleibt `SaveLoadScreen`, keine Datei angelegt.
  - Base-Code: `UnauthorizedAccessException: Access to the path '…/profil/Spielstaende' is denied.`
- **FIN-01 (#1136):** `rg '\.Book\.Add\(' src` trifft nur `GameState.Manager.cs:76`.
  - `Stocks_SellWithFeeAndWholePercentRemainder` ist grün: Konto +296, Buch −44.
  - Rechnung: `Money += cost` (neutral) plus `Book(revenue − cost)` ergibt `Money += revenue`, der Betrag ist gleich.
- **#1130 Teil 2:** Histogramm-Befehl aus `2026-12-01-abschluss-bedienung.md`, Ausschnitt (20,46)–(63,54):
  - Head `saison/06_saisonende.png`: Farbe 7 = 0, Farbe 30 = 136.
  - `file85_01.png`: Farbe 7 = 0, Farbe 30 = 137.
  - Die Differenz ist der Versatz aus R1143-2.

**Bildschirmfotos (Abnahme, von der Spur nicht geliefert):** `dotnet run -c Release --project src/EishockeyManager.Tools -- screens
gamedata "$ziel" wm` bzw. `… saison`.
- `wm/04_endrunde.png`: alle zwölf Zeilen Sieger links mit größerer Torzahl. Das HF „RUSSLAND – FINNLAND 5:2“ ist umsortiert
  (Russland Sieger VF4, Platz 12).
- `saison/06_saisonende.png`: Farben wie `file85_01`. Lage siehe R1143-2, die Inhalte sind zufallsbedingt verschieden.
- Die Bilder bleiben außerhalb des Repos.

**Gegenproben (Rückmutation, temporärer Worktree):** Den Quellcode von `src/` auf Base `76f0407` zurückgesetzt. Bei
`SeasonEndScreen` nur die Verwendungen von `SubheadingColor` auf `HeadingColor` gesetzt, sonst kompiliert der Test nicht.
- Rot: `Rows_ShowGoalsOfTheCountryOnTheSameSide` (Saaten 5, 1, 2), `WriteAtomic_MissingWritePermissionForDirectory_ThrowsIOException`,
  `Subheadings_UseColor30`, `FinanceBook_IsOnlyWrittenThroughGameStateBook`.
- Mutation `Money += revenue` neben `Book(…)` (Doppelbuchung): `Stocks_SellWithFeeAndWholePercentRemainder` wird rot.
- Danach Worktree wieder sauber auf `d851caf`.

**Erwartet offen bestätigt** (`gh api …/issues/<nr>`, alle `open`):
- #1130: Teil 1 an `pruefung-karte`. Der PR schließt das Issue nicht und nennt es nur als „Teil 2 von“.
- #1100, #1120, #1121, #1127, #1128, #1134.

**Hängeschutz/Endlosschleifen:** Die neuen Tests haben Abbruchzähler (`i < 500` bzw. `guard < 20000`).

**Akzeptierte `[APPROX]`:** keine neuen.
**Annahmen:**
- `file85_01.png` ist eine exakte Bildschirmkopie, belegt durch die identische Palette und den pixelgleichen Rahmen.
- Der WM-Vergleich stützt sich auf ein Videobild (eisbaeren_f44). Er belegt Zuordnung und Reihenfolge, nicht die Pixellage.
