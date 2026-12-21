# P8 – Session-Schicht: Inventur, Varianten, Gruppenschnitt

Entscheidungsvorlage der Spur `p8-konzept` (Runde 33, Welle 1, R33-D1 = A) zu
[openem-uebernahme.md](openem-uebernahme.md) P8 („Aktionen und Tageswechsel laufen auf einer Kopie und werden erst bei Erfolg
übernommen; Zeichnen bekommt nur eine lesende Sicht, Eingabe getrennt“). Stand `main` `9185f5e` (20.12.2026). Tabelle:
[p8-session.csv](p8-session.csv). Nur Doku; kein Code geändert.

## 0. Kurzfassung

- **Inventur:** 257 schreibende Stellen in `UI`, `Desktop` und `Tools` (Zählregel 1.1). Davon sind 89 Werkzeug (`Tools`,
  `ScreenDriver`), 80 Aktionen auf Eingabe, 8 Tageswechsel, 4 zulässige Kern-Ereignisse, 4 Ersetzen des Spielstands, 2 neue
  Spielstände, 11 Spielvorbereitung (`GameSetup`), 42 Anlegen beim ersten Zugriff (`??=`), 11 Anlegen mit Zufall
  (Börse, davon 9 beim Zeichnen oder Öffnen), 1 Verstoß beim Zeichnen, 2 Grenzfälle beim Öffnen und 3 Fehlalarme.
  `Desktop` schreibt nichts.
- **Messung** mit Originaldaten (2 Manager, Tag 54, 15 Spieltage): Spielstand 3,6 MB; Mediane aus 4 Läufen:
  `SaveGame.Save` 31–50 ms, `SaveGame.Load` 70–98 ms, eine Tiefenkopie über die Felder (Reflexion, 6 351 Objekte) 8–10 ms,
  `Continue()` 14–20 ms (höchstens 78–87 ms).
  Die Kopie über das Spielstandformat und die Tiefenkopie sind bytegleich und verhalten sich über 10 weitere `Continue()` gleich
  wie das Original.
- **Empfehlungen** (der Nutzer entscheidet; Fragen F1–F5 in Abschnitt 2):
  F1 **B** (Rückfallpunkt per Spielstandformat, Rücksprung nur bei Fehler oder Abbruch);
  F2 **D** (Schreibrechte des Kerns `internal`, Lesen öffentlich, dazu ein Architekturtest für die Pfade von Zeichnen und Öffnen);
  F3 **B** (`Update` bekommt die Aktionen als Parameter, `Draw` nur die Lesesicht);
  F4 **A** (beim Spielstart, Laden und Import anlegen; Abfragen legen nichts mehr an);
  F5 **A** (`GameSession` im Kern; Live-Eingriffe gehören zum laufenden Tageswechsel).
- **Gruppenschnitt:** `p8-kern` (Welle 2), danach parallel `p8-team` (Team + Manager), `p8-wettbewerbe` (Competitions +
  Statistics + `TableScreen`), `p8-live` (Live + `MatchDayScreen`) und `p8-rest` (oberste Ebene + SaveLoad). `p8-abschluss`
  schaltet die Sperre ein und zieht `Tools` und Tests nach (Abschnitt 3).

## 1. Inventur

### 1.1 Methode und Zählregel

Ausgewertet wurde mit einem Roslyn-Programm, das die Projekte mit ihrem Semantikmodell lädt: Core, UI, Desktop und Tools.
Den Quelltext des Programms enthält der Kommentar „Analyseprogramm“ in PR #1348; er ist nicht Teil des Repos.

- **Spielstand** sind die Core-Typen, die von `GameState` aus über Instanzfelder erreichbar sind, samt Basis- und abgeleiteten
  Typen. Das sind 92 der 261 Core-Typen. Hilfstypen wie `TableRow`, `LineupGrid` oder `StrengthRow` zählen nicht.
- **Zeile der Tabelle** ist eine Stelle im Quelltext von `src/EishockeyManager.UI`, `.Desktop` oder `.Tools`, die den Spielstand
  schreibt. Es gibt vier Arten:
  - **Feld:** Zuweisung, `++`/`--` oder `ref`/`out` auf ein Feld oder eine Eigenschaft eines Zustandstyps.
  - **Element:** Zuweisung an einen Indexer.
  - **Liste:** `Add`, `Remove`, `Clear`, `Sort` usw. auf eine Liste des Spielstands.
  - **Kern-Aufruf:** Aufruf einer Core-Methode, eines Getters oder Konstruktors, der den Spielstand schreibt. Das gilt auch, wenn
    die Methode es erst über weitere Aufrufe tut.
  Dazu kommt **Spielstand ersetzen** (`ScreenHost.Game =`). Stehen mehrere Arten in einer Zeile des Quelltexts, ist jede eine
  eigene Tabellenzeile.
- **Wirkung eines Kern-Aufrufs** wird je Empfänger bestimmt: Schreiben über `this`, über einen Parameter oder auf anderen
  Zustand. Eine Methode, die nur ein frisch erzeugtes Objekt füllt, schreibt nicht. Eine Methode, die einen übergebenen
  Zustand ändert, schreibt nur, wenn das Argument Zustand ist. Die Analyse führt das bis zum Fixpunkt.
  - `Zufall` heißt, die Methode zieht aus einem Strom des Spielstands (`BorlandRandom`, `LRandom`).
  - `Anlegen` heißt, sie schreibt nur über `??=`, legt also beim ersten Zugriff an.
  - `Anlegen mit Zufall` heißt, dieses Anlegen zieht dabei aus dem Strom.
- **Auslöser** folgt aus dem Aufrufgraphen der UI, ausgehend von festen Wurzeln:
  - `Screen.Draw`-Überschreibungen → Zeichnen;
  - `Enter` und Konstruktoren von Bildschirmen → Öffnen;
  - `Update` → Eingabe;
  - Methoden mit `[MenuEntry]` → Menükachel;
  - Szenarien, `ScreenDriver` und `Tools` → Werkzeug.

  Reicht eine Methode von mehreren Wurzeln aus, nennt die Spalte alle. Zwei Fälle sind von Hand berichtigt:
  - Die Iteratoren des Live-Bildschirms (`Script`, `Speak`, `Message`) laufen erst beim `MoveNext` aus `Update` → „Frame“.
  - `LiveSession.Run` läuft auf dem Arbeitsthread von `Continue` → „Arbeitsthread“.
