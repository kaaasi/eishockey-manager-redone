# Arbeitspakete

Die Portierung ist in Pakete aufgeteilt, die parallel in eigenen Chats bearbeitet werden können.
Jedes Paket hat einen Branch `paket/<name>`, eigene Dateien und klare Abnahmekriterien.
Regeln und Einrichtung: [AGENTS.md](../AGENTS.md). Den Status pflegt jedes Paket nur in seinem eigenen Abschnitt.
Abgeschlossene Runden stehen in [archiv/](archiv/) und müssen beim Einstieg nicht gelesen werden.

**Koordination:** Die Leitstelle verteilt Pakete, prüft und mergt Pull Requests und pflegt Fahrplan und Doku
(Rollen: [prozess/zusammenarbeit.md](prozess/zusammenarbeit.md)).

## Aktuelle Runde: Runde 30 – Übernahmen nach dem Vergleich mit OpenEM (Welle A), Nutzerbefunde 0.9, dann v1.0 (Plan 06.12.2026, Go offen)

Runde 29 abgeschlossen am 02.12.2026: [archiv/runde-29.md](archiv/runde-29.md). Stand: Testversion **0.9** veröffentlicht
(Vorabversion, Tag `v0.9`); Restliste V = 0, X = 0, D = 3; Abweichungsliste
[analyse/abweichungen-v1-stand-r29.md](analyse/abweichungen-v1-stand-r29.md).

**Auftrag Runde 30 (Nutzer 06.12.2026):** Übernahmen nach dem Vergleich mit OpenEM, Punkte P1–P9 in
[analyse/openem-uebernahme.md](analyse/openem-uebernahme.md); Beginn vor v1.0. Dazu wie bisher die Befunde aus der Nutzerprobe
von 0.9 (Label `nutzer-befund`; das Sammel-Issue „0.9: Befunde aus der Nutzerprobe“ legt der Befund-Chat an, Stand 06.12.2026
noch nicht vorhanden), #1176 (P3) und der Generatorlauf für `restliste-v1.md` (A1050 → X). **Modellwahl (Nutzer 17.11.2026):**
je Lauf möglichst wenig Tokens für ein brauchbares Ergebnis. **Läufe melden ihr Ende** per Push-Benachrichtigung
(`prozess/anhang.md` F).

**Entscheidungen Nutzer 06.12.2026** (aus dem Auftrag): **N1** – P1–P9 werden übernommen, Beginn vor v1.0. **N2** – einzige
Zielplattform Windows; Linux nur für die Entwicklungsautomatisierung (CI, Sitzungen), kein macOS, keine CI auf mehreren
Systemen. **N3** – Spielstände ab v1.0 abwärtskompatibel (P7); löst R27 A1 = B / R27-D2 = B („nur das aktuelle Schema“) ab
v1.0 ab. **Offen** (Optionen im Plan-PR): R30-D1 (was blockiert v1.0), R30-D2 (Original-Zufall Ersatz oder Modus), R30-D3
(Zuschnitt P4), R30-D4 (Ort Emulator-Harness), R30-D5 (Rundenschnitt), R30-D6 (Folgen von N2), R30-D7 (Ort P9-Prototyp).
Der Zuschnitt unten folgt den Empfehlungen; er wird nach den Entscheidungen nachgezogen.

**Regeln der Runde:**

- Base = aktueller `main` beim Start, ein Branch `paket/<spur>`, ein PR, Teile als Commits, höchstens drei Fortsetzungen; keine
  geplanten Aufgaben aus Läufen (R15-E4); fremde Tests nach R15-E2 = C; erwartete Werte fremder Tests je Testdatei begründen
  (R21-D2 = A).
- Abnahme je Spur zusätzlich nach `AGENTS.md` §5. Code-Spuren: Erstreview mit allen drei Läufen von `tools/pruefen.sh`,
  Fixläufe `--schnell`. Belege nach `zusammenarbeit.md` §5 Punkt 7.
- **Kein Code aus OpenEM** (GPL-3.0): übernommen werden Ideen und Vorgehen. Wer OpenEM liest, nennt im PR nur, welche Idee er
  übernimmt; Bezeichner, Tabellen und Kommentare werden neu geschrieben.
