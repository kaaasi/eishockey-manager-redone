# Arbeitspakete

Die Portierung ist in Pakete aufgeteilt, die parallel in eigenen Chats bearbeitet werden können.
Jedes Paket hat einen Branch `paket/<name>`, eigene Dateien und klare Abnahmekriterien.
Regeln und Einrichtung: [AGENTS.md](../AGENTS.md). Den Status pflegt jedes Paket nur in seinem eigenen Abschnitt.
Abgeschlossene Runden stehen in [archiv/](archiv/) und müssen beim Einstieg nicht gelesen werden.

**Koordination:** Die Leitstelle verteilt Pakete, prüft und mergt Pull Requests und pflegt Fahrplan und Doku
(Rollen: [prozess/zusammenarbeit.md](prozess/zusammenarbeit.md)).

## Aktuelle Runde: Runde 32 – Emulator-Abgleich P2 (Plan 14.12.2026, Entscheidungen und Go 14.12.2026)

Runde 31 abgeschlossen am 14.12.2026: [archiv/runde-31.md](archiv/runde-31.md). Auftrag:
[analyse/openem-uebernahme.md](analyse/openem-uebernahme.md) P2 (R30-D5 = A: Runde 32 P2), R30-D4 = A (Harness außerhalb der
ausgelieferten Pakete).

**Inhalt Runde 32:** P2 Emulator-Abgleich; als erster Auftrag die Abweichungen aus dem Verlaufsvergleich #1290–#1294 (R31-E3 = B:
Züge nach dem Laden, doppelt so viele rand-Züge je Ereignistag, abweichende Spielergebnisse, Spielzähler, Rundreise nach Spieltag);
Rest der HOK-Rundreise #1279 (37 Regeln, Teil 3; R31-E2 = C) mit Hilfe des Emulators (nach R32-D1 = D: DOSBox-Debugger); P3 #1296. Grundlage: Zugkarte
(`analyse/zufall-zugkarte.*`), Verlauf FILE52 (`analyse/dosbox-verlauf.md`, Referenz-Repo `original/spielstaende/verlauf/`),
`emtool hok diff`, Szenario `verlauf-tag`.

**Ausgangslage (Base `main` `89b6f4d`):** Es gibt einen eigenen kleinen 8086-Interpreter in Python
(`tools/reverse-engineering/zufall/cpu.py`, 573 Zeilen, ohne Zusatzpakete): lädt das Programmbild von em.exe unverschoben, führt
einzelne Funktionen samt Overlay-Code aus, Belege u. a. Wanderung 0x9D1B, Poolverteilung 0x057E3, DEB-Pokal-Auslosung 0x341AB,
Spielerwert 0x49D36. Er kennt nur die bisher gebrauchte 8086-Teilmenge und keinen Spielstand im Speicher. Unbelegt sind die
Zugzahlen des Spieltags 0x36B5D (im Aufrufbaum je Aufruf 59 random- und 61 lrandom-Aufrufstellen, davon direkt in 0x36B5D 2 bzw. 15), von 0x3F833, 0x39DEC und 0x3ED01
(`analyse/zufall-zugkarte.md` Teil 3) – genau dort liegt der rand-Überschuss (#1291: Remake-Bereich „Spieltag“ 2.900–3.700 Züge,
Original je ganzem Tag 1.300–2.600). Unicorn (GPLv2) ist in Cloud-Sitzungen nicht installierbar (Paketinstallation gesperrt).
Im Code stehen 481 `[APPROX]` in 193 Dateien (111 in Core). Die Pakete des Releases enthalten Desktop und Tools
(`release.yml`), nicht die Testprojekte.

**Regeln der Runde:** wie Runde 31 (Base = aktueller `main` beim Start, ein Branch `paket/<spur>`, ein PR, Teile als Commits,
höchstens drei Fortsetzungen, keine geplanten Aufgaben aus Läufen, R15-E2 = C, R21-D2 = A, Belege nach `prozess/zusammenarbeit.md`
§5 Punkt 7, kein Code aus OpenEM, keine Originaldaten oder Bilder im Code-Repo, kein `markerliste.py --write`). Zusätzlich:

- **Spielstände** dürfen bis v1.0 inkompatibel werden (R30-D1 = C); Spuren mit Schemawechsel nacheinander mergen, nach dem Rebase
  nächste freie Nummer (`prozess/anhang.md` F).
- **Abdrücke und Sollwerte** (`RngTwinProbeTests`, Mehrsaison) nur aus einem Lauf am Head; Begründung einmal im PR, nicht im Code.
- **Mitschnitt als Beleg (R32-D1 = D):** Zugfolgen und Schreiber des Originals kommen aus Mitschnitten des DOSBox-Debuggers
  (Spur `dosbox-debug`, Ablage im Referenz-Repo `original/spielstaende/verlauf/…/mitschnitt/`). Wer sie als Beleg nutzt, nennt
  Datei, Tag, Aufrufstelle und Zug-Nummer; Mitschnitt schlägt Lesart (`zusammenarbeit.md` §5 Punkt 7). Cloud-Spuren lesen die
  Mitschnitte nur; fehlt einer, Kurzaufruf „Lokale Session“ mit dem genauen Auftrag im Übergabekommentar, die Leitstelle gibt ihn
  dem Nutzer.
- **Lange Testläufe** bei Bedarf lokal auf JK-NUC6CAY (Nutzer 13.12.2026), ebenso per Kurzaufruf.
- Neue Befunde ohne P0/P1 als P3-Issue an `p3-reste`; P0/P1 oder Verhaltensänderung erst nach Vorlage beim Nutzer.

**Entscheidungen für den Nutzer** (Problem, Möglichkeiten, Empfehlung):

