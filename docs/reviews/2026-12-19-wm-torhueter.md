# Review PR #1334 und #1336 – `wm-torhueter` (WM-Lauf ohne Torhüterwerte)

Erstreview, Claude Code (Sonnet 5.5), frische Sitzung ohne Implementierungskontext, geplanter Lauf 19.12.2026.
PR A #1334 (Beleg, Doku): Base `e6f262e7d9085adb81b63b9c8bfeb8c942f59549`, Head `fdc2090aa725f4f62efddeb989e272e0cf097227`.
PR B #1336 (Fix): Base `e6f262e7d9085adb81b63b9c8bfeb8c942f59549`, Head `585e926466f1178e659b8a379fc533ca9c7b216e`
(Checkout von B: `git rev-parse HEAD` = Head, `git status --porcelain` leer; Zugriff auf das Referenz-Repo war vorhanden).
Entscheidung des Nutzers: R32-E6 = C (erst belegen), danach 19.12.2026 Fix ja.

## 1. Merge-Empfehlung

- **#1334: Ja** für Head `fdc2090`. Der Bericht stimmt mit den Daten aus kaaasi/eishockey-manager-referenz#61 überein (Teil 3);
  die Disassembly-Stellen habe ich an den Bytes nachgelesen. Einzige Änderung: neue Datei `docs/analyse/wm-torhueter.md`.
- **#1336: Ja** für Head `585e926`, **nach #1334** (der Fix-PR ändert `docs/analyse/spiel-zuege.md` und verweist auf
  `wm-torhueter.md`, das erst #1334 anlegt; Reihenfolge ist keine Code-, nur eine Dokuabhängigkeit). Der Fix bucht im WM-Lauf
  keine Torhüterminuten und Gegentore mehr, Spiele und übrige Zähler bleiben; die drei geänderten Fremdtests ändern genau diese
  Erwartung und werden bei Rückschaltung rot; kein echter Fehler wird verdeckt. Offen bleibt nur der erwartete Belegumfang (P3).

## 2. Befunde

Kein P0–P2. Zwei P3, beide erwartet bzw. Annahme, keine Änderung nötig.

- **P3 (erwartet offen, bestätigt)** Beleg = ein Gruppenspiel (WM Gruppe 1, Tag 1, 60 Minuten, keine Verlängerung). Verlängerung,
  Endrunde und Torhüterwechsel im Spiel sind nicht als Spielstand belegt. Die Disassembly deckt sie: WM-Lauf ruft 0x36B5D mit
  Ligamaske 0 (Datei 0x30F58–0x30F65 Gruppe, 0x3101C–0x3102B Endrunde); `0x874D` (Minuten) nur im Ligateil (Datei 0x37F8B);
  `0xA3F7` (Gegentore) nur bei `[0xD0C2]` = 7 (Datei 0xA3FD). Bytes an 0xA3F0 gelesen (`cmp byte [0xd0c2],0x7` an 0xA3FD, `jnz`
  über den Zähler); bei 0x30F58 folgen vor dem Fernaufruf `push 3`, `push 0`, `push 0`, `push 8`, `push 0` (Parameter nicht einzeln gedeutet). Vorbehalt wie im Review `2026-12-16-hok-tore.md`: Bytesuche
  deckt andere Adressierungsformen nicht ab; der Spielstand bestätigt aber das Ergebnis am real gespielten Fall.
- **P3 (Annahme)** Der Bericht liest Satz 5 `+0x03` beim Torhüter als „Gegentore“. `PlayerDataWindow.cs:83` nennt für Torhüter dasselbe (Gegentore nur durch 0xA3F7 in `+0x03`). Beleg selbst unabhängig davon: weder `+0x03`
  noch Pool `+0x1B`/`+0x1F` des Torhüters ändern sich trotz 6 Gegentoren und 60 Minuten.

Werkzeug-Befund DOSBox-Start (Abschnitt im Bericht): gehört zu #1335, hier nicht bewertet. Der Bericht schlägt dort nur einen
Werkzeug-PR vor und ändert nichts an `tools/`.

## 3. Ausgeführte Prüfungen

**Gegenbeispiel 1 – HOK-Diff FILE18 → TAG01** (`dotnet run -c Release --project src/EishockeyManager.Tools -- hok diff
~/referenz/original/spielstaende/FILE18.HOK ~/referenz/original/spielstaende/verlauf/wm-torhueter/TAG01.HOK`, 755 Zeilen):
- TAG01 SHA-256 `2876446b…9751` wie im Bericht. Mein Diff gleicht dem abgelegten `diff-file18-tag01.txt` Zeile für Zeile
  (Unterschied nur Kodierung von Pfeil, Gedankenstrich und Anführungszeichen; 0 Wertunterschiede).
- Satz 5 Platz 0–2 (Torhüter, Pool 17/11/3): `+0x03` ohne Zeile, `+0x22` ohne Zeile; Platz 0 `+0x08` 0 → 1, `+0x20–0x21` 0 → 1,
  `+0x1A` 00 → 80, `+0x02` 00 → 01. Pool 3/11/17: nur `+0x19` 0 → 1, keine Zeile an `+0x1B`/`+0x1F`.
- Feldspieler Satz 5 Platz 13–17: `+0x03` und `+0x22–0x23` je 0 → 1 (fünf Tore, Tabellensatz 54 Tore 5 / Gegentore 6 / Spiele 1 /
  Niederlagen 1 = Deutschland, 5:6). Ein Vereinsplatz (Satz 0–4) mit Zeile an `+0x03`/`+0x22`: keiner.