- Keine Originaldaten, Bilder oder Emulatorausgaben mit Originalinhalt im Code-Repo (Regel 2.1); DOSBox-Automatisierung nur im
  privaten Referenz-Repo bzw. in Claude-Sitzungen.
- Neue Befunde ohne P0/P1 als P3-Issue an den letzten Lauf der Runde; ein neuer P0/P1 oder eine Verhaltensänderung wird dem
  Nutzer vorgelegt, bevor sie umgesetzt wird.
- Kein `markerliste.py --write` außer im letzten Lauf vor v1.0 (ein Generatorlauf).

**Folge (Empfehlung R30-D5 = A):** Welle 1 `spielordner` (P6), `spielstand-kompat` (P7), `dosbox-probe` (P9, Prototyp)
parallel (Dateien disjunkt); Welle 2 `kommentare` (P4) nach Merge von Welle 1 – laufen dann schon Spuren für die Nutzerbefunde,
erst nach deren Merge; Welle 3 Nutzerbefunde 0.9 (Spuren als Nachtrag, sobald das Sammel-Issue steht), `pruefung-karte` (#1176,
Generatorlauf), `release-v1` (Version 1.0, Windows-Paket). Integration in der Reihenfolge der Fertigstellung
(`prozess/anhang.md` F). Danach (Runden 31 ff.): Welle B P1, P3, P9-Ausbau; Welle C P2; Welle D P8, dann P5 (Auftrag §4).

| Spur | Welle | Inhalt | Modell (Vorschlag) | Grund |
|---|---|---|---|---|
| `spielordner` | 1 | P6 | Sonnet 5.5, Erstreview Sonnet 5.5 | klein, keine Spielregel |
| `spielstand-kompat` | 1 | P7 | Opus 5.5, Erstreview Opus 5.5 | Laden/Speichern, Datenverlust bei Fehlern |
| `dosbox-probe` | 1 | P9 Prototyp | Opus 5.5, Review Sonnet 5.5 | Umgebung unbekannt, wenig Raten |
| `kommentare` | 2 | P4 | Sonnet 5.5, Erstreview Sonnet 5.5 | nur Kommentare und eine Prüfregel |
| Nutzerbefunde 0.9 | 3 | Sammel-Issue | je Spur (Nachtrag) | – |
| `pruefung-karte` | 3 | #1176, Generatorlauf | Sonnet 5.5 | mechanisch |
| `release-v1` | 3 | Version 1.0, Windows-Paket (R30-D6) | Sonnet 5.5 | Workflow und Doku |

Plan-Review Sonnet 5.5.

### Spur `spielordner` – Spielordner finden und Erststart (Welle 1, P6)

- **Befund:** Unter Windows ohne Konsole endet das Spiel stumm, wenn der Spielordner fehlt (`Desktop/Program.cs` schreibt nur auf
  `Console.Error`, Rückgabe 1). `GameData.Locate` sucht schon Argument und `gamedata` im aktuellen bzw. Programmverzeichnis und
  darüber, aber nur mit `kb` in Kleinschreibung; `GameData.cs`/`Assets.cs` erwarten `kb`, `tore`, `em.exe`, `{n}.vga` klein.
