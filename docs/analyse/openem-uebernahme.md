# Auftrag an die Leitstelle: Übernahmen nach dem Vergleich mit OpenEM (Runde 30)

## Kurzaufruf

> Repo kaaasi/eishockey-manager-redone. Du bist die Leitstelle nach `docs/vorlagen/leitstelle-start.md`.
> Auftrag: Runde 30 planen nach der angehängten Datei `leitstelle-auftrag-openem.md` (Übernahmen nach dem Vergleich mit OpenEM,
> Beginn vor v1.0). Lege die Datei im Plan-PR als `docs/analyse/openem-uebernahme.md` ab.
> Freigabe Nutzer: Lese- und Schreibzugriff (`add_repo` access `push`) auf `kaaasi/eishockey-manager-referenz` ist ausdrücklich erteilt.
> Vertretung: –

---

## 1. Hintergrund

[OpenEM](https://github.com/Weyoune/OpenEM) (C++20/SDL2, GPL-3.0-only, Stand 1.0.0 beta 4, 14.11.2026) baut denselben
Eishockey Manager nach. Funktional ist es etwa gleich weit wie das Remake. Bei der Originaltreue der Regeln ist es methodisch
voraus:

- **Emulator-Abgleich („REAL-CODE“):** Routinen aus `EM.EXE` laufen im Unicorn-Emulator mit denselben Eingaben wie die
  C++-Regel; die Ergebnisse werden verglichen. Später kamen DOS-/BIOS-Nachbildung und Eingabeskripte für die Hauptschleife dazu.
- **Original-Zufall:** Borland-`rand()` (`seed = seed * 22695477 + 1`) und `lrandom` sind exakt nachgebaut, in derselben
  Zugreihenfolge wie das Original. Ein Zustand ist dadurch Byte für Byte mit dem Original vergleichbar.
- **Spielstand als Wahrheit:** Der Zustand ist der HOK-Byteblock; HOK lässt sich in beide Richtungen tauschen.

Das Remake vergleicht dagegen mit Videobildern, `ndisasm` und DOSBox-Ständen, und zieht seinen Zufall aus `GameRandom`
(Nachbau von `System.Random`, `src/EishockeyManager.Core/Rng.cs`). Laut `MatchEngine.LRandom.cs` ist das `[APPROX]`.
Parität ist so nur statistisch erreichbar.

**Wichtig:** Kein Code aus OpenEM kopieren (GPL-3.0). Übernommen werden Ideen und Vorgehen.

## 2. Entscheidungen des Nutzers (06.12.2026)

- **N1:** Die Punkte P1–P9 unten werden übernommen. Die Umsetzung **beginnt vor v1.0**.
- **N2:** Einzige Zielplattform ist **Windows**. Linux nur für die Entwicklungsautomatisierung (CI, Sitzungen), **kein macOS**.
  Eine CI auf mehreren Systemen ist abgelehnt.
- **N3:** Spielstände sind **ab v1.0 abwärtskompatibel** (P7). Das löst R27 A1 = B („keine Migrationen“) ab v1.0 ab. **Geändert (Nutzer 28.12.2026,
  R35-D2 = A): schon ab Testversion 0.91.**

## 3. Punkte

Pfade beziehen sich auf `main` `20c704a8` (02.12.2026). Aufwand: S/M/L. Abnahme jeweils zusätzlich nach `AGENTS.md` §5.

### P1 – Original-Zufall statt `System.Random` (L)

- **Ist:** `GameRandom : Random` bildet Knuth/.NET nach; `LRandomCycle` ersetzt korrelierte `lrandom`-Züge durch Häufigkeiten
  über den Zyklus; Nebenquellen (z. B. Finanz-, Pokal-, Vertrags-, Kaderquelle).
- **Soll:** Nur die Quellen des Originals: Borland-`rand()`/`rand(lo, hi)` und `lrandom` (Datei 0xBFD5), Zugreihenfolge wie im
  Original (`[ORIGINAL]` mit Fundstelle je Zug). Zustand im Spielstand. Zug-Protokoll mit Bereichsnamen (Test-/Debug-Haken,
  z. B. `using (Draws.Scope("Torchance"))`), damit der erste abweichende Zug sofort zu finden ist.
- **Bezug:** zieht den „Bitgenauen Zufallsmodus“ aus `docs/anforderungen/zusatzfunktionen.md` vor (siehe D2).
- **Abnahme:** keine Verwendung von `System.Random` in Core mehr; Protokolltest; Abdrücke in `RngTwinProbeTests` neu
  (Begründung einmalig im PR, nicht im Code, siehe P4).

### P2 – Differentielle Tests gegen `EM.EXE` (L)

- **Soll:** Werkzeug, das eine Funktion aus der Funktionskarte (`docs/re-abdeckung.md`) im Emulator mit gegebenem Speicher-
  und Zufallszustand ausführt und das Ergebnis neben die C#-Regel legt. Mit Originaldaten als `[GameDataFact]`; ohne Daten nicht
  registriert.
- **Reihenfolge:** zuerst Spiel-Engine (Minute, Torchance, Linienwechsel), dann die `[APPROX]`-Stellen der Regeln und die D-Fälle.
  Klasse K ist „kosmetisch“ und hat keine Priorität.
- **Ziel:** `[APPROX]` → `[ORIGINAL]` mit Testbeleg statt Lesart des Disassemblys.
- **Hinweis:** Unicorn steht unter GPLv2 (siehe D4).
- **Abhängig von:** P1 für alle Funktionen, die Zufall ziehen.

### P3 – Byte-genauer Zustandsvergleich (M)

- **Soll:** Objektmodell bleibt. HOK-Export/-Import (`OriginalExport`, `OriginalImport`) verlustfrei; `emtool`-Befehl, der zwei
  Spielstände feldweise mit Namen vergleicht (Original nach N Tagen gegen Remake nach N Tagen).
- **Abnahme:** Rundreise HOK → Remake → HOK bytegleich für die Stände in `original/spielstaende/`; Diff-Befehl mit Test.
- **Zusammen mit P1/P9:** erst dann sind ganze Verläufe vergleichbar.

### P4 – Keine Prozesshistorie im Code (M)

- **Ist:** rund 1.300 Verweise auf Spur, Runde, PR- und Review-Nummern in `src/` (z. B. `GameState.Integration.cs`,
  Doc-Kommentar von `RngTwinProbeTests` als fortlaufendes Änderungsprotokoll).
- **Soll:** Kommentare beschreiben, **was das Original tut und warum der Code es genauso macht** (Fundstelle `em.exe`). Geschichte
  steht in Git und PRs. `[APPROX]`/`[ORIGINAL]` bleiben (Regel 2.7).
- **Regel:** neue Zeile in `AGENTS.md` §2 oder §4; Prüfung per Skript (z. B. `grep` in `tools/pruefen.sh`), damit es nicht
  wiederkommt.
- **Hinweis:** reine Kommentaränderung, kann früh und parallel laufen; IDs der Markerliste (`restliste-v1.md`) erhalten.

### P5 – Code nach Fachlichkeit schneiden (L)

- **Ist:** partial-Dateien folgen oft den Spuren (`MatchEngine.*` 26, `Transfer.*` 16, `GameState.*` 14,
  `CupsNational.*` 13 Dateien).
- **Soll:** fachliche Module mit klaren Schnittstellen (z. B. Transfer, Finanzen, Nationalmannschaft, Spiel). Keine
  Riesendateien als Gegenreaktion.
- **Regel:** `AGENTS.md` §4 („neue Daten eines Pakets in eine eigene Datei“) und die Dateigrenzen in `arbeitspakete.md` anpassen.
- **Zeitpunkt:** nach P1 und P8, nicht parallel zu Spuren, die dieselben Dateien berühren.

### P6 – Spielordner finden und Erststart (S)

- **Ist:** `GameData.cs`/`Assets.cs` erwarten fest `gamedata/kb`, `tore`, `em.exe`, `{n}.vga` in Kleinschreibung. Fehlt der
  Ordner, schreibt `Desktop/Program.cs` nur auf `Console.Error` und endet mit 1. Unter Windows ohne Konsole beendet sich das
  Spiel stumm.
- **Soll:** Dateinamen unabhängig von Groß-/Kleinschreibung auflösen (DOS-Kopien haben `EM.EXE`, `KB\`, unter Linux wichtig
  für die Automatisierung); Suche neben dem Programm, Argument, Umgebungsvariable, gemerkter Pfad im Benutzerordner;
  Ordnerwahl oder verständliche Meldung im Fenster.
- **Abnahme:** Test mit großgeschriebener Kopie (synthetisch); Start ohne Daten zeigt eine Meldung statt zu enden.
- **Vor v1.0 fertig.**

### P7 – Spielstände ab v1.0 abwärtskompatibel (M)

- **Ist:** `SaveGame.Reader.cs:43–45` lehnt ältere Schemas ab.
- **Soll:** ab dem v1.0-Schema neue Felder mit Standardwerten laden, entfallene ignorieren, Prüfsumme; Test je Schemaschritt
  mit einem eingefrorenen Spielstand (synthetisch, im Repo erlaubt).
- **Vor v1.0 fertig** (sonst sind die Spielstände der ersten Nutzer beim ersten Fix verloren).

### P8 – Session-Schicht, Renderer nur lesend (L)

- **Ist:** `Screen` vereint Dialogzustand, `Update` und `Draw` und ändert `Host.Game` direkt. Die Regel „Bildschirme verändern
  keinen Spielzustand durch bloßes Öffnen“ gilt nur per Konvention.
- **Soll:** Aktionen und Tageswechsel laufen auf einer Kopie und werden erst bei Erfolg übernommen (kein halber Spieltag nach
  Abbruch oder Fehler). Zeichnen bekommt nur eine lesende Sicht (`IReadOnly…`), Eingabe getrennt.
- **Nutzen:** Regel vom Compiler erzwungen; Grundlage für die spätere moderne Grafik (`zusatzfunktionen.md`).
- **Zeitpunkt:** schrittweise je Bildschirmgruppe; vor P5 oder zusammen mit P5 planen.

### P9 – DOSBox-Pflichtprobe automatisieren (M)

- **Ist:** Pflichtproben klickt der Nutzer von Hand (`docs/vorlagen/dosbox-aufnahme.md`, zuletzt #1128/#1141/#1145).
- **Soll:** DOSBox ohne Fenster unter Linux (Xvfb). Autoexec bindet `gamedata` und einen Spielstand-Ordner ein und startet
  EM.EXE; Tasten per `xdotool`, Bildschirmfotos aus DOSBox; die geschriebenen HOK prüft `emtool hok dump` gegen den Export des
  Remakes.
- **Ort:** Workflow im **privaten** Repo `eishockey-manager-referenz` oder Claude-Sitzung mit `fetch-reference.sh`. Nie in der
  öffentlichen CI, keine Originaldaten oder Bilder im Code-Repo (Regel 2.1).
- **Eigenheiten:** DOSBox je Lauf neu starten („Keinen heutigen Spielstand laden !“). Zufall wegen `srand(time(0))` nicht
  reproduzierbar, daher nur zufallsfreie Prüfungen (Laden, Datum, Konto, Saisonende).
- **Erster Teil:** Prototyp – nimmt eine aktuelle DOSBox-Variante unter Xvfb Tasten von `xdotool` an? Ergebnis vor dem Ausbau
  dem Nutzer melden.
- **Später:** durch P2 (Emulator mit fester Uhr) abgelöst oder ergänzt.

## 4. Vorschlag für die Reihenfolge

| Welle | Punkte | Begründung |
|---|---|---|
| A | P6, P7, P4, P9 (Prototyp) | klein bzw. unabhängig, P6/P7 vor v1.0 nötig |
| B | P1, P3, P9 (Ausbau) | Grundlage für exakte Vergleiche |
| C | P2 | braucht P1 |
| D | P8, dann P5 | große Umbauten, wenn wenig andere Spuren laufen |

Die Leitstelle schneidet die Spuren, Dateigrenzen und Modelle nach den Regeln der Runde selbst (Modellwahl Nutzer 17.11.2026).

## 5. Offene Entscheidungen für den Nutzer (im Plan-PR als Optionen vorlegen)

- **D1 – Was blockiert v1.0?**
  - A) nur P6 und P7, Rest danach
  - B) zusätzlich P1–P3 (v1.0 = zugexakt)
  - C) alle Punkte

  Empfehlung: A. Die offene Runde 29 regulär abschließen; v1.0 nach P6/P7, die übrigen Punkte als v1.x.
- **D2 – Original-Zufall als Ersatz oder als Modus?**
  - A) ersetzt `GameRandom` vollständig
  - B) abschaltbarer Modus wie in `zusatzfunktionen.md`

  Empfehlung: A. Zwei Zufallswelten verdoppeln Tests und Abweichungsliste.
- **D3 – P4 in einem Zug oder je Datei mit anderen Spuren?** Empfehlung: ein eigener Zug je Projekt (Core, UI, Tools), weil es
  nur Kommentare betrifft und Konflikte sonst lange mitlaufen.
- **D4 – Wo liegt der Emulator-Harness (Unicorn, GPLv2)?**
  - A) im privaten Referenz-Repo bzw. als eigenes Werkzeug außerhalb der ausgelieferten Pakete
  - B) in `tools/` des Code-Repos

  Hängt davon ab, unter welche Lizenz das Remake gestellt wird.

## 6. Quellen

- Vergleich OpenEM/Remake (Claude Code, 06.12.2026) und Gemini-Analyse `auswertung_repos.md` (Nutzer), geprüft am Code.
- Gemini-Aussagen, die **nicht** zutreffen: „164 partial-Dateien in GameState“ (Core gesamt 163, `GameState.*` 14);
  `EM_ORIGINAL_LOOK` als Ersatz für K-Fälle (K = kosmetisch; ein solcher Schalter passt höchstens zu einem Teil der E-Fälle).
