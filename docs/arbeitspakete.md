# Arbeitspakete

Die Portierung ist in Pakete aufgeteilt, die parallel in eigenen Chats bearbeitet werden können.
Jedes Paket hat einen Branch `paket/<name>`, eigene Dateien und klare Abnahmekriterien.
Regeln und Einrichtung: [AGENTS.md](../AGENTS.md). Den Status pflegt jedes Paket nur in seinem eigenen Abschnitt.
Abgeschlossene Runden stehen in [archiv/](archiv/) und müssen beim Einstieg nicht gelesen werden.

**Koordination:** Die Leitstelle verteilt Pakete, prüft und mergt Pull Requests und pflegt Fahrplan und Doku
(Rollen: [prozess/zusammenarbeit.md](prozess/zusammenarbeit.md)).

## Aktuelle Runde: Runde 33 – Session-Schicht P8 (Plan 20.12.2026, Entscheidungen und Go 20.12.2026)

Runde 32 abgeschlossen am 20.12.2026: [archiv/runde-32.md](archiv/runde-32.md). Auftrag:
[analyse/openem-uebernahme.md](analyse/openem-uebernahme.md) P8 Session-Schicht, Renderer nur lesend (R30-D5 = A: Runde 33 P8).

**Inhalt Runde 33 (Umfang C, Nutzer 20.12.2026):** Welle 1 räumt vor P8 auf: P3-Spur (#1278, #1176, #1337), #1331 (Rest Züge
nach dem Laden), lokale DOSBox-Session mit #1335 (DOSBox-Start) und dem zweiten Verlauf über den Saisonwechsel (R32-D4 Variante D);
parallel das P8-Konzept (nur Doku). Danach P8 in Wellen: Kern, Bildschirmgruppen, Abschluss (Sperre).

**Ausgangslage (Base `main` `1cfecf6`):** `ScreenHost.Game` ist ein öffentlich setzbares `GameState?`; rund 43–59 Dateien in
`src/EishockeyManager.UI` greifen auf den Spielstand zu (je nach Zählweise; `p8-konzept` legt die Zählregel fest), Aufrufe reichen von reinen Abfragen (`Finance`, `RankHistory`, `Inbox`)
bis zu Aktionen (`Continue`, `AddManagers`, `NegotiateRenewal`, `SellStock`, `ToggleNomination`, `Game.CurrentManager =` …) und
direkten Feldänderungen an `Club`/`Player`/`Manager`. 32 Einträge in `UI/Screens` (Gruppen: Competitions 24 Dateien/4.519 Zeilen,
Team 12/3.241, Live 11/2.398, Manager 9/2.334, Statistics 7/1.531, SaveLoad 6/1.191, Rest auf oberster Ebene: Hauptmenü,
Spieltag, Saisonende, Setup, Titel, Einstellungen, Tabelle …). Kopie oder Lesesicht des Spielstands gibt es nicht
(`IReadOnly…` nur an Einzellisten). #1198 (B1, B2, B4) ist mit `dosbox-verlauf` (#1256) erledigt (`Assert-EmFocus`,
`Assert-EmStartValues`, README „Markierungstag“) – die Leitstelle schließt es mit dem Merge des Plans.

**Regeln der Runde:** wie Runde 32 (Base = aktueller `main` beim Start, ein Branch `paket/<spur>`, ein PR, Teile als Commits,
höchstens drei Fortsetzungen, keine geplanten Aufgaben aus Läufen, R15-E2 = C, R21-D2 = A, Belege nach `prozess/zusammenarbeit.md`
§5 Punkt 7, Mitschnitt schlägt Lesart, kein Code aus OpenEM, keine Originaldaten oder Bilder im Code-Repo, kein
`markerliste.py --write`; Spielstände dürfen bis v1.0 inkompatibel werden, Schemawechsel nacheinander mergen). Zusätzlich:

- **P8 ist ein Umbau ohne Verhaltensänderung:** Verlauf FILE52 Tag 1–8 bleibt bei 0 Feldern (Szenario `verlauf-tag`,
  `tools/dosbox/verlauf-remake.ps1` bzw. Test), Abdrücke (`RngTwinProbeTests`, Mehrsaison) und Bildschirmfotos ändern sich
  nicht. Ändert sich ein Abdruck, ist das ein Befund, keine neue Sollwerttabelle.
- **Dateigrenzen der P8-Gruppenspuren** sind die Ordner der Gruppe; gemeinsame Bausteine (`Screen.cs`, `Widgets.cs`,
  `MenuTiles.cs`, `MainMenuScreen.cs`, `ScreenTransition.cs` und die geteilten Bausteine aus „Spurgruppe P8“) ändert nur
  `p8-kern` bzw. die Spur, der sie zugeteilt sind.
- Neue Befunde ohne P0/P1 als P3-Issue (Sammlung für den letzten Lauf der Runde); P0/P1 oder Verhaltensänderung erst nach
  Vorlage beim Nutzer.

**Entscheidungen** (Problem, Möglichkeiten, Empfehlung; Nutzer 20.12.2026 alle wie empfohlen):

- **R33-D1 – Zuschnitt P8.** P8 ist „L“ und berührt alle Bildschirme. Wie Session und Lesesicht aussehen (Kopie des Spielstands
  je Aktion, Lesesicht auch für `Club`/`Player`/`Manager`, Erzwingung durch Typen oder Prüfung), ist noch nicht untersucht; ein
  falscher Ansatz wäre in vier Gruppenspuren zu korrigieren.
  - A) **Konzept → Kern → Gruppen → Abschluss:** Welle 1 `p8-konzept` (nur Doku: Inventur je Bildschirm, 3–5 Varianten,
    Empfehlung, Gruppenschnitt), Entscheidung des Nutzers, Welle 2 `p8-kern`, Welle 3 Gruppenspuren parallel, Welle 4
    `p8-abschluss` (Sperre einschalten). + Konzept läuft konfliktfrei neben den Fixspuren, Ansatz steht vor dem Umbau fest;
    − eine Entscheidungsrunde mehr, P8 endet frühestens mit Welle 4.
  - B) Kern sofort mit Konzept als Teil 1, Gruppen danach. + eine Welle weniger; − Entscheidung fällt im Lauf ohne den Nutzer, der
    Kern wartet auf die Fixspuren (gleiche Core-Dateien).
  - C) Eine Spur für ganz P8 nacheinander. + keine Konflikte; − drei Fortsetzungen reichen nicht, ein Review über alles.
  - D) In Runde 33 nur Konzept und Kern; Gruppen zusammen mit P5 in Runde 34. + Umbau einmal, im Zuschnitt von P5; − Runde 34 wird
    sehr groß, Erzwingung kommt erst danach.
  - **Empfehlung A.**
  - **Entscheidung Nutzer 20.12.2026: A.**