- **Teile:** 1. Dateinamen unabhängig von Groß-/Kleinschreibung auflösen (DOS-Kopien: `EM.EXE`, `KB\`); Suche zusätzlich über
  Umgebungsvariable `EM_GAMEDATA` und einen gemerkten Pfad im Benutzerordner (`%APPDATA%`, unter Linux `$XDG_CONFIG_HOME`).
  2. Ohne Daten im Fenster eine verständliche Meldung mit Ordnerwahl bzw. Hinweis auf README statt Ende; gewählter Pfad wird
  gemerkt. Originaltreue: Remake-Erweiterung (kein Bildschirm des Originals), im Stil der Meldungsfenster.
- **Dateien:** `src/EishockeyManager.Formats/GameData.cs`, neue Datei für die Pfadauflösung in `src/EishockeyManager.Formats/`,
  `src/EishockeyManager.UI/Assets.cs` (nur Dateinamen), `src/EishockeyManager.Desktop/` (Start), neue Datei für die Meldung in
  `src/EishockeyManager.UI/Screens/`; Tests dazu; README Abschnitt „Originaldateien bereitstellen“ (zwei Sätze).
- **Abnahme:** synthetischer Test mit großgeschriebener Kopie (temporärer Ordner, Dateinamen gespiegelt, keine Originalinhalte);
  Test „ohne Daten → Meldung, kein Ende“ auf Ebene der Startlogik; Bildschirmfoto der Meldung; `--schnell`.
- **Status:** wartet auf Go.

### Spur `spielstand-kompat` – Spielstände ab v1.0 abwärtskompatibel (Welle 1, P7, N3)

- **Befund:** `SaveGame.Reader.cs` Z. 43–45 lehnt jedes ältere Schema ab (R27-D2 = B, Schema 65).
- **Teile:** 1. Lesepfad mit Standardwerten für neue Felder, Ignorieren entfallener Felder und klarer Meldung bei Schemas vor
  dem v1.0-Schema; Prüfsumme über den Inhalt (Meldung „beschädigt“ statt Absturz). 2. Regel für künftige Schemaschritte
  (Kurzdoku in `docs/formate/` und eine Zeile in `AGENTS.md` §4 oder §6: jeder Schemaschritt bringt einen eingefrorenen
  synthetischen Spielstand und einen Ladetest mit). 3. Eingefrorener Spielstand des v1.0-Schemas (synthetisch, im Repo erlaubt)
  und Ladetest; Probe: künstliches Schema v1.0 + 1 mit neuem Feld lädt den eingefrorenen Stand.
- **Dateien:** `src/EishockeyManager.Core/SaveGame*.cs`, neue Dateien dazu, `tests/EishockeyManager.Core.Tests/` (neue
  Testdatei, eingefrorene Stände unter einem neuen Testdatenordner), `docs/formate/` (neue Kurzdoku), `AGENTS.md` (eine Zeile,
  gemeinsame Datei, im PR begründet).
- **Abnahme:** roter Test zuerst (älteres Schema mit fehlendem Feld wird heute abgelehnt); Rundreise Schreiben → Lesen
  unverändert; Prüfsummenfehler gibt Meldung; Mehrsaisonprobe entfällt (keine Regeländerung); alle drei Läufe (Testdatenordner).
- **Hinweis:** Das v1.0-Schema ist das Schema beim Tag `v1.0`; spätere Schemaschritte in Runde 30 (Nutzerbefunde) erhöhen es
  bis dahin ohne Kompatibilitätspflicht. Ab v1.0 gilt die Pflicht auch für P1 (Zufallszustand im Spielstand).
- **Status:** wartet auf Go.

### Spur `dosbox-probe` – DOSBox-Pflichtprobe automatisieren, Prototyp (Welle 1, P9 Teil 1)

- **Frage:** Nimmt eine aktuelle DOSBox-Variante unter Xvfb Tasten von `xdotool` an, und lassen sich Laden, Datum und Konto
  einer `*.HOK` ohne Mensch prüfen? Ergebnis wird dem Nutzer vor dem Ausbau gemeldet (Auftrag P9).
- **Ort (Empfehlung R30-D7 = A):** Workflow `workflow_dispatch` im privaten Referenz-Repo (Runner mit `apt`), Skripte unter
  `tools/dosbox/` dort; PR im Referenz-Repo, Merge durch Leitstelle oder Nutzer. In den Claude-Sitzungen dieses Kontos fehlen
  `dosbox` und `xdotool` und Paketinstallationen sind gesperrt (geprüft 06.12.2026; `Xvfb` ist vorhanden).
- **Teile:** 1. Workflow: DOSBox und `xdotool` installieren, Autoexec bindet `original/gamedata` und einen Spielstand-Ordner ein,
  startet `EM.EXE`; je Lauf neuer DOSBox-Start. 2. Probe: `EXPORT44.HOK` laden (Tasten), Bildschirmfoto, Ende; Bildschirmfoto
  als Artefakt des privaten Repos. 3. Bericht `docs/analyse/dosbox-probe.md` im Code-Repo (ohne Bilder): was ging, was nicht,
  Laufzeit, Minutenverbrauch, Vorschlag für den Ausbau (Welle B).
- **Dateien:** Referenz-Repo `.github/workflows/dosbox-probe.yml`, `tools/dosbox/`; Code-Repo nur der Bericht.
- **Abnahme:** ein grüner Workflowlauf mit Bildschirmfoto nach dem Laden (Link im Bericht) oder belegtes Scheitern mit Log;
  keine Originaldaten oder Bilder im Code-Repo.
- **Status:** wartet auf Go und R30-D7.

### Spur `kommentare` – Keine Prozesshistorie im Code (Welle 2, P4)

- **Befund:** rund 1.300 Verweise auf Spur, Runde, PR- und Review-Nummern in `src/` (Core 952, UI 253, Tools 87; Muster
  `Spur |Runde [0-9]|#[0-9]{3,4}|R[0-9]{1,2}-[DE][0-9]|PR #`, 06.12.2026), weitere rund 2.400 Treffer in `tests/` (z. B.
  Doc-Kommentar von `tests/…/RngTwinProbeTests.cs`).
