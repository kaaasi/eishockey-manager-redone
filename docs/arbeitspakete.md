# Arbeitspakete

Die Portierung ist in Pakete aufgeteilt, die parallel in eigenen Chats bearbeitet werden können.
Jedes Paket hat einen Branch `paket/<name>`, eigene Dateien und klare Abnahmekriterien.
Regeln und Einrichtung: [AGENTS.md](../AGENTS.md). Den Status pflegt jedes Paket nur in seinem eigenen Abschnitt.
Abgeschlossene Runden stehen in [archiv/](archiv/) und müssen beim Einstieg nicht gelesen werden.

**Koordination:** Die Leitstelle verteilt Pakete, prüft und mergt Pull Requests und pflegt Fahrplan und Doku
(Rollen: [prozess/zusammenarbeit.md](prozess/zusammenarbeit.md)).

## Aktuelle Runde: Runde 30 – Übernahmen nach dem Vergleich mit OpenEM, Welle A (Plan 06.12.2026, Entscheidungen und Go 07.12.2026)

Runde 29 abgeschlossen am 02.12.2026: [archiv/runde-29.md](archiv/runde-29.md). Stand: Testversion **0.9** veröffentlicht
(Vorabversion, Tag `v0.9`); Restliste V = 0, X = 0, D = 3; Abweichungsliste
[analyse/abweichungen-v1-stand-r29.md](analyse/abweichungen-v1-stand-r29.md).

**Auftrag (Nutzer 06.12.2026):** Übernahmen nach dem Vergleich mit OpenEM, Punkte P1–P9 in
[analyse/openem-uebernahme.md](analyse/openem-uebernahme.md), alle vor v1.0. Dazu die Befunde aus der Nutzerprobe von 0.9
(Label `nutzer-befund`; das Sammel-Issue „0.9: Befunde aus der Nutzerprobe“ legt der Befund-Chat an, Stand 07.12.2026 noch
nicht vorhanden) und #1176 (P3). **Modellwahl (Nutzer 17.11.2026):** je Lauf möglichst wenig Tokens für ein brauchbares
Ergebnis. **Läufe melden ihr Ende** per Push-Benachrichtigung (`prozess/anhang.md` F).

**Entscheidungen Nutzer 06.12.2026** (aus dem Auftrag): **N1** – P1–P9 werden übernommen, Beginn vor v1.0. **N2** – einzige
Zielplattform Windows; kein macOS, keine CI auf mehreren Systemen (ergänzt durch R30-D6). **N3** – Spielstände ab v1.0
abwärtskompatibel (P7); löst R27-D2 = B („nur das aktuelle Schema“) ab v1.0 ab.

