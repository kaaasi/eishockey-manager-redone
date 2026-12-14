# Arbeitspakete

Die Portierung ist in Pakete aufgeteilt, die parallel in eigenen Chats bearbeitet werden können.
Jedes Paket hat einen Branch `paket/<name>`, eigene Dateien und klare Abnahmekriterien.
Regeln und Einrichtung: [AGENTS.md](../AGENTS.md). Den Status pflegt jedes Paket nur in seinem eigenen Abschnitt.
Abgeschlossene Runden stehen in [archiv/](archiv/) und müssen beim Einstieg nicht gelesen werden.

**Koordination:** Die Leitstelle verteilt Pakete, prüft und mergt Pull Requests und pflegt Fahrplan und Doku
(Rollen: [prozess/zusammenarbeit.md](prozess/zusammenarbeit.md)).

## Aktuelle Runde: Runde 32 – Emulator-Abgleich P2 (Plan 14.12.2026, Entscheidungen offen)

Runde 31 abgeschlossen am 14.12.2026: [archiv/runde-31.md](archiv/runde-31.md). Auftrag:
[analyse/openem-uebernahme.md](analyse/openem-uebernahme.md) P2 (R30-D5 = A: Runde 32 P2), R30-D4 = A (Harness außerhalb der
ausgelieferten Pakete).

**Inhalt Runde 32:** P2 Emulator-Abgleich; als erster Auftrag die Abweichungen aus dem Verlaufsvergleich #1290–#1294 (R31-E3 = B:
Züge nach dem Laden, doppelt so viele rand-Züge je Ereignistag, abweichende Spielergebnisse, Spielzähler, Rundreise nach Spieltag);
Rest der HOK-Rundreise #1279 (37 Regeln, Teil 3; R31-E2 = C) mit Hilfe des Emulators; P3 #1296. Grundlage: Zugkarte
(`analyse/zufall-zugkarte.*`), Verlauf FILE52 (`analyse/dosbox-verlauf.md`, Referenz-Repo `original/spielstaende/verlauf/`),
`emtool hok diff`, Szenario `verlauf-tag`.

**Ausgangslage (Base `main` `89b6f4d`):** Es gibt einen eigenen kleinen 8086-Interpreter in Python
(`tools/reverse-engineering/zufall/cpu.py`, 573 Zeilen, ohne Zusatzpakete): lädt das Programmbild von em.exe unverschoben, führt
einzelne Funktionen samt Overlay-Code aus, Belege u. a. Wanderung 0x9D1B, Poolverteilung 0x057E3, DEB-Pokal-Auslosung 0x341AB,
Spielerwert 0x49D36. Er kennt nur die bisher gebrauchte 8086-Teilmenge und keinen Spielstand im Speicher. Unbelegt sind die
Zugzahlen des Spieltags 0x36B5D (59 random- und 61 lrandom-Stellen je Aufruf), von 0x3F833, 0x39DEC und 0x3ED01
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
- **Emulator als Beleg:** Wer eine Zugfolge oder einen Originalwert mit dem Emulator belegt, nennt Funktion, Eingangszustand
  (Spielstand bzw. synthetisch, rand/lrandom) und Ausgabe; Emulator-Ergebnis schlägt Lesart (`zusammenarbeit.md` §5 Punkt 7).
  Bricht der Emulator an einem unbekannten Befehl ab, wird der Befehl ergänzt, nie geraten.
- **Lange Testläufe** (Emulator über ganze Tage) bei Bedarf lokal auf JK-NUC6CAY (Nutzer 13.12.2026); dann Kurzaufruf
  „Lokale Session“ im Übergabekommentar, die Leitstelle gibt ihn dem Nutzer.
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
- **R32-D4 – Abnahme des Verlaufs.**
  - A) Verlauf FILE52 über 8 Tage (Modus einzeln): rand- und lrandom-Zustand nach jedem Tag gleich, 0 neue Felder im Diff, Rundreise
    TAG01–08 bytegleich; Reste nach Ausschöpfen der Fortsetzungen als Vorlage an den Nutzer. + messbares Ziel „zugexakt“; − kann
    mehr als eine Runde brauchen.
  - B) Nur Zufallszustände gleich, Feldreste als Issues. + sicher erreichbar; − Spielzähler und Felder bleiben offen.
  - C) Nur die Tage mit gleichen Ligaergebnissen müssen feldgleich sein. − verdeckt #1292.
  - D) A und zusätzlich ein zweiter Verlauf mit Saisonwechsel-Tag. + deckt Saisonwechsel ab; − neue DOSBox-Aufnahme, größer.
  - **Empfehlung A;** D als erster Auftrag von Runde 33, falls A erreicht ist.
