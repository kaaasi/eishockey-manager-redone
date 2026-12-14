# Arbeitspakete

Die Portierung ist in Pakete aufgeteilt, die parallel in eigenen Chats bearbeitet werden können.
Jedes Paket hat einen Branch `paket/<name>`, eigene Dateien und klare Abnahmekriterien.
Regeln und Einrichtung: [AGENTS.md](../AGENTS.md). Den Status pflegt jedes Paket nur in seinem eigenen Abschnitt.
Abgeschlossene Runden stehen in [archiv/](archiv/) und müssen beim Einstieg nicht gelesen werden.

**Koordination:** Die Leitstelle verteilt Pakete, prüft und mergt Pull Requests und pflegt Fahrplan und Doku
(Rollen: [prozess/zusammenarbeit.md](prozess/zusammenarbeit.md)).

## Aktuelle Runde: Runde 31 – Original-Zufall, Bytevergleich, P9-Ausbau (Plan 11.12.2026, Entscheidungen und Go 11.12.2026)

Runde 30 abgeschlossen am 11.12.2026: [archiv/runde-30.md](archiv/runde-30.md). Auftrag und Entscheidungen:
[analyse/openem-uebernahme.md](analyse/openem-uebernahme.md), R30-D1 = C (alle Punkte P1–P9 vor v1.0), R30-D2 = A (Original-Zufall
ersetzt `GameRandom`), R30-D4 = A (Emulator-Harness im Referenz-Repo), R30-D6 (Windows und Linux parallel entwickeln, nur Windows
veröffentlichen).

**Inhalt Runde 31 (R30-D5 = A):** P1 Original-Zufall (inkl. N6-Quellen A061, A271, A274, A438, A452), P3 Bytevergleich HOK
(Rundreise, Diff-Befehl), P9-Ausbau (Verlaufsvergleich Original/Remake über N Tage mit fester DOS-Uhr; #1198; DOSBox übernimmt
die Systemzeit des Hosts, notfalls DOSBox Staging). Dazu die Befunde aus dem Pixelabgleich #1235–#1240 und #1219 (Pool-Kondition).

**Ausgangslage (Base `main` `1bf7987`):** `GameRandom` (Knuth-Nachbau von `System.Random`, `Core/Rng.cs`) wird in 12 Core-Dateien
erzeugt oder gesichert, rund 140 Zugstellen in 70 Core-Dateien; `LRandomCycle` ersetzt lrandom-Folgen durch Häufigkeiten
(`[APPROX]`); weitere `new Random(…)` in `Highscore.cs`, `PlayerDataWindow.cs`, `DebCupDrawLive.cs`. Das HOK enthält **keinen**
Zufallszustand (`formate/spielstand-original.md` „Zufallszustand“); das Original ruft `srand(time(0))` nur beim Programmstart
(Datei 0x25B31, Zustand DGROUP 0x5984), lrandom hat einen eigenen Langwort-Zustand (DGROUP 0xE017). Mit fester DOS-Uhr startet
das Original reproduzierbar (`analyse/dosbox-probe.md`: 08:00:00 gibt immer dieselbe Handbuchfrage). Die Rundreise HOK → Remake →
HOK erlaubt noch 72 Abweichungsregeln (`OriginalExportRoundTripTests.Allowed`; ungedeutete Bytes, Reste, Drittel-DM-Rundung,
Vorsaisonwerte), drei Stände sind ausgenommen.

**Regeln der Runde:** wie Runde 30 (Base = aktueller `main` beim Start, ein Branch `paket/<spur>`, ein PR, Teile als Commits,
höchstens drei Fortsetzungen, keine geplanten Aufgaben aus Läufen, R15-E2 = C, R21-D2 = A, Belege nach `prozess/zusammenarbeit.md`
§5 Punkt 7, kein Code aus OpenEM, keine Originaldaten oder Bilder im Code-Repo, kein `markerliste.py --write`). Zusätzlich:

- **Spielstände** dürfen bis v1.0 inkompatibel werden (R30-D1 = C); neue Schemanummer ohne Migration, Spuren mit Schemawechsel
  nacheinander mergen (`prozess/anhang.md` F).
- **Abdrücke** (`RngTwinProbeTests`, Mehrsaison-Sollwerte) ändern sich mit dem Zufall vollständig: Begründung einmal im PR, nicht
  im Code (`AGENTS.md` §2 Nr. 8); jede neue Sollzahl stammt aus einem Lauf am Head, nie aus dem Kopf.
- **Zugreihenfolge:** jeder Zug im Code mit `[ORIGINAL]` und Fundstelle aus der Zugkarte (`re-zufall`) oder `[APPROX]` mit Grund.
- Neue Befunde ohne P0/P1 als P3-Issue an `p3-reste`; P0/P1 oder Verhaltensänderung erst nach Vorlage beim Nutzer.

**Entscheidungen für den Nutzer** (Problem, Möglichkeiten, Empfehlung):