- **Teile (Empfehlung R30-D3 = B, ein Teil je Projekt):** 1. Core, 2. UI, 3. Tools/Formats/Desktop/Tests – Kommentare beschreiben,
  was das Original tut und warum der Code es so macht (Fundstelle em.exe); Geschichte steht in Git und PRs. `[APPROX]`/`[ORIGINAL]`
  und die IDs der Markerliste (`restliste-v1.md`, z. B. A667) bleiben. 4. Regel in `AGENTS.md` (§2 oder §4) und Prüfung in
  `tools/pruefen.sh` (z. B. `grep` mit Ausnahmeliste), dazu `tools/pruefen-selbsttest.sh`.
- **Dateien:** Kommentare in `src/**` und `tests/**` (kein Code), `AGENTS.md` (eine Regel), `tools/pruefen.sh`,
  `tools/pruefen-selbsttest.sh`.
- **Abnahme:** `git diff --stat` und ein Skript zeigen: nur Kommentarzeilen geändert (Build-Ausgabe der Assemblies ohne
  Doc-Datei gleich); Markerliste ohne `--write` unverändert (gleiche IDs, gleiche Klassen); Prüfregel schlägt bei einem
  eingefügten Verweis an; alle drei Läufe (Änderung an `tools/pruefen.sh`).
- **Status:** wartet auf Go; Start erst nach Merge von Welle 1.

### Welle 3 – Nutzerbefunde 0.9, Abschluss, v1.0

- **Nutzerbefunde:** Spuren nach Bereich als Plan-Nachtrag, sobald das Sammel-Issue steht (Optionen nach der Regel „Problem +
  3–5 Möglichkeiten + Empfehlung“).
- **`pruefung-karte`:** #1176 (P3, Verdacht), gesammelte P3 der Runde, Generatorlauf (`markerliste.py --write`, A1050 → X).
- **`release-v1`:** Version 1.0, `CHANGELOG.md` `[1.0]`, Release-Workflow nur Windows x64 (R30-D6), README „Installation“;
  Tag per Workflow nach Merge.

### Zurückgestellt (Entscheidung Nutzer bzw. fehlende Grundlage)

- R8-A01 (Spielstände aus Spurbranches laden nicht): Spurbranches sind keine Ausgabestände.

### Vormerkungen

- **DOSBox-Aufnahme `runde-22`:** offen nur noch Sitzung 3 Nr. 1/2 (A095, A625; nach v1.0, Nutzer 01.12.2026); Sitzung 2
  aufgenommen und ausgewertet (Runde 29, `analyse/abgleich-dosbox-22c.md`), Sitzung 7 Nr. 2/3 nicht mehr nötig (A896, A912 aus
  em.exe geklärt). A706 (D): Fall in Sitzung 2 nicht eingetreten, ggf. Aufnahme ohne Leihspieler.
- **Vor v1.0 (R20-D3-Zusatz):** Abweichungsliste vorgelegt und entschieden (24.11.2026, Runde 24).
- **Letzter Schritt vor v1.0 (Nutzer 17.11.2026, #936):** Aufräumen (Runde 27), Abschlussprüfung (Runde 28) und deren Fixes
  (Runde 29) erledigt; Testversion 0.9 veröffentlicht, v1.0 nach den Fixes aus der Nutzerprobe (Runde 30).
- **Testlücke Gesamtreview #848:** Speichern/Laden mitten in einer angehaltenen Live-Paarung (über die Oberfläche nicht
  erreichbar; prüfen, sobald ein Speicherweg im Live-Spiel dazukommt).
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