- **R32-D5 – Gesamtreview am Rundenende.**
  - A) Risikoorientiert durch ChatGPT (`prozess/anhang.md` C). B) Eng: Emulator-Harness (Befehlstreue, Speicherbild), Spieltag-Züge,
    Import nach dem Laden. C) Keins; der Verlaufsvergleich (D4) ersetzt es. D) Erst nach Runde 33 zusammen mit P8.
  - **Empfehlung B:** der Verlaufsvergleich prüft nur FILE52; das Review prüft, ob der Harness nicht dieselben Fehler wie das
    Remake mitmacht.

**Folge (bei Empfehlung):** Welle 1 `emu-kern`, `laden-zuege`, `hok-felder-2` Teil 1 parallel (Dateien disjunkt). Welle 2 nach
Merge von `emu-kern`: `spiel-zuege`, `hok-felder-2` Teile 2–3, `approx-inventur`. Welle 3: `dosbox-verlauf` Teil 3 (lokal) und
`p3-reste`. **Merge-Folge:** `laden-zuege` vor `hok-felder-2` (beide `OriginalImport*`); Spuren mit Schemawechsel nacheinander;
sonst Reihenfolge der Fertigstellung (`prozess/anhang.md` F). Start erst nach Go des Nutzers und Merge des Plans.

| Spur | Welle | Inhalt | Modell (Vorschlag) | Grund |
|---|---|---|---|---|
| `emu-kern` | 1 | P2 Kern: C#-Interpreter, Speicherbild aus HOK, Zugprotokoll, erster Abgleich 0x36B5D | Opus 5.5, Erstreview Opus 5.5 | Disassembly, Test-Infrastruktur |
| `laden-zuege` | 1 | #1290 Züge 0x54E71/0x44E3F nach dem Laden | Opus 5.5, Erstreview Opus 5.5 | Import, Zugfolge (klein) |
| `hok-felder-2` | 1 (Teil 1), 2 (Teile 2–3) | #1294, #1279 Rest, #1264 P3-2 | Opus 5.5, Erstreview Opus 5.5 | Laden/Speichern, Disassembly |
| `spiel-zuege` | 2 | #1291, #1292, #1293; Spiel-Engine `[APPROX]` | Opus 5.5, Erstreview Opus 5.5 | Spielkern, Zugfolge |
| `approx-inventur` | 2 | D3 = B: Liste aller `[APPROX]` | Opus 5.5, Review Sonnet 5.5 | Zuordnung zur Funktionskarte, Urteil |
| `dosbox-verlauf` | 3 | Teil 3: Nachmessung FILE52, #1296 (lokal JK-NUC6CAY) | Opus 5.5, Review Sonnet 5.5 | Original bedienen, Bewertung |
| `p3-reste` | 3 | #1187, #1189, #1221, #1272 P3-3, #1288 und neue P3 | Sonnet 5.5, Erstreview Sonnet 5.5 | Einzelpunkte, mechanisch |

Plan-Review Sonnet 5.5 (reiner Doku-PR). Gesamtreview (D5): ChatGPT GPT-6.2 Sol (stärkstes verfügbares Modell für lange Diffs
und Interpreter-Code), ergänzend Gemini 4 Hydrogen nur, falls der Nutzer eine zweite Bewertung möchte.

### Spur `emu-kern` – Emulator-Harness in C# (Welle 1, P2 Kern, R32-D1)