- **Bewertung** ist von Hand nachgeprüft; jede Zeile, die vom Auslöser „Eingabe“ abweicht, ist im Quelltext angesehen.
  Fehlalarme bleiben in der Tabelle, sind markiert und gehen in keine Summe ein.
- **Grenzen:** Aliase über lokale Variablen (`var plan = game.ActiveManager.Training; plan[d, u] = …`) erkennt die Analyse nur,
  wenn die lokale Variable aus dem Spielstand stammt. Das ist der Normalfall; eine frisch erzeugte Liste wäre nicht Zustand.
  - Aufrufe über Delegaten (`Func<…>` in `ContractDialog`, `AutoLineupSwitch`) laufen über die Stelle, an der der Delegat entsteht.
  - Pfadabhängigkeit fehlt. `SponsorRating.Compute(…, randomSource ?? game.OriginalRandom)` zählt deshalb als Zug aus dem
    Spielstand, auch wenn ein eigener Strom übergeben wird. Daraus kommen die Fehlalarme der Bestenliste.

**Zählweise „wie viele Dateien greifen zu“** (Ausgangslage im Plan: 43–59): 53 Dateien der UI nennen `ScreenHost.Game`. 78
Dateien der UI greifen auf irgendein Core-Element zu (lesend oder schreibend, einschließlich `Testing`). 30 Dateien der UI
schreiben (ohne `Testing` und Fehlalarme). Für P8 zählt die letzte Zahl je Gruppe, für die Lesesicht die zweite.

### 1.2 Ergebnis je Gruppe

Spalten: Dateien und Zeilen der Gruppe; Dateien mit Kernzugriff; Lesezugriffe (lesende Core-Elementzugriffe); Dateien und
Stellen mit Schreibzugriff (ohne Fehlalarme). Aufteilung der Stellen:

- **Aktion:** einschließlich Spielvorbereitung, Ersetzen und neuer Spielstand; Werkzeug bei Tools und Testing.
- **Tag/Ereignis:** Tageswechsel und zulässige Ereignisse.
- **Anlegen:** beim ersten Zugriff, auch mit Zufall.
- **Verstoß:** Verstoß, Verdacht oder Grenzfall beim Zeichnen oder Öffnen.

| Gruppe | Dateien | Zeilen | mit Kernzugriff | Lesezugriffe | schreibend | Stellen | Aktion | Tag/Ereignis | Anlegen | Verstoß |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| Oberste Ebene (`Screens/*.cs`) | 26 | 3 830 | 14 | 358 | 7 | 33 | 24 | 6 | 1 | 2 |
| Competitions | 24 | 4 519 | 23 | 593 | 5 | 15 | 14 | 1 | 0 | 0 |
| Live | 11 | 2 398 | 9 | 392 | 4 | 12 | 2 | 5 | 3 | 2 |
| Manager | 9 | 2 334 | 8 | 260 | 7 | 53 | 17 | 0 | 29 | 7 |
| SaveLoad | 6 | 1 191 | 4 | 40 | 1 | 3 | 3 | 0 | 0 | 0 |
| Statistics | 7 | 1 531 | 7 | 191 | 1 | 8 | 0 | 0 | 8 | 0 |
| Team | 12 | 3 241 | 11 | 373 | 5 | 41 | 37 | 0 | 3 | 1 |
| UI-Bausteine (`UI/*.cs`) | 14 | 1 275 | 1 | 3 | 0 | 0 | 0 | 0 | 0 | 0 |
| Testing (`ScreenDriver`) | 1 | 210 | 1 | 3 | 1 | 1 | 1 | 0 | 0 | 0 |
| Desktop | 6 | 598 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | 0 |
| Tools | 60 | 5 449 | 36 | 487 | 24 | 88 | 88 | 0 | 0 | 0 |

**Zusammenfassung je Gruppe:**

- **Oberste Ebene:**
  - `GameOptionsScreen`: 7 Optionen.
  - `SetupScreen`: 11 Stellen Spielvorbereitung auf `GameSetup`/`ManagerSetup` vor dem Spielstart; dazu `AddManagers`,
    `NewGame.Create`, `ScreenHost.Game =` und das erste `Continue()`.
  - `SeasonEndSummaryScreen`: Saisonwechsel (`StartNextSeasonWithRenewals`, `ReturnToFirstActiveManager`, `Continue`).
  - `MainMenuScreen`: `Continue()` und das zulässige `OnMainMenu`.
  - `SeasonEndGameOverScreen` ersetzt den Spielstand.
  - Dazu ein Verstoß beim Zeichnen und ein Verdacht (1.4).
- **Competitions:**
  - `NationalLineupScreen`: 10 Aufstellungsaktionen des Bundestrainers.
  - `NationalSquadScreen`: `AutoNominate`, `ToggleNomination`.
  - `FriendliesScreen`: `PlayFriendly`.
  - `TeamInfoWindow`: `ToggleWatch`.
  - `DebCupDrawLive`: zulässiges `OnDebCupDrawLive`.
  - Sonst nur Anzeige (593 Lesezugriffe, die meisten aller Gruppen).
- **Live:**
  - `LiveSession` führt `Continue()` auf einem eigenen Thread aus. Der Bildschirm rechnet jede Minute über `LiveMatchDay.Step`.
  - Eingriffe setzen `CurrentManager` und übernehmen die Aufstellung (`LiveLineup.Apply`, `ApplyNationalLineup`), *während*
    der Tageswechsel angehalten ist.
  - Zwinkern zieht aus dem gemeinsamen Strom (zulässig, `LiveClock`).
