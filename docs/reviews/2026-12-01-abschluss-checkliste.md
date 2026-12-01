# Review PR #1119 – Abschlussprüfung Welle 3 (`abschluss-checkliste`)

Prüfer: Claude (Sonnet 5.5), unabhängige Sitzung, keine Mitarbeit am PR. Base `f6e3c6c`, Head `8bcb417576f607787d2b86fc2010392fa4f017d5`
(`git rev-parse HEAD` gleich Head, `git status --porcelain` leer). SDK 10.0.402, Originaldaten aus dem Referenz-Repo.
Datum 01.12.2026.

## 1. Merge-Empfehlung

**Ja** für genau diesen Head (mit Testnachweis, kein „nur Codelesen“). Der PR ändert nur Bericht, `tools/claude/linkpruefung.py` und
eine Statuszeile im eigenen Abschnitt von `docs/arbeitspakete.md` (`git diff --stat f6e3c6c HEAD`: 3 Dateien, +142/−1, kein Produktcode,
keine gemeinsame Datei). Alle Zahlen und Gegenbeispiele sind reproduzierbar. Ein P2 betrifft die Aussage zu Kriterium 5 (siehe 2); er
ändert das Ergebnis „Checkliste bis auf #1100, #1120, #1121 erfüllt“ nicht, sollte aber in #1121 bzw. im Bericht richtiggestellt werden.

## 2. Befunde

**P2-1 – Kriterium 5 / F068, F076: „fehlt im Remake“ ist veraltet.**
[Bericht Z. 16](https://github.com/kaaasi/eishockey-manager-redone/blob/8bcb417576f607787d2b86fc2010392fa4f017d5/docs/analyse/abschluss-checkliste.md?plain=1#L16)
nennt F068 (0x3183C) und F076 (0x35CBE) „fehlt im Remake, nur Anzeige“ und als „dokumentiert“. Beleg des Gegenteils:
- `grep -rn '0x35CBE' src/` → `UI/Screens/Live/LivePenaltyScreen.cs:11` (`[ORIGINAL] Hintergrund 0x35CBE …`) und `:34`;
  Klasse `LivePenaltyScreen` seit Commit `fac1ad5` („Penalty-Bildschirm (S04, F076)“), in `main` f6e3c6c enthalten.
- `grep -rn '0x3183C' src/` → `UI/Screens/Live/LivePageScreens.cs:11`, `Competitions/EuropeanCupScreen.cs:29`,
  `Competitions/PromotionRoundScreen.cs:97` (`[ORIGINAL] Laufende Stände … WM-Gruppen 0x3183C`), die Seiten zeigen Minute und Stand.
- `funktionskarte.py em.exe --csv`: beide Funktionen stehen auf Head mit Status **umgesetzt** (`Aufruf+Prolog+Stub`), Fundstellen
  „umgesetzt: …LivePenaltyScreen.cs“; „dokumentiert“ stammt nur aus Doku-Fundstellen (u. a. aus dem Bericht selbst).
- Die Zeilen F068/F076 in `docs/analyse/restliste-v1-klassen.csv` (Beleg „grep -rn … src/ 0 Treffer“) sind damit selbst veraltet.
Folge: Kriterium 5 ist vermutlich eher „erfüllt“ als „teilweise“; #1121 sollte statt der Funktionskarte die Klassenliste (F068/F076,
auch A1000 „Anzeige … gibt es noch nicht“) prüfen. Ob die Anzeige mit dem Video übereinstimmt, habe ich nicht gemessen.

**P3-1 – A667 als Klasse X fraglich.** Die Abweichung der Zeile nennt „nicht an einem Spielstand geprüft“, der Marker
`SeasonFlow.Zwangsabstieg.cs:205` sagt „Ohne DOSBox-Beleg“. Bei Klasse X (Marker veraltet) passt das nicht; Verdacht, ohne Beleg
einer Umstellung. Sollte in #1120 mitgeklärt werden, bevor der Marker auf `[ORIGINAL]` geht.

**P3-2 – Verschobene Zeilenangabe im Beleg A484.** Beleg „Warnung in UI/Screens/MainMenuScreen.cs:197“; die Warnung steht jetzt
bei `MainMenuScreen.cs:210–213` (`grep -n 'Bundestrainer mit zu kleinem Kader'`). Inhalt stimmt, nur die Zeile.