- **R31-D1 – Zuschnitt P1.** P1 berührt rund 140 Zugstellen; eine Spur hat höchstens drei Fortsetzungen, parallele Spuren
  kollidieren in den Abdrücken und im gemeinsamen Strom.
  - A) Zwei Spuren nacheinander: `zufall-kern` (Generatoren, Zustand, Protokoll, Spielstart/Import, Spielkern), dann
    `zufall-regeln` (Tagesablauf, Transfer/Kader, Saison, Wettbewerbe, Finanzen, Nationalteam, N6-Quellen). + je Spur überschaubar,
    Kern früh geprüft; − zwei Erstreviews, Abdrücke zweimal neu.
  - B) Eine Spur mit fünf Teilen. + ein Review, Abdrücke einmal; − drei Fortsetzungen reichen wahrscheinlich nicht, später Review
    eines sehr großen Diffs.
  - C) `zufall-kern`, danach drei Bereichsspuren parallel. + schneller; − Konflikte in gemeinsamen Tests und in der Zugfolge
    innerhalb eines Tages, Integrationsaufwand.
  - D) In Runde 31 nur `zufall-kern`, Rest in Runde 32 vor P2. + kleinere Runde; − verschiebt P2 und den Verlaufsvergleich.
  - **Empfehlung A:** Zugfolge eines Tages bleibt in einer Hand, Reviews bleiben prüfbar.
  - **Entscheidung Nutzer 11.12.2026: A.**
- **R31-D2 – Zufallszustand nach dem Laden eines HOK und beim Spielstart.** Das HOK enthält keinen Zustand; im Original hängt er
  an der Uhr beim Programmstart und an den Zügen bis zum Laden (u. a. Handbuchfrage, die das Remake nicht zeigt).
  - A) Wie im Original: Startzustand aus DOS-Datum und -Uhrzeit (Standard: Uhr des Rechners; `emtool` und Tests mit fester
    Uhrzeit), die Züge bis zum Laden bzw. Spielstart nach der Zugkarte verbrauchen – auch die der Handbuchfrage, ohne Anzeige.
    + Verlaufsvergleich mit DOSBox möglich, A560 wird `[ORIGINAL]`; − Züge vor dem Laden müssen vollständig belegt sein.
  - B) Wie A, aber ohne die Züge der Handbuchfrage. + einfacher; − Original und Remake laufen ab dem ersten Zug auseinander.
  - C) Fester Startwert je Import. + reproduzierbar; − nie gleich mit dem Original.
  - D) Zustand aus dem Inhalt des HOK (Prüfsumme). + ohne Uhr reproduzierbar; − ebenfalls nie gleich mit dem Original.
  - **Empfehlung A:** nur so ist der Verlaufsvergleich (P9-Ausbau, P2) zugexakt; ein Remake-Spielstand sichert den Zustand selbst.
  - **Entscheidung Nutzer 11.12.2026: A.**
- **R31-D3 – Drittel-DM (#1240, Konto/Werbung/Gehalt in der Rundreise).** N1 = B (Runde 20) führt Beträge in ganzen DM; das
  Original rechnet in Drittel-DM. Folge: 5 DM Abweichung nach einer Saison (#1240), mehrere Rundungsregeln in der Rundreise.
  - A) Intern Drittel-DM wie im Original, Anzeige wie im Original (N1 = B nur für die Anzeige). + bytegleich, Verlauf ohne
    Rundungsrauschen; − Umbau aller Beträge und Buchungen (eigene Spur `drittel-dm`).
  - B) Ganze DM bleiben; Diff und Verlaufsvergleich tolerieren Rundung. + kein Umbau; − Konten driften, Verlauf nie exakt.
  - C) Nur Konto und Verträge führen einen Drittel-Rest. + kleiner; − zwei Rechenarten nebeneinander.
  - D) Entscheidung nach dem Verlaufsvergleich (`dosbox-verlauf` Teil 2), wenn die Größe der Abweichung bekannt ist. + Entscheidung
    mit Daten; − Rundreise bleibt bis dahin mit Rundungsregeln.
  - **Empfehlung A:** Ziel der Runden 31/32 ist Zug- und Bytegleichheit; B und C lassen bekannte Abweichungen dauerhaft stehen.
  - **Entscheidung Nutzer 11.12.2026: A.**
- **R31-D4 – Ungedeutete Bytes und Reste in der Rundreise (P3).** Viele erlaubte Abweichungen sind keine Spielwerte (Reste
  gelöschter Nachrichten, Füllbytes, ungedeutete Felder).
  - A) Rohblock: der Import merkt sich ungedeutete Bytes und Reste, der Export schreibt sie zurück. + sofort bytegleich; − die
    Rohbytes veralten im Spiel, sagen nichts über Regeln.
  - B) Jedes Feld in em.exe deuten, Regelliste auf null. + vollständig; − sehr teuer, viele Felder ohne Spielwirkung.
  - C) Felder mit Spielwirkung oder Anzeige deuten (u. a. #1235–#1239), Reste und Füllbytes per Rohblock; Regelliste nur noch für
    begründete Rundungs- oder Plattformfälle. + bytegleich, Aufwand dort, wo es zählt; − zwei Wege im Import.
  - D) Regelliste bleibt, nur der Diff-Befehl kommt. + billig; − Abnahme P3 („bytegleich“) nicht erfüllt.
  - **Empfehlung C.**
  - **Entscheidung Nutzer 11.12.2026: B** (abweichend von der Empfehlung): jedes Feld deuten, Regelliste auf null; Reste und
    Füllbytes bildet das Remake so nach, wie das Original sie hinterlässt. Folge im Zuschnitt: eigene Spur `hok-felder` (Welle 3).