- **Ziel:** Funktionen von em.exe mit gegebenem Speicher- und Zufallszustand ausführen und neben die C#-Regel legen.
- **Teile:** 1. **Interpreter:** `cpu.py` als eigener C#-Code (8086-Teilmenge, unbekannte Befehle brechen ab), Programmbild
  unverschoben, Overlays wie `zufall.py` (Segment 0x7000), Fernaufrufe umleitbar, INT 21h über Haken; Selbsttest gegen die
  Belege von `zufall.py pruefen` (Generatoren, Wanderung 0x9D1B, Poolverteilung 0x057E3, Spielerwert 0x49D36). 2. **Speicherbild:**
  HOK nach der Feldkarte (`formate/spielstand-original.md`) in DGROUP und far-Tabellen schreiben, wie das Original es beim Laden
  tut (Ladefunktion im Emulator ausführen, wenn möglich, sonst Feldkarte; Beleg: nach dem Laden lesen die Getter dieselben Werte
  wie `emtool hok dump`). 3. **Haken:** rand/lrandom-Zustand setzen und lesen, Zugprotokoll mit Aufrufstelle (Datei-Adresse aus
  der Zugkarte), Schreibhaken je Adressbereich (für `hok-felder-2`), Platzhalter für Bildschirm/Eingabe/Ton ohne Zug (wie
  `ablauf.py`). 4. **Erster Abgleich:** ein Ligaspiel 0x36B5D aus FILE52 mit dem Zustand des Originals vor Tag 1
  (`original-zustand/`): Zugzahl rand/lrandom und Ergebnis gegen den Verlauf (TAG01), Zugprotokoll je Aufrufstelle als Datei;
  `[GameDataFact]` neben `MatchEngine`; Ergebnis als Abschnitt in `docs/analyse/emulator-abgleich.md` (neu).
- **Dateien:** `tests/EishockeyManager.Emulation.Tests/**` (neu), Eintrag in `EishockeyManager.slnx` (minimal, begründet),
  `tools/pruefen.sh` nur wenn das neue Projekt sonst nicht läuft (dann `pruefen-selbsttest.sh`), `docs/analyse/emulator-abgleich.md`
  (neu), `docs/reverse-engineering.md` (Abschnitt Emulator). Nicht `src/**` (keine Regeländerung), nicht `tools/reverse-engineering/zufall/`.
- **Abnahme:** Selbsttest gleich mit den Python-Belegen; Speicherbild-Test für FILE52; Abgleich 0x36B5D mit Zugprotokoll; ohne
  Originaldaten nicht registriert; alle drei Läufe von `tools/pruefen.sh` (neues Testprojekt); Laufzeit des Projekts im PR.
- **Status:** offen (Go ausstehend).

### Spur `laden-zuege` – Züge nach dem Laden (Welle 1, #1290)

- **Teile:** 1. Roter Test: Zustand nach dem Laden von FILE52 mit Uhr 08:00:12 = `0xB7F391E9`. 2. Tagesfunktion je Manager
  `random(0, M + 2)` (Datei 0x54E71) und Menüaufbau `random(85, 115)` (Datei 0x44E3F) bei Ereignisbyte ∉ {0, 0xFF} samt Wirkung
  (Listenwechsel, Gehaltsfaktor) wie im Original (`analyse/zufall-zugkarte.md` Schritte 3, 4); Markierungstag ohne die Züge.
- **Dateien:** `src/EishockeyManager.Core/OriginalImport*.cs`, Zugstellen der beiden Schritte (nur Aufruf), Tests dazu. Nicht
  `OriginalExport*.cs`, keine Feldkarte.
- **Abnahme:** Abnahme aus #1290; Rückschaltprobe; `--schnell`.
- **Status:** offen (Go ausstehend).

### Spur `hok-felder-2` – Rundreise nach Spieltagen und Rest (Welle 1/2, #1294, #1279, R31-D4 = B)