**P3-3 – Kleine Zahlenabweichungen im Bericht.** Kopfzeile nennt Commit `0a5b982` für die Läufe, der Head ist `8bcb417`
(Skript meldet `Commit: 8bcb417…`, Zahlen identisch). Linkprüfung auf dem Head: 399 statt 398 Dateien (der Bericht liegt jetzt dabei),
sonst gleich. Mehrsaisonprobe: mein Filter `MultiSeason|FourSeasons` ergibt 195 grüne Tests (Bericht 200 mit weiteren
Namensmustern); Aussage unverändert.

Keine P0/P1.

## 3. Ausgeführte Prüfungen

| Prüfung | Befehl | Ergebnis |
|---|---|---|
| Alle drei Läufe | `tools/pruefen.sh` (Head 8bcb417) | siehe Tabelle; Build Warnungen als Fehler grün, „Ergebnis: bestanden“ |
| Linkprüfung | `python3 tools/claude/linkpruefung.py [--anchors]` | 399 Dateien, 295 relative Links, 61 defekt, **alle** in `docs/archiv/`; 0 in aktiver Doku |
| Markerliste | `python3 tools/reverse-engineering/markerliste.py` (ohne `--write`) | V 0, D 8, E 275, K 199, X 4 (A613, A667, A707, A713), unklassifiziert 0; Arbeitsbaum unverändert |
| Funktionskarte | `funktionskarte.py em.exe --csv` | 340 umgesetzt, 3 genähert, 109 dokumentiert, 227 unbekannt (wie Bericht); F068/F076 siehe P2-1 |
| X-Marker | `sed -n <Zeile>p` an den vier Stellen | `[APPROX]` steht noch (Bestätigung von #1120) |
| Ablauf | `dotnet run --project src/EishockeyManager.Tools -- screens gamedata <ziel> highscore` | Rückgabe 0, 2 Bilder; 81 `[Scenario]`, keine doppelten Namen |
| Mehrsaisonprobe | `EM_REQUIRE_GAMEDATA=1 dotnet test tests/EishockeyManager.Core.Tests --filter "MultiSeason|FourSeasons"` | 195 bestanden, 0 fehlgeschlagen |

| Lauf | bestanden | fehlgeschlagen | übersprungen |
|---|---:|---:|---:|
| Mit Originaldaten | 4212 | 0 | 0 |
| Ohne Originaldaten | 2907 | 0 | 696 |
| Pflichtlauf ohne Daten (scheitert gewollt) | 2908 | 1304 | 0 |

Alle drei Zeilen stimmen mit der PR-Beschreibung und dem Bericht überein.

**Stichproben (eigene Wahl):** K A483 (`CupsNational.GameState.cs:87`) und A484 (`:92`): Marker an der Stelle, Beleg vorhanden
(A484 mit P3-2). E A001 (`AudioMixer.cs:13`) und A488 (`CupsNational.GameState.cs:283`): Marker an der Stelle, Quelle genannt
(A488: Entscheidung Nutzer, AGENTS.md §4 E4 = B). Die Pixelvergleiche des Berichts (A270, A745, A355) habe ich nicht wiederholt:
keine Videobilder geladen; die Grenze „Sichtvergleich, kein Template-Matching“ nennt der Bericht selbst.

**Kriterienabdeckung** (`restliste-v1.md` „Vorschlag Umfang der Abschlussprüfung“): V erledigt (Z. 1), D entschieden (Z. 2), X auf
`[ORIGINAL]` (Z. 3, nicht erfüllt, #1120), je fünf K/E (Z. 6–7), Mehrsaisonprobe (Z. 8), Funktionskarte (Z. 5, teilweise, P2-1). Jedes
Kriterium hat Ergebnis und Beleg; Z. 9–11 sind sinnvolle Ergänzungen.

**Erwartet offen, bestätigt:** #1100, #1120, #1121 (Runde 29); D „offen nach v1.0“ = A095, A128, A131, A132, A625, A629, A630, A706
(R28-D3 = B); 61 Archiv-Links nicht korrigiert.

**Akzeptierte `[APPROX]`:** keine neuen; PR ändert keinen Code. **Annahmen:** Videovergleiche und die Kennung R688S-03 (A660) nicht
selbst geprüft; Aussage zu F068/F076 beruht auf Codesuche und Funktionskarte, nicht auf Bildvergleich.