- **Manager:**
  - Aktionen: `FinanceScreen` (Bank, Kredite, Aktien: 6), `AdvertisingScreen` (Angebote, Verlängerung: 3),
    `StadiumScreen` (Bauauftrag, Eintrittspreis: 3), `YouthScreen` (Förderung: 3), `InboxScreen` (Antworten: 2).
  - 29 der 53 Stellen sind Anlegen beim ersten Zugriff (`Finance(manager)`, `Stocks`) in Zeichenpfaden.
- **SaveLoad:** Laden und Import ersetzen den Spielstand. `SaveGame.Load` selbst schreibt nur in ein neues Objekt (Fehlalarm).
- **Statistics:** keine Aktion; nur Anlegen beim ersten Zugriff über `Finance(manager)` in `ClubStatisticsScreen`.
- **Team:**
  - `TransferScreen`: 15 Aktionen (Gebote, Verkauf, Vertrag, Talentsuche, Zuschuss).
  - `TacticsScreen`: 10, davon 3 direkte Feldänderungen an `Tactics`.
  - `LineupScreen`: 7, darunter das Feld `Club.AutoLineupEnabled`.
  - `ContractsScreen`: 4.
  - `TrainingScreen`: schreibt direkt in den Trainingsplan des Managers (`_plan[day, unit] =`).
- **Tools und Testing:** 88 Stellen in 24 Dateien. Die Szenarien setzen den Stand für Bildschirmfotos direkt, z. B.
  `Stadium.SetLevel`, Finanzfelder oder `HokCompare`/`HokExport`. `ScreenDriver.NextDay` ruft `AutoNominate`.
- **Desktop:** kein Zugriff auf den Spielstand.

**Schreibende API für die Session:** 63 verschiedene Ziele mit Bewertung „Aktion“ aus der UI (ohne `Tools`/`Testing`; alle
Kern-Aufrufe zusammen 100 Ziele, gezählt über die Spalte `Ziel` der CSV, Art „Kern-Aufruf“). Kern-Aufrufe:

- `GameState`: 34 Methoden.
- `TransferMarket`: 8.
- `Club`: 8.
- `NationalCoach`: 7.
- `Tactics`: 3.
- `GameOptions`: 2.
- `Contracts`: 1.
- `TalentScout`: 1.

Dazu kommen direkte Felder an `GameOptions`, `Tactics`, `Stadium`, `Club`, `GameState.CurrentManager` und `ManagerSetup`.

**Lesesicht:** Die UI liest 475 verschiedene Elemente aus 67 Zustandstypen. Am häufigsten:

- `GameState` 80;
- `Player` 40;
- `Stadium` 20;
- `NationalCoach` 19;
- `Club` 16;
- `Tactics` 14.

Dazu kommen Elemente aus 82 Core-Typen außerhalb des Spielstands, z. B. Tabellenzeilen und Regeln.

### 1.3 Abläufe, die die Session tragen muss

1. **Tageswechsel:** `MainMenuScreen.Continue_` (`Continue()`).
   - `LiveSession.Work` ruft `Continue()` auf dem Arbeitsthread. Der UI-Thread treibt dort die Minuten über `Step`/`Skip`
     und kann Eingriffe machen (`LiveMatchScreen.BeginIntervention`/`EndIntervention`).
   - Weitere Tageswechsel: `SetupScreen.TryStart` (erstes `Continue`) und `SeasonEndSummaryScreen`.
2. **Aktionen auf Eingabe:** 80 Stellen. Fast immer ist es ein Kern-Aufruf je Eingabe.
   - Ausnahme 1: `TransferScreen.Confirm` ruft je nach Fall `Bid`, `AnswerSeller`, `Offer`, `Accept` usw. hintereinander.
   - Ausnahme 2: `ContractsScreen.Offer` ruft `NegotiateRenewal` und danach `Contracts.Negotiate`.
3. **Spielstand ersetzen:** neues Spiel, Laden, Import, Spielende (4 Stellen `ScreenHost.Game =`).
4. **Spielvorbereitung:** `GameSetup` vor dem ersten `GameState`. Das gehört nicht zum laufenden Spielstand.
5. **Nebenkanäle ohne Spielstandsfeld:**
   - `ConditionalWeakTable` je `GameState`: Bestenlisten-Einträge des Saisonwechsels, `MatchGate.PreparedGates`, Zähler.
   - `[ThreadStatic]`-Felder des Spielkerns: Live-Treiber, `ManagerDayFlag`, `s_startMix`, `LastRules`.
   - Sie hängen am Objekt bzw. am Thread und nicht am Spielstandformat.

### 1.4 Verstöße „Zustand beim Öffnen/Zeichnen“ (getrennt gemeldet)

Keiner ist P0/P1. Bildschirmfotos und Abdrücke ändern sich durch keinen davon. Gesammelt als P3-Issue (siehe PR).

| # | Stelle | Was passiert | Bewertung |
|---|---|---|---|
| V1 | `MainMenuScreen.cs:364` (`DrawInfoBar`, Zeichnen) → `GameState.UpcomingMatch` → `MatchOn` → `Playoffs.SeriesOn` → `Playoffs.Prepare` (`Playoffs.cs:173`) | Legt die nächste Playoff-Runde an, sobald die vorige entschieden ist. Deterministisch, ohne Zufall; derselbe Aufruf steht auch in `InfoBarWindows.cs:44` (Eingabe). | Verstoß beim Zeichnen. Abhilfe in `p8-kern`: Runde im Tageswechsel anlegen, `SeriesOn` nur lesen. |
| V2 | `FinanceScreen.cs:212` (`Enter`), `:602/603/680/712/828` (Zeichnen), `MenuLamps.cs:117` (Zeichnen), `TransferScreen.cs:503` (Zeichnen) → `GameState.Stocks` | Getter `_stocks ??= StockMarket.Create(OriginalRandom)` zieht beim ersten Zugriff 90 Börsentage aus dem Strom. | Verdacht, praktisch nicht erreichbar: `NewGame.Create`, Import (`OriginalImport.Finance.cs:83`) und Laden setzen `_stocks`. Nur von Hand gebaute Stände (Tests, Szenarien) treffen ihn. Abhilfe F4. |
| V3 | 41 Stellen `Finance(manager)`, `Inbox`, `Ads`, `HomeGate`, `IsAdSlotAvailable` … (Zeichnen/Öffnen) | `manager.FinanceData ??= new ManagerFinance { … }`, ohne Zufall. | Anlegen beim ersten Zugriff. Für eine Lesesicht unzulässig. Abhilfe F4. |
| V4 | `LiveMatchScreen.cs:590/591` (`EndIntervention` aus `Enter`) | Beim Zurückkehren aus dem Eingriff übernimmt `Enter` die Aufstellung (`LiveLineup.Apply`) und setzt `CurrentManager` zurück. | Grenzfall: Abschluss einer Eingabe, kein bloßes Öffnen. Gehört in P8 als Ende der Aktion „Eingriff“ (F5) statt in `Enter`. |
| V5 | `HighscoreScreen.cs:101` (Konstruktor) → `HighscoreStore.Record` | Trägt beim Öffnen der Bestenliste ein und speichert die Datei `high\h.<Schlüssel>`; Zufall nur aus einem eigenen Strom. | Kein Spielstand (Fehlalarm der Analyse). Seiteneffekt auf eine Datei, wie im Original vor dem Anzeigen. Bleibt so. |