- **R33-D2 – Datum der Nachrichten (#1278 P3-1).** Das Original datiert jede Nachricht um `random(0, 3)` Tage zurück (em.exe
  0x4B2F6, Datei 0x4B33E); das Remake zieht den Wurf, zeigt aber den heutigen Tag (`[APPROX]` in `FinanceInbox.cs`).
  - A) Wie im Original: Posteingang und Nachrichtenleiste zeigen das zurückdatierte Datum, Wert im Spielstand. + Originaltreue,
    Wurf ist schon da; − Verhaltensänderung, Rundreise des Datumsfelds prüfen.
  - B) Heutiges Datum bleibt als `[ABWEICHUNG]` (lesbarer). + keine Arbeit; − Abweichung ohne Not.
  - C) Wie im Original, Remake-Verhalten nach v1.0 als Einstellung. + beides; − Einstellung kostet zusätzlich.
  - D) Erst per DOSBox belegen (lokale Session), dann A. + sichtbarer Beleg; − Wurf und Feld sind schon aus em.exe belegt.
  - **Empfehlung A.**
  - **Entscheidung Nutzer 20.12.2026: A.**
- **R33-D3 – #1331 (Züge nach dem Laden, Rest).** WM-Schleife 0x555A3 → 0x44E3F ist belegt, der Fix (`e4b4180`) verschiebt den
  Zufall im Modus 4 und bricht 7 fremde Saat-/Sollwerttests; „nur Weltkugel“ (Würfe 0x554FD–0x55557) braucht einen Mitschnitt.
  - A) Eigene Spur `laden-zuege-2`: Teil 1 WM-Schleife mit Anpassung der fremden Tests (R15-E2 = C), Teil 2 „nur Weltkugel“ nach
    dem Mitschnitt aus `dosbox-saison` (Fortsetzung). + klare Zuständigkeit, Beleg vor Änderung; − zweiter Teil wartet auf die
    lokale Session.
  - B) Beides in `p3-reste`. + ein Lauf weniger; − kein P3, mischt Verhaltensänderung mit Einzelpunkten.
  - C) Nur WM-Schleife jetzt, „nur Weltkugel“ in Runde 35. + Runde kleiner; − Rest bleibt offen.
  - D) Beides erst nach dem Mitschnitt in Welle 2. + ein Teil; − WM-Schleife wartet ohne Grund.
  - **Empfehlung A.**
  - **Entscheidung Nutzer 20.12.2026: A.**
- **R33-D4 – Abnahme zweiter Verlauf (R32-D4 Variante D).** `tage-sichern` bedient keine Fenster mit Eingabe
  (Vertragsverhandlungen, Saisonwechsel); der Verlauf FILE52 deckt nur September/Oktober ab.
  - A) Verlauf ab einem Stand kurz vor dem Saisonwechsel (Vorschlag FILE84, 16.04.1994) bis mindestens zum dritten Spieltag der
    neuen Saison, Modus `einzeln`: Zufallszustände je Tag gleich, 0 Felder, Rundreise 0; Mitschnitt rand/lrandom der Tage mit
    Saisonwechsel. Abweichungen als Issues an eine Fixspur `verlauf-saison-fix` (Welle 2). + messbar wie D4 = A; − Fixspur kann
    die Runde verlängern.
  - B) Nur Zufallszustände gleich, Felder als Issues für Runde 34. + sicher erreichbar; − Saisonwechsel bleibt ungeprüft.
  - C) Nur Bericht, Fixes in Runde 35 vor 0.91. + Runde bleibt klein; − Befunde liegen lange.
  - D) A, aber nur bis zum 1. Mai (Saisonwechsel selbst), ohne neue Saison. + kürzer; − Saisonstart (Spielplan, Kader) fehlt.
  - **Empfehlung A.**
  - **Entscheidung Nutzer 20.12.2026: A.**
- **R33-D5 – Gesamtreview am Rundenende.**
  - A) Risikoorientiert durch ChatGPT (`prozess/anhang.md` C). B) Eng: Session-Schicht (Übernahme nur bei Erfolg, Abbruch, Laden
    und Speichern, Tageswechsel, Lesesicht), Saisonwechsel-Verlauf, #1331. C) Keins; Verläufe ersetzen es. D) Erst nach Runde 34
    zusammen mit P5.
  - **Empfehlung B:** P8 soll kein Verhalten ändern; das Review sucht genau dort Stellen, an denen es doch passiert.
  - **Entscheidung Nutzer 20.12.2026: B.**

**Folge (Entscheidungen 20.12.2026):** Welle 1 parallel `p3-reste`, `laden-zuege-2` (Teil 1), `p8-konzept` (nur Doku) und
`dosbox-saison` (lokal JK-NUC6CAY). `p3-reste` und `laden-zuege-2` können sich in Saat-/Sollwerttests treffen: Merge in
Reihenfolge der Fertigstellung, der zweite rebaset (Fixlauf ohne Befund). Nach `p8-konzept` hat der Nutzer die
Varianten entschieden (R33-E1, „Spurgruppe P8“). Welle 2: `p8-kern` (Startbedingung in „Spurgruppe P8“), dazu `laden-zuege-2` Teil 2 (nach dem Mitschnitt)
und `verlauf-saison-fix` (nur bei Abweichungen). Welle 3 nach Merge von `p8-kern`: Gruppenspuren parallel (Abschnitte unten). Welle 4: `p8-abschluss`, dann Gesamtreview. **Go Nutzer 20.12.2026** für alle Wellen samt Folgeläufen,
Reviews und Plan-Review, Modelle wie in der Tabelle; die Leitstelle arbeitet die Runde selbständig ab und legt nur vor, was ohne
Entscheidung des Nutzers nicht weitergeht. Start nach Merge des Plans.

