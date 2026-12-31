# Arbeitspakete

Die Portierung ist in Pakete aufgeteilt, die parallel in eigenen Chats bearbeitet werden können.
Jedes Paket hat einen Branch `paket/<name>`, eigene Dateien und klare Abnahmekriterien.
Regeln und Einrichtung: [AGENTS.md](../AGENTS.md). Den Status pflegt jedes Paket nur in seinem eigenen Abschnitt.
Abgeschlossene Runden stehen in [archiv/](archiv/) und müssen beim Einstieg nicht gelesen werden.

**Koordination:** Die Leitstelle verteilt Pakete, prüft und mergt Pull Requests und pflegt Fahrplan und Doku
(Rollen: [prozess/zusammenarbeit.md](prozess/zusammenarbeit.md)).

## Aktuelle Runde: Runde 35 – Spielstände abwärtskompatibel P7 und Testversion 0.91 (Plan, Entscheidungen und Go 28.12.2026)

Runde 34 abgeschlossen am 28.12.2026: [archiv/runde-34.md](archiv/runde-34.md). Auftrag:
[analyse/openem-uebernahme.md](analyse/openem-uebernahme.md) P7 (R30-D5 = A: Runde 35 P7 und Testversion 0.91).

**Inhalt:** Hauptthema ist P7. Davor werden alle Reste aus Runde 34 aufgeräumt (R35-D1 = D) und die für Runde 35 zugesagten Punkte
umgesetzt (#1196, #1247, #1248); die Reste des Umbaus P5 folgen neben und nach P7. Die RE-Spur „Zweigabdeckung“ (#1276) läuft
daneben, ohne Spielcode zu ändern. Am Ende stehen Generatorlauf, Gesamtreview und Testversion 0.91 (nur Windows). v1.0 folgt nach den Befunden aus 0.91, nicht in dieser Runde.

**Ausgangslage (Base `main` `e1f1cfc`):**

- Spielstand: Schema 77. `SaveGame.Load` nimmt nur 77 und 76 an; für 76 steht ein Einzelfall in `Reader.ReadFields`
  (`Manager.Scrolling`). Fehlt ein Feld oder ist eins unbekannt, gilt die Datei als beschädigt. Eine Prüfsumme gibt es nicht.
- Risiko beim Weglassen alter Felder: Objekte tragen fortlaufende Nummern, spätere Stellen verweisen darauf (`$id`, `$ref`). Wird
  ein entfallenes Feld übersprungen, fehlen seine Nummern, und der Rest der Datei lädt nicht mehr.
- Version 0.9 schrieb Schema 65; diese Stände lädt schon `main` nicht mehr.
- Markerliste: 238 Stellen ohne Klasse, dazu viele Klassen zu entfallenen Stellen (`markerliste.py` endet mit Rückgabe 1).
- Funktionskarte: 679 Funktionen, davon 360 „umgesetzt“, 4 „genähert“, 98 „dokumentiert“, 217 „unbekannt“ (22 von 310 KB). „Umgesetzt“
  zählt je Funktion, nicht je Zweig (#1276).
- `release.yml` baut noch Windows- und Linux-Pakete, `Version` ist 0.9.

**Regeln der Runde:** Base = aktueller `main` beim Start, ein Branch `paket/<spur>`, ein PR, Teile als Commits, höchstens drei
Fortsetzungen (Prüfpunkt der Leitstelle nach der zweiten), keine geplanten Aufgaben aus Läufen, R15-E2 = C, R21-D2 = A, Belege nach
`prozess/zusammenarbeit.md` §5 Punkt 7, Mitschnitt schlägt Lesart, kein Code aus OpenEM, keine Originaldaten oder Bilder im Code-Repo.
`markerliste.py --write` und `funktionskarte.py --write` nur in `version-091`. Zusätzlich:

- **Schemawechsel** vor `spielstand-stufen` nur in `saison-reste`, den `funde`-Spuren und `export-reste`; jede nimmt beim Rebase die nächste freie
  Nummer (`Spielstand/SaveGame*.cs` nur Schemanummer und Vorgänger: ältere Stände melden „falsche Version“, nicht „beschädigt“). Danach nur noch mit Umstellungsschritt.
- **Umbauspuren** (`p5-spieler`, `p5-schnitt-2`) ändern kein Verhalten: `tools/umbau-nachweis/nachweis.py` meldet gegen die Base der Spur
  im vollen Vergleich keinen Unterschied (`tag.ems` bytegleich, ohne `--schemaunabhaengig`). Verschieben und inhaltliche Änderung stehen nie im selben Commit.
- **Funde bündeln:** weitere Unterschiede zum Original werden Issues und dem Nutzer einmal am Rundenende vorgelegt; sofort nur P0/P1.
- **Verlauf:** FILE52 Tag 1–8 bleibt bei 0 Feldern, FILE84 Tag 1–6 und `file80-weltkugel` haben je Tag nicht mehr Felder als auf der Base; Zugfolgen gleich. Ausnahme
  `file80-weltkugel`: Felder des Verlaufs, die R35-E3 bewusst ändert, einzeln im PR genannt.

**Entscheidungen** (Problem, Möglichkeiten, Empfehlung):

- **R35-D1 – Reste aus Runde 34: Was kommt noch vor 0.91?** Offen sind drei Gruppen. (1) Unterschiede zum Original nach dem
  Saisonwechsel, die im Spiel wirken **können**: Teamwerte Deutschlands (#1407), Saisonverlauf für die Bestenliste (#1408, #1429),
  Energie der Kaderplätze (#1410), Aufstellung im Modus „nur Weltkugel“ (#1430), ein Wert, der nach dem Laden anders weiterläuft (#1437),
  Reihenfolge der Nachrichten (#1414). (2) Unterschiede, die nach heutigem Stand nur im Export für das DOS-Spiel stehen (#1409, #1411,
  #1428), und die Strafbank (#1412), für die erst ein Mitschnitt fehlt. (3) Reste des Umbaus P5: Schreibschutz für Spieler, statische Felder,
  Unter-Namensräume, eigene Projekte; ohne Wirkung im Spiel und ohne Änderung am Spielstandformat (statische Felder, für die
  das nicht geht, bleiben).
  In jedem Fall dabei: der unzuverlässige Test #1487 und die P3 ohne Verhaltensänderung aus #1414 und #1361.
  - A) **Keine der drei Gruppen.** + schnellster Weg zu 0.91; − bekannte, vielleicht sichtbare Unterschiede stecken in der Testversion.
  - B) **Nur Gruppe 1**, Gruppen 2 und 3 nach v1.0. + alles, was der Spieler merken kann, ist vor dem Test geklärt; − der Export für das
    DOS-Spiel behält kleine Reste.
  - C) **Gruppen 1 und 2**, Gruppe 3 nach v1.0. + Verlauf FILE84 Tag 1 wird fast ganz gleich; − mehr Aufwand ohne Wirkung im Spiel, für
    die Strafbank eine DOSBox-Session auf dem Rechner des Nutzers.
  - D) **Alles.** + keine Altlasten; − zweiter großer Umbau in derselben Runde, 0.91 kommt deutlich später.
  - **Empfehlung B.**
  - **Entscheidung Nutzer 28.12.2026: D** (abweichend von der Empfehlung)**.**
- **R35-D2 – Ab welcher Version bleiben Spielstände ladbar?** Beschlossen ist „ab v1.0“ (N3). Die Testversion 0.91 erscheint aber vorher, und
  ihre Spielstände entstehen beim Testen.
  - A) **Ab 0.91.** Stände aus 0.91 laden in jeder späteren Version. + Testspiele gehen nicht verloren, das neue Verfahren wird vor v1.0
    im Alltag erprobt; − jede Formatänderung zwischen 0.91 und v1.0 braucht schon einen Umstellungsschritt.
  - B) **Erst ab v1.0**, wie beschlossen. + bis v1.0 darf sich alles ändern; − laufende Testspiele enden womöglich mit der nächsten Version.
  - C) **Ab 0.91 bis auf Widerruf:** Stände aus 0.91 laden, solange es wenig kostet. + wenig Bindung; − keine Zusage, auf die man sich
    verlassen kann.
  - D) **Schon ab 0.9.** + auch alte Stände laden; − zwölf Formatschritte nachträglich bauen und prüfen, vermutlich für niemanden.
  - **Empfehlung A.**
  - **Entscheidung Nutzer 28.12.2026: A.** Ersetzt N3 „ab v1.0“.