- **R32-D1 – Form und Ort des Emulator-Harness.** P2 verlangt, eine Funktion aus der Funktionskarte mit gegebenem Speicher- und
  Zufallszustand auszuführen und das Ergebnis neben die C#-Regel zu legen, als `[GameDataFact]`. Der vorhandene Interpreter ist
  Python und kennt keinen Spielstand im Speicher.
  - A) **C#-Interpreter als Testhilfe:** `cpu.py` als eigener Code nach C# übertragen (neues Testprojekt
    `tests/EishockeyManager.Emulation.Tests`, nicht im Release), Speicherbild aus einem HOK (Feldkarte → DGROUP/far-Tabellen),
    Haken für rand/lrandom (Zustand setzen, Zugprotokoll mit Aufrufstelle), Schreibhaken für Adressbereiche; Vergleichstests als
    `[GameDataFact]` direkt gegen Core. + genau die Abnahme von P2, läuft in `tools/pruefen.sh`, keine Lizenzfrage, schnell;
    − Portierung und Ausbau der Befehlsteilmenge (Overlays, Fernaufrufe) kosten einen Teil.
  - B) **Python-Interpreter ausbauen**, er erzeugt Prüfvektoren (Eingang, Ausgang, Zugfolge) als Dateien im Referenz-Repo, C#-Tests
    lesen sie. + baut auf Vorhandenem auf; − zwei Welten, Vektoren veralten, Python langsam (`pruefen --anzahl 300` > 8 min),
    Tests hängen am Stand des Referenz-Repos.
  - C) **Unicorn** (GPLv2) im Referenz-Repo (R30-D4 = A). + vollständiger x86, schnell; − nur lokal installierbar, Lizenz,
    keine Tests im Code-Repo.
  - D) **DOSBox-Debugger lokal** (Haltepunkte auf rand/lrandom, Aufrufer protokollieren) statt Funktionsemulator. + echte ganze
    Tage ohne Speichernachbau; − nur lokal und von Hand, keine gezielten Zustände, keine Tests.
  - **Empfehlung A:** nur A liefert dauerhafte Vergleichstests, die bei jeder späteren Änderung mitlaufen; der Python-Interpreter
    bleibt Werkzeug für Erkundung.
  - **Entscheidung Nutzer 14.12.2026: D** (abweichend von der Empfehlung). Folge: Spur `dosbox-debug` (lokal) statt `emu-kern`;
    die Abnahme von P2 „Vergleichstest als `[GameDataFact]`“ entfällt in dieser Runde, der Vergleich läuft über Mitschnitte des
    Originals gegen das Zugprotokoll des Remakes; die Spur nennt im Bericht, was ein späterer Harness (A) noch bringen würde.
- **R32-D2 – Zuschnitt und Reihenfolge.** #1291–#1293 brauchen die Zugfolge des Originals je Aufrufstelle im Spieltag, die nur
  der Emulator zuverlässig liefert; #1290 und #1294 gehen ohne ihn; #1279 Rest braucht Schreiber, die die Disassembly nicht findet.
  - A) **Drei Wellen:** Welle 1 parallel `emu-kern` (Harness, Speicherbild, Zugprotokoll, erster Abgleich 0x36B5D),
    `laden-zuege` (#1290), `hok-felder-2` Teil 1 (#1294 ohne Emulator); Welle 2 nach Merge von `emu-kern`: `spiel-zuege`
    (#1291–#1293 am Spieltag mit Emulator), `hok-felder-2` Teile 2–3 (#1279 mit Schreibhaken), `approx-inventur` (siehe D3);
    Welle 3 `dosbox-verlauf` Teil 3 (lokal, Nachmessung, #1296) und `p3-reste`. + Emulator früh, Befunde dort, wo er Belege
    liefert; − `spiel-zuege` wartet auf das Erstreview von `emu-kern`.
  - B) Verlaufsbefunde zuerst ohne Emulator (Disassembly + Zugprotokoll), Emulator parallel. + schneller Start; − #1291 ist ohne
    Original-Zugfolge je Stelle kaum belegbar (59 Stellen, Zugzahl unbelegt), Gefahr von Lesarten statt Belegen.
  - C) Eine Spur `emulator-abgleich` für alles nacheinander. + keine Konflikte; − drei Fortsetzungen reichen sicher nicht.
  - D) Wie A, aber `spiel-zuege` startet schon in Welle 1 mit dem Python-Interpreter. + früher; − doppelte Arbeit, Belege
    später nach C# umzuziehen.
  - **Empfehlung A.**
  - **Entscheidung Nutzer 14.12.2026: A,** mit D1 = D: `dosbox-debug` (lokal) ersetzt `emu-kern` in Welle 1.
- **R32-D3 – Umfang `[APPROX]` → `[ORIGINAL]` in dieser Runde** (Ziel von P2; 481 Marken in 193 Dateien).
  - A) Nur Spiel-Engine (Minute, Torchance, Linienwechsel) und die Züge des Tagesablaufs; übrige `[APPROX]` bei der nächsten
    Berührung. + Runde bleibt beherrschbar; − kein Überblick, was der Emulator noch klären kann.
  - B) A und eine **Inventur**: jede `[APPROX]`-Stelle mit Funktion der Funktionskarte, „emulatorprüfbar ja/nein“, Aufwand;
    Ergebnis als Liste für spätere Runden und die Zweigabdeckung (#1276, Runde 35); Umstellung nur, wo der Vergleichstest in der
    Spur nebenbei entsteht. + Grundlage für Planung; − ein zusätzlicher Lauf.
  - C) A und zusätzlich die `[APPROX]` mit Geld, Kader und Saisonwechsel umstellen. + mehr Originaltreue jetzt; − Runde wird zu
    groß, überschneidet sich mit P8 (Runde 33).
  - D) Alle `[APPROX]` in dieser Runde. − nicht in einer Runde machbar.
  - **Empfehlung B.**
  - **Entscheidung Nutzer 14.12.2026: B** („emulatorprüfbar“ heißt nach D1 = D „per Mitschnitt oder Speicher-Haltepunkt prüfbar“).