- **Teile:** 1. (Welle 1) Stände nach Spieltagen in die Rundreise aufnehmen (TAG01–08 aus `original/spielstaende/verlauf/file52/`):
  Vereinssätze 9657 +0x2F–0x33, Angriff des letzten Spiels, Kaderplätze `Sperre (Markt)` und `+0x1B`, Tabellensätze `Wert je
  Land`; Spielerpool `Spiele` nur, soweit es Import/Export ist (Zählregel an `spiel-zuege`). 2. (Welle 2, nach Merge `emu-kern`)
  restliche 37 Regeln mit Schreibhaken im Emulator (Vorarbeit je Regel in #1275, #1279), #1264 P3-2. 3. FILE22, FILE44, FILE84A;
  `Allowed` leer.
- **Dateien:** wie `hok-felder` in Runde 31 (`OriginalImport*.cs` nach `laden-zuege`, `OriginalExport*.cs`, neue Core-Dateien für
  Reste, `formate/spielstand-original.md`, `OriginalExportRoundTripTests.cs` und Tests dazu); im Emulator-Projekt nur neue Testdateien.
- **Abnahme:** Rundreise bytegleich für alle Stände in `original/spielstaende/` und `verlauf/file52/`; `--schnell`. Reichen die
  Fortsetzungen nicht, Rest dem Nutzer vorlegen.
- **Status:** offen (Go ausstehend).

### Spur `spiel-zuege` – Spieltag zugexakt (Welle 2, #1291–#1293)

- **Teile:** 1. Zugprotokoll des Originals (Emulator, je Aufrufstelle) gegen das Remake-Protokoll für Tag 1 und 2 von FILE52:
  erste abweichende Stelle je Bereich („Spieltag“, „Takt“, „Tagesabschluss“); Zugzahlen von 0x36B5D, 0x3F833, 0x39DEC, 0x3ED01 in
  der Zugkarte belegen. 2. Remake-Zugfolge des Spieltags wie im Original (Minute, Torchance, Linienwechsel; `[APPROX]` → `[ORIGINAL]`
  mit Vergleichstest). 3. Spielzähler (#1293): wer ein Spiel angerechnet bekommt (Kader, Pool, Reihen). 4. Tage 2, 4, 5, 6
  (#1292) im Emulator nachprüfen.
- **Dateien:** `src/EishockeyManager.Core/MatchEngine*`, Statistikzählung des Spiels, `analyse/zufall-zugkarte.*` (nur Ergänzung der
  Zugzahlen), Tests dazu und neue Testdateien im Emulator-Projekt. Nicht `OriginalImport/Export*`.
- **Abnahme:** Emulator-Vergleichstest für mindestens ein Liga-, ein Pokal- und ein Play-off-Spiel; Verlauf Tag 1–8 in
  `verlauf-tag` (Szenario) mit gleichen Zuständen, soweit in der Cloud messbar; Mehrsaisonprobe; Abdrücke neu; `--schnell`.
- **Status:** offen (Go ausstehend).

### Spur `approx-inventur` – Liste aller `[APPROX]` (Welle 2, R32-D3 = B)

- **Teile:** 1. Je `[APPROX]` in `src/**`: Datei/Zeile, Funktion der Funktionskarte, Grund, „emulatorprüfbar ja/nein“, Aufwand S/M/L.
  2. Gruppierung nach Bereich, Vorschlag der Reihenfolge für spätere Runden (Bezug #1276).
- **Dateien:** `docs/analyse/approx-inventur.md` und `.csv` (neu). Kein Code.
- **Abnahme:** Zahl der Zeilen = Zahl der Marken am Base-Head (Skript im PR); Review Sonnet 5.5.
- **Status:** offen (Go ausstehend).

### Spur `dosbox-verlauf` – Teil 3 Nachmessung (Welle 3, lokal JK-NUC6CAY)

- **Teile:** 3. Verlauf FILE52 über 8 Tage gegen den neuen `main` messen (Modus einzeln), Werte statt Untergrenze („neu“), #1296
  V-01–V-03; Bericht in `analyse/dosbox-verlauf.md`; Abweichungen als Issues.
- **Dateien:** `tools/dosbox/**`, `docs/analyse/dosbox-verlauf.md`, Szenario `verlauf-tag` (nur #1296 V-03).
- **Abnahme:** Abnahme D4; Review Sonnet 5.5.
- **Status:** offen (Go ausstehend); Kurzaufruf „Lokale Session“ nach Merge der Welle 2.

### Spur `p3-reste` – gesammelte P3 (Welle 3)

- **Inhalt:** #1187, #1221, #1272 P3-3 und die P3 der Runde; #1189 und #1288 nur mit Windows-Probe (sonst lokale Session).
- **Dateien:** je Issue; gemeinsame Dateien nur minimal.
- **Abnahme:** je Punkt Test oder Begründung; `--schnell`.
- **Status:** offen (Go ausstehend).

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