| Spur | Welle | Inhalt | Modell | Grund |
|---|---|---|---|---|
| `p3-reste` | 1 | #1278 (P3-1 nach D2, P3-2), #1176, #1337 ohne P3-1 der Runde 32 (`mitschnitt-auswerten.py` → `dosbox-saison`) | Opus 5.5, Erstreview Opus 5.5 | Jugend/Rangliste/Torhüterwertung, HOK-Kopf: Spielkern |
| `laden-zuege-2` | 1/2 | #1331 nach D3 | Opus 5.5, Erstreview Opus 5.5 | Zufallsfolge, fremde Sollwerte |
| `p8-konzept` | 1 | Inventur, Varianten, Gruppenschnitt (nur Doku) | Opus 5.5, Review Sonnet 5.5 | Architekturentscheidung |
| `dosbox-saison` | 1 | #1335, Verlauf Saisonwechsel nach D4, Mitschnitt „nur Weltkugel“, #1337 P3-1 (lokal) | Opus 5.5, Review Opus 5.5 | Original bedienen, Mitschnitt, Bewertung |
| `verlauf-saison-fix` | 2 | Abweichungen aus `dosbox-saison` (nur bei Bedarf) | Opus 5.5, Erstreview Opus 5.5 | Saisonwechsel, Spielkern |
| `p8-kern` | 2 | Session mit Rückfallpunkt (F1 B), Lesesicht, Hauptmenü, geteilte Bausteine, Muster an 2 Bildschirmen | Opus 5.5, Erstreview Opus 5.5 | Architektur, Laden/Speichern, Tageswechsel |
| `p8-team` | 3 | `Screens/Team`, `Screens/Manager` | Opus 5.5, Erstreview Opus 5.5 | viele Aktionen (Verträge, Transfer, Finanzen) |
| `p8-wettbewerbe` | 3 | `Screens/Competitions`, `Screens/Statistics`, `TableScreen` | Sonnet 5.5, Erstreview Opus 5.5 | überwiegend Anzeige, nach Muster mechanisch |
| `p8-live` | 3 | `Screens/Live`, `MatchDayScreen` | Opus 5.5, Erstreview Opus 5.5 | Live-Eingriffe, Minutenschritt |
| `p8-rest` | 3 | `Screens/SaveLoad`, Setup, Titel, Saisonende, Einstellungen, übrige oberste Ebene | Opus 5.5, Erstreview Opus 5.5 | Laden/Speichern, Spielstart, Saisonende |
| `p8-abschluss` | 4 | Sperre einschalten (Typen bzw. Prüfung nach Konzept), neue P3 der Runde | Opus 5.5, Erstreview Opus 5.5 | Erzwingung bricht ggf. Tests |

**Modelle (Nutzer 21.12.2026):** alle ab jetzt neu angelegten Läufe mit Claude Opus 5.6 bzw. Sonnet 5.6 statt 5.5; die Tabelle
nennt für die schon gelaufenen Spuren das tatsächlich verwendete Modell.

Plan-Review Sonnet 5.5 (reiner Doku-PR). Gesamtreview (D5): ChatGPT GPT-6.2 Sol (lange Diffs über viele Bildschirme, Verhalten
unverändert prüfen), ergänzend Gemini 4 Hydrogen nur auf Wunsch.

### Spur `p3-reste` – gesammelte P3 (Welle 1)

- **Inhalt:** #1278 P3-1 (Datum der Nachrichten nach R33-D2) und P3-2 zusammen mit #1176 (gleiche Ursache: Torhüter-/Rangliste
  nach der Jugendaufnahme, `SaisonendeBesterTorhueterTests`; erst klären, ob die Jugend beim Belegen eines Poolplatzes dessen
  Saisonstatistik übernimmt – Beleg nach `zusammenarbeit.md` §5 Punkt 7, dann Test oder Fix); #1337: P3-1 bis P3-4 aus
  `reviews/2026-12-17-p3-reste.md`, P3 aus `reviews/2026-12-17-dosbox-verlauf.md` nur R-03 (R-01 gehört `dosbox-saison`, R-02 ohne Handlungsbedarf), aus dem Gesamtreview
  Punkte 2–4 (HOK-Kopf `OriginalSaveWriter.cs` +0x25–0x37, Marken `CupsWorld.cs`/`AutoSave.cs`, Testlücke `965B+0xE6`).
- **Dateien:** je Issue; `FinanceInbox.cs` und Nachrichtenanzeige in `UI` nur für #1278 P3-1; gemeinsame Dateien minimal. Nicht
  `tools/dosbox/**` und `docs/analyse/dosbox-verlauf.md` (gehören `dosbox-saison`), nicht `OriginalImport.cs`/`GameState.LoadQuirk.cs` (gehört `laden-zuege-2`).
- **Abnahme:** je Punkt Test (rot → grün) oder Begründung mit Beleg; für #1278 P3-1 Rundreise des Datumsfelds (`SaveGame` und
  `OriginalExportRoundTripTests` grün; Bildschirme Posteingang/Nachrichtenleiste ändern sich hier gewollt); Mehrsaisonprobe bei
  Jugend/Saisonende; `--schnell`. Ändern `p3-reste` und `laden-zuege-2` denselben Sollwert (z. B. A706 in `LadenZuegeTests.cs`),
  gilt nach dem Rebase die Messung am neuen Head.
- **Status (20.12.2026):** PR #1347, alle drei Teile fertig, Review offen. Teil 1: Kennungen Torhüter/Topscorer vor der Jugend
  (Jugend übernimmt Poolstatistik wie im Original, `r33_jugend_poolplatz.py`); Teil 2: `Message.DateBack` (Schema 74); Teil 3:
  HOK-Kopf, Marken, Testlücke 965B+0xE6, Kleinkram. Ohne Änderung: #1337 P3-1 (Kommentare nennen den Sollwert schon „aus dem
  Remake“), P3-3 (akzeptiert), dosbox-verlauf R-03 (PS-5.1-Probe nur unter Windows, Dateien von `dosbox-saison`). Neu: #1350 (P3).

### Spur `laden-zuege-2` – Züge nach dem Laden, Rest (Welle 1, Teil 2 in Welle 2, #1331)