Die zulässigen Ereignisse nach `AGENTS.md` §4 erscheinen in der Tabelle als „Ereignis im Kern (zulässig)“:

- `OnMainMenu` (`MainMenuScreen.cs:122`, beim Aufbau);
- `OnDebCupDrawLive` (Eingabe);
- Zwinkern aus `LiveClock`/`LiveReporter`.

## 2. Varianten

### 2.0 Messung

Messprogramm: Konsolenprojekt gegen `EishockeyManager.Core.dll` (Release-Build des Messprogramms, .NET 10). Quelltext im PR-Kommentar
„Messprogramm“.

- **Aufruf:** `dotnet p8bench.dll gamedata 40`.
- **Ablauf:**
  - Neues Spiel aus den Originaldaten: Manager A Verein 2 Level 1, Manager B Verein 17 Level 3, Startwert 11.
  - 40 × `Continue()` (Stand: Tag 54, 15 Spieltage).
  - Je 30 × `SaveGame.Save`/`SaveGame.Load`.
  - 10 × eine Tiefenkopie über alle Instanzfelder per Reflexion: dieselbe Feldmenge wie `SaveGame.Fields`, Verweise einmal
    kopiert.
- **Rechner:** Cloud-Container mit 2 Kernen; 4 Läufe (einer gegen den Debug-, drei gegen den Release-Build des Kerns), die
  Spannen zeigen das Rauschen. Die Zahlen sind Größenordnungen, keine Abnahme.

| Messung | Ergebnis |
|---|---|
| Spielstand (JSON) | 3 613 864 Bytes |
| `Continue()` je Aufruf | Median 13,5–20,3 ms, Max 77–87 ms (n = 39 je Lauf) |
| `SaveGame.Save` | Median 30,8–50,2 ms (Min 14, Max 90) |
| `SaveGame.Load` | Median 69,8–97,6 ms (Min 42, Max 238) |
| Kopie über das Spielstandformat (Save + Load) | ≈ 110–150 ms |
| Tiefenkopie per Reflexion | Median 8,4–9,5 ms (Min 8,1, Max 48), 6 351 Objekte (`Player` 1 445, `PoolDatabaseName` 1 321, `int[]` 828 …) |
| `Save(Load(Save(g)))` = `Save(g)` | ja (bytegleich) |
| Original und Kopie über Spielstandformat nach 10 × `Continue()` | gleich (bytegleich, Tag 62) |
| Original und Tiefenkopie nach 10 × `Continue()` | gleich |
| Delegaten/Threading-Objekte im Objektgraphen | keine |

### F1 – Übernahme nur bei Erfolg

**Problem:** Wirft `Continue()` mitten im Tag eine Ausnahme oder wird der Tag abgebrochen, bleibt ein halber Spieltag im
Spielstand. Das sind Teile der Abrechnung, gezogene Züge und ein halb gerechneter Live-Spieltag. Dasselbe gilt für Aktionen aus
mehreren Kern-Aufrufen (`TransferScreen.Confirm`). Ziel ist alles oder nichts, ohne Verhaltensänderung: gleiche Züge,
Abdrücke und Bildschirme.

- **A) Arbeitskopie je Aktion über das Spielstandformat** (Save + Load, auf der Kopie arbeiten, bei Erfolg austauschen).
  - **Vorteile:**
    - Kein neuer Kopiercode.
    - Die Rundreise ist bytegleich und verhält sich über 10 Tage gleich.
    - `SaveGame.Fields` und der Schematest gibt es schon.
  - **Nachteile:**
    - ≈ 110–150 ms je Aktion, spürbar bei Aufstellungsklicks.
    - Nach dem Austausch zeigen alle Verweise der Bildschirme ins Leere. Betroffen sind gehaltene `Club`, `Player`,
      `TrainingPlan` (`_plan`) und `LiveSession._game`; jeder Bildschirm müsste über IDs neu auflösen.
    - Nebenkanäle (`ConditionalWeakTable`) hängen am alten Objekt.
    - Der Live-Tag läuft auf der Kopie, während die Oberfläche das Original liest.