- **R31-D5 – Gesamtreview am Rundenende.**
  - A) Risikoorientiert durch ChatGPT wie bisher (`prozess/anhang.md` C). B) Eng: nur Zufall-Umbau, Import/Export und
    Drittel-DM. C) Keins; der Verlaufsvergleich mit dem Original ersetzt es. D) Erst nach Runde 32 zusammen mit P2.
  - **Empfehlung B:** die Runde ändert vor allem Zufall und Spielstand; der Verlaufsvergleich deckt nur geladene Stände ab.
  - **Entscheidung Nutzer 11.12.2026: B.**

**Folge:** Welle 1 `re-zufall`, `hok-bytegleich`, `dosbox-verlauf` Teil 1 parallel (Dateien disjunkt).
Welle 2 nach Merge von `re-zufall` und `hok-bytegleich`: `zufall-kern` und `drittel-dm` parallel; `zufall-kern` ändert keine
Finanz-, Vertrags- oder Transferdateien (Übergang über eine Schnittstelle vom Typ `Random`, siehe Spur), `drittel-dm` keine
Zugstellen. **Merge-Folge:** `drittel-dm` zuerst; danach rebased `zufall-kern` (Fixlauf ohne Befund) und erzeugt Abdrücke und
Mehrsaison-Sollwerte am neuen Head neu. **Schemawechsel:** jede Spur, die gespeicherten Zustand ändert (`hok-bytegleich` bei neuen
Importfeldern, `drittel-dm`, `zufall-kern`, `hok-felder`), mergt nacheinander und nimmt nach dem Rebase die nächste freie Nummer
(`prozess/anhang.md` F); in Welle 3 mergt `hok-felder` vor `zufall-regeln`, wenn beide das Schema ändern. Welle 3 `zufall-regeln` und `hok-felder` parallel (Dateien disjunkt). Welle 4 `dosbox-verlauf` Teil 2 (lokal) und `p3-reste`. Integration in der
Reihenfolge der Fertigstellung (`prozess/anhang.md` F). **Go Nutzer 11.12.2026** für alle Spuren von Runde 31 samt Folgeläufen, Modelle wie in der Tabelle; Start nach Merge des Plans.

| Spur | Welle | Inhalt | Modell (Vorschlag) | Grund |
|---|---|---|---|---|
| `re-zufall` | 1 | Zugkarte em.exe, Startzustand, N6-Quellen, #1219 Fundstelle | Opus 5.5, Review Sonnet 5.5 | Disassembly, Nachbildung als Beleg |
| `hok-bytegleich` | 1 | P3: Diff-Befehl, #1235–#1239, Rundreise bytegleich | Opus 5.5, Erstreview Opus 5.5 | Laden/Speichern, Feldkarte |
| `dosbox-verlauf` | 1 (Teil 1), 4 (Teil 2) | P9-Ausbau, #1198, lokale Session JK-NUC6CAY | Opus 5.5, Review Sonnet 5.5 | Original bedienen, Skripte |
| `zufall-kern` | 2 | P1 Teil A | Opus 5.5, Erstreview Opus 5.5 | Spielkern, Zugfolge |
| `drittel-dm` | 2 | #1240, Beträge in Drittel-DM | Opus 5.5, Erstreview Opus 5.5 | Finanzen, Saisonwechsel |
| `zufall-regeln` | 3 | P1 Teil B, #1219 | Opus 5.5, Erstreview Opus 5.5 | Spielregeln, Zugfolge |
| `hok-felder` | 3 | P3 Rest (D4 = B): alle Regeln der Rundreise deuten | Opus 5.5, Erstreview Opus 5.5 | Disassembly, Laden/Speichern |
| `p3-reste` | 4 | #1187, #1189, #1203, #1221, #1249 und neue P3 | Sonnet 5.5, Erstreview Sonnet 5.5 | Einzelpunkte, mechanisch |

Plan-Review Sonnet 5.5. Gesamtreview (D5): ChatGPT GPT-6.2 Sol (stärkstes verfügbares Modell für lange Diffs), ergänzend
Gemini 4 Hydrogen nur, falls der Nutzer eine zweite Bewertung möchte.

### Spur `re-zufall` – Zugkarte des Originals (Welle 1, P1 Grundlage)