- Bilder im Bericht (`vor_spieler_01`, `nach_spieler_01`, `vor_wm_01`, `nach_wm_01`, `tag01_aufstellung_01`, `tag_01`) liegen im
  Referenz-Repo; Dauer 168,7 s laut `protokoll.txt` (Bericht: 169 s). Bilder nicht ausgewertet (nicht nötig für den Beleg).

**Gegenbeispiel 2 – Rückschaltprobe** (Fix in temporärer Kopie am Head von #1336 zurückgenommen: Torhüterbuchung in
`CreditWorldCupSquad` wieder eingefügt; danach `git checkout -- .`):
- `dotnet test tests/EishockeyManager.Core.Tests --filter "NationalCountersTests|NationalMutationProbeTests"` →
  `WorldCup_CreditsTheNationalLineupWithoutGoalieCounters` **rot** (1 von 6), übrige grün.
- `EM_REQUIRE_GAMEDATA=1 dotnet test tests/EishockeyManager.UI.Tests --filter AufstellungS07NationalTests` →
  `WorldCupMatch_GamesCountAtKickOffAndPlacement_NotAgainAtEnd` **rot** (`Assert.Equal`, Minuten weichen ab).
- Gegenprobe zum neuen Zeugen in S07: `ClampStrain` in `CreditWorldCupSquad` entfernt → `AufstellungS07NationalTests` rot
  (Erwartet 150, Ist 400) und `NationalMutationProbeTests.CreditWorldCupSquad_ClampsStrainOfAllSquadSlots` rot. Der neue
  Abrechnungsbeweis (Belastung der Reserve statt Torhüterminuten) beweist also, dass die Abrechnung am Spielende läuft.

**Besonders prüfen:**
1. **Bericht** `docs/analyse/wm-torhueter.md`: Tabelle (Satz 5 `+0x03`/`+0x08`, Pool `+0x1B`/`+0x1F`/`+0x19`), Feldspieler-Namen
   (Pool-Liste LEDLIN, SCHINKO, DRAISAITL, ZERWESZ, JOORIS für `+0x1B`; J.MEYER, SCHINKO, ZERWESZ, JOORIS, DEISENBERGER für
   `+0x1F`), Sperre 0x80, Tabellensatz 54 und Disassembly-Adressen stimmen mit `torhueter.txt`, `diff-file18-tag01.txt` und
   `em.exe` überein. Namen und Spielinhalt stehen nur im Referenz-Repo (Regel 2.1 eingehalten).
2. **`CreditWorldCupSquad`** (`MatchEngine.National.cs`): Torhüterblock entfernt, Parameter `against` mit entfernt; Spiele
   (`CountGame(Europe)`, nur bei `countGames`), Belastung (`ClampStrain`), Tore/Vorlagen/Strafen unverändert. Einziger weiterer
   Aufrufer `MatchEngine.Live.cs:557`: Einzeiler nur Folge der Signatur, begründet. Kommentar mit `[ORIGINAL]` und Fundstelle,
   ohne Prozesshistorie (`tools/kommentarpruefung.py` grün).
3. **Fremde Tests**, je Grund: `NationalCountersTests` (A412): Erwartung ≥ 60 Minuten widerspricht dem Beleg; neu: Torhüter-Summen
   vor/nach gleich, Spiel erreicht (`EuropeGames > 0`, Abbruchzähler 400) – Rückschaltprobe rot (s. o.). `NationalMutationProbeTests`:
   nur Signatur. `AufstellungS07NationalTests`: alte Behauptung „Minuten > vorher“ ersetzt durch Gleichheit plus Belastungsbeweis;
   beide Assertions wirken (Rückschaltprobe und Mutation rot). R15-E2 = C und R21-D2 = A: der Zufall der fremden Tests ändert sich
   nicht (keine Zufallszüge im entfernten Block); kein Test wurde gelockert, kein echter Fehler verdeckt.
4. **Nationalstatistik-Anzeige** nach dem Fix: Aufstellung des Nationalkaders (`NationalLineupScreen.cs:282`) zeigt beim Torhüter
   „-“ in der TO-Spalte wie im Original (`tag01_aufstellung_01`), SP wird gezählt. Die Spielerstatistik (`StatisticsPlayers.cs`)
   schützt Minuten 0 (`GoalsAgainstPerGameHundredths` → 0, Sortierung nur ab `GoalieSortMinutes`, Liste ab `GoalieListMinutes`);
   keine leeren oder negativen Werte. Die WM-Statistik zeigt die Länderübersicht, keine Torhüterwerte.

**`tools/pruefen.sh`** am Head von #1336 (alle drei Läufe, SDK 10.0.402, Originaldaten aus Referenz-Repo, Commit `585e926`):

| Lauf | bestanden | fehlgeschlagen | übersprungen |
|---|---:|---:|---:|
| Mit Originaldaten (`EM_REQUIRE_GAMEDATA=1`) | 4898 | 0 | 0 |
| Ohne Originaldaten (`EM_SKIP_GAMEDATA=1`) | 3060 | 0 | 848 |
| Pflichtlauf ohne Daten (scheitert wie gewollt) | 3061 | 1837 | 0 |

Build mit Warnungen als Fehler und Kommentarprüfung grün. #1334 ändert nur eine Markdown-Datei; kein eigener Lauf nötig.

**Akzeptierte `[APPROX]`:** unverändert das Spielerfeld Tore `+0x1B` (am Spieler nicht getrennt geführt, `CreditLineup`).
**Annahmen (nicht geprüft):** Verhalten bei Verlängerung und Endrunde stützt sich auf die Disassembly, nicht auf einen Spielstand;
`main` ist seit der Base weitergelaufen (`eabdc63`), ein Rebase-Konflikt wurde nicht geprüft (Leitstelle vor dem Merge).