- **B) Rückfallpunkt per Spielstandformat** (vor `Continue()` und vor jeder Session-Aktion `SaveGame.Save` in den Speicher,
  auf dem Original arbeiten, nur bei Ausnahme oder Abbruch `SaveGame.Load` und Spielstand ersetzen).
  - **Vorteile:**
    - Im Erfolgsfall bleibt die Objektidentität: keine toten Verweise, Nebenkanäle und `LiveSession` unverändert.
    - Es kostet 30–50 ms je Aktion; das Laden (70–100 ms) nur im Fehlerfall.
    - Nutzt nur geprüfte Teile (Rundreise bytegleich).
    - Der Test „Abbruch mitten im Tageswechsel lässt den Spielstand unverändert“ ist direkt formulierbar (Save vorher =
      Save nach Rücksprung).
  - **Nachteile:**
    - Kein „Arbeiten auf der Kopie“ im Wortsinn. Zwischenstände sind während der Aktion sichtbar; gewollt nur für die
      Live-Anzeige.
    - Nach einem Rücksprung ist das Objekt neu, die Oberfläche kehrt ins Hauptmenü zurück.
    - Ein Rückfallpunkt mitten in einer angehaltenen Live-Paarung ist nicht möglich. Speichern dort ist nicht geprüft
      (Vormerkung #848). Deshalb gehören Live-Eingriffe zur Transaktion des Tageswechsels (F5).
- **C) Handgeschriebene Tiefenkopie** (`Clone()` je Zustandstyp, als Arbeitskopie wie A oder als Rückfallpunkt wie B).
  - **Vorteile:**
    - Schnell: ≤ 10 ms, die Reflexionskopie ist die obere Schranke.
    - Kein JSON.
  - **Nachteile:**
    - 92 Zustandstypen zu pflegen; ein vergessenes Feld ist ein stiller Fehler.
    - Braucht einen eigenen Prüftest (Save(Kopie) = Save(Original)).
    - Als Arbeitskopie hat sie dieselben Verweisprobleme wie A.
    - Variante: eine generische Kopie über `SaveGame.Fields` (8–10 ms, keine Pflege). Sie wäre aber ein zweiter Weg neben dem
      Spielstandformat für dieselbe Aufgabe.
- **D) Befehlsjournal mit Rücknahme** (jede Änderung als Befehl mit Gegenbefehl).
  - **Vorteile:**
    - Keine Kopie.
    - Liefert nebenbei ein Protokoll.
  - **Nachteile:**
    - `Continue()` ändert in einem Tag tausende Felder über hunderte Methoden (rund 650 schreibende Core-Elemente laut Analyse).
    - Gezogene Züge müssten zurückgedreht werden.
    - Praktisch ein Neuschreiben des Kerns; kein Weg ohne Verhaltensrisiko.
- **E) Nur `Continue()` transaktional** (Rückfallpunkt wie B nur vor dem Tageswechsel, Aktionen direkt).
  - **Vorteile:**
    - Billigster Weg.
    - Deckt das größte Risiko ab (halber Spieltag).
    - 30–50 ms auf einen Tageswechsel mit Median 14–20 ms.
  - **Nachteile:**
    - Mehrteilige Aktionen (`TransferScreen.Confirm`, `ContractsScreen.Offer`) bleiben ohne Schutz.
    - Die Regel „Aktionen nur bei Erfolg“ gilt nur halb.

**Wirkung:**

- **Tests:** `TestSeason`/Core-Tests rufen `Continue()` weiter direkt. Die Session ist eine Schicht darüber, deshalb bleiben
  alle Abdrücke gleich.
- **`ScreenDriver`:** Über die Session kostet jeder Tag bei B/E +30–50 ms. Bei einem Szenario mit 200 Tagen sind das ≈ 6–10 s.
- **Moderne Grafik:** profitiert von B, weil Renderer auf stabile Objekte zeigen dürfen.
- **P5:** A/C binden P5 an die Kopiersemantik jedes Moduls; B nicht.

**Empfehlung B.** Gleiche Garantie wie A ohne die Verweisprobleme, zum Preis eines Speicherns je Aktion. Wird das bei Klicks
spürbar, kann `p8-kern` den Rückfallpunkt intern auf die generische Kopie über `SaveGame.Fields` (C-Variante, 8–10 ms)
umstellen, ohne Schnittstelle oder Gruppenspuren zu ändern.

### F2 – Lesesicht und Erzwingung

**Problem:** Die Regel „Bildschirme verändern keinen Spielzustand durch bloßes Öffnen oder Zeichnen“ gilt nur per Konvention.
Die UI schreibt an 20 Stellen direkt in Felder, Elemente und Listen (12 Aktionen, 7 Spielvorbereitung, 1 Grenzfall; dazu 36
in `Tools`). 30 Dateien schreiben, und aus Zeichenpfaden werden Kern-Methoden aufgerufen, die anlegen (V1–V3).

- **A) `IReadOnly…`-Schnittstellen für `GameState` und alle Einheiten** (`IReadOnlyClub`, `IReadOnlyPlayer` …; die UI sieht nur
  diese).
  - **Vorteile:**
    - Der Compiler erzwingt es vollständig.
  - **Nachteile:**
    - 67 Zustandstypen mit 475 gelesenen Elementen als Schnittstellen nachbauen.
    - Jede Abfrage des Kerns, die Einheiten liefert, braucht eine Lesevariante.
    - Kollidiert mit P5, das die Module neu schneidet.
    - Das größte Umbauvolumen.
- **B) Fassade nur für `GameState`** (`IGameView` mit Abfragen; Einheiten bleiben veränderbare Klassen).
  - **Vorteile:**
    - Klein.
    - Bündelt die 80 meistgelesenen `GameState`-Elemente.
  - **Nachteile:**
    - `club.AutoLineupEnabled = …`, `tactics.LineChange = …`, `_plan[d, u] = …` bleiben möglich.
    - Die halbe Erzwingung.
- **C) Architekturtest bzw. Roslyn-Analysator** (die Analyse dieser Inventur als Test: keine schreibende Stelle in Pfaden, die
  von `Draw`/`Enter`/Konstruktoren erreichbar sind; in der UI Schreiben nur über die Session).
  - **Vorteile:**
    - Keine Typänderung.
    - Deckt auch Kern-Aufrufe ab, die indirekt schreiben (V1, V2), was kein Typsystem kann.
  - **Nachteile:**
    - Kein Compilerfehler, nur ein roter Test.
    - Heuristisch: Aliase, Delegaten, Pfadabhängigkeit.
    - Braucht `Microsoft.CodeAnalysis.CSharp` als Testpaket. Neue feste Version, Offline-Spiegel im Release
      `claude-werkzeuge` nachziehen.
    - Laufzeit ≈ 15 s.