- **Ziel:** belegte Grundlage für P1, keine Code-Änderung am Spiel.
- **Teile:** 1. **Generatoren:** Borland `rand`/`srand` (Datei 0x24DF/0x24CE, Zustand DGROUP 0x5984), `random(n)` des Originals
  (Formel), lrandom (Datei 0xBFD5, DGROUP 0xE017: Startwert und wo er gesetzt wird); `time(0)` aus DOS-Datum/-Uhrzeit (Zeitzone der
  Borland-Laufzeit). 2. **Startpfad:** alle Züge von `srand` (Datei 0x25B31) bis „Spielstand geladen“ bzw. „Spielstart“ (Titel,
  Handbuchfrage, Spielvorbereitung, Ligamischung A560). Beleg: Nachbildung sagt die Handbuchfrage für 08:00:00 aus
  `analyse/dosbox-probe.md` voraus. 3. **Zugkarte:** jede Aufrufstelle von rand/random/lrandom mit Funktion (Funktionskarte
  `re-abdeckung.md`), Bereich, Bedingung, zugehöriger Remake-Stelle; Reihenfolge der Züge innerhalb eines Tages (Tagesablauf,
  Spiele, Transfer, Saisonwechsel). 4. **N6-Quellen** A061, A271, A274, A438, A452: gemeinsamer Strom oder eigene Quelle im
  Original (R30-D2 = A). 5. **#1219:** Fundstelle der Pool-Kondition (Strain) am Saisonwechsel, Vorschlag.
- **Dateien:** `docs/analyse/zufall-zugkarte.md` (neu), `docs/analyse/zufall-zugkarte.csv` (neu, maschinenlesbar für die
  Protokolltests: Adresse, Funktion, Bereich, Generator, Remake-Stelle; keine Originalbytes), `tools/reverse-engineering/zufall/`
  (neu, Nachbildung über die Bytes von em.exe mit Ausgabe), Ergänzungen in `docs/re-abdeckung.md`. Nicht
  `docs/formate/spielstand-original.md` (Abschnitt „Zufallszustand“ ergänzt `zufall-kern`).
- **Abnahme:** Skript läuft mit `gamedata/em.exe` und gibt Zugliste und Handbuchfrage aus; jede Zeile der Zugkarte mit Datei-Adresse;
  offene Stellen als „unbelegt“ markiert (keine Lesart ohne Nachbildung, §5 Punkt 7); Review Sonnet 5.5.
- **Status:** Review, PR #1254. Teile 1, 3, 4, 5 fertig (Generatoren im Interpreter belegt; N6: alle fünf Stellen ziehen
  im Original aus dem gemeinsamen Strom, an eine Benutzerwahl gebunden; #1219 ist ein Messartefakt). Teil 2: „Spielstand
  geladen“ fertig (rand t₂ + 3 Züge, lrandom k + 370), Spielstart Reihenfolge fertig; im Interpreter gegen das Remake belegt:
  Wanderung 0x9D1B (608 lrandom-Züge), Poolverteilung 0x057E3, DEB-Pokal-Auslosung 0x341AB, Börsentag; offen 0x494EF und die
  Züge vor `srand` Nr. 3. Teil 3 fertig: CSV mit berechneten Grenzen als Ausdruck und struktureller Bedingung,
  Tagesreihenfolge 0x54C9F (statisch gelesen; Zugzahlen der Unterfunktionen außer Interpreter-Belegen unbelegt).
  Alle Teile bearbeitet, Restlücken als „unbelegt“ im Bericht; Review offen.

### Spur `hok-bytegleich` – Bytevergleich und Rundreise (Welle 1, P3)

- **Teile:** 1. `emtool hok diff <a.hok> <b.hok> [--toleranz <datei>]`: feldweise mit Namen aus der Feldkarte, Rückgabe 0/1,
  synthetischer Test. 2. Importlücken (V, Belege #1230): #1236 (Ewige Tabelle, Vereinsgeschichte, WM-Statistik; Hervorhebung des
  Managers am Zug), #1237 (Taktikwerte), #1238 (Scorer vor dem ersten Spieltag), #1239 (Zugstand und offene Nachrichten),
  #1235 (Ordnung bei Gleichstand aus den Platzfeldern, A508; em.exe lesen). 3. Regeln in `Allowed`, die Spielwerte betreffen
  (Vorsaison, Tabellen, Kader, Nachrichten), deuten und abbauen; Rest an `hok-felder`.
- **Dateien:** `src/EishockeyManager.Core/OriginalImport*.cs`, `OriginalExport*.cs`, neue Dateien für importierte Werte in Core
  (`SaveGame*.cs` nur bei neuen gespeicherten Feldern, Schema siehe Folge), `src/EishockeyManager.Tools/` (`HokDump.cs`,
  `HokCompare.cs`, neue Datei für `diff`, Aufruf in `Program.cs`/`HokArgs.cs` minimal), `docs/formate/spielstand-original.md`
  (Feldkarte, nicht Abschnitt „Zufallszustand“),
  Tests dazu; Anzeige nur, wo ein Import-Befund es verlangt (Ewige Tabelle: Hervorhebung, im PR begründen). Kein Zufall (`Rng*`).