- **Teile:** 1. WM-Schleife nach dem Laden (Datei 0x555A3 → 0x44E3F) wie `e4b4180` (Branch `paket/p3-reste`, zurückgenommen)
  samt Anpassung der 7 fremden Saat-/Sollwerttests (Liste in #1325) nach R15-E2 = C/R21-D2 = A. 2. „nur Weltkugel“ nach dem Laden
  (Datei 0x54CEE → 0x553FF, Würfe 0x554FD–0x55557) nach dem Mitschnitt aus `dosbox-saison` Teil 3 – erst nach dessen Merge, als
  Fortsetzung. 3. #1354 (P2): Laden am Markierungstag (Modus 4, FILE84) würfelt Deutschland vor den WM-Spielen des ersten „Tag
  weiter“, nicht am 29. April (Zuteilung Leitstelle R33).
- **Dateien:** `OriginalImport.cs`, `GameState.LoadQuirk.cs`, `GameState.MainMenu.cs`/`GameState.HotSeat.cs` (nur der Faktor),
  `GameState.Integration.cs` minimal, die betroffenen Tests.
- **Abnahme:** roter Test je Teil, Rückschaltprobe; Verlauf FILE52 Tag 1–8 weiter 0 Felder; `--schnell`.
- **Status:** Teile 1–3 fertig in #1346 (Ready for review), Erstreview offen.

### Spur `p8-konzept` – Session-Schicht entwerfen (Welle 1, nur Doku)

- **Ziel:** Entscheidungsvorlage für P8 (`analyse/openem-uebernahme.md` P8), Bericht `docs/analyse/p8-session.md` (neu).
- **Inhalt:** 1. **Inventur:** je Bildschirm (32 Einträge in `UI/Screens` samt Unterordnern) jeder schreibende Zugriff auf den
  Spielstand – Kern-Aufruf (`GameState.*`) oder direkte Feldänderung an `Club`/`Player`/`Manager`/Listen – mit Datei:Zeile,
  ausgelöst durch Eingabe, Öffnen (`Enter`) oder Zeichnen; dazu Zugriffe aus `Desktop` und `Tools` (`ScreenDriver`, Szenarien).
  Ergebnis als Tabelle (`docs/analyse/p8-session.csv`, Zählregel angeben) und Zusammenfassung je Gruppe. Verstöße „Zustand beim Öffnen/Zeichnen“
  getrennt melden (P3-Issue bzw. Vorlage, wenn P0/P1). 2. **Varianten (3–5, Vor-/Nachteile, Empfehlung):** Übernahme nur bei
  Erfolg (Kopie je Aktion über das Spielstandformat, handgeschriebene Tiefenkopie, Befehlsjournal mit Rücknahme, nur
  `Continue()` transaktional), Lesesicht (`IReadOnly…` für `GameState` und Einheiten, Fassade nur für `GameState`, Architekturtest
  bzw. Roslyn-Analysator, Momentaufnahme fürs Zeichnen), Eingabe getrennt von `Update`; Kosten je Variante (Laufzeit einer Kopie
  mit Originaldaten messen, Zahl betroffener Stellen), Wirkung auf Tests, `ScreenDriver`, spätere moderne Grafik und P5.
  3. **Gruppenschnitt** für Welle 3 (Dateigrenzen, Reihenfolge, Modell) und Abnahme je Gruppe.
- **Dateien:** nur `docs/analyse/p8-session.md`/`.csv` (neu). Kein `src/**`, keine Tests.
- **Abnahme:** jede Zeile der Inventur mit Datei:Zeile; Messung der Kopie mit Befehl und Zahl; Review Sonnet 5.5.
- **Status (20.12.2026):** Teile 1–3 fertig, [analyse/p8-session.md](analyse/p8-session.md) und `.csv`, PR #1348 – Review.

### Spur `dosbox-saison` – DOSBox-Start, Verlauf über den Saisonwechsel (Welle 1, lokal JK-NUC6CAY)

- **Teile:** 1. **#1335:** `Start-EmGame` mit `--noconsole`, Fenstersuche über `[EmWin]::WindowOf(…, 'PDCurses')` statt
  `MainWindowHandle` (auch `mitschnitt.ps1:138`), Fenster erst ab Client-Größe > 0; README-Voraussetzung „aus eigenem
  PowerShell-Fenster starten“ (Vordergrundsperre). #1337 P3-1 (`mitschnitt-auswerten.py` `realign`: Scheinstelle bei
  erfolgloser Stapelkorrektur) mit Probe; R-01 aus `reviews/2026-12-17-dosbox-verlauf.md` (Ablage `abgleich.md` je Tag im
  Bericht berichtigen). Abnahme: Pflichtprobe EXPORT44 läuft durch. 2. **Verlauf Saisonwechsel (R33-D4):**
  `tage-sichern`/Abläufe um die Fenster mit Eingabe des Saisonwechsels erweitern (zuerst Seitenfotos je Tag, welche Fragen kommen),
  Ausgangsstand Vorschlag FILE84; Original sichern, Wiederholbarkeit und Zustände wie `analyse/dosbox-verlauf.md` Teil 1;
  Mitschnitt rand/lrandom der Tage mit Saisonwechsel (`mitschnitt.ps1`). 3. **Mitschnitt „nur Weltkugel“ nach dem Laden** für
  `laden-zuege-2` Teil 2 (Stand mit Modus „nur Weltkugel“; fehlt einer, per `emtool hok patch` herstellen oder Rückfrage).
  4. **Remake-Vergleich** (`verlauf-remake.ps1`, Modus `einzeln`) gegen `main`; Abweichungen je Feld als Issues (Label `befund`,
  P0–P3) für `verlauf-saison-fix`.
- **Dateien:** `tools/dosbox/**`, `docs/analyse/dosbox-verlauf.md` (neuer Abschnitt „Verlauf Saisonwechsel“), Szenario
  `verlauf-tag` nur, falls für den Saisonwechsel nötig. Stände und Mitschnitte nur im Referenz-Repo
  (`original/spielstaende/verlauf/<stand>/`, selbst ablegen und mergen, Branch `daten/dosbox-saison`). Nicht `src/**` sonst.
- **Abnahme:** Teil 1 wie #1335; Teil 2 Wiederholbarkeit (zwei Läufe bytegleich), Mitschnitt vollständig; Teil 4 Tabelle je Tag
  (Züge, Zustände, Felder, Rundreise) wie Teil 3 von `dosbox-verlauf`; Review Opus 5.5.