- **R32-D4 – Abnahme des Verlaufs.**
  - A) Verlauf FILE52 über 8 Tage (Modus einzeln): rand- und lrandom-Zustand nach jedem Tag gleich, 0 neue Felder im Diff, Rundreise
    TAG01–08 bytegleich; Reste nach Ausschöpfen der Fortsetzungen als Vorlage an den Nutzer. + messbares Ziel „zugexakt“; − kann
    mehr als eine Runde brauchen.
  - B) Nur Zufallszustände gleich, Feldreste als Issues. + sicher erreichbar; − Spielzähler und Felder bleiben offen.
  - C) Nur die Tage mit gleichen Ligaergebnissen müssen feldgleich sein. − verdeckt #1292.
  - D) A und zusätzlich ein zweiter Verlauf mit Saisonwechsel-Tag. + deckt Saisonwechsel ab; − neue DOSBox-Aufnahme, größer.
  - **Empfehlung A;** D als erster Auftrag von Runde 33, falls A erreicht ist.
  - **Entscheidung Nutzer 14.12.2026: A.**
- **R32-D5 – Gesamtreview am Rundenende.**
  - A) Risikoorientiert durch ChatGPT (`prozess/anhang.md` C). B) Eng: Emulator-Harness (Befehlstreue, Speicherbild), Spieltag-Züge,
    Import nach dem Laden. C) Keins; der Verlaufsvergleich (D4) ersetzt es. D) Erst nach Runde 33 zusammen mit P8.
  - **Empfehlung B:** der Verlaufsvergleich prüft nur FILE52; das Review prüft, ob der Harness nicht dieselben Fehler wie das
    Remake mitmacht.
  - **Entscheidung Nutzer 14.12.2026: B** (mit D1 = D: Mitschnitt-Auswertung statt Harness, Spieltag-Züge, Import nach dem Laden).

**Entscheidungen während der Runde** (Vorlage jeweils mit Problem, Möglichkeiten, Empfehlung im genannten PR/Issue):