- **Abnahme:** Regelliste kleiner, jede abgebaute Regel mit Test; Diff-Befehl mit Test;
  Bildschirmfotos `pixel-file85` für #1236–#1238 gegen die Originalbilder (`tools/pixelvergleich.py`); `--schnell`.
- **Status:** in Arbeit (PR #1255, Claude Code). Teil 1 fertig (`emtool hok diff`). Teil 2: #1237 (Anzeige „AUTOM.“ aus dem
  Vereinssatz), #1239 (Zugfolge, offene Gebote samt Meldung A706), #1238 (Statistik der Poolangebote aus dem Poolsatz), #1235
  Tabelle (Platzliste 0x5CCB, Schema 66) fertig; #1219 (Pool-Mittel der Belastung aus `emtool abgleich`) erledigt; #1236 (Ewige
  Tabelle, Bilanz, Saisonverlauf, WM-Platzfolgen; `pixel_frueher`, `pixel_verein`, `pixel_wm_statistik` pixelgleich) und #1235
  (Stärken in Satzfolge mit Tauschsortierung, Platz in den Paarungen aus 0x8288) fertig. Teil 3 fertig: Regeln `8257 +0x4D–0x4E`,
  `965B +0x18–0xE3`, `965B +0xFE–0x159` (Zuschauerverlauf der Vorsaison), `0387`, `D0E6`, `0388` (Titelträger der Vorsaison)
  abgebaut, `8257` „Tabellensätze der Vorsaison“ auf Sätze ohne Liga begrenzt; Rest an `hok-felder` (Liste in PR #1255). Spur
  fertig – Review.

### Spur `dosbox-verlauf` – Verlaufsvergleich Original/Remake (Welle 1 und 4, P9-Ausbau, lokal JK-NUC6CAY)

- **Teile:** 1. (Welle 1) #1198 B1/B2/B4; Handbuchfrage: automatisch nächste Uhrzeit (+10 s) statt Neustart, Uhrzeit im Protokoll;
  Ablauf `tage-sichern N`: Stand mit fester Uhr laden, N Tage weiter, nach jedem Tag sichern; Folge FILE-Stände mit Startuhr
  im Referenz-Repo `original/spielstaende/verlauf/` (selbst ablegen und mergen). 2. (Welle 4, nach `zufall-regeln`) Remake lädt
  denselben Stand mit derselben Startuhr, spielt N Tage, Export je Tag, `emtool hok diff` gegen das Original; Bericht erster
  abweichender Tag/Feld/Zug (Zugprotokoll), Abweichungen als Issues für Runde 32.
- **Dateien:** `tools/dosbox/**`, `docs/analyse/dosbox-verlauf.md` (neu); Szenario in `src/EishockeyManager.Tools/Scenarios/` nur
  in Teil 2.
- **Abnahme:** Teil 1: Folge über mindestens 7 Tage aus zwei Läufen mit gleicher Uhr bytegleich (Wiederholbarkeit); Teil 2: Bericht
  mit Diff je Tag; Review Sonnet 5.5.
- **Kurzaufruf (lokal, Opus 5.5):**

  > EM R31 dosbox-verlauf – Repo kaaasi/eishockey-manager-redone. Arbeite nach `docs/vorlagen/spur-start.md`. Spur:
  > `dosbox-verlauf`. Agent: Claude Code (lokal, JK-NUC6CAY). Zuerst in beiden Klonen unter `C:\Github-Repos\`
  > (`eishockey-manager-redone`, `eishockey-manager-referenz`) `git fetch origin` und `main` auf `origin/main` bringen (nur ohne
  > lokale Änderungen, sonst Rückfrage). Originaldaten aus dem Referenz-Klon; Software nur nach Rückfrage installieren; Rückfragen
  > an den Nutzer erlaubt. Bilder und Spielstände legst du selbst im Referenz-Repo ab und mergst sie selbst (Branch
  > `daten/<name>`, PR und Merge per `gh api`); Link im Code-PR; nichts davon ins Code-Repo (Regel 2.1). Besonderheiten: nur Teil 1.

- **Status:** Teil 1 fertig 11.12.2026 (#1256, Review offen): FILE52 über 8 Tage aus zwei Läufen bytegleich, Stände in
  `original/spielstaende/verlauf/file52/` (Referenz-Repo #54, gemergt), Bericht `analyse/dosbox-verlauf.md`; Zusatzauftrag
  srand-Probe für `re-zufall`: `srand` Nr. 2 = Startuhr + 2 s (5/5 Läufe), Nr. 3 offen. Teil 2 fertig 14.12.2026 (#1289):
  `verlauf-remake.ps1` + Szenario `verlauf-tag`, Diff je Tag über FILE52/8 Tage, Zustände des Originals je Tag (Referenz-Repo #55);
  erste Abweichung beim Laden (2 rand-Züge, #1290), rand-Überschuss je Tag (#1291), Ergebnisse Tag 2/4/5 (#1292), Spielzähler (#1293),
  Rundreise nach Spieltagen (#1294); #1260 Befunde 1–7 erledigt. Spur fertig – Review.

### Spur `zufall-kern` – Original-Zufall, Kern (Welle 2, P1 Teil A, R31-D1 = A)

- **Teile:** 1. Generatoren `rand`/`random(n)`/lrandom als eigene Klassen nach der Zugkarte, Zustand im Spielstand (neue
  Schemanummer), Zugprotokoll mit Bereichsnamen (`Draws.Scope("…")`, nur Test/Debug, ohne Verbrauch). 2. Startzustand nach D2
  (Spielstart, HOK-Import, `emtool`/Tests mit fester Uhr); A560. 3. Spielkern: `MatchEngine*` und Live-Spiel ziehen aus den
  Original-Strömen, `LRandomCycle` entfällt. 4. `GameRandom` aus `MatchEngine*`, Live-Spiel, Spielstart und Import entfernt (Prüfung
  im Test für diese Dateien); übrige Zugstellen ziehen über eine Übergangsschnittstelle vom Typ `Random` aus dem Original-Strom,
  ohne dass ihre Dateien geändert werden (Ablösung in `zufall-regeln`). Abdrücke nach dem Rebase auf `drittel-dm` neu.
- **Dateien:** `src/EishockeyManager.Core/Rng*.cs`, neue Dateien für Generatoren und Protokoll, `MatchEngine*.cs`, `LiveClock.cs`,
  `NewGame.cs`, `SaveGame*.cs` (Zustand), `OriginalImport.cs` (nur Startzustand), `UI/Screens/Live/LiveMatchScreen.cs` und
  `LiveReporter.cs` (A452, Zwinkern), `src/EishockeyManager.Tools/HokExport.cs` und `HokArgs.cs` (feste Uhrzeit statt `--seed`),
  `docs/formate/spielstand-original.md` (nur Abschnitt „Zufallszustand“); Rng-/Match-Tests und Abdrücke. Keine Finanz-, Vertrags-,
  Transfer- oder `Player*`-Dateien.
- **Hinweise aus Welle 1:** Startpfad und Uhr: `analyse/zufall-zugkarte.md` (rand = srand(t₂) + 3 Züge bis zur Hauptschleife) und
  `analyse/dosbox-verlauf.md` (t₂ = Startuhr + 2 s); bis zum Hauptmenü kommen zwei Züge hinzu (0x54E71, 0x44E3F), aber nur bei
  Ereignisbyte ∉ {0, 0xFF} – die Zugzahl nach dem Laden ist nicht konstant (#1260 Befund 1). t₃ (neues Spiel) ist offen: Spielstart
  mit `[APPROX]`. Schema: nächste freie Nummer nach 66.
- **Abnahme:** Nachbildung aus `re-zufall` und C#-Generator liefern für drei Uhrzeiten dieselben ersten 1.000 Züge (`[GameDataFact]`
  gegen das Skript bzw. synthetisch gegen dessen festgehaltene Ausgabe); Protokolltest;
  Mehrsaisonprobe; `--schnell`.
- **Status:** Review (PR #1266). Teil 1 fertig 11.12.2026 (Generatoren, Schema 67 → nach Rebase 68, Zugprotokoll); Teil 2 fertig
  11.12.2026 (Uhr, Startpfad, Länder- und Ligamischung aus lrandom, HOK-Import, `--uhr`; A560); Teil 3 fertig 11.12.2026
  (Spielkern aus rand/lrandom, Aufwärmen je Drittel, `LRandomCycle` entfällt); Teil 4 fertig 11.12.2026 (`GameRandom` aus
  Spielkern, Spielstart und Import entfernt, `GameState.Random` als Übergangsschnittstelle auf rand); Spur fertig – Review.
  Fixlauf 12.12.2026: auf `main` nach #1267 rebased, Schema 68, Abdrücke und Mehrsaison-Sollwerte neu; zwei Finanztests
  vergleichen in Drittel-DM (DM-Abrundung je Summe hing am Zufallsverlauf).

### Spur `drittel-dm` – Beträge in Drittel-DM (Welle 2, R31-D3 = A)

- **Teile:** 1. Beleg der Rechenstellen (Konto, Buchungen, Werbung, Gehalt, Zinsen) und Anzeige-Rundung des Originals; #1240
  nachstellen (roter Test mit A706). 2. Umbau: intern Drittel-DM wie im Original, Anzeige wie im Original; neue Schemanummer. 3. Rundungsregeln der Rundreise entfernen.
- **Dateien:** Finanz- und Vertragsdateien in Core (`Finance*.cs`, `Player.Contract.cs`, `Transfer.Contract.cs` nur
  Beträge), `Transfer*.cs` und `Player*.cs` nur Beträge, `SaveGame*.cs` (Schema), Export/Import der Beträge, Anzeige der Beträge in
  UI; keine `Rng*`- und `MatchEngine*`-Dateien, keine Zugstellen. Begründete Berührungen im PR.
- **Abnahme:** #1240 rot → grün, Mehrsaisonprobe (passiv und aktiv), Bildschirmfotos Finanzen unverändert bis auf belegte Ziffern;
  `--schnell`.
- **Status:** Teil 1 fertig (11.12.2026, #1267; Beleg `analyse/drittel-dm.md`, Tageszins einmal geteilt); Teil 2 Schritt 1 (Konto, Finanzbuch, Monatsabschluss, Gehalt, Werbung; Schema 67; A706 = 745.479 DM) und Schritt 2 (Bank, Manager-Kredite, Tageszins, Börse, Ablöse, Abfindung, Training, Anzeigesummen) und Schritt 3 (Gehaltsforderung der Verhandlung) fertig; Teil 3 fertig (Rundungsregeln `C313` und `5DC3 +0x28` entfernt bzw. verengt). Review.

### Spur `zufall-regeln` – Original-Zufall, Regeln (Welle 3, P1 Teil B)

- **Teile:** 1. Tagesablauf und Transfer/Kader. 2. Saisonwechsel, Wettbewerbe, Nationalteam, Finanzen; #1219 nach Fundstelle aus
  `re-zufall`. 3. N6-Quellen und `new Random(…)` in `Highscore.cs`, `PlayerDataWindow.cs`, `DebCupDrawLive.cs` nach der Zugkarte;
  #1261 (Meldung beim Gebot für eigene Marktspieler, em.exe 0x07355–0x073C2/0x073AB; Nutzer 11.12.2026: in dieser Spur) in Teil 1;
  Zugreihenfolge eines Tages gegen `analyse/zufall-zugkarte.csv` (Protokolltest über einen Spieltag und einen Saisonwechsel);
  Übergangsschnittstelle aus `zufall-kern` entfernt; Abdrücke neu.
- **Dateien:** Zugstellen außerhalb des Kerns in `src/EishockeyManager.Core/` (Transfer, Saison, Cups, National, Finanzen,
  Highscore), genannte UI-Dateien; Tests dazu.
- **Hinweise aus Welle 2:** P3 aus dem Erstreview `zufall-kern` (#1272: Grenzen der Übergangsschnittstelle, Prüfung „Vorlagen ≤
  Tore“ nur Vereinsspiele, Strafminuten-Spanne wieder enger); Liga-Strafminuten FILE02→03 Mittel 1.350 gegen 1.447 (Zugfolge
  prüfen); nach dem Laden zwei rand-Züge bis zum Hauptmenü bei Ereignisbyte ∉ {0, 0xFF} (0x54E71, 0x44E3F; #1260); noch aus
  `GameState.Random`: Spielabrechnung 0x544C0 (`MatchGate.cs`), Tagesform der WM-Gruppen (`CupsWorld.cs`), Lader 0x2EF1B.
- **Abnahme:** keine Verwendung von `System.Random`/`GameRandom` mehr in Core und UI-Spielregeln (Prüfung im Test); Protokolltests;
  Mehrsaisonprobe; `--schnell`.
- **Status:** fertig – Review (PR #1274). Teil 1 fertig 12.12.2026: Meldung beim Gebot auf eigene Marktspieler (#1261, 0x073AB),
  Datumswurf random(0, 3) jeder Nachricht (0x4B33E), `ContractTurnFactor` ohne `GameRandom`, simulierte Verkäuferantwort ohne
  Zufall; Abdrücke und Proben-Saaten neu. #1219 war schon geschlossen (Messartefakt, keine Codeänderung). Teil 2 fertig
  12.12.2026: Gruppenwertung zieht ab 30 Tore 30 ab (#1268, 0x30906; Tabelle, WM-Begegnung und Tagesform, Aufstiegsrunde),
  Länder- und Ligamischung am Saisonwechsel aus lrandom (0x35EDD), Gehalt am Saisonende ohne eigene Quelle. Spielabrechnung
  0x544C0, Tagesform 0x4F527 und Lader 0x2EF1B ziehen schon aus dem richtigen Strom (nur Schnittstelle, Teil 3);
  `ComputerSquadRandom` und `ComputerSquadSource` (ohne Gegenstück im Original, Spielstand) mit dem Typ `Random` in Teil 3. Teil 3
  in Arbeit 13.12.2026: `System.Random`, `GameRandom`, `OriginalStreamRandom` und `GameState.Random` aus Core und UI entfernt
  (Zugstellen über `RandomSource`, im Spiel `GameState.OriginalRandom`; Prüfung im Test), Computerkader aus eigenen
  Original-Strömen, Tests und Abdrücke neu. Teil 3 fertig 13.12.2026: Rebase nach `hok-felder`, Schema 70; N6 nach R31-E1 = D
  (Auslosung live und Zwinkern aus dem gemeinsamen Strom als Kernereignis, Bestenliste eigene Quelle `[APPROX]`); Protokolltest
  Spieltag/Saisonwechsel (`ZugprotokollTests`, Bereiche `DrawScopes`). Ergänzung `AGENTS.md` §4 (Ausnahme der Bildschirmregel)
  steht aus – Leitstelle.

### Spur `hok-felder` – Rundreise bytegleich, alle Felder gedeutet (Welle 3, P3 Rest, R31-D4 = B)

- **Teile:** 1. Ungedeutete Felder der Regelliste in em.exe deuten (Beleg: Nachbildung über die Bytes von em.exe), Feldkarte
  ergänzen. 2. Reste und Füllbytes (gelöschte Nachrichten, Pokalrunden, ungenutzte Kaderplätze, Namensreste) wie im Original
  nachbilden. 3. Ausgenommene Stände (FILE22, FILE44, FILE84A) einbeziehen; `Allowed` leer.
- **Dateien:** `src/EishockeyManager.Core/OriginalImport*.cs`, `OriginalExport*.cs`, neue Dateien für nachgebildete Reste in Core,
  `docs/formate/spielstand-original.md`, `tests/EishockeyManager.Core.Tests/OriginalExportRoundTripTests.cs` und Tests dazu;
  keine Zugstellen (`zufall-regeln`).
- **Hinweise aus Welle 1/2:** Rest-Regeln laut PR #1255 („Rest an `hok-felder`“); C313 Fernseh-Angebote Platz 5–9 (FILE09,
  FILE29–31) aus #1267; Satzfolge der Plätze ohne Liga (Satz 36–41) nach dem Saisonwechsel, Mischung 0x5644E (#1264 P3-2).
- **Abnahme:** Rundreise HOK → Remake → HOK bytegleich für alle Stände in `original/spielstaende/`; `--schnell`. Reicht die Zahl der
  Fortsetzungen nicht, Rest dem Nutzer vorlegen.
- **Status:** in Arbeit (PR #1275, Claude Code). Teil 1 begonnen: Vereinsfelder 0x1E–0x25 (Energie der Reihen), DGROUP 0xA88D
  (Anzeigereihen), 0xCAE3 (Block des Taktikbildschirms), 0x22C, 0x38B (DEB-Pokal-Finalist), Managerwert 965B+0xF0, Pokalrunden 0x5CF3/0x7AD, Monat 0xA8A0, 0xCFFB,
  Freundschaftsspiele früherer Ämter (0xD0DB ff.), Zug 0xA70E/0xA70D im Modus 1, Über-/Unterzahl des Satzes 5, Zeile 0x5CAB
  (WM-K.-o., Freundschaftsspiel), Satz 5 der Kaderplätze und Reste freigegebener Markt-Plätze (0x425B6) gedeutet, nachgebildet und
  aus `Allowed` entfernt (Schema 69; 64 → 37 Regeln). Fortsetzungen erschöpft (3 von 3): Rest 37 Regeln, Teile 2 und 3 offen –
  Entscheidung Nutzer.

### Spur `p3-reste` – gesammelte P3 (Welle 4)

- **Inhalt:** #1187, #1189, #1203, #1221, #1249 und die P3 der Runde: #1259, #1264 (nur P3-1; P3-2 an Runde 32 mit #1279),
  #1270, #1272, #1283, #1284; aus #1260 nur, was nicht `dosbox-verlauf` Teil 2 übernimmt (Skript-Randfälle, README). Nicht #1176,
  #1196, #1247, #1248 (Runde 35).
- **Dateien:** je Issue; gemeinsame Dateien nur minimal.
- **Abnahme:** je Punkt Test oder Begründung; `--schnell`.
- **Status:** Go 11.12.2026; Lauf 1 (PR #1286, Draft): erledigt #1203, #1249, #1259, #1270, #1272 (P3-1/P3-2), #1283, #1264 (P3-1),
  #1189 (Ordnerwahl nebenläufig, Meldungszeile), #1284 bewertet (Tabelle bleibt, Begründung im Code). Offen: #1187 (Klickfläche des
  Logos, Disassembly), #1221 (Pokal-/Play-off-Tage, DOSBox-Probe lokal), #1272 P3-3 (Spanne erst nach weiterer Zugablösung), #1189
  Windows-Ordnerdialog (nicht prüfbar ohne Windows), #1260-Reste (Issue #1260), #1264 P3-2 (Issue #1279).

**Ausblick (R30-D5 = A):** Runde 32 P2 (Emulator-Abgleich), Runde 33 P8, Runde 34 P5, Runde 35 P7, #1176, #1196, #1247, #1248,
Generatorlauf, Abschluss, Testversion 0.91 (Release nur Windows); ab Runde 36 Befunde des Nutzers aus 0.91, dann v1.0.

**Lokale Sessions (JK-NUC6CAY):** Kurzaufruf mit Name „EM R<Runde> <Name>“, zuerst `main` in beiden Klonen pullen, Bilder und
Spielstände selbst im Referenz-Repo ablegen und mergen (`docs/vorlagen/spur-start.md`).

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
- **Mit dem Original-Zufall (P1, N6 = A, Nutzer 16.11.2026):** eigene Zufallsquellen der Darstellung (A061, A271, A274, A438,
  A452) erneut prüfen.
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