- **R35-D3 – Wie erscheint 0.91?** Bei 0.9 zeigte erst die Probe des Pakets auf dem Rechner des Nutzers Fehler.
  - A) **Erst Entwurf, dann öffentlich:** Der Nutzer probiert das Windows-Paket aus dem nicht öffentlichen Entwurf kurz aus und gibt es frei.
    + grobe Fehler fallen vor der Veröffentlichung auf; − wartet auf die Probe.
  - B) **Sofort öffentlich** nach dem Gesamtreview. + kein Warten; − grobe Fehler sind öffentlich.
  - C) **Nur Entwurf**, nie öffentlich. + kein Risiko; − nur der Nutzer kann testen.
  - **Empfehlung A.**
  - **Entscheidung Nutzer 28.12.2026: A.**
- **R35-D4 – Go Nutzer 28.12.2026** für Plan, alle Läufe und Folgeläufe (Fortsetzungen, Erstreviews, Fixläufe, Nachprüfungen), Modelle wie im
  Plan; Start nach Merge des Plans. Die durch D1 = D dazugekommenen Spuren nutzen dieselbe Aufteilung (Opus 5.6 für Kern, Disassembly und
  Architektur).
- **R35-E1 – Unter-Namensräume und eigene Projekte** (Vorlage `analyse/p5-schnitt-2.md`, #1497). Empfehlung: nur die Sitzung abtrennen (P-B), keine
  Unter-Namensräume (N-A). **Entscheidung Nutzer 28.12.2026: P-C** (Sitzung und Grundlagen, abweichend von der Empfehlung), N-A.
- **R35-E2 – Funde der Zweigabdeckung** (`analyse/zweigabdeckung.md`, Z-01 bis Z-42): Möglichkeiten nur P1; P1 und P2; alle; keine vor 0.91. Empfehlung
  P1 und P2. **Entscheidung Nutzer 28.12.2026: alle vor 0.91, samt Go** für die `funde`-Spuren
  (Opus 5.6, Erstreviews Opus 5.6) und Folgeläufe. Festlegung der Leitstelle: Z-43 bis Z-56 aus der Fortsetzung (#1502) fallen darunter. Z-27, Z-34 und Z-18
  sind in Welle 1 erledigt (#1196, #1414, #1408). Z-25 hängt am Mitschnitt `dosbox-strafbank`; fehlt er beim Start von `export-reste`, kommt Z-25 in die Nutzervorlage am Rundenende.
- **R35-E3 – Eigenheiten des Originals, die wie Fehler wirken. Entscheidung Nutzer 28.12.2026: alle vier korrigieren** (`[ABWEICHUNG]`): Titel und
  Europapokal bleiben beim Spielstart beim gewählten Verein (Z-05: DEG, EV Landshut); der Reihenwechsel nach Energie berücksichtigt alle besetzten Reihen (Z-12); die Grenze von
  29 Spielern gilt immer (Z-24); der Verlauf im Modus „nur Weltkugel“ zeigt keine Play-offs und keinen Pokal, die nicht gespielt wurden (Frage aus #1493). Sinngemäß ebenso Z-53 (Genesener Torhüter in einer Feldreihe).
- **R35-E4 – Fehlende Funktionen. Entscheidung Nutzer 28.12.2026:** Die Laufwerksknöpfe A: bis G: im Dialog Laden/Sichern werden umgesetzt; der versteckte
  Dauerlauf (Z-38) entfällt bewusst (`[ABWEICHUNG]`), sinngemäß ebenso die versteckten Klicks Z-50 (nur der auf (0, 0)) und Z-54.

**Festlegungen der Leitstelle:** 0.91 wartet nicht auf `zweigabdeckung`; deren Liste geht mit den übrigen Funden am Rundenende an den
Nutzer (P0/P1 sofort). Gesamtreview eng wie in Runde 34: Laden/Speichern über Stufen, Saisonwechsel, Verhaltensänderungen vor P7; durch ChatGPT
GPT-6.2 Sol. Plan-Review Sonnet 5.6 (reiner Doku-PR).

**Folge:**

- **Welle 1** parallel, Merge nach Fertigstellung, `saison-reste` als letzte Codespur (ändert Abdrücke und Schema).
- **Welle 1b** (Nachtrag 28.12.2026) `funde-spiel`, `funde-ablauf`, `funde-vertrag`, `funde-anzeige` parallel nach dem Merge der Codespuren von Welle 1. Merge
  nacheinander, `funde-vertrag` vor `funde-anzeige`, `funde-ablauf` zuletzt; `funde-anzeige` stellt den Teil 5 zurück, bis `funde-vertrag` gemergt ist, notfalls als Fortsetzung. Bekannte Berührungen: `SeasonEndSummaryScreen.cs`
  (`funde-ablauf` nur Symbol 11, `funde-anzeige`), `ContractDialog.cs`, `ContractsScreen.cs`, `TransferScreen.cs` (`funde-vertrag`, `funde-anzeige`), `LiveClock.cs` (`funde-spiel`, `funde-anzeige`), `MatchDayScreen.cs` (Z-37
  gegen Z-36), `FinanceInbox.cs` (`funde-ablauf`; Z-29 stimmt sich dort ab). Abdrücke, die zwei Spuren ändern, zieht die später gemergte nach (Rebase, Begründung je Testdatei).
- **Welle 2** `export-reste` nach dem Merge von Welle 1b.
- **Welle 3** `spielstand-stufen` und `p5-spieler` parallel, disjunkte Dateien. `p5-spieler` wird zuerst gemergt, wenn beide fertig sind.
- **Welle 4** `p5-schnitt-2`, allein; solange ändert keine andere Spur `src/**` oder `tests/**`.
- **Welle 5** `version-091`, dann Gesamtreview, dann Release nach R35-D3.
- `zweigabdeckung`, `p5-konzept-2` und `dosbox-strafbank` ändern keinen Spielcode, starten in Welle 1 und halten keine Welle auf. Fehlt der Mitschnitt beim Start von `export-reste`, bleibt #1412 dort außen vor.

| Spur | Welle | Inhalt | Modell | Grund |
|---|---|---|---|---|
| `saison-reste` | 1 | #1437, #1408 mit #1429, #1407, #1410, #1430 | Opus 5.6, Erstreview Opus 5.6 | Disassembly, Saisonwechsel, Schema |
| `p3-reste-35` | 1 | #1487, #1414, Rest #1361 | Opus 5.6, Erstreview Opus 5.6 | Nachrichtenfolge aus em.exe, Rücksprung |
| `zusagen-35` | 1 | #1196, #1247, #1248 | Opus 5.6, Erstreview Opus 5.6 | Regel im Kern, Dateizugriff unter Windows |
| `zweigabdeckung` | 1 | #1276, nur Werkzeug und Liste | Opus 5.6, Erstreview Opus 5.6 | Disassembly |
| `p5-konzept-2` | 1 | Namensräume und Projekte, nur Doku | Opus 5.6, Erstreview Opus 5.6 | Architekturentscheidung |
| `dosbox-strafbank` | 1 | Mitschnitt zu #1412 (lokal JK-NUC6CAY) | Opus 5.6, Review Sonnet 5.6 | Original bedienen; Review prüft Vollständigkeit |
| `funde-spiel` | 1b | Z-02, Z-03, Z-04 und übrige Funde der Spielrechnung | Opus 5.6, Erstreview Opus 5.6 | Spielrechnung, Zufallsfolge |
| `funde-ablauf` | 1b | Z-01 und Funde zu Tag, Saison, Wettbewerben | Opus 5.6, Erstreview Opus 5.6 | Regeln, Geld, Wettbewerbe |
| `funde-vertrag` | 1b | Funde zu Verträgen, Transfermarkt, Versicherung | Opus 5.6, Erstreview Opus 5.6 | Regeln, Geld, Zufallsfolge |
| `funde-anzeige` | 1b | P3 der Anzeige, Laufwerksknöpfe, P3 aus den Reviews | Opus 5.6, Erstreview Opus 5.6 | Bildvergleich, Dateizugriff |
| `export-reste` | 2 | #1409, #1411, #1428, #1412, Z-25, Z-40, Nachrichtenspeicher 40 | Opus 5.6, Erstreview Opus 5.6 | Disassembly, HOK-Export |
| `anzeige-reste` | 2 | acht Unterschiede aus #1515, „Wer weiß...“ ohne Kopf | Opus 5.6, Erstreview Opus 5.6 | Bildvergleich, Bedienung |
| `verlauf-strafbank` | 2 | 617 und 681 abweichende Felder beim Strafbank-Vergleich (Review #1492) | Opus 5.6, Erstreview Opus 5.6 | Zufallsfolge gegen Mitschnitt |
| `verlauf-reste` | 2 | drei Funde aus #1524, veraltete Fundstellen der Zweigliste | Opus 5.6, Erstreview Opus 5.6 | Regel im Livespiel, Disassembly |
| `vorbereitung-reste` | 2 | Spielvorbereitung bei „nur Weltkugel“, Namensfeld, Überschreiben-Rückfrage | Opus 5.6, Erstreview Opus 5.6 | Bedienung, Bildvergleich |
| `dosbox-file73` | 2 | Mitschnitt rand/lrandom ab FILE73, 15 Tage (lokal JK-NUC6CAY) | Opus 5.6, Review Sonnet 5.6 | Original bedienen; Review prüft Vollständigkeit |
| `verlauf-file73` | 2 | Ursache der 300 bis 1.065 abweichenden Felder ab FILE73 | Opus 5.6, Erstreview Opus 5.6 | Zufallsfolge gegen Mitschnitt, Disassembly |
| `spielstand-stufen` | 3 | P7 | Opus 5.6, Erstreview Opus 5.6 | Datenverlust bei Fehlern, trägt alle späteren Versionen |
| `p5-spieler` | 3 | private Setter für `Player`, statische Felder | Opus 5.6, Erstreview Opus 5.6 | Zustand im ganzen Kern |
| `p5-schnitt-2` | 4 | Projekte Sitzung und Grundlagen (P-C) | Opus 5.6, Erstreview Opus 5.6 | Architektur |
| `version-091` | 5 | Generatorlauf, Klassen, Release nur Windows, Changelog | Sonnet 5.6, Erstreview Opus 5.6 | mechanisch; das Review prüft die Klassen |

### Spur `saison-reste` – Unterschiede nach dem Saisonwechsel, die im Spiel wirken können

- **Teile:** 1. #1437: den Merker suchen, der nicht im Spielstand steht; beide Verläufe (nahtlos, nach dem Laden) gleich. 2. #1408 mit
  #1429: Schreiber von +0x1A und +0xF3, Suche nach dem Tabellenplatz im Modus „nur Weltkugel“; klären, ob ein Wert der Bestenliste daran
  hängt. 3. #1407: Taktikfelder der Länder, Teamwerte Deutschlands; klären, ob die Spielrechnung betroffen ist. 4. #1410: Energie
  der Kaderplätze. 5. #1430: Aufstellung von Satz 0 im Modus „nur Weltkugel“.
- **Vorgehen:** je Teil zuerst am em.exe belegen, ob der Wert im Spiel gelesen wird. Wirkt er nur im Export und ist der Aufwand groß:
  Beleg ins Issue, Code unverändert, weiter mit dem nächsten Teil.
- **Dateien:** `src/EishockeyManager.Core/Saison/**`, `Kader/**`, `Nationalmannschaft/**`, `Statistik/**`, `Originalstand/**`,
  `Spiel/**` nur für Taktikfelder und Energie, `Ablauf/**` minimal, `Spielstand/SaveGame*.cs` nur Schemanummer und Vorgänger-Sonderfall (Stände 76 und 77 dürfen
  entfallen, müssen dann aber „falsche Version“ melden, nicht „beschädigt“); Tests und betroffene Doku. `Saison/**` nicht an der Stelle des Europacup-Teilnehmers (`zusagen-35`).
  Nicht die Nachrichten (`p3-reste-35`).
- **Abnahme:** je Teil rot → grün oder Beleg im Issue; FILE84 Tag 1: Restfelder mit Soll- und Ist-Zahl je Issue im PR, Zugfolge
  unverändert; #1437 an allen 28 Ständen des Umbau-Nachweises (Zahl im PR); Mehrsaisonprobe passiv und aktiv; geänderte Abdrücke je Testdatei begründet.
- **Status:** gemergt (#1493, Review #1501).

### Spur `p3-reste-35` – unzuverlässiger Test und gesammelte P3

- **Teile:** 1. #1487: `Settle` in `SpielordnerMeldungTests` wartet auf das Ende der Auswahl statt auf eine feste Zahl Bilder; der Fehler
  ist unter Last nachgestellt, danach 50 Läufe unter Last grün. 2. #1414 P3-1 und P3-2 aus #1405: Folge gleicher Schlüssel und
  Zeitpunkt des Sortierens wie im Original (54EA9h). 3. P5A-01: ausgeschiedene Manager beim Rücksprung überspringen. 4. Ohne
  Verhaltensänderung: übrige Punkte aus #1414 (Tests, Begründungen, Doku) samt Testlücke der Werbebuchung. 5. #1361 gegen den Code prüfen, Erledigtes im Issue
  nennen, Rest erledigen.
- **Dateien:** Nachrichten im Kern (`FinanceInbox.cs`, `OriginalImport.Messages.cs` und Export dazu), `TransferReferences`,
  `Ablauf/GameState.Manager.cs` nur für den Zeitpunkt des Sortierens (minimal, Ereignis im Kern; `saison-reste` berührt diese Stelle nicht), Tests, Doku. Nicht `MainMenuScreen.cs` (`zusagen-35`). `tools/dosbox/**` nicht (nur lokal prüfbar, bleibt Issue).
- **Abnahme:** Liste aller Punkte aus #1414 und #1361 im PR (Soll = erledigt + bleibt offen mit Grund); Nachrichtenfolge gleich dem
  Original an FILE84 TAG02/TAG04, FILE44, FILE20; Rundreise der Nachrichten bytegleich; Mehrsaisonprobe passiv und aktiv
  (Nachrichten, Kaderverweise, Werbebuchung).
- **Status (28.12.2026):** alle fünf Teile fertig (#1494), Punkteliste zu #1414 und #1361 im PR; geprüft und gemergt.

### Spur `zusagen-35` – Europacup-Symbol, „und tschüß“, „.“ und „..“

- **Teile:** 1. #1196: Der Kern liefert die deutschen Europacup-Teilnehmer der nächsten Saison (34872h), „Saisonende“ zeigt Symbol 7 an
  der belegten Stelle der Folge (2726Dh). 2. #1247 (E5 = C): Kachelreihe der zuvor gewählten Kachel bleibt bei „und tschüß“ stehen.
  3. #1248 (E6 = D): „.“ und „..“ beim Laden und Sichern anzeigen und wählbar; Wechsel aus dem Spielordner heraus samt Laufwerkswurzel,
  fehlenden Rechten und Windows-Pfaden: Meldung statt Absturz.
- **Dateien:** `src/EishockeyManager.Core/Wettbewerbe/**` und `Saison/**` nur für den Europacup-Teilnehmer, `UI/Screens/SeasonEndSummaryScreen.cs`,
  `MainMenuScreen.cs` (minimal), `QuitQuestion.cs`, `UI/Screens/SaveLoad/**`; Tests, Bildschirmfoto-Abläufe, betroffene Doku. Kein neues Zustandsfeld; braucht es doch
  eins, vorher an die Leitstelle.
- **Abnahme:** je Punkt rot → grün; Bildvergleich `pixel_tschuess` ohne die 11.006 abweichenden Pixel des Befunds; Symbol 7 bei einem und bei keinem
  Teilnehmer; Mehrsaisonprobe.
- **Status:** gemergt (#1495, Review #1500).

### Spur `zweigabdeckung` – Abdeckung von em.exe je Zweig (#1276, nur Werkzeug und Liste)

- **Teile:** 1. Werkzeug auf Grundlage von `funktionskarte.py`: alle bedingten Sprünge und Sprungtabellen des Spielcodes mit Funktion und nächster
  Fundstelle im Remake, Zahl je Bereich. 2. Zuordnung für Spiel, Tagesablauf, Saisonwechsel und Wettbewerbe: je Zweig
  „umgesetzt“ (Stelle), „ohne Wirkung“ (Grund), „bewusst anders“ oder „fehlt“. 3. Liste der fehlenden Zweige mit Beleg und vermuteter Wirkung
  im Spiel, nach Wirkung geordnet.
- **Dateien:** `tools/reverse-engineering/zweige/**` (neu), `docs/analyse/zweigabdeckung.md` und `.csv` (neu, nur Adressen und eigene Worte). Kein
  `src/**`, kein `--write` der bestehenden Werkzeuge.
- **Abnahme:** Soll = Zahl der Zweige des Werkzeugs, Ist = Zahl der zugeordneten, je Bereich im PR; Gegenprobe: Der Zweig aus #1268 (Torsperre bei 29) erscheint als
  eigener Zweig; Stichprobe des Reviews: 40 Zweige. Reicht die Spur nicht für alle Bereiche, gilt die Folge aus Teil 2, der Rest wird mit Zahl gemeldet.
- **Status:** fertig, gemergt (#1496, #1502; Reviews #1498, #1507, ja): 3.378 von 5.935 Zweigen zugeordnet, Funde Z-01 bis Z-56; 2.557 Zweige der übrigen
  165 Funktionen (vor allem Zeichnen) offen.

### Spur `p5-konzept-2` – Unter-Namensräume und eigene Projekte (nur Doku)

- **Teile:** 1. Messung am heutigen Stand: Abhängigkeiten je Modulpaar, Kreise, geteilte Typen, Mitglieder, die über Projektgrenzen `internal`
  verlöre. 2. Je Thema drei bis fünf Möglichkeiten mit Aufwand, Gewinn und Risiko, darunter „nichts tun“ und ein Teilschnitt (nur
  die Module, die ohne Kreis gehen). 3. Probe des empfohlenen Schnitts an einem Modul in einer Wegwerfkopie: baut, Umbau-Nachweis grün. 4. Spurschnitt
  für `p5-schnitt-2` je Möglichkeit.
- **Dateien:** `docs/analyse/p5-schnitt-2.md` (neu). Kein `src/**`.
- **Abnahme:** jede Zahl mit Befehl nachprüfbar; höchstens 150 Zeilen; Zusammenfassung in einfacher Sprache für R35-E1.
- **Status:** gemergt (#1497, Review #1506).

### Spur `dosbox-strafbank` – Mitschnitt zur Strafbank (#1412, lokal JK-NUC6CAY)

- **Frage:** Bleibt nach zwei gleichzeitigen Strafen der zweite Spieler eingetragen, und setzt ihn das Tagesende noch einmal ein (35686h, 550DEh–55194h)?
- **Teile:** 1. Spieltage im Original mit Speicher-Haltepunkten auf DGROUP D095h mitschneiden, bis zwei gleichzeitige Strafen vorkommen; höchstens 30 Spieltage,
  danach Ergebnis „nicht eingetreten“. 2. Folge für verletzte oder herausgenommene Spieler zeigen, wenn der Fall eintritt.
- **Dateien:** `tools/dosbox/**`, `docs/analyse/dosbox-verlauf.md`; Daten nur im Referenz-Repo (`original/spielstaende/verlauf/…`). Kein `src/**`.
- **Abnahme:** Zahl der gespielten Tage; Stand nach dem Mitschnitt inhaltlich gleich einem Lauf ohne Debugger; Kommentar in #1412 mit Pfad.
- **Status:** gemergt, PR #1492 (29.12.2026, Review ja). Ja: Der Eintrag bleibt stehen, das Tagesende setzt den Spieler wieder ein. 18 Spieltage gespielt (16 verschiedene),
  in drei Läufen war dadurch eine Verletzung gelöscht. Bericht `docs/analyse/dosbox-verlauf.md`, Abschnitt „Strafbank“.

### Spur `funde-spiel` – Funde der Zweigabdeckung in der Spielrechnung

Grundlage für alle vier `funde`-Spuren: `docs/analyse/zweigabdeckung.md` (Fundstellen, Wirkung) und `docs/reviews/2026-12-28-zweigabdeckung.md`.
Jede führt im PR eine Liste ihrer Nummern (Soll = umgesetzt + bewusst anders mit Marke + widerlegt mit Beleg).

- **Teile:** 1. **Z-04 zuerst** (Absturz bei „Minuten-Vorgabe“; Fehler des Originals, beheben), Probe des Reviews mit den Startwerten 1–6 als Test. 2. Z-02: Tore und
  Vorlagen ohne Zusehen. 3. Z-03: Versicherung bei Verletzung im Spiel. 4. Z-11, Z-20, Z-23: Torhüterwechsel, Verletzungen des eigenen Landes, leeres
  Tor, Strafen, Belastung. 5. Z-09, Z-37: Verlängerung und Seiten nach dem Drittel im Live-Spiel. 6. Z-42, soweit Spielrechnung (0A473h, 54217h), aus
  „Beifang“ des Berichts die Vorlage im Penaltyschießen (5424Ch) und das Feld der Freundschaftsspiele. 7. Z-47 (Aufstellen im laufenden Spiel nur mit vorher Eingesetzten;
  der Test `Placing_InMatch_NoLimit22_RightClickPlacesLikeLeft` beschreibt das Remake, nicht das Original; wer im Spiel vom Platz genommen wird, bleibt eingesetzt und lässt sich wieder
  aufstellen, 4115Fh). Dazu das widerlegte `[APPROX]` in `Squad.Lineup.Club.cs` (Genesener, 4120Dh). 8. Z-12 und Z-53 bleiben, Marke `[ABWEICHUNG]` mit Beleg.
- **Dateien:** `src/EishockeyManager.Core/Spiel/**`, `Nationalmannschaft/**`, `Statistik/**` nur für Torschützen, `Transfer/**` nur die Versicherungszahlung;
  `Kader/Squad.Lineup*.cs` und `Kader/Player.Competitions.cs` (nur Zuordnung der Freundschaftsspiele); `LiveMatchScreen.cs`, die Live-Seiten und `MatchDayScreen.cs` nur für Z-37;
  Tests, `docs/spielberechnung.md`, `docs/analyse/live-spieltag.md`. Nicht `Saison/**`, `Wettbewerbe/**`, `Finanzen/**`.
- **Abnahme:** je umgesetztem Fund Nachbildung am em.exe bzw. vorhandener Beleg des Reviews, Test rot → grün; Z-02: Summe der Spielertore gleich den Toren des Vereins bei allen
  drei Stufen des Zusehens; Mehrsaisonprobe passiv und aktiv; geänderte Abdrücke je Testdatei begründet (R21-D2).
- **Status:** fertig (PR #1512, Erstreview ja, P3-1 und P3-2 behoben; gemergt 29.12.2026).

### Spur `funde-ablauf` – Funde zu Tag, Saison und Wettbewerben

- **Teile:** 1. Z-01: Europapokal im Modus „nur Fahne“ (dazu „Wer weiß...“ aus Z-30). 2. Geld: Z-21, Z-22. 3. Spielstart: Ausschluss des Meisterplatzes
  (Z-43), Z-10, Z-41; Z-05 bleibt, Marke `[ABWEICHUNG]`, dazu EV Landshut. 4. Saisonende und Wettbewerbe: Z-13, Z-15, Z-17 (widerlegt A059/R21-E1: Stufen 2
  und 4 wie im Original), Z-19, Rest Z-42. 5. Z-14: zuerst am em.exe nachbilden, dann Tests und `docs/wettbewerbe.md` berichtigen. 6. Meldungen: Z-33 und
  PR35-01 bis PR35-03 (`docs/reviews/2026-12-28-p3-reste-35.md`). 7. Verlauf im Modus „nur Weltkugel“ (R35-E3); Z-18 ist durch `saison-reste`
  erledigt, nur mit Test bestätigen. 8. Kernanteil von Z-28 (Laufbahnende und Invalidität als Ereignis der Saison; das Symbol zeichnet diese Spur im Fenster „Saisonende“ gleich mit). 9. „Beifang“ des Berichts: Saisonzahl der Bestenliste, Vermerk zur Handbuchfrage, Stadionwert (Überlauf bleibt
  behoben, Marke `[ABWEICHUNG]`).
- **Dateien:** `src/EishockeyManager.Core/Ablauf/**`, `Saison/**`, `Finanzen/**`, `Kader/**` (beide ohne Versicherung und Verträge; ohne `Squad.Lineup*.cs` und
  `Player.Competitions.cs`), `Wettbewerbe/**`,
  `Transfer/**` nur für den Spielstart (Z-10), `SeasonEndSummaryScreen.cs` nur Symbol 11,
  `Statistik/**` nur Bestenliste und Verlauf, `Originalstand/**` nur für dieselben Werte und PR35-01; Tests, betroffene Doku. Nicht `Spiel/**`.
- **Abnahme:** je Fund Nachbildung oder vorhandener Beleg, Test rot → grün; Liste aller Nummern im PR (Soll = umgesetzt + bewusst anders + widerlegt mit Beleg);
  Mehrsaisonprobe passiv und aktiv in allen drei Modi; geänderte Abdrücke je Testdatei begründet.
- **Status:** fertig (PR #1513, Erstreview ja, P3-1 und P3-2 behoben; nach #1514 rebased, Schema 80; gemergt 29.12.2026).

### Spur `funde-vertrag` – Funde zu Verträgen, Transfermarkt und Versicherung

- **Teile:** 1. Z-45 zuerst (unverändertes Gehalt wird ausgewürfelt und meist abgelehnt), Z-44 nur zusammen mit Z-07, Z-49, dazu Eingabe „0“ bei
  Laufzeit und Gehalt. Maßgeblich sind die Hinweise und P3-1 in `docs/reviews/2026-12-28-zweigabdeckung-2.md`. 2. Z-46, Z-48, Z-08, Z-16. 3. Z-06 (Kündigungssperre der Versicherung). 4. Z-24 bleibt,
  Marke `[ABWEICHUNG]`; „Beifang“: offene Meldung je Spieler, Leihe eines Poolspielers des eigenen Vereins. 5. `docs/transfer.md` und Kommentare, die das Gegenteil als Original
  beschreiben, berichtigen.
- **Dateien:** `src/EishockeyManager.Core/Transfer/**` (ohne Versicherungszahlung im Spiel und ohne Spielstart), Verträge und Versicherung in jedem Modulordner des Kerns, Verhandlungsfenster und Transferliste der
  Oberfläche nur für diese Regeln; Tests, `docs/transfer.md`. Nicht `Saison/**`, `Spiel/**`.
- **Abnahme:** je umgesetztem Fund Nachbildung oder vorhandener Beleg, Test rot → grün; Z-45: 500 Verhandlungen mit leerer Eingabe, alle angenommen, kein Zufallszug, ebenso mit getipptem gleichem
  Betrag ohne Drittelrest; Mehrsaisonprobe passiv und
  aktiv; geänderte Abdrücke je Testdatei begründet.
- **Status:** gemergt 29.12.2026 (#1514, Erstreview ja, P3-1 bis P3-3 behoben). Z-06, Z-07, Z-08, Z-16, Z-44, Z-45, Z-46, Z-48, Z-49, Eingabe „0“ und beide Punkte des Beifangs umgesetzt; Z-24 bleibt mit Marke. Schema 79.

### Spur `funde-anzeige` – Funde der Anzeige, Laufwerksknöpfe, P3 aus den Reviews

- **Teile:** 1. Laden/Sichern: Laufwerksknöpfe A: bis G: (5E786h–5E793h; fehlendes Laufwerk: Meldung), „FILENAME“ vorbelegt (5DDC6h), „\“ in der Verzeichniszeile, ZS-01 bis ZS-03
  (`docs/reviews/2026-12-28-zusagen-35.md`; ZS-01 zuerst, weil es fremde Dateien löscht). 2. Fenster „Saisonende“ und Titelfenster: Z-30 (ohne „Wer weiß...“), Z-31, Platzzeile. 3. Hauptmenü und Meldungen:
  Z-26, Z-29, Z-32, Z-35 (Auswahl nach dem Laden), erneuter Klick auf die gewählte Kachel, Nachrichtenleiste (4B5F4h). 4. Z-36, Z-39. 5. Z-50, Z-51, Z-52,
  Z-55, Z-56 (Verhandlung, Transferliste, Aufstellung, Spielvorbereitung; nach dem Merge von `funde-vertrag`, weil dieselben Fenster). 6. Finanzen (Beifang aus #1502): stehen gebliebener Betrag (5914Bh); der Klick
  auf eine fünfte Aktie bleibt ohne Wirkung, Marke `[ABWEICHUNG]`. 7. Z-38 und Z-54: Marke
  `[ABWEICHUNG]`, falschen Kommentar in `LiveClock.cs` berichtigen.
- **Dateien:** `src/EishockeyManager.UI/**` außer Live-Spiel (`funde-spiel`; Z-39 dort nur der eine Klick), `LiveClock.cs` nur Kommentar; Tests, Bildschirmfoto-Abläufe, Doku. Ereignisse im Kern
  (Z-29, Z-32) nur, wenn nötig, minimal und mit Begründung; kein neues Zustandsfeld ohne Rücksprache.
- **Abnahme:** je umgesetztem Fund Test rot → grün, Bildvergleich, wo ein Original-Bild vorliegt (im PR nennen, wo nicht); Öffnen ändert keinen Zustand; Pfade unter Windows am
  Code und mit Tests, Probe auf echtem Windows durch den Nutzer vor 0.91.
- **Status:** gemergt 29.12.2026 (#1515, Erstreview ja, FA-01 bis FA-06 behoben).

### Spur `anzeige-reste` – Reste der Anzeige und Bedienung vor 0.91

Nutzer 29.12.2026: R35-E5 = Kopf bei „Wer weiß...“ weglassen, R35-E6 = alle acht Unterschiede vor 0.91.

- **Teile:** 1. Fenster „Weltmeister – Wer weiß...“ im Modus „nur Fahne“: kein Kopf (Fehler des Originals: es zeigt den Manager auf Vereinssatz 0), Marke `[ABWEICHUNG]`.
  2. (a) Finanzen: Das Original wählt die Seite beim Überfahren, das Remake erst beim Klick. (b) Banner „DEB-Pokal“ auch an Terminen ohne eigenes Spiel (35E4Ch).
  3. (c) Laden: Verzeichniszeile per Klick editierbar, Rechtsklick auf Verzeichnis- oder Namenszeile führt aus. (d) Blättern in der Leiste am Saisonende.
  (e) Glyphe „ß“ (7Fh im Original, 7Eh hier) prüfen. 4. (f) Bei offenem Kauffenster bleibt die Herkunftszeile stehen (`file40_08`). (g) „unfair“ ist ein Fragefenster mit „Nie“ und „Nein“ (4C246h).
  (h) Spielvorbereitung: Klick auf das leere Wappenfeld öffnet die Vereinswahl; nach jeder Kopfwahl wird der Name neu gefragt.
  5. **DOS-Spielstände löschen (R35-E9, Nutzer 29.12.2026):** „LÖSCHEN“ löscht auch `*.HOK` wie im Original; die Rückfrage nennt den vollen Dateinamen mit Endung, gelöscht wird genau diese Datei, nie die
  gleichnamige `.ems` (und umgekehrt). Marke `[ABWEICHUNG]` und Meldung aus #1515 entfallen. 6. `TransferScreen.ShowPlayerData` zeigt bei einem selbst angebotenen Spieler das Gehalt, die Rangliste verbirgt es: am em.exe prüfen, angleichen.
- **Vor dem Umbau** je Punkt am em.exe bestätigen (die Übergaben in #1515 nennen sie nur). Hat die Antwort auf (g) eine Folge im Spiel, diese mit umsetzen und im PR nennen.
  **Nachtrag für den Fixlauf (Nutzer 29.12.2026):** R35-E11 = ein getippter Pfad auf einem anderen Laufwerk (`D:\SPIELE`) wird sofort gezeigt (`[ABWEICHUNG]`); R35-E12 = DOS-Spielstände auch im Dialog „Sichern“ anklickbar und
  löschbar; R35-E13 = Unterschiede (i), (k), (l), (m) der Übergabe beheben, bei unvollständigen Zeilen nennt „Los jetzt!“ den Grund (`[REMAKE]`), auch bei der Kachel „Neuer“.
- **Dateien:** `src/EishockeyManager.UI/**`, Tests, Bildschirmfoto-Abläufe, Doku; im Kern nur, wenn (g) es verlangt, minimal und mit Begründung.
- **Abnahme:** je Punkt Test rot → grün oder begründet „schon gleich“; Bildvergleich, wo ein Original-Bild vorliegt; Öffnen ändert keinen Zustand. Nummernliste im PR (Soll 11).
- **Status:** gemergt 29.12.2026 (#1525, Nachprüfung ja; AR-05 und AR-06 in `vorbereitung-reste` erledigt).

### Spur `verlauf-strafbank` – Abweichung beim Strafbank-Vergleich klären

Nutzer 29.12.2026: R35-E7 = vor 0.91 untersuchen. Grundlage: „Hinweis an die Leitstelle“ in `docs/reviews/2026-12-29-dosbox-strafbank.md`, `docs/analyse/dosbox-verlauf.md` Abschnitt „Strafbank“.

- **Frage:** Warum weicht das Remake (`verlauf-tag`, `srand` +2 s) zu 12:00:00 in 681 und zu 16:37:00 in 617 Feldern vom Original ab, zu 18:26:00 nur in 35? Startwert des Vergleichs oder Regelunterschied?
- **Teile:** 1. Abweichung auf aktuellem `main` neu messen. 2. Zu 16:37:00 den ersten abweichenden Zug gegen den Mitschnitt (`zuege-original.tsv.gz`, 2.930 rand, 28.231 lrandom) bestimmen und die
  Ursache am em.exe belegen. 3. Prüfen, ob dieselbe Ursache 12:00:00 und die 35 Felder zu 18:26:00 erklärt. 4. Regelunterschied beheben (erst roter Test), wenn er in `Spiel` oder `Ablauf` liegt; sonst Befund
  und Vorschlag in der Übergabe. Liegt es am Vergleich, Werkzeug oder Beschreibung berichtigen.
- **Dateien:** `src/EishockeyManager.Core/Spiel/**`, `Ablauf/**`, `src/EishockeyManager.Tools/**`, Tests, `docs/analyse/dosbox-verlauf.md`. Nicht `Originalstand/**` (`export-reste`) und nicht `UI/**` (`anzeige-reste`).
- **Abnahme:** Felderzahl je Startuhr vorher und nachher; übrige Verlaufsvergleiche nicht schlechter; geänderte Abdrücke je Testdatei begründet. Nach zwei Teilen ohne Ursache: Stand dokumentieren und enden.
- **Status:** gemergt 29.12.2026 (#1524, Erstreview ja, P3-1 bis P3-3 behoben).

### Spur `verlauf-reste` – Funde aus `verlauf-strafbank` (#1524)

Umfang nach R35-E2 (alle Funde vor 0.91).

- **Teile:** 1. Ein Torhüter behält beim Wechsel vom Pool auf die Transferliste seine Gegentore (`Player.ApplyNewSlot`; Original kopiert sie, Datei 0x42E93–0x42E9A). 2. Text der Meldung
  „Verletzung außerhalb des Spieles“ wie im Original „NAME  (Art)“ (DGROUP 0x4855/0x4858); das `[APPROX]` dort entfällt. 3. Nach einer Verletzung eines eigenen Spielers im live gezeigten Spiel öffnet sich die
  Aufstellung von selbst (0x5418F → 0x5434C); danach läuft das Spiel mit der geänderten Aufstellung weiter. Verlässt der Spieler sie ohne Änderung, bleiben Ergebnis und Zufallsfolge wie nach #1524. Ohne Live-Anzeige
  ändert sich nichts. Das `[APPROX]` in `MatchEngine.Injuries.cs` entfällt. 4. `zweige.py pruefen` ohne Fehler: veraltete Fundstellen in `Transfer.cs` (0x07353, 0x46BE2, 0x46C0C) und zu den DEB-Pokal-Membern nachziehen.
- **Dateien:** `src/EishockeyManager.Core/Kader/**`, `Transfer/**`, `Spiel/**`, Bildschirme des Livespiels und der Aufstellung, `docs/analyse/zweigabdeckung.*`, Tests.
- **Abnahme:** je Teil Test rot → grün; Teil 3 mit mehreren Managern, Ausfall des Torhüters und zwei Verletzungen in einem Spiel, kein Hänger, Rücksprung und Spielstand während des Spieltags unverändert; Felder zu
  12:00:00, 16:37:00, 18:26:00 und FILE84 Tag 1 nicht schlechter; geänderte Abdrücke je Testdatei begründet.
- **Status:** gemergt 29.12.2026 (#1535; Erstreview und Nachprüfung nein, alle Befunde behoben, Delta-Prüfung ja). N-P3-1 nach Runde 36.

### Spur `vorbereitung-reste` – Spielvorbereitung bei „nur Weltkugel“, Überschreiben-Rückfrage

Entscheidungen des Nutzers vom 29.12.2026 (14:45).

- **Teile:** 1. **Modus „nur Weltkugel“ (R35-E15):** Der Spieler trainiert nur die Nationalmannschaft, also wird kein Verein verlangt und „Los jetzt!“ meldet keinen fehlenden. Das Wappenfeld nimmt in diesem Modus keinen Klick an und bleibt
  leer. Intern braucht der Managersatz einen Verein: Das Remake vergibt ihn selbst wie vor #1525. Marke `[ABWEICHUNG]` (das Original verlangt den Verein in jedem Modus, Datei 0x29617–0x29693, ohne Prüfung des Modus). Der vergebene Verein darf in diesem Modus nirgends als Verein des
  Spielers erscheinen; Stellen, an denen das Original ihn zeigt, im PR nennen. Es gibt genau einen Manager: Stehen durch einen Moduswechsel mehrere in den Zeilen, startet das Spiel nicht und nennt den Grund (Meldung aus #1515); keine Zeile wird
  stillschweigend gelöscht. 2. **Namensfeld (R35-E16, geändert 14:49):** Der Name eines Managers bleibt per Klick auf das
  Namensfeld änderbar, solange er nicht im Spiel ist: vor „Los jetzt!“ bei jeder Zeile, bei der Kachel „Neuer“ nur bei der neu hinzugefügten. Namen von Managern eines laufenden Spiels sind nirgends änderbar. Marke `[ABWEICHUNG]` (im Original öffnet
  das Feld keine Eingabe, 0x28A8F–0x28A9C, 0x28F5E–0x28FD2). Ist das schon so, genügen die Tests. 3. **Überschreiben
  (R35-E17):** Vor dem Überschreiben eines Spielstands kommt das Fragefenster 0x4C246 („File existiert“, „bereits.“, „Überschreiben ?“, „Ach bitte !“ / „Bloß nicht !“, 0x5BAB1–0x5BAEA).
  4. **Aus der Nachprüfung von #1525:** AR-05 („Los jetzt!“ ohne Spielmodus nennt den Grund, `[REMAKE]`) und AR-06 („Sichern“ schreibt in die angeklickte `*.ems`, auch bei `NAME.ems` neben `name.ems`).
- **Dateien:** `SetupScreen.cs`, `SaveLoad/**`, `Core/Ablauf/GameSetup.cs` und `NewGame*.cs` nur für Teil 1; Tests, Bildschirmfoto-Abläufe.
- **Abnahme:** je Teil Test rot → grün; Start in allen drei Modi, auch nach Wechseln des Modus, und Kachel „Neuer“ (vorhandene Manager unverändert); nach „Bloß nicht !“ und Esc bleibt die Datei unverändert. Nummernliste im PR (Soll 5).
- **Status:** gemergt 29.12.2026 (#1539): fünf von fünf Punkten.

### Spur `dosbox-file73` – Mitschnitt des Verlaufs ab FILE73 (lokal JK-NUC6CAY)

Nutzer 29.12.2026: R35-E14 = neue Aufnahme vor 0.91. Grund: Ohne Zustand von rand nach dem Laden hebt sich im Vergleich ab FILE73 kein Startwert ab (`docs/reviews/2026-12-29-verlauf-strafbank.md`, Hinweis).

- **Teile:** 1. Zustand des Originals nach dem Laden und nach dem Tag (`tag-zustand`) und Mitschnitt von srand, rand und lrandom (`tag-mitschnitt`) für alle 15 Tage: Start je Tag aus FILE73 bzw. dem abgelegten
  `verlauf/file73/TAG<k−1>.HOK`, DOS-Datum und Startuhr wie in `verlauf/file73/verlauf.txt` (08:00:10). Zuerst Tag 1 vollständig ablegen und mergen, dann die übrigen. 2. Je Tag prüfen, dass der danach gesicherte Stand
  bytegleich mit dem abgelegten `TAG<k>.HOK` ist; weicht er ab, Startuhr, Handbuchfrage und Neustarts nennen und den Tag wiederholen.
- **Dateien:** `tools/dosbox/**`, `docs/analyse/dosbox-verlauf.md`; Daten nur im Referenz-Repo unter `original/spielstaende/verlauf/file73/mitschnitt/tag<NN>/` (Aufbau wie `file84/mitschnitt/tag03/`). Kein `src/**`, keine Auswertung.
- **Abnahme:** 15 Tage mit Zugliste, Zustand und Prüfsumme; Tabelle Tag, Züge, bytegleich ja/nein im Bericht.
- **Status:** gemergt 29.12.2026 (#1533, Review ja); 15 von 15 Tagen, 12 bytegleich, Tag 2, 12 und 14 nur Speicherreste anders.

### Spur `verlauf-file73` – Abweichungen ab FILE73 klären

- **Teile:** 1. `srand` und rand-Zustand aus dem Mitschnitt in den Vergleich übernehmen, Tag 1 neu messen. 2. Ersten abweichenden Zug bestimmen, Ursache am em.exe belegen und beheben (erst roter Test); wiederholen, bis Tag 1 bis auf
  begründete Reste gleich ist. 3. Dasselbe für die übrigen Tage, jeder Tag aus dem Stand des Originals vom Vortag. Liegt ein Unterschied an den Grenzen des Imports, benennen statt nachbauen.
- **Dateien:** Kern nach Ursache (Module im PR nennen), `src/EishockeyManager.Tools/**`, Tests, `docs/analyse/dosbox-verlauf.md`; Überschneidung mit laufenden Spuren vor Beginn mit der Leitstelle klären (Kommentar im PR).
- **Abnahme:** Felderzahl je Tag vorher und nachher, jeder Rest begründet; FILE52, FILE84 und `file80-weltkugel` nicht schlechter; geänderte Abdrücke je Testdatei begründet.
- **Status:** gemergt 30.12.2026 (#1551; Erstreview nein, P2-1, P3-1 und P3-2 behoben, Delta-Prüfung ja): Zugfolge an allen 15 Tagen gleich, Felder 0 bis 24 statt 299 bis 1.065, jeder Rest begründet (`docs/analyse/dosbox-verlauf.md`).

### Spur `export-reste` – Reste im Export für das DOS-Spiel

- **Teile:** 1. #1428: am Saisonwechsel den Verein eintragen, der jetzt auf der alten Satznummer steht. 2. #1411: Reihenfolge des Leerens der
  Nachrichten im Saisonwechsel (4B101h, 4B127h). 3. #1409: je Block den Schreiber bestimmen und den Rest nachführen. 4. Z-40 (nur Export). 5. #1412 Punkt 1 (Z-25): nur mit Beleg
  aus `dosbox-strafbank`. Eindeutiger Fehler nach `AGENTS.md` 2.9 bleibt behoben (Marke und Beleg ergänzen); im Zweifel Frage in die Übergabe, Code
  unverändert. #1412 Punkt 2 wird nicht nachgebaut.
  6. **Nachrichtenspeicher 40 statt 24 Plätze (R35-E8, Nutzer 29.12.2026):** weiter gemeinsam für alle Manager; Marke `[ABWEICHUNG]`. Das Fassungsvermögen im Spiel (40) von der Satzzahl des
  HOK-Blocks D294h (24) trennen: Import, Export und `MessageResidue.cs` bleiben bei 24. Sind beim Export mehr als 24 Nachrichten offen, zuerst die mit offenem Angebot schreiben, dann die neuesten; für
  entfallene bleibt Pool +1Eh = 0. Posteingang und Nachrichtenleiste (`InboxScreen.cs`, `NewsBar.cs`) mit 40 Nachrichten eines Managers prüfen. Datumswurf bleibt auch bei vollem Speicher. Verlaufsvergleiche mit dem Original
  rechnen, wenn nötig, mit 24. Ein Vereinsangebot ohne Meldung verfällt weiterhin (`[ABWEICHUNG]` an 07654h bestätigt).
- **Dateien:** `src/EishockeyManager.Core/Originalstand/**`, `Saison/**`, `Finanzen/FinanceInbox.cs`, `Spiel/**` nur für Strafbank und Z-40,
  `Finanzen/FinanceMonthly.cs`, `Kader/**` und `Ablauf/**` nur für die Felder aus Z-40, für Teil 6 bei Bedarf `InboxScreen.cs` und `NewsBar.cs`, `Spielstand/SaveGame*.cs` nur
  Schemanummer und Vorgänger-Sonderfall wie bei `saison-reste`; Tests, betroffene Doku.
- **Abnahme:** FILE84 Tag 1 bis auf die Ausnahmen aus R33-E4 = B feldgleich, jeder übrige Rest einzeln im PR begründet; die vier Punkte aus Z-40 und Z-25 einzeln mit Test oder
  Beleg „schon erledigt“; Teil 6: Tests für die 40. und 41. Nachricht, Export mit mehr als 24 und Bildprobe mit 40; Zugfolge unverändert, solange höchstens 24 Nachrichten liegen; Rundreise weiter 0.
- **Status:** gemergt 29.12.2026 (#1526, Erstreview ja, P3-1 bis P3-3 behoben).

### Spur `p5-spieler` – Schreibschutz für Spieler, statische Felder

- **Teile:** 1. Private Setter für `Player` nach dem Muster von `Manager` und `Club`: Schreiben nur im `partial`-Teil des Besitzers (155 Stellen laut
  `docs/analyse/p5-module.md`; Zahl zuerst neu messen). 2. Die veränderlichen statischen Felder des Kerns (11 laut
  Konzept, neu messen) auflösen, soweit das ohne neues Instanzfeld in `GameState`, `Club`, `Manager`, `Player` oder den Modulen geht (z. B. als
  Parameter oder eigenes Laufzeitobjekt außerhalb des Spielstands); die übrigen bleiben statisch und stehen einzeln begründet in der Liste des Architekturtests. 3. Architekturtest: kein neues veränderliches statisches Feld,
  kein Setter von `Player` von außen (`init` ausgenommen).
- **Dateien:** `src/EishockeyManager.Core/**` außer `Spielstand/**`, Aufrufer in `Tools` und Tests, `tests/**/Architektur/**`. Kein neues Zustandsfeld.
- **Abnahme:** Umbau-Nachweis ohne Unterschied; Soll- und Ist-Zahl der Stellen und Felder im PR; Gegenprobe: ein Schreibzugriff von außen baut nicht; alle drei Läufe von `tools/pruefen.sh`.
- **Status:** gemergt 30.12.2026 (#1550, Erstreview ja; P3-1 geht an `p5-schnitt-2`).

### Spur `p5-schnitt-2` – Projekte „Sitzung“ und „Grundlagen“ (P-C, Umfang nach `docs/analyse/p5-schnitt-2.md` §4 samt Zusatz zu P-C)

- **Teile:** 1. Prüfungen, die nur die Kern-Assembly oder deren Ordner sehen (neun Testdateien und drei Hilfsklassen), und `SaveGame` auf eine gemeinsame Liste der Assemblies
  umstellen, solange alles im Kern liegt. 2. Projekt
  `EishockeyManager.Session` über dem Kern (Speichern, Laden, `GameSession`, Aktionsklassen, `TransferReferences`), nur Umzug. 3. Projekt
  `EishockeyManager.Basics` unter dem Kern (Zufall, Aufzählungen, kleine Datentypen), maschinell. 4. `nachweis.py`, `AGENTS.md` §4, Doku. Zahlen und Dateilisten vorher neu messen.
- **Dateien:** `src/EishockeyManager.Core/**`, neue Projekte, Projektdateien, `EishockeyManager.slnx`, Tests, `tools/umbau-nachweis/**`, `AGENTS.md` §4.
- **Abnahme:** Umbau-Nachweis ohne Unterschied; eingefrorene Spielstände aus `spielstand-stufen` laden unverändert; jeder Zustandstyp steht im Schema (Zahl vorher und nachher gleich); jede der neun Testdateien einzeln im PR (betroffen oder nicht, mit
  Grund); Zahl der Typen und Dateien Soll und Ist; Gegenproben: Aufruf von `SaveGame` im Kern und Zugriff der Grundlagen auf den Kern bauen nicht, jeder Verstoß der Tabelle
  aus P5K2-01 bleibt in den neuen Projekten rot; Obergrenzen in `ModulzugriffeTests` unverändert, Soll = Ist; alle drei Läufe von `tools/pruefen.sh`.
- **Status:** gemergt 30.12.2026 (#1556, Erstreview ja).

### Spur `spielstand-stufen` – alte Spielstände laden (P7)

- **Ziel:** Ab der ersten Stufe (Testversion 0.91, R35-D2 = A) lädt jede spätere Version jeden älteren Spielstand.
- **Teile:** 1. **Stufenfolge:** je Formatänderung ein Schritt, der den Dateiinhalt vor dem Lesen auf die nächste Stufe bringt (neues Feld mit
  Anfangswert, entfallenes Feld, umbenanntes Feld, geänderter Typ oder Aufzählungswert). Entfallene Felder werden so entfernt, dass spätere
  Verweise auf Objekte darin gültig bleiben. Der Einzelfall für Schema 76 in `Reader.ReadFields` entfällt. 2. **Wächter:** Feldliste je Stufe
  eingefroren im Testprojekt; weicht das Format ohne passenden Schritt ab, ist der Test rot und nennt Feld und Stufe. Kein neues Feld
  bekommt still den Wert 0. Eingefroren werden auch Namen und Reihenfolge aller Aufzählungen, die als Index oder Zahl gespeichert werden und in keinem Feldtyp stehen (z. B.
  `FinanceCategory`); die Spur sucht sie alle und nennt die Liste im PR. 3. **Prüfsumme** über den Inhalt; stimmt sie nicht, „beschädigt“ statt halb geladen. 4. **Eingefrorene
  Spielstände** je Stufe, gepackt im Testprojekt, nur aus erfundenen Testdaten (`AGENTS.md` 2.1): zwei Dateien je Stufe – Saisonmitte mit laufenden Wettbewerben und zwei
  Managern, Modus „nur Weltkugel“ – und zu jeder ein Soll-Abdruck der Werte. 5. **Anleitung** in `docs/formate/spielstand.md` (auf den heutigen Stand gebracht) und ein Satz in `AGENTS.md` §4:
  was eine Spur bei einer Formatänderung tut.
- **Festlegungen:** Innerhalb einer Stufe bleibt das Lesen streng (fehlende oder unbekannte Felder = beschädigt). Neuere Stände werden weiter mit
  „falscher Version“ abgelehnt. Laden ändert die Datei nicht; erst Sichern schreibt die aktuelle Stufe. Stufen, die nie
  veröffentlicht wurden, dürfen zusammengefasst werden. HOK-Import und -Export bleiben unberührt.
- **Dateien:** `src/EishockeyManager.Core/Spielstand/**`, `UI/Screens/SaveLoad/**` nur für Meldungen, `HokCompareSnapshot.cs`/`HokCompareClasses.cs`
  und `tools/umbau-nachweis/**` nur, falls Kopf oder Prüfsumme sie brechen; Tests, `docs/formate/spielstand.md`, `AGENTS.md` (ein Satz).
- **Abnahme:** Test zählt Stufen und eingefrorene Stände (Soll = 2 × Stufen); nach dem Laden stimmen alle Werte mit dem Soll-Abdruck
  überein, Abweichungen durch Umstellungsschritte sind je Stufe einzeln benannt; eine künstliche Stufe nur im Test belegt alle Arten von Schritten, darunter ein
  entfallenes Feld, auf dessen Objekt später verwiesen wird; jeder eingefrorene Stand lädt, sichert, lädt gleich und spielt vier
  Saisonwechsel; Gegenproben, je rot bzw. abgelehnt: Feld ohne Schritt, falscher
  Anfangswert in der künstlichen Stufe, umgeordnete `FinanceCategory`, ein geändertes Byte, abgeschnittene Datei; Laden dauert höchstens 25 % länger als auf der Base
  (Median aus 10 Läufen, im PR). Erstreview zusätzlich mit
  Fuzzing der Datei.
- **Status:** gemergt 30.12.2026 (#1547; Erstreview nein, P2-1, P2-2, P3-1 und P3-2 behoben, Delta-Prüfung ja). Erste Stufe ist Schema 81.

### Spur `version-091` – Generatorlauf und Testversion

- **Teile:** 0. Kommentare „Saat N statt M“ in den Tests entfernen oder ohne Historie formulieren. 1. `markerliste.py --write` mit Klassen für alle offenen Stellen, entfallene Klassen entfernt; `funktionskarte.py --write`; ein Lauf je Werkzeug auf
  dem letzten Codestand. 2. `release.yml`: nur noch `win-x64`, Texte in Paket, Release und `README.md` angepasst (Linux nur
  für die Entwicklung). 3. `Version` 0.91, `CHANGELOG.md`: Änderungen seit 0.9 aus Sicht des Spielers, darunter behobene Fehler des Originals, F12-Fehlerbericht,
  Zusage zu den Spielständen (R35-D2), Hinweis, dass Stände aus 0.9 nicht laden.
  4. Aus `docs/reviews/2026-12-30-p5-schnitt-2.md`: P3-1 (Pfad in `docs/formate/spielstand-original.md`) und P3-2 (in `ModulzugriffeTests.Limits` Transfer, Finanzen und Statistik → Kader auf das gemessene Ist senken).
- **Dateien:** `tests/**` nur Kommentare (dazu die drei Zahlen aus Teil 4), `docs/formate/spielstand-original.md`, `docs/analyse/restliste-v1*`, `docs/re-abdeckung.md`, `.github/workflows/release.yml`, `README.md`, `CHANGELOG.md`, `Directory.Build.props`.
- **Abnahme:** `markerliste.py` endet mit Rückgabe 0, 0 Stellen ohne Klasse; kein Kommentar „Saat N statt M“ mehr in `tests/**` (#1361, laden-zuege-2 P3-2); `release.yml` läuft auf dem Branch mit `release=keins` grün und liefert genau ein
  Paket ohne Originaldateien; alle drei Läufe von `tools/pruefen.sh` (Änderung unter `.github/`).
- **Status:** gemergt 30.12.2026 (#1560; Erstreview nein wegen des Changelogs, behoben, Delta-Prüfung ja). Nächster Schritt: Gesamtreview.

### Release 0.91 (Leitstelle, nach Gesamtreview und R35-D3)

`release.yml` auf `main` mit `entwurf`, Probe des Nutzers nach kurzer Liste (Start mit Spielordner, neues Spiel, Spieltag live,
Sichern/Laden samt anderem Laufwerk und gesperrtem Ordner, F12), danach `veroeffentlichen`. Befunde aus 0.91 bekommen das Label `nutzer-befund` und gehen in die nächste Runde.

- **Probe (31.12.2026, lokale Session auf JK-NUC6CAY, Entwurf 15 von `73ee2090`):** acht Punkte bestanden, voller USB-Stick, hörbarer Ton und
  rechte Maustaste offen (Nutzer). Befund: F11 lässt Windows manchmal auf 1024 × 768 (#1565); Nutzer: Behebung in Runde 36, 0.91 mit
  Hinweis im Changelog veröffentlichen (R35-E19).

### Zurückgestellt (Entscheidung Nutzer bzw. fehlende Grundlage)

- R8-A01 (Spielstände aus Spurbranches laden nicht): Spurbranches sind keine Ausgabestände.

### Vormerkungen

- **DOSBox-Aufnahme `runde-22`:** erledigt bzw. ersetzt durch die lokalen DOSBox-Sessions der Runde 30 (A625, A706 belegt;
  A095 im Original nicht herstellbar, bleibt D).
- **Vor v1.0 (R20-D3-Zusatz):** Abweichungsliste vorgelegt und entschieden (24.11.2026, Runde 24).
- **Letzter Schritt vor v1.0 (Nutzer 17.11.2026, #936):** Aufräumen (Runde 27), Abschlussprüfung (Runde 28) und deren Fixes
  (Runde 29) erledigt; Testversion 0.9 veröffentlicht. Nach R30-D5 = A: Testversion 0.91 in Runde 35, Testversion 0.92 in Runde 36, v1.0 danach.
- **Runde 36 – gezielte Fehlersuche und Testversion 0.92 (Nutzer 29.12.2026):** Die Runde dient nur der Suche nach Unterschieden zum Original und ihrer Behebung; Ergebnis ist die Testversion 0.92. Befunde des Nutzers aus 0.91 (`nutzer-befund`) legt
  der Rundenplan zur Entscheidung vor. Dazu kommen die Funde aus Runde 35, die nach dem 29.12.2026, 20:58 gemeldet oder in #1511 dafür vorgemerkt sind. Vorgemerkte Wege: (1) **Zweigabdeckung schließen:** die 2.557 noch nicht zugeordneten Zweige von em.exe (165 Funktionen, vor allem Bildschirme, `docs/analyse/zweigabdeckung.md`). (2) **Duell im Emulator:** em.exe Tag für Tag aus
  einem HOK-Stand mit festem Zufall gegen das Remake laufen lassen und jede Abweichung melden. Zuerst ein Machbarkeitsversuch, denn `emu16.py` führt bisher nur einzelne Funktionen aus; Ausbau erst nach Entscheidung. (3) Nur bei Bedarf: zweite, blinde Zuordnung (Stichprobe von 40: ein
  übersehener Unterschied) und gezielte DOSBox-Aufnahmen. Vorschlag für das Ende der Suche: alle Zweige zugeordnet, und das Duell läuft über eine im Plan festgelegte Zahl von Tagen ohne unerklärte Abweichung. Formatänderungen brauchen ab 0.91 einen Umstellungsschritt (P7).
- **Regel für Funde (Nutzer 29.12.2026, R35-E18):** Was Spuren der Runde 35 neu finden, wird in der Übergabe gemeldet und erst in Runde 36 behoben, ausgenommen Befunde eines Reviews am eigenen PR.
- **Für Runde 36, Funde aus dem Fixlauf von `verlauf-reste` (#1535)** (bisher nur gelesen, je Teil zuerst am em.exe bestätigen): 1. Ändert der Spieler im Halt eines Vereins ohne Reihe die Taktik, gelten Einsatz und Angriff sofort (0x26/0x2C, 0x48E62). 2. Nach einem Eingriff per Klick auf Kopf oder Logo die Vereinsfelder 0x18–0x1D neu berechnen (0x952C bei jedem Verlassen der Aufstellung, Datei 0x41513–0x4151A; N-P3-1 der Nachprüfung). 3. Ein ersetzter Verletzter im Nationalteam behält seine alte Reihe (+0x15), auch im Export. 4. „VERL.“ in Farbe 0x10 (0x422E3). Abnahme: je Teil Test rot → grün; Halt ohne Änderung weiter bytegleich; Felder der Strafbank-Vergleiche und FILE84 Tag 1 nicht schlechter.
- **Testlücke Gesamtreview #848:** Speichern/Laden mitten in einer angehaltenen Live-Paarung (über die Oberfläche nicht
  erreichbar; prüfen, sobald ein Speicherweg im Live-Spiel dazukommt).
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