- **D) Schreibrechte über die Assembly-Grenze plus Test für Zeichnen/Öffnen** (Setter und mutierende Methoden der
  Zustandstypen werden `internal`; die UI schreibt nur über öffentliche Session-Aktionen im Kern; Lesen bleibt öffentlich;
  dazu ein schmaler Architekturtest nach C nur für die Pfade von `Draw`/`Enter`).
  - **Vorteile:**
    - Der Compiler erzwingt „UI schreibt nicht direkt“, weil die UI eine eigene Assembly ist.
    - Die 20 direkten Schreibstellen der UI werden Session-Aktionen.
    - Der Test schließt die Lücke „Zeichnen ruft eine Aktion“.
  - **Nachteile:**
    - Öffentliche `List<T>`-Eigenschaften (z. B. `Club.Players`) bleiben über `Add` beschreibbar, bis sie `IReadOnlyList`
      werden. Heute nutzt die UI das an 1 Stelle (`GameSetup.Managers.RemoveAt`).
    - `UI.Tests`, `Tools` und Szenarien brauchen `InternalsVisibleTo` oder einen Werkzeugzugang für ihren Testaufbau.
- **E) Momentaufnahme fürs Zeichnen** (`Draw` bekommt eine Kopie).
  - **Vorteile:**
    - Zeichnen kann den echten Stand nie ändern.
  - **Nachteile:**
    - Eine Kopie je Bild ist unbezahlbar (8–150 ms bei 60 Bildern/s).
    - Eine Kopie je Änderung braucht Änderungsverfolgung.
    - Versteckt Fehler (V2 würde auf der Kopie ziehen und verschwinden) statt sie zu melden.

**Wirkung:**

- **Tests:** D und A brechen den Testaufbau, der Felder direkt setzt (144 Testdateien der UI nennen `Host.Game`). Bei D reicht
  `InternalsVisibleTo` für `UI.Tests` (Core hat es schon für `Core.Tests`).
- **`ScreenDriver`:** unverändert, er bedient die Oberfläche.
- **Moderne Grafik:** profitiert bei A und D (der Renderer sieht nur Lesbares).
- **P5:** D setzt nur Zugriffsrechte und verträgt jeden späteren Modulschnitt; A legt Schnittstellen fest, die P5 wieder
  umwirft.

**Empfehlung D.** Größte Erzwingung pro Aufwand; der Compiler prüft die Assembly-Grenze, der Test nur das, was Typen nicht
ausdrücken können. Die `List<T>`-Lücke schließt `p8-abschluss` mit `IReadOnlyList` dort, wo die UI liest.

### F3 – Eingabe getrennt von `Update`

**Problem:** `Screen.Update` verarbeitet Eingabe, zählt Zeit (Live-Minuten, Animationen) und ruft Aktionen; Hilfsmethoden werden
aus `Update` und `Draw` gerufen. Beispiele: `AdvertisingScreen.CurrentOffer`, `FinanceScreen.StockOffset`,
`NewsBar.Shown`, `InboxScreen.Page`.

- **A) Bestand plus Test** (Regel nur über den Architekturtest aus F2).
  - **Vorteile:**
    - Kein Umbau der Bildschirme.
  - **Nachteile:**
    - Die Trennung bleibt unsichtbar.
    - Hilfsmethoden aus beiden Pfaden bleiben.
- **B) Fähigkeit als Parameter:** `Update(InputState input, GameActions actions)` und `Draw(Surface s, GameView view)`; der
  Bildschirm hält keinen schreibbaren Spielstand mehr. `ScreenHost.Game` entfällt zugunsten von `ScreenHost.Session`.
  - **Vorteile:**
    - Im Code sichtbar.
    - Der Compiler verhindert Aktionen aus `Draw`, solange der Bildschirm `GameActions` nicht in einem Feld ablegt. Das
      prüft der Test aus F2.
    - Mechanisch je Bildschirm umsetzbar.
  - **Nachteile:**
    - Signaturen von 51 Bildschirmklassen (`Update`/`Draw`) ändern sich.
    - Gemeinsame Hilfsmethoden müssen geteilt werden.
- **C) Befehlsobjekte:** `Update` liefert `GameCommand`s, der Host führt sie über die Session aus.
  - **Vorteile:**
    - Sauber.
    - Protokollierbar.
    - Gut für Wiederholung und Fernsteuerung.
  - **Nachteile:**
    - Dialoge, die das Ergebnis sofort zeigen (`Contracts.Negotiate`, `TransferMarket.Bid`, `QuoteConstruction`), werden
      zweistufig.
    - 60–100 Befehlstypen (63 Ziele mit Bewertung „Aktion“, 100 Ziele aller Kern-Aufrufe; siehe 1.2).
    - Mehr Umbau als B ohne mehr Erzwingung.
- **D) Eigene Steuerschicht je Bildschirm** (Controller/ViewModel, `Screen` nur Ansicht).
  - **Vorteile:**
    - Beste Grundlage für eine moderne Grafik.
  - **Nachteile:**
    - Neuschreiben fast aller Bildschirme.
    - Größe von P5.
    - Gehört nach v1.0.

**Wirkung:**

- **Tests:** B ändert die Testaufrufe von `Update`/`Draw` nur dort, wo Tests sie direkt rufen; die meisten gehen über
  `ScreenDriver`.
- **`ScreenDriver`:** ruft weiter `Host.Update`/`Host.Draw`.
- **Moderne Grafik:** B ist der Zwischenschritt zu D.
- **P5:** B ist unabhängig vom Modulschnitt.

**Empfehlung B.** Die Trennung wird im Code sichtbar, der Umbau bleibt mechanisch; D erst nach v1.0 mit der modernen Grafik.

### F4 – Anlegen beim ersten Zugriff (`??=`)

**Problem:** 53 Stellen in Zeichen- und Eingabepfaden legen über Getter an (42 ohne, 11 mit Zufall). Betroffen sind `Finance(manager)` → `FinanceData`
und `Stocks` (mit Zufall, V2); dazu `Playoffs.Prepare` (V1). Eine Lesesicht darf nicht anlegen. Ein Rückfallpunkt würde sonst
„Lesen“ als Änderung sehen.