- **Kurzaufruf (lokal, Opus 5.5):**

  > EM R33 dosbox-saison – Repo kaaasi/eishockey-manager-redone. Arbeite nach `docs/vorlagen/spur-start.md`. Spur:
  > `dosbox-saison`. Agent: Claude Code (lokal, JK-NUC6CAY). Zuerst in beiden Klonen unter `C:\Github-Repos\`
  > (`eishockey-manager-redone`, `eishockey-manager-referenz`) `git fetch origin` und `main` auf `origin/main` bringen (nur ohne
  > lokale Änderungen, sonst Rückfrage). Originaldaten aus dem Referenz-Klon; Software nur nach Rückfrage installieren; Rückfragen
  > an den Nutzer erlaubt. Bilder und Spielstände legst du selbst im Referenz-Repo ab und mergst sie selbst (Branch
  > `daten/<name>`, PR und Merge per `gh api`); Link im Code-PR; nichts davon ins Code-Repo (Regel 2.1). Besonderheiten: DOSBox-Läufe
  > startet der Nutzer aus seinem eigenen PowerShell-Fenster (#1335), du gibst ihm dafür die fertigen Befehle.
- **Status (21.12.2026):** PR #1345, alle vier Teile fertig, Review offen. Teil 1: EXPORT44 läuft durch (aus der Sitzung, ohne
  Nutzer), realign-Probe alt rot/neu grün. Teil 2: FILE84 über 6 Tage (Saisonwechsel + 5 Tage), Mitschnitt Tag 1 und 2;
  **Abnahme „bytegleich“ nur für TAG01**, TAG02–06 inhaltlich gleich, Rest-Bytes in D294 schwanken im Original selbst.
  Teil 3: nach dem Laden im Modus „nur Weltkugel“ keine Würfe 0x554FD–0x55557 (4 Stände). Teil 4: Befunde #1354 (P2) und
  #1355 (P3, Entscheidung zu Hot-Seat-Vergleichen). Daten: kaaasi/eishockey-manager-referenz#62.
  Fixlauf (21.12.2026) zum Review: P2-1 → #1362 (Rundreise Tag 6), P3-1 Satz im Bericht, P3-2 Probe mit allen drei
  Verwerf-Zweigen, P3-3 = #1360.

### Spur `verlauf-saison-fix` – Vergleich über den Saisonwechsel (Welle 2)

- **Modell:** Opus 5.5, Erstreview Opus 5.5. **Abhängig von:** Merge `dosbox-saison`. **Befunde:** #1355 und die Abweichungen,
  die der Vergleich danach zeigt.
- **R33-E2 = B (Nutzer 21.12.2026, #1355):** Vergleichsschalter „Börsentag je Manager wie im Original“ (em.exe 0x5784A je
  Tagesabschluss eines Managers) nur für das Szenario `verlauf-tag` und Tests, als `[REMAKE]` markiert; das Spiel bleibt bei #188
  (Börsentag einmal je Kalendertag). #1354 gehört `laden-zuege-2`.
- **Teile:** 1. Schalter samt Test (mit Schalter rand-Folge FILE84 Tag 2 über den ersten Tagesabschluss hinaus gleich dem Mitschnitt,
  ohne Schalter Verhalten unverändert). 2. Verlauf FILE84 Tag 1–6 mit Schalter gegen die abgelegten Stände
  (`original/spielstaende/verlauf/file84/`) in der Cloud nachrechnen; Abweichungen reproduzieren, roter Test, Fix wie im Original
  (P0/P1 oder Verhaltensänderung erst nach Vorlage). Tag 1 erst nach Merge der `laden-zuege-2`-Fortsetzung (#1354) werten.
- **R33-E4 = B (Nutzer 21.12.2026, #1366, nach Beleg aus C):** Meisterterm aus dem Play-off-Rest der Vorsaison (0x5D3B über
  8-Bit-Umlauf ab [0xCFFA] = 0xFF) ist ein Fehler des Originals und bleibt korrigiert (N2 = B), im Code als `[ABWEICHUNG]` an
  `CurrentParticipation`; Werbebewertung, Werbeangebote und Folgefelder nach dem Saisonwechsel sind aus dem Verlaufsvergleich
  ausgenommen (Bericht benennt die Felder).
- **Dateien:** Schalter in einer eigenen Datei `GameState.*.cs` bzw. in der Börsenrechnung minimal, `Scenarios/Verlauf.cs`, je
  Abweichung die betroffene Kerndatei; nicht `OriginalImport.cs`/`GameState.LoadQuirk.cs` (gehören `laden-zuege-2`).
- **Abnahme:** Verlauf Saisonwechsel FILE84 Tag 1–6 mit Schalter 0 Felder (TAG02–06 inhaltlich, D294-Restbytes ausgenommen wie im
  Bericht), Zufallszustände je Tag gleich; FILE52 Tag 1–8 weiter 0; Mehrsaisonprobe; `--schnell`.
- **Status (21.12.2026, Fortsetzung 3, Spur fertig – Review):** PR #1365. Teil 1 (Schalter), #1359, #1362, Teil 3 (Schritt (c),
  WM-Zusatzwurf, Gebote 0x059B8), #1366 nach R33-E4 = B; dazu Werbebewertung ohne beendete Aufstiegsrunde (Tag 1 rand gleich bis
  Nr 5965) und Nachrichtenspeicher D294 (Restlaufzeit nach den Menüs, Satzfolge im Export; Tag 2–4 bis auf Speicherreste gleich).
  Offen als Befunde: #1379 (Tag 1 Saisonschleife 0x26F20), #1380 (Tag 4), #1381 (Tag 5), #1382 (Tag 6).

### Spur `dosbox-weltkugel` – Rücksprung der WM-Schleife im Modus 1 (lokal JK-NUC6CAY, R33-E3 = D)

- **Modell:** Opus 5.5, Review Opus 5.5. **Befund:** #1360. **R33-E3 = D (Nutzer 21.12.2026):** erst per DOSBox-Mitschnitt
  belegen, dann entscheidet der Nutzer zwischen A (stehen bleiben wie im Original), B (`[ABWEICHUNG]`, weiterspielen) und C.
- **Inhalt:** Mitschnitt (`tools/dosbox/mitschnitt.ps1`) von `file80-weltkugel/TAG07` → `TAG08` (Referenz-Repo
  `original/spielstaende/verlauf/`) mit Haltepunkten an Datei 0x54CEE, 0x553FF, 0x554CF und in der WM-Schleife; belegen, wo die
  WM-Schleife in der zweiten Saison zurückkehrt und ob das Original wirklich bei jedem „Tag weiter“ ohne Fortschritt neu ernennt
  (Etat +500.000 DM); dazu ein zweiter „Tag weiter“ (TAG08 → TAG09) zur Wiederholbarkeit.
- **Dateien:** `tools/dosbox/**` nur falls nötig, `docs/analyse/dosbox-verlauf.md` (Abschnitt „Modus 1 ab der zweiten Saison“).
  Mitschnitte im Referenz-Repo (`original/spielstaende/verlauf/file80-weltkugel/`, Branch `daten/dosbox-weltkugel`, selbst
  ablegen und mergen). Kein `src/**`.
- **Abnahme:** Rücksprungstelle mit Adresse belegt, Ergebnis als Kommentar in #1360; Review Opus 5.5.
- **Status (21.12.2026):** PR #1374 fertig, Review offen. Original hängt nicht: „Tag weiter“ im Menü 0x555A3 wird bei leerem
  WM-Kader abgewiesen (0x454B4–0x454F2, Kurzmeldung), den Etat bucht das Laden (0x54CEE → 0x553FF); mit WM-Kader „auto“ geht
  es weiter (16.04.1995). Daten kaaasi/eishockey-manager-referenz#63.

### Spur `weltkugel-kader` – Modus 1 ab der zweiten Saison wie im Original (Welle 5, R33-E3 neu = A)

- **Modell:** Opus 5.6, Erstreview Opus 5.6. **Abhängig von:** Merge `p8-abschluss`. **Befund:** #1360 (Beleg aus
  `dosbox-weltkugel`, #1374; `docs/analyse/dosbox-verlauf.md` „Modus 1 ab der zweiten Saison“).
- **R33-E3 neu = A (Nutzer 21.12.2026):** wie im Original – (1) der Saisonwechsel leert den WM-Kader des Bundestrainers (Satz 5
  ab TAG07 0 Plätze), (2) das Hauptmenü weist „Tag weiter“ mit weniger als 10 Spielern im WM-Kader ab und zeigt die Kurzmeldung
  „Wollen Sie die WM wirklich mit SO wenigen Spielern bestreiten?“ (em.exe Datei 0x454B4–0x454F2, 0x0C0B8; Prüfung als Ereignis
  im Kern über die Session, nicht im Bildschirm), (3) geändert (Nutzer 22.12.2026): der Etat wird genau einmal je
  Ernennung gebucht, beim Laden nicht (weder `*.ems` noch HOK); die erneute Buchung bei jedem Laden im Modus 1 (0x43B09 → 0x54CEE →
  0x553FF → 0x554A6) ist ein Fehler des Originals und bleibt korrigiert (`[ABWEICHUNG]`).
- **Dateien:** Kern (Saisonwechsel Bundestrainer, Laden Modus 1), Hauptmenü-Ereignis, Szenario `verlauf-tag` (Kader „auto“ vor
  „Tag weiter“ im Modus 1), Tests.
- **Abnahme:** je Punkt roter Test (Stände `file80-weltkugel/TAG06`–`TAG09` im Referenz-Repo), Verlauf Modus 1 TAG07 → TAG10
  feldgleich bis auf das Konto von Satz 5 (Etat je Laden, siehe (3)); TAG08 ist der Stand nach der Abweisung, der WM-Tag nach „auto“
  (AUTO08) ist #1392; FILE52 Tag 1–8 weiter 0; Mehrsaisonprobe Modus 1 (`FourSeasonChanges_WorldOnly` mit „auto“);
  `--schnell`.
- **Status (22.12.2026):** PR #1389 fertig, Review offen. (1) war schon erfüllt (Test ergänzt), (2) Prüfung in
  `GameSession.RequestDay`, (3) Laden bucht keinen Etat mehr. TAG07 → TAG08 → TAG09 → TAG10 feldgleich bis auf das Konto von Satz 5.
  Dazu „auto“ nach den Poolwerten. Offen: WM-Tag nach „auto“ (#1392, 449 Felder), Ausländer nach Pool +0x13 (PURVES).

### Spurgruppe P8 (Wellen 2–4)

**R33-E1 (Nutzer 20.12.2026, alle Empfehlungen aus [analyse/p8-session.md](analyse/p8-session.md) Abschnitt 2):** F1 = B
(Rückfallpunkt per Spielstandformat vor `Continue()` und jeder Session-Aktion, Rücksprung nur bei Ausnahme oder Abbruch;
bei spürbarer Last intern auf generische Kopie über `SaveGame.Fields` umstellbar), F2 = D (Setter und mutierende Methoden des
Kerns `internal`, Lesen öffentlich, schmaler Architekturtest für `Draw`/`Enter`/Konstruktoren), F3 = B
(`Update(InputState, GameActions)`, `Draw(Surface, GameView)`, `ScreenHost.Game` entfällt zugunsten `ScreenHost.Session`),
F4 = A (Anlegen nur bei Spielstart, Laden, Import, `AddManagers`; Getter werfen bei `null`; `Playoffs.Prepare` im
Tageswechsel), F5 = A (`GameSession` im Kern, Live-Eingriffe gehören zur Transaktion des Tageswechsels). Gruppenschnitt wie
Bericht Abschnitt 3.

**Folge:** `p8-kern` (Welle 2) startet nach Merge von `p8-konzept` und `p3-reste`, ohne auf `laden-zuege-2` (Teil 2 wartet auf
den Mitschnitt) zu warten. `laden-zuege-2` und `p8-kern` berühren `OriginalImport*.cs`: wer später gemergt wird, rebaset und
weist die feste Abnahme (Abdrücke, FILE52) gegen den dann aktuellen `main` nach (Fixlauf ohne Befund). `ScreenHost.Game` bleibt
neben `ScreenHost.Session` bis `p8-abschluss`. Danach `p8-team`,
`p8-wettbewerbe`, `p8-live`, `p8-rest` parallel (Welle 3), dann `p8-abschluss` (Welle 4). Gemeinsame Bausteine (`Screen.cs`,
`Widgets.cs`, `MenuTiles.cs`, `MainMenuScreen.cs`, `ScreenTransition.cs`) und die **geteilten Bausteine** (`Team/TeamUi.cs` samt
`AutoLineupSwitch`, `PlayerInfoPopup`, `PlayerDataWindow`, `PlayerHintLine`, `NewsBar`; `UI/*.cs` außerhalb `Screens` wie
`ShortMessageTexts.cs`, `OriginalDialog.cs`, `MenuEntries.cs`, `Assets.cs`) bekommen ihre endgültige Signatur in `p8-kern`;
danach ändert sie keine Gruppenspur. Gemeinsame Testdateien (`BildschirmeFreipruefungTests.cs`,
`BildschirmeOeffnenZustandTests.cs`) gehören `p8-kern`; Gruppenspuren passen dort höchstens ihre eigenen Zeilen an (R15-E2 = C). braucht eine Gruppenspur dort
etwas, meldet sie es im PR (Label `spur-wartet`), die Leitstelle entscheidet.

**Feste Abnahme aller P8-Spuren:** kein geänderter Abdruck; Verlauf FILE52 Tag 1–8 0 Felder; Bildschirmfoto-Abläufe unverändert
(Rauchtest); `--schnell`. `p8-kern` und `p8-abschluss` zusätzlich alle drei Läufe von `tools/pruefen.sh`.

#### Spur `p8-kern` – Session, Rückfallpunkt, Lesesicht (Welle 2)

- **Modell:** Opus 5.5. **Abhängig von:** Merge `p8-konzept`, `p3-reste`. **Befunde:** #1349; P3-3/P3-4 aus
  `reviews/2026-12-20-p8-konzept.md`.

- **Teile:** 1. `GameSession` im Kern (F5 A) mit Rückfallpunkt (F1 B): Aktionen, `Run(Continue)`/`ContinueLive(driver)`,
  Ersetzen (neu, laden, importieren, Spielende); Tests „Abbruch mitten im Tageswechsel lässt den Spielstand unverändert“ (Save
  vorher = Save nach Rücksprung) und „Fehler in einer Aktion → Rücksprung“. 2. F4 A: Anlegen beim ersten Zugriff an feste
  Stellen (V1–V3 aus Bericht 1.4, #1349), Getter rein. 3. Live-Transaktion samt Eingriff (V4), `LiveSession` dünner.
  4. `Update`/`Draw`-Signaturen nach F3 B mit Übergangsweg (alte Überschreibung ruft neue), `ScreenHost.Session`; Muster an
  `Manager/YouthScreen.cs` und `Team/TrainingScreen.cs`; Architekturtest unter `tests/EishockeyManager.UI.Tests/Architektur/`
  zunächst als Bericht (Liste), nicht als Fehler.
- **Dateien:** `src/EishockeyManager.Core/GameSession*.cs` (neu), Getter aus F4 (`GameState.Manager.cs`, `Playoffs.cs`, Anlegen in
  `NewGame.cs`/`SaveGame.Reader.cs`/`OriginalImport*.cs` nur die Anlegestellen), `UI/Screen.cs`, `UI/Screens/Live/LiveSession.cs`,
  `MainMenuScreen.cs`, `MenuLamps.cs`, `InfoBarWindows.cs`, `ScreenTransition.cs`, `Widgets.cs`/`MenuTiles.cs` nur für die
  Signaturen, die zwei Musterbildschirme, Architekturtest, geteilte Bausteine (siehe „Folge“) samt endgültiger Signatur, gemeinsame Testdateien, Tests dazu.
- **Risiko:** Getter werfen bei `null` (F4 A) – Spielstände ohne angelegte Daten (z. B. `FinanceData`) legt `SaveGame.Reader`
  beim Laden an (bis v1.0 dürfen Spielstände inkompatibel werden, R30-D1 = C).
- **Abnahme:** feste Abnahme; die zwei neuen Tests rot vor dem Umbau (bzw. Rückschaltprobe); #1349 erledigt; Erstreview Opus 5.5.
- **Status:** Teile 1–4 fertig (#1363), Erstreview offen; Muster für die Gruppenspuren: [analyse/p8-muster.md](analyse/p8-muster.md).

#### Spur `p8-team` – Team und Manager (Welle 3)

- **Modell:** Opus 5.5. **Abhängig von:** Merge `p8-kern`.
- **Inhalt:** Aktionen auf die Session (`TransferScreen` 15, `TacticsScreen` 10, `LineupScreen` 7, `ContractsScreen` 4,
  `FinanceScreen` 6, `AdvertisingScreen` 3, `StadiumScreen` 3, `InboxScreen` 2; direkte Felder `Tactics.*`,
  `Club.AutoLineupEnabled`, `Stadium.TicketPrice`), Signaturen nach F3 B.
- **Dateien:** `UI/Screens/Team/**`, `UI/Screens/Manager/**` (ohne die Muster aus `p8-kern`), Tests dazu.
- **Abnahme:** Architekturtest ohne Meldung für die Dateien der Gruppe; jede umgestellte Aktion mit Test über die Session,
  mehrteilige mit Rücksprung bei Fehler; Abläufe Mannschaft, Aufstellung, TransferVertrag, TransferAngebot, Finanzen, Manager
  bytegleich mit `main`; Erstreview Opus 5.5.
- **Teile:** 1. Manager (`FinanceScreen`, `FinanceBookScreen`, `AdvertisingScreen`, `StadiumScreen`, `InboxScreen`).
  2. Team (`TacticsScreen`, `LineupScreen`, `ContractsScreen` samt `ContractDialog`). 3. Transfer (`TransferScreen`,
  `TransferDialog`), Architekturtest der Gruppe, Abläufe bytegleich.
- **Status:** Teile 1–3 fertig (#1369); Erstreview: P2-1 (Tests je Aktion) im Fixlauf behoben, Delta-Prüfung offen.

#### Spur `p8-wettbewerbe` – Wettbewerbe und Statistik (Welle 3)

- **Modell:** Sonnet 5.5. **Abhängig von:** Merge `p8-kern`.
- **Inhalt:** `NationalLineupScreen` 10, `NationalSquadScreen` 2, `FriendliesScreen` 1, `TeamInfoWindow` 1, `DebCupDrawLive`
  (Ereignis im Kern bleibt), sonst Signaturen und `GameView`.
- **Dateien:** `UI/Screens/Competitions/**`, `UI/Screens/Statistics/**`, `UI/Screens/TableScreen.cs`, Tests dazu.
- **Abnahme:** wie `p8-team`; Abläufe Paarungen, Nationalteam, Statistiken, TabellenOriginal; Erstreview Opus 5.5.
- **Status:** fertig, Erstreview offen. Signaturen nach F3 B für alle Bildschirme der Gruppe, Aktionen über `actions.Do` (Nationalaufstellung, WM-Kader, Freundschaftsspiele, Auslosung live, Markierung zum Zusehen). Offen für `p8-abschluss`: `InfoBarWindows.Update` (gemeinsamer Baustein) ruft noch den Übergangsweg `Update(input, GameState?)` der Info-Fenster; `NationalLineupScreen.Tactics` nutzt `TacticsScreen` (`p8-team`) mit `host.Game`. Fixlauf zum Erstreview: Tests über die Session für Nationalaufstellung, Einzelnominierung, Markierung, Auslosung live und Rücksprung des Freundschaftsspiels; `Draw` von `CupPairingsScreen`, `LeaguePairingsScreen`, `EuropeanCupScreen` und `StrengthScreen` liest nur `view`; Lambdas der Nationalaufstellung nutzen den Spielstand der Aktion. Für `p8-abschluss` bleiben die lesenden Eigenschaften (`Overview`, `Group`, `Rankings`, `Order`, `Sections`, `Trophies` u. a.) und `Update`-Wege der Gruppe mit `Host.Game` (Test-API), vor Entfernen von `ScreenHost.Game` auf `GameView` umzustellen.

#### Spur `p8-live` – Live-Spiel (Welle 3)

- **Modell:** Opus 5.5. **Abhängig von:** Merge `p8-kern`.
- **Inhalt:** Eingriffe (`BeginIntervention`, Rückkehr) auf die Live-Transaktion aus `p8-kern`, darunter
  `MatchEngine.ApplyNationalLineup` in `LiveMatchScreen.EndIntervention` (fehlt in der Inventur, P3-1 aus
  `reviews/2026-12-20-p8-konzept.md`; klären, ob `LiveTeam` zum Spielstand zählt); `GoalSceneCall`, Reporter, Signaturen.
- **Dateien:** `UI/Screens/Live/**` ohne `LiveSession.cs`, `UI/Screens/MatchDayScreen.cs`, Tests dazu.
- **Abnahme:** wie `p8-team`; Abläufe Live, LiveRechtsklick, LiveVerschraenkt, TorszeneDauer; Probe über einen Live-Spieltag mit
  Eingriff mit gleichen Zügen wie `main` (`RngTwinProbeTests`); Erstreview Opus 5.5.
- **Status:** fertig (#1370), Erstreview Nein (P2-1, P3-1), Fixlauf: beide behoben, Delta bei der Leitstelle. Eingriffe am Halt
  als je eine Aktion (`LiveIntervention.Act`, Abbruch über `LiveRun.Abort`); der Rahmen `LiveInterventionFrame` beendet den
  Eingriff in der Eingabe der Rückkehr; `LiveTeam` steht nicht im Spielstand, gehört aber zur Transaktion des Tags
  (`analyse/p8-muster.md`).

#### Spur `p8-rest` – Laden/Speichern, Start, Saisonende, Optionen (Welle 3)

- **Modell:** Opus 5.5. **Abhängig von:** Merge `p8-kern`.
- **Inhalt:** Ersetzen (neu, laden, importieren, Spielende) über die Session, Saisonwechsel, Optionen (7), Spielvorbereitung
  bleibt auf `GameSetup`.
- **Dateien:** `UI/Screens/SaveLoad/**`, `SetupScreen.cs`, `TitleScreen.cs`, `SeasonEnd*.cs`, `SettingsScreen.cs`,
  `GameOptionsScreen.cs`, übrige `UI/Screens/*.cs` außer den Dateien von `p8-kern`, `p8-wettbewerbe`, `p8-live`; Tests dazu.
- **Abnahme:** wie `p8-team`; Abläufe Speichern, HokImportAblauf, Saisonende, Einstellungen, NeuerManager; Mehrsaisonprobe
  über die Session (4 Saisonwechsel, passiver und aktiver Manager); Erstreview Opus 5.5.
- **Status:** Teile 1–3 fertig (#1372), Erstreview offen.

#### Spur `p8-abschluss` – Sperre einschalten (Welle 4)

- **Modell:** Opus 5.5. **Abhängig von:** Merge aller Welle-3-Spuren. **Befunde:** neue P3 der Runde.
- **Inhalt:** `internal` für Setter und Mutatoren (F2 D), `IReadOnlyList` für gelesene Listen (z. B. `GameSetup.Managers`),
  Werkzeugzugang bzw. `InternalsVisibleTo` für `UI.Tests`, `Tools`, Szenarien (89 Werkzeugstellen), Architekturtest von Bericht
  auf Fehler, Übergangsweg der alten Signaturen und `ScreenHost.Game` entfernen; danach neue P3 der Runde.
- **Dateien:** `Core` (Sichtbarkeit), `src/EishockeyManager.Tools/**`, `UI/Testing/ScreenDriver.cs`, Testprojekte, gemeinsame
  Bausteine nur für das Entfernen des Übergangswegs.
- **Abnahme:** feste Abnahme; Build ohne Warnungen; Architekturtest als Fehler grün; Test „Abbruch mitten im Tageswechsel lässt
  den Spielstand unverändert“ weiter grün (Rückfallpunkt greift auch mit `internal`); `ScreenHost.Game` entfernt; Erstreview
  Opus 5.5.
- **Status:** Teile 1 und 3 fertig, Teil 2 zum Teil (#1386): `ScreenHost.Game` und alte Signaturen entfernt, Abbruch am Host,
  Architekturtest als Fehler; Setter des Kerns `internal` (Werkzeugzugang für `UI.Tests` und `emtool`), P3 aus #1361. Offen –
  Entscheidung Nutzer: Sperre der mutierenden Methoden (die Aktionen der Oberfläche sind Lambdas in `actions.Do`, die diese
  Methoden aus der UI-Assembly rufen) und `IReadOnlyList`; Vorschlag im PR.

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
  Zusätzlich eigene RE-Spur „Zweigabdeckung von em.exe“ (#1276, Nutzer 12.12.2026; Abdeckung je Zweig statt je Funktion, Opus 5.6).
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