- **R32-E1 = C** (15.12.2026, #1302): Fortsetzung von `dosbox-debug` behebt P2-1 und macht Schreiber-Läufe für alle Tage 2–8.
- **R32-E2 = B** (15.12.2026, #1310/#1311): zwei Marken `[REMAKE]` (kein Gegenstück) und `[ABWEICHUNG]` (bewusst anders) statt
  `[APPROX]`; Spur `marken-remake`.
- **R32-E3 = B** (16.12.2026, #1314/#1317): HOK-Zähler außerhalb der Dateigrenzen von `spiel-zuege` als eigene Spur `hok-tore`.
- **R32-E4 = A** (16.12.2026, #1313): vom Remake erzeugte `EXPORT*.HOK` gehören nicht zur Rundreise-Abnahme.

**Folge (Entscheidungen 14.12.2026):** Welle 1 `dosbox-debug` (lokal), `laden-zuege`, `hok-felder-2` parallel; `dosbox-debug` ist
zu beiden disjunkt, `laden-zuege` und `hok-felder-2` **teilen `OriginalImport.cs`** (`laden-zuege` nur dort, `hok-felder-2`
auch die übrigen `OriginalImport*`/`OriginalExport*`): `laden-zuege` mergt zuerst, `hok-felder-2` rebaset danach (Fixlauf ohne
Befund, falls nötig). Welle 2 nach Merge von `dosbox-debug` (Code-PR und Mitschnitte im Referenz-Repo): `spiel-zuege`,
`hok-felder-3` (nach Merge von `hok-felder-2`), `approx-inventur`. Welle 3 (Nachtrag 16.12.2026) nach Merge von `hok-felder-3`:
`hok-tore` und `p3-reste` parallel (Überschneidung siehe `p3-reste`; `hok-tore` mergt zuerst); `marken-remake` startet erst
nach Merge beider (berührt 86 Dateien in `src/**`, so ohne Rebase-Konflikte); `dosbox-verlauf` Teil 3 (lokal) nach Merge von
`hok-tore`, parallel zu `marken-remake` (das nur Kommentare ändert).
**Merge-Folge:** `laden-zuege` vor `hok-felder-2` (beide `OriginalImport*`); Spuren mit Schemawechsel nacheinander;
sonst Reihenfolge der Fertigstellung (`prozess/anhang.md` F). **Go Nutzer 14.12.2026** für alle Spuren von Runde 32 samt
Folgeläufen und das Plan-Review, Modelle wie in der Tabelle; Start nach Merge des Plans.

| Spur | Welle | Inhalt | Modell (Vorschlag) | Grund |
|---|---|---|---|---|
| `dosbox-debug` | 1 | P2 nach D1 = D: Debugger einrichten, Mitschnitt rand/lrandom je Aufrufstelle FILE52 Tag 1–8, Schreiber der #1279-Felder (lokal JK-NUC6CAY) | Opus 5.5, Review Opus 5.5 | Original bedienen, Disassembly, Grundlage aller Belege |
| `laden-zuege` | 1 | #1290 Züge 0x54E71/0x44E3F nach dem Laden | Opus 5.5, Erstreview Opus 5.5 | Import, Zugfolge (klein) |
| `hok-felder-2` | 1 | #1294 (Stände nach Spieltagen) | Opus 5.5, Erstreview Opus 5.5 | Laden/Speichern, Disassembly |
| `hok-felder-3` | 2 | #1279 Rest, #1264 P3-2, FILE22/44/84A | Opus 5.5, Erstreview Opus 5.5 | Laden/Speichern, Schreiber aus Mitschnitt |
| `spiel-zuege` | 2 | #1291, #1292, #1293: Zugfolge des ganzen Tags (Spieltag, Takt, Tagesabschluss, Jugend); Spiel-Engine `[APPROX]` | Opus 5.5, Erstreview Opus 5.5 | Spielkern, Zugfolge eines Tags in einer Hand |
| `approx-inventur` | 2 | D3 = B: Liste aller `[APPROX]` | Opus 5.5, Review Sonnet 5.5 | Zuordnung zur Funktionskarte, Urteil |
| `dosbox-verlauf` | 3 | Teil 3: Nachmessung FILE52, #1296 (lokal JK-NUC6CAY) | Opus 5.5, Review Sonnet 5.5 | Original bedienen, Bewertung |
| `p3-reste` | 3 | #1187, #1189, #1221, #1272 P3-3, #1288, #1305, #1308, #1315 und neue P3 | Sonnet 5.5, Erstreview Sonnet 5.5 | Einzelpunkte, mechanisch |
| `hok-tore` | 3 | #1317 (R32-E3 = B) und #1318: alle Restfelder des FILE52-Diffs Tag 1–8 | Opus 5.5, Erstreview Opus 5.5 | Laden/Speichern, Spielkern, Disassembly |
| `marken-remake` | 3 | #1311 (R32-E2 = B): Marken `[REMAKE]`/`[ABWEICHUNG]`, P3 der Inventur | Sonnet 5.5, Erstreview Opus 5.5 | mechanisch, aber Regeländerung |

Plan-Review Sonnet 5.5 (reiner Doku-PR). Gesamtreview (D5): ChatGPT GPT-6.2 Sol (stärkstes verfügbares Modell für lange Diffs
und Auswertung der Mitschnitte), ergänzend Gemini 4 Hydrogen nur, falls der Nutzer eine zweite Bewertung möchte.

### Spur `dosbox-debug` – Mitschnitte des Originals im DOSBox-Debugger (Welle 1, P2, R32-D1 = D, lokal JK-NUC6CAY)

- **Ziel:** Zugfolge des Originals je Aufrufstelle und Schreiber von HOK-Feldern als Beleg für `spiel-zuege` und `hok-felder-2`.
- **Teile:** 1. **Einrichten:** DOSBox mit Debugger (Debug-Build; prüfen, ob DOSBox Staging 0.83.1 einen mitbringt, sonst Build
  nach Rückfrage installieren); feste Uhr wie `tools/dosbox` (Sekunde unter Last prüfen, srand-Probe vor jedem Mitschnitt).
  Belegen, dass der Debugger dieselben Stände erzeugt wie Teil 1 von `dosbox-verlauf` (TAG01 bytegleich). 2. **Mitschnitt
  rand/lrandom:** je Zug Generator, Ergebnis, Grenzen, Aufrufstelle (Datei-Adresse, Rücksprung vom Stapel), Bereich der Zugkarte;
  automatisiert (Haltepunkt mit Protokoll oder Ablauf-Mitschnitt mit Filterskript), für das Laden von FILE52 und Tag 1–8 (Modus
  einzeln). Zugzahlen je Funktion (0x36B5D, 0x3F833, 0x39DEC, 0x3ED01) in `analyse/zufall-zugkarte.md` belegen. 3. **Schreiber:**
  Speicher-Haltepunkte auf die Felder der Regeln aus #1279 und #1294 (Liste in #1275, #1279), je Feld schreibende Stelle und
  Bedingung. 4. **Abgleich-Skript:** Mitschnitt gegen das Zugprotokoll des Remakes (`zuege.txt`) – erste abweichende Stelle je
  Bereich; Bericht in `docs/analyse/dosbox-debug.md` (neu), dazu was ein späterer Harness (D1 = A) zusätzlich brächte.
- **Dateien:** `tools/dosbox/**` (Debug-Abläufe, Filter- und Abgleich-Skript), `docs/analyse/dosbox-debug.md` (neu), Ergänzung
  Zugzahlen in `docs/analyse/zufall-zugkarte.md`/`.csv`. Mitschnitte und Stände nur im Referenz-Repo (selbst ablegen und mergen,
  Branch `daten/dosbox-debug`). Nicht `src/**`.
- **Abnahme:** srand-Probe und TAG01 bytegleich; Mitschnitt Laden vollständig (5 rand-Züge von `srand` bis zum ersten Hauptmenü,
  Zustand `0xB7F391E9`, #1290); Mitschnitt Tag 1 vollständig (1.706 rand-Züge vom Hauptmenü nach dem Laden bis zum Hauptmenü nach
  dem Tag, Zählweise wie `analyse/dosbox-verlauf.md`; lrandom wie in `original-zustand/`), Tag 1–8 abgelegt; Schreiber je #1279-Regel oder „nicht geschrieben“ mit Beleg; Review Opus 5.5.
- **Kurzaufruf (lokal, Opus 5.5):**

  > EM R32 dosbox-debug – Repo kaaasi/eishockey-manager-redone. Arbeite nach `docs/vorlagen/spur-start.md`. Spur:
  > `dosbox-debug`. Agent: Claude Code (lokal, JK-NUC6CAY). Zuerst in beiden Klonen unter `C:\Github-Repos\`
  > (`eishockey-manager-redone`, `eishockey-manager-referenz`) `git fetch origin` und `main` auf `origin/main` bringen (nur ohne
  > lokale Änderungen, sonst Rückfrage). Originaldaten aus dem Referenz-Klon; Software nur nach Rückfrage installieren; Rückfragen
  > an den Nutzer erlaubt. Bilder und Spielstände legst du selbst im Referenz-Repo ab und mergst sie selbst (Branch
  > `daten/<name>`, PR und Merge per `gh api`); Link im Code-PR; nichts davon ins Code-Repo (Regel 2.1).

- **Status:** Review offen (Claude Code lokal, JK-NUC6CAY, 14.12.2026): Teile 1, 2, 4 fertig (Laden und Tag 1–8 bytegleich,
  1.706 rand-Züge Tag 1); Teil 3 Schreiber aller 36 Felder durch Lesen (Abschnitt und Funktion), genauer Befehl für
  9 Felder per Speicher-Haltepunkt (ein Feld je Lauf, 15.12.2026). Fortsetzung 2 (15.12.2026): verschobene Halte korrigiert
  (keine Aufrufstelle ohne Abbildung), Schreiber-Läufe Tag 2–8 (je bytegleich); 5CFB+00 im Tag an Tag 5–7, 965B[0]+197 an
  Tag 7, Befehle per Speicher-Haltepunkt (0x34DD7, 0x34D30, 0x349C9; 0x3E805). Bericht [analyse/dosbox-debug.md](analyse/dosbox-debug.md).

### Spur `laden-zuege` – Züge nach dem Laden (Welle 1, #1290)

- **Teile:** 1. Roter Test: Zustand nach dem Laden von FILE52 mit Uhr 08:00:12 = `0xB7F391E9`. 2. Tagesfunktion je Manager
  `random(0, M + 2)` (Datei 0x54E71) und Menüaufbau `random(85, 115)` (Datei 0x44E3F) bei Ereignisbyte ∉ {0, 0xFF} samt Wirkung
  (Listenwechsel, Gehaltsfaktor) wie im Original (`analyse/zufall-zugkarte.md` Schritte 3, 4); Markierungstag ohne die Züge.
- **Dateien:** `src/EishockeyManager.Core/OriginalImport.cs`, `GameState.DailyRun.cs` (`MainPathListChanges`/`RollListChanges`,
  Wirkung Listenwechsel), `GameState.MainMenu.cs`/`GameState.HotSeat.cs` (Gehaltsfaktor des Zugs, nur wenn dort fehlend),
  `GameState.Integration.cs` nur minimal und begründet (gemeinsame Datei), Tests dazu. Teil 1 klärt zuerst, ob die Wirkung schon
  vorhanden ist und nur der Zug fehlt (dann nur `OriginalImport.cs`). Nicht `OriginalExport*.cs`, keine Feldkarte.
- **Abnahme:** Abnahme aus #1290; Rückschaltprobe; `--schnell`.
- **Status:** Teile 1–2 fertig, Review (PR #1303; Restfälle Markierungstag-Menü 0x55350, „nur Weltkugel“, WM-Schleife als P3 #1305);
  Fixlauf 1: R1 (P2, Faktor an Europapokaltagen mit Managerspiel) behoben, wartet auf Leitstellen-Delta.

### Spur `hok-felder-2` – Rundreise nach Spieltagen (Welle 1, #1294, R31-D4 = B)

- **Teile:** 1. Stände nach Spieltagen in die Rundreise aufnehmen (TAG01–08 aus `original/spielstaende/verlauf/file52/`):
  Vereinssätze 9657 +0x2F–0x33, Angriff des letzten Spiels, Kaderplätze `Sperre (Markt)` und `+0x1B`, Tabellensätze `Wert je
  Land`; Spielerpool `Spiele` nur, soweit es Import/Export ist (Zählregel an `spiel-zuege`). Felder ohne Beleg in der Disassembly
  bleiben in `Allowed` und gehen mit Liste an `hok-felder-3` (Schreiber aus `dosbox-debug`).
- **Dateien:** wie `hok-felder` in Runde 31 (`OriginalImport*.cs` – nach `laden-zuege` rebasen –, `OriginalExport*.cs`, neue
  Core-Dateien für Reste, `formate/spielstand-original.md`, `OriginalExportRoundTripTests.cs` und Tests dazu).
- **Abnahme:** Rundreise TAG01–08 ohne neue Regeln für belegte Felder; Restliste in der Übergabe; `--schnell`. Eigener PR, Merge
  vor `hok-felder-3`.
- **Status:** Teil 1 fertig, PR #1304 (auf `laden-zuege` rebaset, R1304-01 behoben, Delta-Prüfung der Leitstelle offen).
  Rundreise TAG01–08 bis auf Regeln ohne Beleg; Schema 71. Restliste für `hok-felder-3` in der Übergabe von #1304.

### Spur `hok-felder-3` – Rest der Rundreise mit Schreibern aus dem Mitschnitt (Welle 2, #1279, R31-D4 = B)

- **Teile:** 1. Restliche Regeln aus `Allowed` (37 aus Runde 31 und Rest von `hok-felder-2`) mit den Schreibern aus `dosbox-debug`
  Teil 3 (Vorarbeit je Regel in #1275, #1279), #1264 P3-2. 2. FILE22, FILE44, FILE84A; `Allowed` leer.
- **Dateien:** wie `hok-felder-2`; neuer Branch `paket/hok-felder-3` von `main` nach Merge von `hok-felder-2`.
- **Abnahme:** Rundreise bytegleich für alle Stände in `original/spielstaende/` und `verlauf/file52/`; `--schnell`. Reichen die
  Fortsetzungen nicht, Rest dem Nutzer vorlegen.
- **Status:** Teile 1 und 2 fertig, PR #1313 (Ready for review, Fortsetzungen 3 von 3): `Allowed` leer, Rundreise bytegleich für
  alle 91 Originalstände in `original/spielstaende/` und TAG01–08, Schema 72; #1264 P3-2 (Sätze 36–47 nach Import und
  Saisonwechsel) umgesetzt. `EXPORT*.HOK` gehören nicht zur Abnahme (R32-E4 = A).

### Spur `spiel-zuege` – Ereignistag zugexakt (Welle 2, #1291–#1293)

- **Teile:** 1. Mitschnitt des Originals (`dosbox-debug`, je Aufrufstelle) gegen das Remake-Protokoll für Tag 1 und 2 von FILE52:
  erste abweichende Stelle je Bereich („Spieltag“, „Takt“, „Tagesabschluss“). 2. Remake-Zugfolge des Spieltags wie im Original (Minute, Torchance, Linienwechsel; `[APPROX]` → `[ORIGINAL]`
  mit Test gegen die Zugfolge aus dem Mitschnitt). 2b. Übrige Bereiche des Tags wie im Original: Takt (0x07169, Stadion 0x3D316),
  Tagesabschluss (0x3ED01, Werbebewertung 0x3F833), Jugend (0x39DEC); Zugzahlen in der Zugkarte nachtragen. 3. Spielzähler (#1293): wer ein Spiel angerechnet bekommt (Kader, Pool, Reihen). 4. Tage 2, 4, 5, 6
  (#1292) gegen die Mitschnitte nachprüfen; fehlt ein Mitschnitt (Pokal, Play-off), Kurzaufruf „Lokale Session“.
- **Dateien:** `src/EishockeyManager.Core/MatchEngine*`, Statistikzählung des Spiels, die Zugstellen der Bereiche Takt,
  Tagesabschluss und Jugend (Remake-Stellen laut `analyse/zufall-zugkarte.csv`, Bereichsnamen in `Rng.Draws.cs`; nur Zugfolge und
  deren unmittelbare Wirkung), `analyse/zufall-zugkarte.*` (Zugzahlen), Tests dazu. Nicht `OriginalImport/Export*`, nicht
  `tools/dosbox/**`; gemeinsame Dateien nur minimal und begründet.
- **Abnahme:** Zugfolge des Remakes gleich dem Mitschnitt für die Ligaspiele von Tag 1–8 und das Pokalspiel von Tag 5; Verlauf Tag 1–8 in
  `verlauf-tag` (Szenario) mit gleichen Zuständen, soweit in der Cloud messbar; Mehrsaisonprobe; Abdrücke neu; `--schnell`.
- **Status:** in Arbeit, Draft-PR #1314 (Claude Code, 15./16.12.2026): Teil 1 fertig ([analyse/spiel-zuege.md](analyse/spiel-zuege.md));
  Teile 2/2b/4 für FILE52 Tag 1–8 erreicht (rand und lrandom samt Ergebnissen gleich dem Mitschnitt, auch Pokal Tag 5 und
  K.-o.-Tag 6); Teil 3: Pool, Training (Tendenzwert), Aufstellung, Energie und Vereinsfelder nach K.-o.- und leerem Pokaltermin
  gleich (Fortsetzung 2); offen Kaderzähler Satz 4 (Import/Export) und Satz 1/Pool 0, Vereinsfelder 0x32/0x33 Tag 5; P3 #1315.

### Spur `approx-inventur` – Liste aller `[APPROX]` (Welle 2, R32-D3 = B)

- **Teile:** 1. Je `[APPROX]` in `src/**`: Datei/Zeile, Funktion der Funktionskarte, Grund, „per Mitschnitt/Haltepunkt prüfbar ja/nein“, Aufwand S/M/L.
  2. Gruppierung nach Bereich, Vorschlag der Reihenfolge für spätere Runden (Bezug #1276).
- **Dateien:** `docs/analyse/approx-inventur.md` und `.csv` (neu). Kein Code.
- **Abnahme:** Zahl der Zeilen = Zahl der Marken am Base-Head (Skript im PR); Review Sonnet 5.5.
- **Status:** Teile 1–2 fertig (15.12.2026, PR #1310): 484 Marken, 228 per Mitschnitt/Haltepunkt prüfbar; wartet auf Review.

### Spur `dosbox-verlauf` – Teil 3 Nachmessung (Welle 3, lokal JK-NUC6CAY)

- **Teile:** 3. Verlauf FILE52 über 8 Tage gegen den neuen `main` messen (Modus einzeln), Werte statt Untergrenze („neu“), #1296
  V-01–V-03; Bericht in `analyse/dosbox-verlauf.md`; Abweichungen als Issues.
- **Dateien:** `tools/dosbox/**`, `docs/analyse/dosbox-verlauf.md`, Szenario `verlauf-tag` (nur #1296 V-03).
- **Abnahme:** Abnahme D4; Review Sonnet 5.5.
- **Status:** Teil 3 fertig (16.12.2026, PR #1330): Abnahme D4 erfüllt – 8 Tage `einzeln` und `kette` 0 Felder, Rundreise
  FILE52/TAG01–08 0, rand/lrandom gleich, Zugfolge gleich den Mitschnitten; #1296 V-01/V-03 behoben, V-02 widerlegt; wartet auf
  Review.

### Spur `p3-reste` – gesammelte P3 (Welle 3)

- **Inhalt:** #1187, #1221, #1272 P3-3, #1305 (Züge nach dem Laden, Rest), #1308 (Favorit des Spiels, Test), #1315 und neue P3
  der Runde (nicht #1318, das gehört zu `hok-tore`); #1189 und #1288 nur mit Windows-Probe (sonst Kurzaufruf „Lokale Session“).
- **Dateien:** je Issue; gemeinsame Dateien nur minimal. **Überschneidung mit `hok-tore`:** `OriginalImport*`/`OriginalExport*`
  (#1305 `OriginalImport.cs`/`GameState.LoadQuirk.cs`, #1315 `OriginalImport.Messages.cs`, `OriginalExportRoundTripTests.cs`) und
  `docs/analyse/spiel-zuege.md` – `p3-reste` ändert dort nur die genannten Stellen und rebaset nach dem Merge von `hok-tore`;
  `MatchEngine*` und `MatchGate.cs` nicht.
- **Abnahme:** je Punkt Test oder Begründung; `--schnell`.
- **Status:** fertig – Review, PR #1325, Fortsetzung 2 von 3. Erledigt: #1308 (Test Favorit, Rückschaltprobe rot), #1315 (am
  Stand `main` nicht mehr reproduzierbar: Rundreise ohne `KnownLoss`-Ausnahme gleich; Ausnahme entfernt, Test ergänzt), #1272
  P3-1/P3-2 (schon in `be61e15`), #1272 P3-3 (Liga-Strafminuten FILE02 → FILE03 nur noch 3σ, ohne 8-%-Klausel), #1187 (Laden
  über die Kopfzeile y < 33, Notizbuch ohne Wirkung; em.exe Datei 0x28EB7), #1305 Hauptpunkt (Faktor des Menüs Datei 0x55350 nach
  dem Laden am Markierungstag), #1221 Punkte 1–4
  (Punkt 4: Platz der Minute-60-Seite nach dem Spieltag, 0x50B45 mit laufenden Ständen), P3-1/P3-2 aus
  `docs/reviews/2026-12-16-hok-tore.md` (Test „nur Managerpaarung“, Machbarkeitsprüfungen der Saaten). Offen: #1305 WM-Schleife
  (Faktor im Menü des Bundestrainers, Datei 0x555A3 → 0x44E3F belegt; Fix mit Test in `e4b4180`, zurückgenommen: verschiebt den
  Zufall im Modus 4, 7 fremde Saat-/Sollwerttests rot – eigener Teil) und „nur
  Weltkugel“ nach dem Laden (Datei 0x54CEE → 0x553FF mit Würfen 0x554FD–0x55557 vor dem Menü, ohne Messung nicht geändert),
  #1189, #1288 (lokale Session, PR #1328).

### Spur `hok-tore` – Tor- und Spielzähler in der HOK (Welle 3, #1317, R32-E3 = B)

- **Teile:** 1. Kaderplätze Satz 4 (Markt): Spiele/Tore (+0x06/+0x1C, +0x03/+0x22) – Marktplätze teilen den Spieler mit dem
  Datenbankkader; Import, Export und Zählung wie em.exe. 2. Tore ohne Poolsatz: Index 0 und Reste in Satz 1 (Platz 18/24, Pool 0
  +0x1B) wie im Original. 3. Vereinssätze 52–63 +0x1C–0x1E: Zuordnung der Würfe der Wanderung 0x9D1B zu den Plätzen ohne Liga.
  `ClubRecordOrder` (`GameState.AddManager.cs`) ist zugleich die Vereinsauswahl im Spiel (Datei 0x28030, Aufrufer
  `MatchEngine.TeamValues.cs`, `SeasonFlow.LeagueSlots.cs`, `StatisticsHistory.cs`, `SetupScreen.cs`): zuerst in em.exe klären, ob
  die Wanderung eine eigene Folge nutzt; dann nur die Folge der Wanderung ändern, die Auswahlfolge nur bei Beleg (vgl. Satzfolge
  36–47 aus `hok-felder-3`). 4. #1318: Vereinsfelder 0x32/0x33 nach einer nach 60 Minuten entschiedenen Pokalpaarung (FILE52 Tag 5;
  Stelle der Strafbank-Leerung, bisher geprüft 0x84D7, 0x32AA3, 0x380D0 – mit Mitschnitt/Speicher-Haltepunkt, ggf. Kurzaufruf
  „Lokale Session“), WM-Torhüterminuten (`MatchEngine.National.cs`), beide Tore in derselben Verlängerungsminute (Heimtor-Ereignis,
  `MatchEngine.Minutes.cs`). `docs/analyse/spiel-zuege.md` „Offene Abweichungen“ nachführen.
- **Dateien:** `OriginalImport*.cs`, `OriginalExport*.cs`, Zählstellen in `MatchEngine*`/`MatchGate.cs` (nur diese Felder und die
  Punkte aus #1318), `GameState.AddManager.cs` und nur falls nötig dessen Aufrufer, `formate/spielstand-original.md`,
  `docs/analyse/spiel-zuege.md`, Tests dazu.
- **Abnahme:** `verlauf-tag` FILE52 Tag 1–8 gegen TAG01–08 ohne Felder im Diff (R32-D4 = A), Zugfolge unverändert gleich dem
  Mitschnitt; Rundreise aller Originalstände weiter bytegleich (ohne `EXPORT*.HOK`, R32-E4 = A); Mehrsaisonprobe; alle drei Läufe.
  Bleibt nach den Fortsetzungen ein Feld, Rest mit Stand als Vorlage an den Nutzer (D4 = A).
- **Status:** Teile 1–4 fertig, PR #1324 (Claude Code, 16.12.2026): `verlauf-tag` FILE52 Tag 1–8 ohne Felder im Diff, Zugfolge
  gleich dem Mitschnitt, Schema 73. Rest: WM-Torhüterminuten (beleg-strittig gegen A412, `analyse/spiel-zuege.md`).

### Spur `marken-remake` – Marken `[REMAKE]` und `[ABWEICHUNG]` (Welle 3, #1311, R32-E2 = B)

- **Teile:** 1. Regel: AGENTS.md 2.7 um `[REMAKE]` (kein Gegenstück im Original) und `[ABWEICHUNG]` (bewusst anders, Begründung
  ohne Entscheidungs-ID) ergänzen; `tools/kommentarpruefung.py` prüft die Marken (bekannt sind nur `[ORIGINAL]`, `[APPROX]`,
  `[REMAKE]`, `[ABWEICHUNG]`; Probe: eine unbekannte Marke wie `[REMAKE2]` → rot), Markerliste/Funktionskarte kennen die Marken. 2. Die 149 Stellen
  laut `analyse/approx-inventur.csv` (Art „Remake-eigen“ 132, „Bewusst“ 17) umstellen, Stand am Head neu zählen. 3. Inventur-CSV
  nachführen samt P3-1–P3-5 aus `reviews/2026-12-15-approx-inventur.md`.
- **Dateien:** `AGENTS.md` (nur 2.7), `tools/kommentarpruefung.py` und Selbsttest, betroffene Kommentarzeilen in `src/**`
  (nur die Marke und ihr Satz), `docs/analyse/approx-inventur.*`. Kein Verhalten.
- **Abnahme:** Zahlenprobe (Skript im PR): `[APPROX]`(Base des PR) − `[APPROX]`(Head) = `[REMAKE]`(Head) + `[ABWEICHUNG]`(Head);
  Summe der drei Marken am Head = `[APPROX]` am Base; `kommentarpruefung` grün samt Probe der unbekannten Marke; `git diff` ändert in
  `src/**` nur Kommentarzeilen (Skript im PR); `--schnell`; Erstreview Opus 5.5 (Regeländerung). Muss die Spur doch mit Konflikt
  rebasen, laufen Zahlenprobe und Diff-Skript neu, Nachprüfung statt Delta-Prüfung.
- **Status:** alle 3 Teile fertig, Erstreview (Opus 5.5) behoben im Fixlauf 20.12.2026, PR #1338 wartet auf Nachprüfung (Go R32-E2 = B 15.12.2026).

### Zurückgestellt (Entscheidung Nutzer bzw. fehlende Grundlage)

- R8-A01 (Spielstände aus Spurbranches laden nicht): Spurbranches sind keine Ausgabestände.

### Vormerkungen

- **DOSBox-Aufnahme `runde-22`:** erledigt bzw. ersetzt durch die lokalen DOSBox-Sessions der Runde 30 (A625, A706 belegt;
  A095 im Original nicht herstellbar, bleibt D).
- **Vor v1.0 (R20-D3-Zusatz):** Abweichungsliste vorgelegt und entschieden (24.11.2026, Runde 24).
- **Letzter Schritt vor v1.0 (Nutzer 17.11.2026, #936):** Aufräumen (Runde 27), Abschlussprüfung (Runde 28) und deren Fixes
  (Runde 29) erledigt; Testversion 0.9 veröffentlicht. Nach R30-D5 = A: Testversion 0.91 in Runde 35, v1.0 danach.
- **Testlücke Gesamtreview #848:** Speichern/Laden mitten in einer angehaltenen Live-Paarung (über die Oberfläche nicht
  erreichbar; prüfen, sobald ein Speicherweg im Live-Spiel dazukommt).
- **Runde 35 (Nutzer 11.12.2026):** #1196 (Europapokal-Symbol am Saisonende), #1247 („und tschüß“, E5 = C), #1248 („.“/„..“
  beim Laden/Sichern, E6 = D).
  Zusätzlich eigene RE-Spur „Zweigabdeckung von em.exe“ (#1276, Nutzer 12.12.2026; Abdeckung je Zweig statt je Funktion, Opus 5.5).
- **Nach v1.0 (Nutzer 02.12.2026):** Unabhängigkeit von den Originaldateien (#1169: Import beim ersten Start, dann eigene
  Ersatzdaten), Bugfixes der Community-Version V1.50 übernehmen und Extras untersuchen (#1170), Android-Version (#1171, nach #1169),
  Tooltips für Einstellungen (#1148), Native AOT zuletzt erneut diskutieren (#1172).
- **Nach v1.0:** Einstellungen aus R15-E3, Sprachen und
  Währungen (N1 = B, `anforderungen/zusatzfunktionen.md` A 2).

## Paket `hok-format` – Original-Spielstände `*.HOK`

Branch: `paket/hok-format` · Status: Analyse gemergt (#176, Review #178): Verschlüsselung, Prüfsummen, Kopf und Blockfolge
belegt, `emtool hok dump`, Doku `docs/formate/spielstand-original.md` (offene Liste dort). Entscheidung Nutzer:
Sicher-/Ladesperre des Originals nicht übernehmen. Weiter in Runde 7 mit `hok-patch` (Spielstände fürs Original);
Import/Export ins Remake danach.

- Nachtrag (#197, Branch `paket/hok-format-2`): Kaderplätze, Spielerpool, Training und Taktik an FILE05 belegt;
  Kaderausgabe in `emtool hok dump`. Spielstände FILE01–05 und `KAPUTT.HOK` im Referenz-Repo `original/spielstaende/`.

## Paket `wettbewerbe` – Paarungen, Stärken, Statistiken, Pokale

Branch: `paket/wettbewerbe` · Status: PR 1–7 gemergt (Runde 3); Restarbeiten in Runde 4 gemergt; PR 8 in Runde 5 gemergt (`paarungen-liga`, #128). Regeln und Belege: [wettbewerbe.md](wettbewerbe.md)

| PR | Inhalt | Stand |
|---|---|---|
| 1 | DEB-Pokal: Auslosung, Heimrecht, „best of three“, Abrechnung, Bildschirm „DEB-Pokal Auslosung“ | gemergt (Runde 3, #54) |
| 2 | Europapokal (Gruppe + Endrunde), Bildschirm Gruppen/Endrunde | gemergt (Runde 3, #54) |
| 3 | WM (2 Gruppen + K.-o.), Bildschirm Gruppe/Tabelle WM | gemergt (Runde 3, #54) |
| 4 | Stärken (Ligen, Länderteams) | gemergt (Runde 3, #54) |
| 5 | Statistiken: Ewige Tabelle (Totale), Früher | gemergt (Runde 3, #54) |
| 6 | Bundestrainer: WM-Kader, „WM Vorbereitung“ (Freundschaftsspiele), Etat; WM: Werte Deutschlands neu ausgewürfelt, Länder 20-mal getauscht | gemergt (Runde 3, #54) |
| 7 | Spielmodus „nur Weltkugel“: Spielvorbereitung, Vereinssaison überspringen, Menü des Bundestrainers | gemergt (#87 über #89) |
| 8 | Paarungen Liga | gemergt (Runde 5, #128); Pixelvergleich Runde 6 (`pixel-wettbewerbe`) |
| – | Statistiken Spieler, Verein, Fairplay, WM-Statistik | Runde 8 (`statistiken`, `nationalteam`) |

- Paarungen (Liga, Playoffs, DEB-Pokal, Europapokal, WM), Freundschaftsspiele.
- Stärken (Ligen, Länderteams: Gesamt/Abwehr/Sturm, Smileys), Statistiken (Totale, Früher, Verein, Spieler, Fairplay, WM).
- DEB-Pokal (32 Teams), Europapokal (Gruppe + Endrunde), WM (2 Gruppen + K.-o.).
- Eigene Dateien: `Core/Cups*.cs`, `Core/Statistics*.cs`, `UI/Screens/Competitions/*`, `UI/Screens/Statistics/*`.

## Paket `speichern` – Laden und Sichern

Branch: `paket/speichern` · Status: Format, Dialog und automatisches Speichern gemergt (Runde 3, [archiv/runde-3.md](archiv/runde-3.md)); #80 in Runde 4 behoben (#105)

- Eigenes Spielstandformat, Laden/Sichern-Dialog wie im Original (Dateiliste, Verzeichnis, Dateiname).
- Optional: Import von Original-Spielständen `*.HOK` (Verschlüsselung in `dateiformate.md`) und Export per Vorlage (`hok-format`) – wartet auf Original-Spielstände des Nutzers.

## Später (nach v0.5)

- `livespiel` – Anzeigetafel, Reporter, Torszenen auf den Ereignissen aus `spielberechnung` (optional abschaltbar, letzter Schritt vor v1.0)
- Zusatzfunktionen nach `docs/anforderungen/zusatzfunktionen.md`