- **A) Anlegen an festen Stellen:**
  - Wo: `NewGame.Create`, `SaveGame.Load`, Import und `AddManagers`.
  - Getter: liefern nur noch und werfen bei `null`.
  - `Playoffs.Prepare`: im Tageswechsel.
  - **Vorteile:**
    - Abfragen sind rein.
    - Der Fehler wird laut, falls ein Weg das Anlegen vergisst.
  - **Nachteile:**
    - Von Hand gebaute Teststände müssen anlegen.
    - Für das Original belegte Zugzeitpunkte (Börse 0x43AA4) bleiben, weil sie schon in `NewGame` liegen.
- **B) Reine Abfragevariante neben dem Getter** (`TryFinance`, `PeekStocks`): die UI nutzt die Abfrage, der Kern den Getter.
  - **Vorteile:**
    - Lokal.
  - **Nachteile:**
    - Zwei Wege.
    - Der alte Getter bleibt für die UI erreichbar, wenn F2 D ihn nicht `internal` macht.
- **C) Lassen und als `[APPROX]` dokumentieren.**
  - **Vorteile:**
    - Keine Arbeit.
  - **Nachteile:**
    - Widerspricht P8.
    - V2 bleibt ein Verdacht auf Zugverschiebung bei von Hand gebauten Ständen.

**Empfehlung A** in `p8-kern`. Die Abdrücke ändern sich nicht: Neue Spiele, Laden und Import legen schon heute an (V2).

### F5 – Ort der Session, Live-Tag und Nebenkanäle

**Problem:** Wo liegt die Session, und wie verhält sich der Live-Tag? Dort laufen `Continue()` auf einem Arbeitsthread und
Eingriffe der Oberfläche während der angehaltenen Paarung (V4).

- **A) `GameSession` im Kern:**
  - Ein Objekt hält den `GameState`.
  - Aktionen sind Methoden (Rückfallpunkt nach F1 B).
  - `Run(Continue)`/`ContinueLive(driver)` kapseln den Tageswechsel samt Live-Treiber.
  - Live-Eingriffe sind Methoden der laufenden Transaktion (`session.Live.Intervene(…)`, `EndIntervention`).
  - Ersetzen (neu, laden, importieren, Spielende) nur über die Session.
  - **Vorteile:**
    - Liegt im selben Assembly wie die `internal`-Mutatoren (F2 D).
    - Ohne Oberfläche testbar.
    - V4 wandert aus `Enter` in eine Aktion.
  - **Nachteile:**
    - Der Kern bekommt eine Schicht über `GameState`.
    - `LiveSession` (UI) wird dünner und verliert die Thread-Logik an den Kern.
- **B) Session in der UI** (`ScreenHost.Session`).
  - **Vorteile:**
    - Kern unverändert.
  - **Nachteile:**
    - Kann `internal`-Mutatoren nicht rufen, also kein F2 D.
    - Tests der Session brauchen die UI.
- **C) Eigene Assembly `EishockeyManager.Session`** zwischen Kern und UI.
  - **Vorteile:**
    - Klare Schicht.
  - **Nachteile:**
    - Neues Projekt in `EishockeyManager.slnx`.
    - `InternalsVisibleTo` vom Kern.
    - Mehr Verwaltung ohne Mehrwert gegenüber A.

**Empfehlung A.** Die Nebenkanäle (`ConditionalWeakTable`, `[ThreadStatic]`) bleiben mit F1 B unberührt, weil das Objekt
im Erfolgsfall dasselbe bleibt. Nach einem Rücksprung sind sie leer wie nach dem Laden; das ist heute schon so (Kommentar an
`SeasonChangeHighscoreEntries`).

### Wirkung der empfohlenen Kombination (F1 B, F2 D, F3 B, F4 A, F5 A)

- **Verhalten:**
  - Keine Änderung: gleiche Züge, Abdrücke und Bildschirme.
  - Der Rückfallpunkt liest nur (`Save`).
  - Das Anlegen wandert an Stellen, die es heute schon tun.
- **Kosten:**
  - `p8-kern`: Session, Rückfallpunkt, Live-Transaktion, F4, Architekturtest, Muster an 1–2 Bildschirmen.
  - Gruppen: 80 Aktionen (darin 12 direkte Schreibstellen) auf Session-Aktionen umstellen, Signaturen nach F3 B anpassen.
  - `p8-abschluss`: `internal` einschalten, `InternalsVisibleTo`/Werkzeugzugang für `UI.Tests` und `Tools` (88 Stellen in
    24 Dateien), `IReadOnlyList` für gelesene Listen.
- **Tests:**
  - Core-Tests unverändert.
  - UI-Tests mit direktem Aufbau bekommen `InternalsVisibleTo`.
  - Neu sind drei Tests: „Abbruch mitten im Tageswechsel lässt den Spielstand unverändert“ (Save vorher = Save nachher),
    „Fehler in einer Aktion → Rücksprung“ und der Architekturtest.
- **`ScreenDriver`:** API gleich; `NextDay` ruft `AutoNominate` über die Session.
- **Moderne Grafik:** Der Renderer bekommt `GameView` (nur lesen) und stabile Objekte.
- **P5:** Zugriffsrechte und Session sind unabhängig vom späteren Modulschnitt. P5 verschiebt Aktionen nur zwischen
  Modulen der Session.

## 3. Gruppenschnitt (Wellen 2–4)

Grundlage sind die schreibenden Stellen und Lesezugriffe aus 1.2. Gemeinsame Bausteine ändert nur `p8-kern`: `Screen.cs`,
`Widgets.cs`, `MenuTiles.cs`, `MainMenuScreen.cs` und `ScreenTransition.cs`. Feste Abnahme aller P8-Spuren laut Plan:

- kein geänderter Abdruck;
- Verlauf FILE52 Tag 1–8 mit 0 Feldern;
- Bildschirmfoto-Abläufe unverändert (Rauchtest);
- `--schnell`.