**Entscheidungen Nutzer 07.12.2026** (Optionen im Plan-PR #1181): **R30-D1 = C** – alle Punkte P1–P9 vor v1.0; es gibt noch
keine Nutzer, Spielstände dürfen bis v1.0 inkompatibel werden (R27-D2 = B gilt bis dahin weiter, P7 deshalb als letzter Umbau
vor v1.0). **R30-D2 = A** – Original-Zufall ersetzt `GameRandom` vollständig; die Anzeigequellen aus N6 bleiben nur getrennt,
wo das Original selbst getrennt zieht (Beleg). **R30-D3 = B** – P4 als eine Spur mit drei Teilen samt `tests/`. **R30-D4 =
A** – Emulator-Harness im privaten Referenz-Repo bzw. als eigenes Werkzeug außerhalb der Pakete. **R30-D6** – Windows und
Linux werden parallel entwickelt (Build, Tests, Start), veröffentlicht wird später nur Windows. **R30-D7 = D** –
DOSBox-Probe auf dem Windows-Rechner des Nutzers (DOSBox und Tastenskript). **R30-D5 = A** – eine Welle je Runde (Ausblick
unten); Runde 35 endet mit der Testversion **0.91** statt v1.0, der Nutzer testet sie und meldet Befunde, v1.0 danach.
**Go Nutzer 07.12.2026** für alle Spuren von Runde 30 samt Folgeläufen, Modelle wie in der Tabelle; Start nach Merge des Plans.

**Regeln der Runde:**

- Base = aktueller `main` beim Start, ein Branch `paket/<spur>`, ein PR, Teile als Commits, höchstens drei Fortsetzungen; keine
  geplanten Aufgaben aus Läufen (R15-E4); fremde Tests nach R15-E2 = C; erwartete Werte fremder Tests je Testdatei begründen
  (R21-D2 = A).
- Abnahme je Spur zusätzlich nach `AGENTS.md` §5. Code-Spuren: Erstreview mit allen drei Läufen von `tools/pruefen.sh`,
  Fixläufe `--schnell`. Belege nach `zusammenarbeit.md` §5 Punkt 7.
- **Kein Code aus OpenEM** (GPL-3.0): übernommen werden Ideen und Vorgehen. Wer OpenEM liest, nennt im PR nur, welche Idee er
  übernimmt; Bezeichner, Tabellen und Kommentare werden neu geschrieben.
- Keine Originaldaten, Bilder oder Emulatorausgaben mit Originalinhalt im Code-Repo (Regel 2.1). DOSBox-Skripte dürfen ins
  Code-Repo (ohne Originaldaten); Bildschirmfotos und Spielstände daraus nur ins Referenz-Repo (Leitstelle oder Nutzer).
- Neue Befunde ohne P0/P1 als P3-Issue an den letzten Lauf der Runde; ein neuer P0/P1 oder eine Verhaltensänderung wird dem
  Nutzer vorgelegt, bevor sie umgesetzt wird.
- Kein `markerliste.py --write` in dieser Runde (Generatorlauf erst vor v1.0).
- **Nutzerbefunde (R30-D5 = A, gilt für Runden 30–35):** Befunde mit Label `nutzer-befund` kommen als Plan-Nachtrag in die
  jeweils laufende Runde, vor deren großen Umbauten.

**Folge (R30-D5 = A, eine Welle je Runde):** Welle 1 `spielordner` (P6) und `dosbox-probe` (P9, Prototyp) parallel
(Dateien disjunkt); Welle 2 `kommentare` (P4) nach Merge von Welle 1. Steht vorher das Sammel-Issue der Nutzerbefunde, kommen
deren Spuren als Plan-Nachtrag vor `kommentare`. Integration in der Reihenfolge der Fertigstellung (`prozess/anhang.md` F).

| Spur | Welle | Inhalt | Modell (Vorschlag) | Grund |
|---|---|---|---|---|
| `spielordner` | 1 | P6 | Sonnet 5.5, Erstreview Sonnet 5.5 | klein, keine Spielregel |
| `dosbox-probe` | 1 | P9 Prototyp, lokale Session auf JK-NUC6CAY | Opus 5.5, Review Sonnet 5.5 | unbekannte Umgebung, wenig Raten |
| `kommentare` | 2 | P4 (R30-D3 = B) | Sonnet 5.5, Erstreview Sonnet 5.5 | nur Kommentare und eine Prüfregel |
| `handbuch` | Nachtrag (parallel) | Abgleich Handbuch ↔ Remake | Opus 5.5, Review Sonnet 5.5 | Abgleich mit Code und em.exe, wenig Fehldeutung |
| `dosbox-belege` | Nachtrag 2 | Belege #1194/#1195 per DOSBox-Skript, lokale Session JK-NUC6CAY | Opus 5.5, Review Sonnet 5.5 | Skript erweitern, Original bedienen |
| `statistik-tabelle` | Nachtrag 2, nach `dosbox-belege` | #1194 Kacheln, #1195 Tabelle nach dem Spieltag | Opus 5.5, Erstreview Sonnet 5.5 | Ablauf nach dem Spieltag, em.exe |
| `dosbox-d-reste` | Nachtrag 3 | Belege offene D-Einträge und Handbuch-Punkte 1.3, lokale Session | Opus 5.5, Review Sonnet 5.5 | Stände herstellen, Original bedienen |
| `dosbox-pixel` | Nachtrag 3, nach `dosbox-d-reste` | Bildschirmfotos aller Bildschirme (lokal), Pixelabgleich K (Cloud) | Opus 5.5, Review Sonnet 5.5 | viele Bildschirme, Bewertung je Abweichung |
| `windows-tests` | Nachtrag 4, parallel | Testfehler unter Windows de-DE (#1191) und Groß-/Kleinschreibung, lokale Session | Sonnet 5.5, Erstreview Sonnet 5.5 | Tests und Skript, mechanisch |
| `d-reste-umsetzung` | Nachtrag 5, nach `dosbox-d-reste` | #1215–#1218 umsetzen, Marker aus `dosbox-d-reste` umstellen | Opus 5.5, Erstreview Sonnet 5.5 | Saisonwechsel und Bedienung |
| `pixel-darstellung` | Nachtrag 6, nach `dosbox-pixel` | #1231–#1234, #1241 (Darstellung aus dem Pixelabgleich) | Opus 5.5, Erstreview Sonnet 5.5 | Pixelarbeit mit Bildvergleich |
| Nutzerbefunde 0.9 | Nachtrag | Sammel-Issue | je Spur (Nachtrag) | – |

Plan-Review Sonnet 5.5.

**Ausblick (R30-D5 = A):**

| Runde | Inhalt |
|---|---|
| 31 | P1 Original-Zufall (R30-D2 = A, inkl. N6-Quellen), P3 Bytevergleich HOK, P9-Ausbau (DOSBox übernimmt die Systemzeit des Hosts; muss die Zeit in DOSBox gesetzt werden, Wechsel auf DOSBox Staging, Hinweis Nutzer 07.12.2026) |
| 32 | P2 Differentielle Tests gegen `EM.EXE` (Harness im Referenz-Repo, R30-D4 = A) |
| 33 | P8 Session-Schicht, Renderer nur lesend (je Bildschirmgruppe) |
| 34 | P5 Code nach Fachlichkeit schneiden |
| 35 | P7 Spielstände abwärtskompatibel, #1176, Generatorlauf, Abschluss, Testversion 0.91 (Release nur Windows) |
| 36 ff. | Befunde des Nutzers aus 0.91, dann v1.0 |

### Spur `spielordner` – Spielordner finden und Erststart (Welle 1, P6)

- **Befund:** Unter Windows ohne Konsole endet das Spiel stumm, wenn der Spielordner fehlt (`Desktop/Program.cs` schreibt nur auf
  `Console.Error`, Rückgabe 1). `GameData.Locate` sucht schon Argument und `gamedata` im aktuellen bzw. Programmverzeichnis und
  darüber, aber nur mit `kb` in Kleinschreibung; `GameData.cs`/`Assets.cs` erwarten `kb`, `tore`, `em.exe`, `{n}.vga` klein.
- **Teile:** 1. Dateinamen unabhängig von Groß-/Kleinschreibung auflösen (DOS-Kopien: `EM.EXE`, `KB\`); Suche zusätzlich über
  Umgebungsvariable `EM_GAMEDATA` und einen gemerkten Pfad im Benutzerordner (`%APPDATA%`, unter Linux `$XDG_CONFIG_HOME`;
  Linux wird parallel entwickelt, R30-D6).
  2. Ohne Daten im Fenster eine verständliche Meldung mit Ordnerwahl bzw. Hinweis auf README statt Ende; gewählter Pfad wird
  gemerkt. Originaltreue: Remake-Erweiterung (kein Bildschirm des Originals), im Stil der Meldungsfenster.
- **Dateien:** `src/EishockeyManager.Formats/GameData.cs`, neue Datei für die Pfadauflösung in `src/EishockeyManager.Formats/`,
  `src/EishockeyManager.UI/Assets.cs` (nur Dateinamen), `src/EishockeyManager.Desktop/` (Start), neue Datei für die Meldung in
  `src/EishockeyManager.UI/Screens/`; Tests dazu; README Abschnitt „Originaldateien bereitstellen“ (zwei Sätze).
- **Abnahme:** synthetischer Test mit großgeschriebener Kopie (temporärer Ordner, Dateinamen gespiegelt, keine Originalinhalte);
  Test „ohne Daten → Meldung, kein Ende“ auf Ebene der Startlogik; Bildschirmfoto der Meldung; `--schnell`.
- **Status:** Go 07.12.2026. Draft-PR #1185, Teil 1 und 2 umgesetzt (Branch `paket/spielordner`), Prüfung siehe PR.

### Spur `dosbox-probe` – DOSBox-Pflichtprobe automatisieren, Prototyp (Welle 1, P9 Teil 1, R30-D7 = D)

- **Frage:** Kann eine lokale Claude-Code-Session auf dem Windows-Rechner des Nutzers die Pflichtprobe (Laden einer `*.HOK`,
  Datum, Konto) per Skript ohne Klicken durchführen? Ergebnis wird dem Nutzer vor dem Ausbau gemeldet (Auftrag P9).
- **Ort (Nutzer 07.12.2026, Weg 1):** lokale Claude-Code-Session auf JK-NUC6CAY, die der Nutzer mit dem Kurzaufruf unten
  startet (kein geplanter Lauf; geplante Läufe erreichen den Rechner nicht). Klone unter `C:\Github-Repos\`
  (`eishockey-manager-redone`, `eishockey-manager-referenz`, Originaldaten dort unter `original/gamedata`). DOSBox in einer
  aktuellen Variante (Installation nur nach Rückfrage beim Nutzer); Tasten per Skript (z. B. PowerShell oder AutoHotkey, Wahl mit
  Begründung im Bericht), Bildschirmfotos aus DOSBox. Abweichung von N2 („Linux für Automatisierung“) auf Entscheidung des Nutzers.
- **Teile:** 1. Skript unter `tools/dosbox/` im Code-Repo (ohne Originaldaten): DOSBox-Konfiguration mit Autoexec (bindet
  `gamedata` und einen Spielstand-Ordner ein, startet `EM.EXE`), je Lauf neuer DOSBox-Start, Tastenfolge „Spielstand laden“,
  Bildschirmfoto, Ende; Anleitung `tools/dosbox/README.md` (Voraussetzungen, Aufruf, wo die Bilder landen). 2. Probe in der
  Session mit `EXPORT44.HOK` (Laden, Datum und Konto im Bildschirmfoto); Bilder bleiben lokal bzw. gehen per PR ins
  Referenz-Repo (Branch `daten/…`, Merge Nutzer). 3. Bericht `docs/analyse/dosbox-probe.md` (ohne Bilder): was ging, was nicht,
  Laufzeit, ob sich die DOS-Uhrzeit beim Start festlegen lässt (für P1, Runde 31; sonst DOSBox Staging), Vorschlag für den Ausbau
  und ob `emtool hok dump` die geschriebenen Stände unter Windows prüfen kann.
- **Dateien:** `tools/dosbox/` (neu), `docs/analyse/dosbox-probe.md`; im Referenz-Repo nur Bilder per Daten-PR.
- **Abnahme:** Skript läuft lokal bis zum Bildschirmfoto nach dem Laden, oder belegtes Scheitern mit Fehlermeldung; keine
  Originaldaten oder Bilder im Code-Repo; Review Sonnet 5.5 (geplanter Lauf, nur Skript und Bericht).
- **Kurzaufruf (lokal, Opus 5.5):**

  > Repo kaaasi/eishockey-manager-redone. Arbeite nach `docs/vorlagen/spur-start.md`. Spur: `dosbox-probe`. Agent: Claude Code
  > (lokal, JK-NUC6CAY). Besonderheiten: Klone unter `C:\Github-Repos\`, Originaldaten aus dem Referenz-Klon; Software nur nach
  > Rückfrage installieren; Rückfragen an den Nutzer erlaubt.

- **Status:** Teil 1–3 erledigt 07.12.2026 (lokal, Claude Code Opus 5.5): Skript `tools/dosbox/pflichtprobe.ps1` lädt `EXPORT44.HOK` ohne Klicken in rund 31 s bis zum Bildschirmfoto des Hauptmenüs; Bericht `docs/analyse/dosbox-probe.md` (DOS-Uhrzeit festlegbar, Zufall des Originals hängt daran; P3-Befund Laden über das Logo). Bilder lokal, Ablage im Referenz-Repo durch Nutzer oder Leitstelle; wartet auf Review.

### Spur `handbuch` – Abgleich des Original-Handbuchs mit dem Remake (Nachtrag 07.12.2026)

- **Anlass:** Der Nutzer hat das gescannte Handbuch (© 1993 Software 2000, 60 Seiten) bereitgestellt; es liegt im Referenz-Repo
  unter `original/handbuch/` (PDF und Texterkennung `handbuch-ocr.txt`, Referenz-PR #49). Erwartet werden Hinweise auf
  Spielabläufe, Regeln und Zahlen (z. B. Zinssätze, Bedienung der Eingabefelder).
- **Teile:** 1. Jede überprüfbare Aussage des Handbuchs (Regel, Zahl, Ablauf, Bedienung) mit gedruckter Seitenzahl erfassen und
  gegen das Remake prüfen (Code, Tests, `docs/`; bei Zweifel em.exe nach `docs/reverse-engineering.md`). Einstufung je Aussage:
  stimmt / Remake weicht ab / im Remake nicht vorhanden / Handbuch widerspricht em.exe (dann gilt em.exe, Regel „wie im
  Original“ meint das Programm) / nicht prüfbar. Texterkennung bei Zahlen und Tabellen im PDF nachprüfen. 2. Bericht
  `docs/analyse/handbuch-abgleich.md`: Tabelle der Abweichungen und Lücken zuerst, dann die bestätigten Aussagen knapp;
  Vorschlag je Abweichung (Klasse nach `restliste-v1.md`, Runde laut Ausblick). 3. Je belegte Abweichung ein Issue (Label
  `handbuch`, Fundstelle Seite und Code), kein Code.
- **Urheberrecht:** Das Handbuch ist Originalmaterial (Regel 2.1). Im Code-Repo nur sinngemäß mit Seitenangabe, höchstens kurze
  Wendungen (unter 15 Wörtern) in Anführungszeichen; keine Abschnitte, Tabellen oder Bilder abschreiben.
- **Dateien:** `docs/analyse/handbuch-abgleich.md` (neu); keine Code- oder Teständerung.
- **Abnahme:** jede Abweichung mit Handbuchseite und Code-Fundstelle (Datei:Zeile) bzw. em.exe-Adresse; Stichprobe des Reviews
  von fünf Aussagen gegen das PDF; keine wörtlichen Abschnitte; `--schnell` entfällt (nur Doku).
- **Status:** Go Nutzer 07.12.2026 (Opus 5.5); läuft unabhängig von `dosbox-probe` und `kommentare` (nur Doku).
  Stand 07.12.2026: Teile 1–3 fertig in PR #1193 (Bericht `docs/analyse/handbuch-abgleich.md`, Issues #1194–#1196), Review offen.

### Spur `dosbox-belege` – Belege für #1194 und #1195 im Original (Nachtrag 08.12.2026, E1 = D, E2 = D)

- **Entscheidung Nutzer 08.12.2026:** E1 = D (#1194 Statistik-Kacheln) und E2 = D (#1195 Tabelle nach dem Spieltag): erst per
  DOSBox-Skript im Original belegen, dann umsetzen (Spur `statistik-tabelle`).
- **Ort:** lokale Claude-Code-Session auf JK-NUC6CAY wie `dosbox-probe` (Werkzeug `tools/dosbox/`, DOSBox Staging,
  feste DOS-Uhrzeit), Start durch den Nutzer mit dem Kurzaufruf unten.
- **Teile:** 1. #1194: Spielstand laden, Menü Statistiken, nacheinander die Kacheln „Totale“, „Früher“, „Verein“ anklicken, je
  Bildschirmfoto; Ergebnis: welche Kachel öffnet welchen Bildschirm. 2. #1195: in den Einstellungen „Tabelle“ für die Ligen setzen,
  einen Spieltag spielen, jede Seite nach dem Spieltag fotografieren; mit einem Stand, in dem Manager in zwei Ligen spielen
  (z. B. FILE44 bzw. ein mit `emtool hok patch` erzeugter Stand), die Reihenfolge von Ergebnis- und Tabellenseiten je Liga
  festhalten. 3. Skript dafür wiederverwendbar erweitern (`tools/dosbox/`, Klickfolgen als Parameter oder eigene Abläufe) und
  Bericht `docs/analyse/dosbox-belege-1194-1195.md` (ohne Bilder): Ablauf, Ergebnis je Kachel bzw. Seitenfolge, Laufbelege.
- **Dateien:** `tools/dosbox/`, `docs/analyse/dosbox-belege-1194-1195.md`; Bilder und erzeugte Spielstände meldet die Session im
  PR, der Nutzer legt sie im Referenz-Repo ab.
- **Abnahme:** Laufbeleg je Teil (Befehl, Ausgabe, Bildschirmfotos im Referenz-Repo), eindeutige Zuordnung der drei Kacheln und
  der Seitenfolge nach dem Spieltag; keine Originaldaten oder Bilder im Code-Repo.
- **Kurzaufruf (lokal, Opus 5.5):**

  > Repo kaaasi/eishockey-manager-redone. Arbeite nach `docs/vorlagen/spur-start.md`. Spur: `dosbox-belege`. Agent: Claude Code
  > (lokal, JK-NUC6CAY). Besonderheiten: Klone unter `C:\Github-Repos\`, Originaldaten aus dem Referenz-Klon; Software nur nach
  > Rückfrage installieren; Rückfragen an den Nutzer erlaubt. Ins Referenz-Repo schreibst du nicht: Bilder und Spielstände
  > meldest du im PR, der Nutzer legt sie ab.

- **Status:** Teil 1–3 erledigt 08.12.2026 (lokal, Claude Code Opus 5.5, PR #1206): #1194 bestätigt (Totale → Serien, Früher → Ewige Tabelle, Verein → Verlauf), #1195 bestätigt, Seitenfolge nach dem Spieltag: alle Ergebnisseiten, dann alle Tabellen in Ligafolge 1. Liga → 2. Liga → Oberliga, Schalter je Liga; Stand FILE85 unverändert (Manager in 1. und 2. Liga). Skript `tools/dosbox/ablauf.ps1` mit Schrittlisten, Bericht `docs/analyse/dosbox-belege-1194-1195.md`; Bilder im Referenz-Repo (kaaasi/eishockey-manager-referenz#51, gemergt). Wartet auf Review.

### Spur `statistik-tabelle` – Statistik-Kacheln und Tabelle nach dem Spieltag (Nachtrag 08.12.2026, nach `dosbox-belege`)

- **Teile:** 1. #1194: Anmeldung der drei Bildschirme nach dem Beleg aus `dosbox-belege` (und em.exe 0x457E1) richten;
  Kommentare und Doku (`docs/reverse-engineering.md`, `docs/wettbewerbe.md`) nachziehen. 2. #1195: nach dem Spieltag bei
  gesetztem Schalter „Tabelle“ die Ligatabelle in der belegten Seitenfolge zeigen (em.exe 0x37889 ff., Titelzahl wie 0x4F986);
  Auslösung als Ereignis im Spielkern bzw. in der Abfolge nach dem Spieltag, nicht beim bloßen Öffnen eines Bildschirms.
- **Dateien:** `src/EishockeyManager.UI/Screens/Statistics/`, Bildschirme der Seitenfolge nach dem Spieltag und
  `GameOptions.cs` (nur Lesen des Schalters), Tests dazu, die genannten Doku-Abschnitte; gemeinsame Dateien nur minimal.
- **Abnahme:** rote Tests zuerst (Kachel öffnet falschen Bildschirm; Schalter ohne Wirkung), Bildschirmfotos gegen die Belege,
  `[ORIGINAL]` mit Fundstelle; Erstreview mit allen drei Läufen.
- **Status:** Go Nutzer 08.12.2026. Teil 1 und 2 fertig 08.12.2026 (geplanter Lauf, Claude Code Opus 5.5, Branch
  `paket/statistik-tabelle`): Kacheln Totale → Serien, Früher → Ewige Tabelle, Verein → Verlauf; Tabelle nach dem
  Ligaspieltag als `LeagueTablesStep` (`Core/MatchDayTables.cs`), angezeigt nach den Ergebnisseiten. Wartet auf Erstreview.

### Spur `dosbox-d-reste` – offene D-Einträge und Handbuch-Punkte im Original belegen (Nachtrag 08.12.2026)

- **Entscheidung Nutzer 08.12.2026:** DOSBox-Gruppen 1 (offene D), 2 (Handbuch 1.3) und 4 (Pixel K) in Runde 30, Gruppe 3
  (Verlaufsvergleich N Tage) bleibt in Runde 31 (P1/P3).
- **Ort:** lokale Claude-Code-Session auf JK-NUC6CAY (`tools/dosbox/ablauf.ps1`, feste DOS-Uhr), Start durch den Nutzer mit dem
  Kurzaufruf unten; Bilder und Stände legt die Session selbst im Referenz-Repo ab und mergt sie (Nutzer 08.12.2026).
- **Teile:** 1. Offene D aus `docs/analyse/restliste-v1.md` („offen nach v1.0“): A625 (Sperre im HOK), A706 (29er-Kader mit
  gelistetem Spieler über den Saisonwechsel), A1050 (Kaderlauf am Saisonwechsel, `hok dump` vorher/nachher), A095 (Reihenwechsel
  mit vierter Reihe, Modus 2/3), A128, A131, A132, A629, A630 (Talente, Leihende); je Eintrag Ausgangsstand (ggf.
  `emtool hok patch`), Ablaufdatei, Ergebnis, Vorschlag Klasse (X/V/K/E). 2. Offene Punkte `docs/analyse/handbuch-abgleich.md`
  1.3: H-A9, H-A15, H-B15/H-D18, H-C1, H-D17 (H-A4/H-A13/H-A18 nur, wenn ohne Zusatzaufwand). 3. Bericht
  `docs/analyse/dosbox-d-reste.md` (ohne Bilder); je belegter Abweichung ein Issue (Label `dosbox`), kein Code.
- **Dateien:** `tools/dosbox/` (Ablaufdateien, ggf. Erweiterungen), `docs/analyse/dosbox-d-reste.md`.
- **Abnahme:** je Eintrag Laufbeleg und Bild im Referenz-Repo oder begründet „nicht herstellbar“; Ergebnis eindeutig; keine
  Originaldaten im Code-Repo. Umsetzung belegter Abweichungen als Plan-Nachtrag nach Entscheidung des Nutzers.
- **Kurzaufruf (lokal, Opus 5.5):**

  > Repo kaaasi/eishockey-manager-redone. Arbeite nach `docs/vorlagen/spur-start.md`. Spur: `dosbox-d-reste`. Agent: Claude Code
  > (lokal, JK-NUC6CAY). Besonderheiten: Klone unter `C:\Github-Repos\`, Originaldaten aus dem Referenz-Klon; Software nur nach
  > Rückfrage installieren; Rückfragen an den Nutzer erlaubt. Bilder und erzeugte Spielstände legst du selbst im Referenz-Repo ab
  > und mergst sie selbst (Branch `daten/dosbox-d-reste`, PR und Merge per `gh api`); Link im Code-PR; nichts davon ins Code-Repo.

- **Status:** Go Nutzer 08.12.2026 (Opus 5.5). Umsetzung fertig 08.12.2026 (lokal, Claude Code Opus 5.5), PR #1213 wartet auf das
  Review. Bericht `docs/analyse/dosbox-d-reste.md`, Belege kaaasi/eishockey-manager-referenz#52. Abweichungen #1215 (A706),
  #1216 (H-A9), #1217 (H-C1), #1218 (H-D17), #1219 (P3 Pool-Kondition); A625, A1050, A629 X; A128/A131/A132/A630 E; A095 nicht
  herstellbar (P2-Harness).

### Spur `dosbox-pixel` – Pixelabgleich der Darstellung mit DOSBox-Bildern (Nachtrag 08.12.2026, nach `dosbox-d-reste`)

- **Ziel:** Klasse K (Darstellung, `[APPROX]`) gegen pixelgenaue Bilder des Originals statt verschobener Videobilder prüfen.
- **Teile:** 1. (lokal, JK-NUC6CAY) Ablauf „alle Bildschirme“ aus einem festen Stand (z. B. FILE85): jede Kachel und Unterseite
  des Hauptmenüs, Spieltag mit Ergebnissen und Tabelle, Saisonende-Fenster soweit herstellbar; Bilder mit Namensliste
  (Bildschirm ↔ Datei) ins Referenz-Repo (selbst mergen). 2. (Cloud, geplanter Lauf) Remake aus demselben Stand per HOK-Import
  und `emtool screens` rendern, je Bildschirm pixelweise vergleichen (Palette 6 Bit), Abweichungen den K-Einträgen der
  Markerliste zuordnen; Bericht `docs/analyse/dosbox-pixel.md` mit Tabelle Bildschirm/Abweichung/K-ID/Vorschlag; Issues nur für
  sichtbare Abweichungen, kein Code.
- **Dateien:** Teil 1 `tools/dosbox/` (Ablaufdatei), Teil 2 `docs/analyse/dosbox-pixel.md`, ggf. neues Szenario in
  `src/EishockeyManager.Tools/Scenarios/` (eigene Datei) und ein Vergleichsskript unter `tools/`.
- **Abnahme:** Liste aller aufgenommenen Bildschirme; je Bildschirm Ergebnis „pixelgleich“ oder Abweichung mit Fundstelle; keine
  Originalbilder im Code-Repo.
- **Kurzaufruf Teil 1 (lokal, Opus 5.5):** wie `dosbox-d-reste`, Spur `dosbox-pixel`, Branch `daten/dosbox-pixel`.
- **Status:** Go Nutzer 08.12.2026 (Opus 5.5); beide Teile lokal (Nutzer 08.12.2026). Fertig 10.12.2026, PR #1230: 60 DOSBox-Bilder
  (kaaasi/eishockey-manager-referenz#53), Remake-Szenarien `pixel-*`, `tools/pixelvergleich.py`, Bericht
  `docs/analyse/dosbox-pixel.md`; 8 Bilder pixelgleich, Abweichungen #1231–#1241 (Label `dosbox`).
### Spur `windows-tests` – Testfehler unter Windows beheben (Nachtrag 08.12.2026)

- **Anlass:** Unter Windows (de-DE, JK-NUC6CAY) scheitern 12 Tests unabhängig von den Spuren: 9 aus #1191 (Spracheinstellung),
  3 Spielordner-Tests, die ein Dateisystem mit Unterscheidung von Groß- und Kleinschreibung voraussetzen; `tools/pruefen.sh`
  liest die deutsche Ausgabe von `dotnet test` nicht. Linux wird parallel entwickelt (R30-D6), beide Systeme sollen grün sein.
- **Ort:** lokale Claude-Code-Session auf JK-NUC6CAY in einem eigenen Arbeitsordner (`git worktree`), parallel zu
  `dosbox-d-reste` möglich.
- **Teile:** 1. Reproduzieren (Windows-Lauf mit Liste der 12 Tests). 2. Ursache je Test; bevorzugt den Test korrigieren
  (Kultur festlegen, Dateisystem-Eigenschaft prüfen statt voraussetzen); Spielcode nur bei echtem Fehler (dann roter Test).
  3. `tools/pruefen.sh` unabhängig von der Sprache der `dotnet test`-Ausgabe (z. B. `DOTNET_CLI_UI_LANGUAGE=en` oder
  TRX-Auswertung), dazu `tools/pruefen-selbsttest.sh`.
- **Dateien:** betroffene Testdateien, `tests/**/Support/` falls nötig, `tools/pruefen.sh`, `tools/pruefen-selbsttest.sh`.
- **Abnahme:** `tools/pruefen.sh --schnell` unter Windows ohne Fehler (Tabelle im PR); Erstreview in der Cloud mit allen drei
  Läufen unter Linux und Selbsttest.
- **Kurzaufruf (lokal, Sonnet 5.5):**

  > Repo kaaasi/eishockey-manager-redone. Arbeite nach `docs/vorlagen/spur-start.md`. Spur: `windows-tests`. Agent: Claude Code
  > (lokal, JK-NUC6CAY). Besonderheiten: eigener Arbeitsordner per `git worktree` (z. B. `C:\Github-Repos\em-windows-tests`),
  > Originaldaten aus dem Referenz-Klon; Software nur nach Rückfrage installieren; Rückfragen an den Nutzer erlaubt.

- **Status:** Go Nutzer 08.12.2026 (Sonnet 5.5). PR #1212 bereit zum Erstreview (08.12.2026): Windows `--schnell` 4308/0/1; Ablösesumme und Spielstand-Zeilenende im Spielcode korrigiert, übrige Tests kultur- und dateisystemunabhängig, `pruefen.sh` erzwingt englische Ausgabe.

### Spur `d-reste-umsetzung` – belegte Abweichungen aus `dosbox-d-reste` umsetzen (Nachtrag 09.12.2026, E3 = B)

- **Entscheidung Nutzer 09.12.2026:** E3 = B – #1215 bis #1218 und die Markerumstellung noch in Runde 30; #1219
  (Pool-Kondition 146 im Original, 85–87 im Remake) nach Runde 31, weil die Ursache mit dem Original-Zufall (P1) zusammenhängen
  kann.
- **Teile:** 1. #1215 (A706, V): gelisteter Rückkehrer bei vollem Kader wird wie im Original einsortiert (letzter Platz rutscht
  auf Platz 30) statt vertragslos (`Core/Transfer.Listed.cs`, Saisonwechsel); HOK-Import und -Export übernehmen den 30. Kaderplatz
  (heute Grenze 29, `Core/OriginalImport.cs`, `Core/OriginalExport.Squads.cs`); Marker A706 umstellen; Mehrsaisonprobe.
  2. A625: `[APPROX]` in `Core/OriginalImport.cs` (Sperrbit) zu `[ORIGINAL]` mit DOSBox-Beleg (Bericht #1213); A1050 und A629
  tragen schon `[ORIGINAL]` (nichts zu tun); A128/A131/A132/A630 im Bericht als E begründet, im Code nur Kommentar, falls ein
  Marker dazu besteht; A095 bleibt D. 3. #1216 (H-A9, V): Manager in der Spielvorbereitung per Rechtsklick auf Porträt oder
  Wappenfeld entfernen, nicht auf den Namen (`UI/Screens/SetupScreen.cs`), `docs/anforderungen/bildschirme.md` nachziehen.
  4. #1217 (H-C1, K): Schuld beim Bankkredit rot (`UI/Screens/Manager/FinanceScreen.cs`), Palettenindex aus Bild bzw. em.exe
  (0x5811F ff.); Grün für Guthaben nicht umsetzen (nicht belegt). 5. #1218 (H-D17, K): Deutschland in „Stärken Länderteams“
  gelb, wenn ein Manager Bundestrainer ist (`UI/Screens/Statistics/StrengthScreen.cs`). Kein `markerliste.py --write`.
- **Läufe:** Branch `paket/d-reste-umsetzung`, ein PR; Lauf 1 Teile 1+2, Fortsetzung 1 Teile 3–5 (höchstens 3 Fortsetzungen).
- **Dateien:** `Core/Transfer.Listed.cs`, `Core/OriginalImport.cs`, `Core/OriginalExport.Squads.cs`, `UI/Screens/SetupScreen.cs`,
  `UI/Screens/Manager/FinanceScreen.cs`, `UI/Screens/Statistics/StrengthScreen.cs`, ihre Tests, `docs/anforderungen/bildschirme.md`;
  gemeinsame Dateien nur minimal mit Begründung.
- **Abnahme:** je Teil roter Test zuerst; HOK-Rundreise mit 30er-Kader; Bildschirmfotos für Teil 3–5 gegen die Belege im
  Referenz-Repo (`original/spielstaende/bilder/`, Referenz-PR #52); Mehrsaisonprobe für Teil 1; Erstreview mit allen drei Läufen.
- **Kurzaufruf (geplanter Lauf, Opus 5.5):** Spurstart nach `docs/vorlagen/spur-start.md`, Spur `d-reste-umsetzung`, mit
  Zugriffsabsatz.
- **Status:** Go Nutzer 09.12.2026 (Opus 5.5). Alle fünf Teile in Lauf 1 umgesetzt (09.12.2026, Claude Code Opus 5.5), PR #1228
  wartet auf das Erstreview. Abweichung vom Plan bei Teil 4: Grün (12) für Guthaben mit umgesetzt, weil em.exe 0x57E1A–0x57E68
  dieselbe Vorzeichenregel wie die Übersicht belegt (im Bild nicht hergestellt).

### Spur `pixel-darstellung` – Darstellungsabweichungen aus dem Pixelabgleich (Nachtrag 10.12.2026, E4 = B)

- **Entscheidung Nutzer 10.12.2026:** E4 = B – Darstellung (#1231 Infoleiste, #1232 Zahlenspalten, #1233 Knopfreihen, #1234
  Vereinszeilen, #1241 Sammelbefund) in Runde 30; Regeln und HOK-Import (#1235–#1240) mit P1/P3 in Runde 31.
- **Grundlage:** Bericht `docs/analyse/dosbox-pixel.md`, Szenarien `src/EishockeyManager.Tools/Scenarios/PixelAbgleich.cs`,
  Vergleich `tools/pixelvergleich.py`, Originalbilder im Referenz-Repo (`pixel_*.png`, Referenz-PR #53).
- **Teile:** 1. gemeinsame Bausteine zuerst (#1231 Infoleiste, #1233 Knopfreihen; Fundstellen em.exe); 2. Listen und Tabellen
  (#1232 Spalten, #1234 Zeilenfarben); 3. Einzelpunkte aus #1241. Je Teil Vorher/Nachher-Zahlen von `pixelvergleich.py` für die
  betroffenen Bilder; Unterschiede durch abweichenden Spielstand (#1235–#1240) nicht anfassen, sondern im Bericht ausweisen.
- **Dateien:** betroffene Bildschirme in `src/EishockeyManager.UI/Screens/`, `src/EishockeyManager.UI/Widgets.cs` (gemeinsame
  Datei, nur für #1231/#1233, Begründung im PR), Tests dazu, Abschnitt „Ergebnis nach Umsetzung“ in `docs/analyse/dosbox-pixel.md`
  (dort auch die Zählung pixelgleicher Bilder korrigieren: 5 plus 1 Bild mit 1 Pixel, Review #1242).
- **Läufe:** Branch `paket/pixel-darstellung`, ein PR; Lauf 1 Teil 1, Fortsetzungen Teile 2 und 3 (höchstens 3).
- **Abnahme:** je Issue roter Test zuerst (Pixeltest gegen synthetische Erwartung oder Bildschirmfoto-Test); Pixelzahlen je Bild
  vorher/nachher im PR, keine neue Abweichung in bisher gleichen Bildern; `[ORIGINAL]` mit Fundstelle; Erstreview mit allen drei
  Läufen.
- **Status:** Go Nutzer 10.12.2026 (Opus 5.5). PR #1245 (Claude Code): Teile 1–3 fertig (20 Bilder pixelgleich, vorher 5; Summe 160 863 → 58 889), bereit zum Erstreview; Verhaltenspunkte aus #1241 zur Entscheidung im PR.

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
- **Hinweis (Plan-Review #1182 P3-6):** Das Zählmuster trifft auch Fundstellen des Originals wie „Runde 0x5CF3“
  (`OriginalExport.Cups.cs`); solche Adressangaben bleiben. Die Prüfregel nimmt `Runde 0x…` aus (z. B. `Runde [0-9]+\b` ohne
  folgendes `x`).
- **Status:** Go 07.12.2026; Start erst nach Merge von Welle 1 (und ggf. der Spuren der Nutzerbefunde).
  Teile 1–4 umgesetzt auf `paket/kommentare` (Claude Code, 07.12.2026): Kommentare per Skript gesäubert (Code-Token gegen `main` gleich, `tools/markerbericht.py` gleich), Regel `AGENTS.md` §2 Nr. 8, Prüfung `tools/kommentarpruefung.py` in `tools/pruefen.sh`. Rest: Messhistorie wie „Rebase auf main …“ in einigen Tests.

### Zurückgestellt (Entscheidung Nutzer bzw. fehlende Grundlage)

- R8-A01 (Spielstände aus Spurbranches laden nicht): Spurbranches sind keine Ausgabestände.

### Vormerkungen

- **DOSBox-Aufnahme `runde-22`:** offen nur noch Sitzung 3 Nr. 1/2 (A095, A625; nach v1.0, Nutzer 01.12.2026); Sitzung 2
  aufgenommen und ausgewertet (Runde 29, `analyse/abgleich-dosbox-22c.md`), Sitzung 7 Nr. 2/3 nicht mehr nötig (A896, A912 aus
  em.exe geklärt). A706 (D): Fall in Sitzung 2 nicht eingetreten, ggf. Aufnahme ohne Leihspieler.
- **Vor v1.0 (R20-D3-Zusatz):** Abweichungsliste vorgelegt und entschieden (24.11.2026, Runde 24).
- **Letzter Schritt vor v1.0 (Nutzer 17.11.2026, #936):** Aufräumen (Runde 27), Abschlussprüfung (Runde 28) und deren Fixes
  (Runde 29) erledigt; Testversion 0.9 veröffentlicht. Nach R30-D5 = A: Testversion 0.91 in Runde 35, v1.0 danach.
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