| Spur | Welle | Dateigrenzen | Inhalt | Umfang (Stellen/Lesezugriffe) | Modell |
|---|---|---|---|---|---|
| `p8-kern` | 2 | `src/EishockeyManager.Core/GameSession*.cs` (neu), die Getter aus F4 (`GameState.Manager.cs`, `Playoffs.cs`, Anlegen in `NewGame.cs`/`SaveGame.Reader.cs`/`OriginalImport*.cs`), `UI/Screen.cs`, `UI/Screens/Live/LiveSession.cs`, `MainMenuScreen.cs`, `MenuLamps.cs`, `InfoBarWindows.cs`, Muster `Manager/YouthScreen.cs` und `Team/TrainingScreen.cs`, Architekturtest unter `tests/EishockeyManager.UI.Tests/Architektur/` | Session (F5 A) mit Rückfallpunkt (F1 B); Live-Transaktion samt Eingriff (V4); F4 A (V1–V3); `Update`/`Draw`-Signaturen nach F3 B mit Übergangsweg (alte Überschreibung ruft neue); Architekturtest zunächst als Bericht (Liste) statt Fehler | 53 Stellen Anlegen (F4), V1, V4; Hauptmenü und `Continue` | Opus 5.5 |
| `p8-team` | 3 | `UI/Screens/Team/**`, `UI/Screens/Manager/**` (ohne die Muster aus `p8-kern`) | Aktionen auf Session: `TransferScreen` 15, `TacticsScreen` 10, `LineupScreen` 7, `ContractsScreen` 4, `FinanceScreen` 6, `AdvertisingScreen` 3, `StadiumScreen` 3, `InboxScreen` 2; Felder `Tactics.*`, `Club.AutoLineupEnabled`, `Stadium.TicketPrice` | 50 Aktionen (54 ohne Muster abzuziehen), 633 Lesezugriffe | Opus 5.5 |
| `p8-wettbewerbe` | 3 | `UI/Screens/Competitions/**`, `UI/Screens/Statistics/**`, `UI/Screens/TableScreen.cs` | `NationalLineupScreen` 10, `NationalSquadScreen` 2, `FriendliesScreen` 1, `TeamInfoWindow` 1, `DebCupDrawLive` (Ereignis); sonst nur Signaturen und `GameView` | 14 Aktionen, 784 Lesezugriffe + `TableScreen` | Sonnet 5.5 |
| `p8-live` | 3 | `UI/Screens/Live/**` (ohne `LiveSession.cs`), `UI/Screens/MatchDayScreen.cs` | Eingriffe (`BeginIntervention`, Rückkehr) auf die Live-Transaktion aus `p8-kern`; `GoalSceneCall`, Reporter, Signaturen | 2 Aktionen + Eingriff, 392 Lesezugriffe | Opus 5.5 |
| `p8-rest` | 3 | `UI/Screens/SaveLoad/**`, `SetupScreen.cs`, `TitleScreen.cs`, `SeasonEnd*.cs`, `SettingsScreen.cs`, `GameOptionsScreen.cs`, übrige `UI/Screens/*.cs` außer den Dateien von `p8-kern`/`p8-wettbewerbe`/`p8-live` | Ersetzen (neu, laden, importieren, Spielende) über die Session; Saisonwechsel; Optionen 7; Spielvorbereitung bleibt auf `GameSetup` | 10 Aktionen, 4 Ersetzen, 2 neue Spielstände, 11 Spielvorbereitung; ≈ 398 Lesezugriffe | Opus 5.5 |
| `p8-abschluss` | 4 | `Core` (Sichtbarkeit), `src/EishockeyManager.Tools/**`, `UI/Testing/ScreenDriver.cs`, Testprojekte (`InternalsVisibleTo`, Testaufbau), neue P3 der Runde | `internal` für Setter und Mutatoren (F2 D), `IReadOnlyList`, Werkzeugzugang für Szenarien (88 Stellen), Architekturtest von Bericht auf Fehler | 89 Werkzeugstellen | Opus 5.5 |

**Reihenfolge:** `p8-kern` → die vier Gruppenspuren parallel → `p8-abschluss`.

- `p8-team` ist die größte Gruppe. Sie startet zuerst bzw. bekommt die erste Fortsetzung.
- Die Gruppen berühren keine gemeinsamen Dateien: `Team.MessageBox` liegt in `Team/TeamUi.cs` und gehört `p8-team`, ebenso
  `NewsBar` (Manager). Die übrigen Nutzer lesen sie nur.

**Abnahme je Gruppe**, zusätzlich zur festen Abnahme:

1. Der Architekturtest meldet für die Dateien der Gruppe keine schreibende Stelle außerhalb von Session-Aktionen. In Pfaden
   von `Draw`/`Enter`/Konstruktoren meldet er gar keine.
2. Jede umgestellte Aktion hat einen Test über die Session, bei mehrteiligen Aktionen den Rücksprung bei Fehler. Die
   Abdrücke der Gruppe bleiben gleich.
3. Die Bildschirmfoto-Abläufe der Gruppe sind bytegleich mit `main`:
   - `p8-team`: Mannschaft, Aufstellung, TransferVertrag, TransferAngebot, Finanzen, Manager.
   - `p8-wettbewerbe`: Paarungen, Nationalteam, Statistiken, TabellenOriginal.
   - `p8-live`: Live, LiveRechtsklick, LiveVerschraenkt, TorszeneDauer.
   - `p8-rest`: Speichern, HokImportAblauf, Saisonende, Einstellungen, NeuerManager.
4. `p8-live` zusätzlich: Mitschnitt-/Verlaufsprobe über einen Live-Spieltag mit Eingriff, gleiche Züge wie `main`
   (`RngTwinProbeTests`).
5. `p8-rest` zusätzlich: Mehrsaisonprobe (Saisonwechsel über die Session, 4 Saisonwechsel, passiver und aktiver Manager).

`p8-kern` und `p8-abschluss` zusätzlich:

- alle drei Läufe von `tools/pruefen.sh`;
- der Test „Abbruch mitten im Tageswechsel lässt den Spielstand unverändert“ (Plan).
