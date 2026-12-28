# Spielstand (eigenes Format)

Spur `speichern` (Runde 3, Welle B, Audit G11). Dieses Dokument wächst mit den Teilen der Spur
(`-rng`, `-ids`, `-format`, `-dialog`). Import der Original-Spielstände `*.HOK` ist nicht Teil dieses Formats.

## Zufallszustand (Teil `-rng`)

Der Spielstand hat vier Zufallsquellen: `GameState.Random`, `FinanceRandom`, `CupRandom`, `ContractRandom`.
Alle sind vom Typ `GameRandom` (`src/EishockeyManager.Core/Rng.cs`).

- **Gleiche Folge wie `System.Random`:** `GameRandom(seed)` bildet den subtraktiven Generator nach Knuth nach, den
  `System.Random(seed)` in .NET verwendet („Net5CompatSeedImpl“). Für jeden Seed sind `Next()`, `Next(max)`,
  `Next(min, max)`, `NextDouble()`, `NextSingle()`, `NextInt64(…)`, `NextBytes(…)` und `Shuffle(…)` wertgleich
  (`RngTests`). Dadurch bleiben alle bisherigen Spielverläufe und Mehrsaison-Referenzwerte unverändert
  (`RngTwinProbeTests`: Abdrücke nach 4 Saisonwechseln, auf `main` `5f8e02a` ermittelt).
- **Zustand:** `RngState` = 56 ganze Zahlen (Feld 0 unbenutzt) und die beiden Zeiger `Next` (0–55) und
  `NextP` (0–55). `GameRandom.Capture()` legt eine Kopie an, `Restore(state)` setzt dieselbe Instanz zurück,
  `GameRandom.FromState(state)` erzeugt eine neue. Danach setzt sich die Folge identisch fort.
- **Verzögerte Erzeugung:** `FinanceRandom`, `CupRandom` und `ContractRandom` entstehen beim ersten Zugriff aus einem
  Saison-Seed (`??=`). `GameState.CaptureRng()` liefert ein `RngSnapshot` mit `null` für eine noch nicht erzeugte
  Quelle und erzeugt dabei nichts; `RestoreRng(snapshot)` stellt „nicht erzeugt“ wieder her, sodass die Quelle
  später wie im ununterbrochenen Spiel aus dem dann gültigen Seed entsteht.
- Ein `GameRandom()` ohne Seed nimmt einen zufälligen Seed (`[APPROX]`: `System.Random()` ohne Seed nutzt in .NET
  einen anderen Algorithmus; dessen Folge ist ohnehin nicht wiederholbar).

Die Ablage in der Datei steht unten im Abschnitt „Datei“ (Feld `Random` usw. als `{"$id", "next", "nextP", "seed"}`).

## Spieler-IDs (Teil `-ids`)

Jeder Spieler hat eine dauerhafte ID `Player.Id` (`src/EishockeyManager.Core/Kader/Player.Identity.cs`, `[APPROX]`:
das Original kennt keine IDs). 0 heißt „noch nicht im Spiel“.

- **Vergabe:** `SquadModule.NextPlayerId` zählt nur aufwärts (Start 1).
  - Spielstart (`NewGame.Create`, nach dem Kaderaufbau): alle Kaderspieler in Vereins- und Kaderreihenfolge.
  - Jedes Talent über `PlayerFactory.CreateTalent(game, …)`: Kader-KI der Computervereine und Talentsuche.
  - Pool, Transfer, Leihe und Laufbahnende erzeugen keine Spieler und behalten die ID; eine ID wird nie neu vergeben,
    auch nicht nach dem Laufbahnende.
- Die Vergabe verbraucht keinen Zufall; die Mehrsaison-Abdrücke aus Teil `-rng` bleiben unverändert (ohne `Id`).
- **Prüfung:** `SquadModule.ValidatePlayerIdentity()` meldet Spieler, die mehrfach vorkommen; ungültige oder doppelte
  IDs; Aufstellungen mit kaderfremden Spielern; Leihen ohne Stammverein; Markt-, Gebots- und Nationalkaderverweise ins
  Leere. `FindPlayer(id)` löst eine ID über Kader, Pool und `RetiredPlayers` auf.
- **Für Teil `-format`** als ID zu sichern: Kader, Aufstellung/Blöcke, Transfermarkt (Angebote, Gebote), vertragsloser
  Pool, Leihe (Stammverein über Vereinsindex), Nationalkader und `RetiredPlayers`. Vereine über ihren Index, Manager
  über ihre Position in `Managers`. Der Posteingang verweist auf den Spieler eines Angebots (`Message.Player`).

## Datei (Teil `-format`)

Umsetzung: `src/EishockeyManager.Core/SaveGame*.cs`. Endung `.ems`, Inhalt UTF-8-JSON mit Einrückung.

**Warum Text (JSON):** lesbar und vergleichbar (Fehlersuche, Diff zweier Spielstände), ohne zusätzliches Paket
(`System.Text.Json` gehört zu .NET). Größe ca. 1 MB je Spielstand, unkritisch.
**Warum feldweise statt eigener Datenklassen:** Der Zustand ist über viele `private`-Felder in den Dateien anderer
Spuren verteilt. Gesichert wird deshalb jedes Instanzfeld per Reflexion – neue Felder sind automatisch dabei, und der
Schemawächter (unten) erzwingt bei jeder Änderung eine neue Schemaversion. Die Dateinamen der Felder sind damit Teil
des Schemas. Heißt ein Feld im Code anders als in der Datei (etwa der Schreibzugriff `WritablePlayers` zur Lesesicht `Players`),
nennt `[StateName]` den Namen in der Datei.

```json
{
  "kennung": "EISHOCKEY-MANAGER-REDONE-SPIELSTAND",
  "schema": 3,
  "spiel":   { …Felder von GameState… },
  "vereine": [ { …Felder von Club… }, … ],     // Reihenfolge = GameState.Clubs
  "manager": [ { …Felder von Manager… }, … ],  // Reihenfolge = GameState.Managers
  "spieler": [ { …Felder von Player… }, … ]    // nach Player.Id sortiert
}
```

- **Prüfung vor dem Lesen:** zuerst `kennung`, dann `schema`. Fremde Datei → „Die Datei ist kein Spielstand dieses
  Spiels.“; höhere Version → „Der Spielstand stammt aus einer neueren Version …“. Ältere Versionen sind seit Runde 27 (A1 = B,
  R27-D2 = B) nicht mehr ladbar: „Spielstände mit Schema … können nicht mehr geladen werden.“ Aktuell ist Schema 80 (`SaveGame.SchemaVersion`).
- **Felder:** alle Instanzfelder (auch `private`, auch geerbte aus Core/Formats), nach Name sortiert. Rückfelder
  automatischer Eigenschaften heißen wie die Eigenschaft (`Age`), andere Felder wie im Code (`_eternal`).
  Beim Laden muss jedes Feld vorhanden und keines unbekannt sein – sonst Meldung „beschädigt“.
- **Module:** Der Spielstand kennt die Modulklassen des Kerns (`GameModule`, z. B. `game.Transfers`) nicht: ihre Felder stehen flach neben
  denen des Rahmens unter `spiel`, im Schema als `GameState.<Feld>`. Feldnamen müssen deshalb über alle Module eindeutig sein
  (`SaveGame.Fields` bricht sonst ab); ein Feld zwischen Modulen umzuziehen ändert das Format nicht.
- **Werte:** Zahlen als JSON-Zahl; `double`/`float`/`decimal` als Zeichenkette (`"R"`, invariant, verlustfrei);
  Aufzählungen als Name; `null` für leere Verweise. Beim Laden ist `null` nur erlaubt, wo Feld bzw. Sammlungselement
  laut Nullable-Annotation leer sein darf (`Club?`, `List<Player?>`); sonst Meldung „… darf nicht leer sein“ (#79).
- **Verweise:**
  - Spieler `{"$spieler": id}` (`Player.Id`), Vereine `{"$verein": index}`, Manager `{"$manager": index}`,
    der Spielstand selbst `{"$spiel": 0}`.
  - Jedes andere Objekt (auch Listen, Felder, Wörterbücher) bekommt beim ersten Auftreten `"$id"` (fortlaufend in
    Schreibreihenfolge) und wird danach als `{"$ref": n}` verwiesen – gemeinsam genutzte Objekte (z. B. ein
    Werbevertrag in Posteingang und Werbung, ein Marktangebot in Markt und Pool) bleiben gemeinsam.
  - Feldtyp abstrakt oder Schnittstelle (z. B. `ISeasonCompetition`): zusätzlich `"$type"` mit dem Klassennamen. Es
    werden nur Klassen aus Core und Formats angenommen, nie fremde Typen.
- **Sammlungen:** `{"$id", "items": [...]}`; zweidimensionale Felder zusätzlich `"dims"`; Wörterbücher
  `{"$id", "entries": [[schlüssel, wert], …]}` in Aufzählungsreihenfolge. Felder vom Typ `IReadOnlyList<T>` werden
  als Feld (`T[]`) wiederhergestellt.
- **Zufall:** `GameRandom` als `{"$id", "next", "nextP", "seed": [56 Zahlen]}`; eine noch nicht erzeugte Quelle ist
  `null`.
- **Gleiche Bytes:** gleicher Zustand ergibt dieselbe Datei; Sichern → Laden → Sichern ist bytegleich.
- **Keine Sammlungshistorie (S71-02, #80):** Die Aufzählungsreihenfolge von `Dictionary` und `HashSet` hängt von früheren
  Entnahmen ab (wiederverwendete Plätze). Der Reader baut die Sammlung neu auf und kennt diese Plätze nicht; Format
  und Schema bleiben unverändert (Schemaabdruck; bei Einreichung Version 3, nach Integration mit `nationalteam-2` Version 4). Sichern → Laden → Sichern bleibt bytegleich, aber nach
  einem späteren Entfernen und Einfügen kann die Reihenfolge von Original und geladenem Spiel abweichen. Deshalb gilt:
  **Wo die Reihenfolge das Spiel beeinflusst (Zufallsverbrauch, Ergebnisreihenfolge), sortiert der Aufrufer stabil.**
  Heute betrifft das `GameState.PlayNextMatchDay` (Ligen nach `League`); die Angebotslisten der Werbung bauen sich bei
  jeder Erneuerung sortiert neu auf. Alle anderen Aufrufer nutzen Wörterbücher und Mengen nur für Zugriff,
  Mitgliedschaft oder Maximum (z. B. `_readyManagers`). Wer eine neue Aufzählung einführt, die Ergebnisse oder
  Zufall beeinflusst, sortiert sie und ergänzt einen Test in `SaveGameOrderTests`.
- **Sichern** prüft vorher `ValidatePlayerIdentity()` und verweigert fehlerhafte Spielstände; **Laden** erzeugt immer
  einen neuen Spielstand und prüft ihn ebenso – der laufende bleibt bei einem Fehler unverändert.

**Schemawächter:** `SaveGame.SchemaDescription()` listet alle erreichbaren Typen, Felder, Feldtypen und
Aufzählungsnamen; `SaveGame.SchemaFingerprint()` ist deren Hash. Der Test `SchemaFingerprint_MatchesSchemaVersion`
kennt den Hash zur aktuellen Version. Wer ein Zustandsfeld hinzufügt, umbenennt oder dessen Typ ändert, erhöht
`SchemaVersion` und führt den Hash nach (Migrationen gibt es seit Runde 27 nicht mehr, ältere Stände werden abgelehnt). `CheckSchemaCoverage()` meldet Felder, deren Typ das Format nicht kennt (z. B. Delegaten), und – über
`SaveGame.CoverageProbe()` – jedes Feld, das der Writer nicht schreibt oder der Reader nicht zurückliest. Die Probe
schreibt für **jeden** erreichbaren Typ ein leeres Objekt, auch für Typen, die in keinem Beispielspielstand vorkommen (#81).

**Migrationen (Verlauf bis Runde 26, historisch):** Der Code enthält sie nicht mehr (A1 = B, R27-D2 = B); die Tabelle bleibt als Herkunft der Felder. Dateinamen `SaveGame.Migration*.cs` bestehen nicht mehr.

| Von → nach | Anlass | Änderung |
|---|---|---|
| 1 → 2 | Spur finanzen-2 (#67) | Neue Felder `GameState.NationalAccount` (0 – in Schema 1 lag der Etat schon auf dem Vereinskonto), `ManagerFinance.CostLeague` (aktuelle Liga des Vereins), `InterestAccrualThirds`/`ManagerLoanAccrualThirds` (0), `SponsorOffer`/`SponsorContract.OptionMonths` (0). Finanzbuch: Kategorie „Gastronomie“ (Index 1) entfällt, ihr Betrag geht in „Eintritt“, die Summe bleibt. Test: `FinanceSaveGameTests`. |
| 2 → 3 | Spur wettbewerbe-weltkugel | `GameSetup.ClubCompetitions` (Fahne, Bit 0 des Spielmodus) = `true` – Schema 2 kannte nur Modi mit Vereinssaison, `DebCup` bleibt unverändert. Neue Liste `GameState.NationalBookings`; ein Nationalkonto ≠ 0 wird eine Buchung `Carryover`, damit Konto = Summe der Buchungen. Neue Objekte bekommen Objektnummern in Dateireihenfolge, alle `$ref` werden umnummeriert. Test: `GameModeSaveGameTests`. |
| 3 → 4 | Spur nationalteam-2 (#103) | Bundestrainer: neue Felder `Formation` (leere Aufstellung), `Tactics` (Grundtaktik, alles `Auto`) und `_dressed` (niemand eingesetzt) – er spielt damit wie bisher mit der Automatik. Ohne Bundestrainer keine Änderung. Datei `SaveGame.Migration3.cs`, Test: `NationalLineupTests.SchemaThreeSave_*`. |
| 4 → 5 | Spur taktik-verein (#121) | Taktikwerte mit neuer Bedeutung (Einsatz 0–100 %, Angriff 0–7): eigene Werte von Vereinen und Bundestrainer werden zu Startwerten, Modi bleiben. Vereine: neue Felder `_dressed` (leer) und `_dressedByHand` (`false`), es gilt die Automatik. Datei `SaveGame.Migration4.cs`, Test: `ClubDressedTests.SchemaFourSave_IsMigrated` (Kette 4 → 5 → 6). |
| 5 → 6 | Spur bundestrainer-modus4 (#123) | Neues Feld `_nationalTurn` (`false`, in älteren Spielständen nie offen). In der Spur als 4 → 5 eingereicht, in der Integration Runde 5 umnummeriert. Schema 5 gibt es daher in zwei Formen; fehlt den Vereinen `_dressed` (Form der Spur), wird zuerst der Schritt 4 → 5 nachgeholt (R5-01, #130). Datei `SaveGame.Migration5.cs`, Tests: `NationalCoachMode4Tests.SchemaFourSave_IsMigrated`, `IntegrationRunde5MigrationTests`. |
| 6 → 7 | Spur finanzen-werbung (#132, #133) | Neue Felder `ManagerFinance.SponsorRating` (−1, beim nächsten Gebrauch berechnet), `SponsorOffer.Rating` und `SponsorContract.SignedRating` (0 – eine Verhandlung alter Verträge endet immer mit der Frage); zweite Eistafel ohne Daten, alte Eisverträge gelten für Tafel 1. Datei `SaveGame.Migration6.cs`, Test: `FinanceWerbungTests.SchemaSix_IsMigrated`. |
| 7 → 8 | Spur heimspiel-statistik (#136) | Neues Feld `_homeStatistics` in `ManagerFinance` (Zuschauerstatistik der Saison) = `null`; wird beim nächsten Zugriff leer angelegt. In der Spur als 6 → 7 eingereicht, in der Integration Runde 6 umnummeriert. Schema 7 gibt es daher in zwei Formen; fehlt `SponsorRating` (Form der Spur heimspiel-statistik), wird zuerst der Schritt 6 → 7 nachgeholt. Datei `SaveGame.Migration7.cs`, Tests: `HeimspielStatistikTests.SchemaSevenSave_IsMigrated_WithEmptyStatistics`, `IntegrationRunde6MigrationTests`. |
| 8 → 9 | Spur heimspiel-statistik (#165) | Neues Feld `ForfeitsMatch` in `Club` (Verein heute nicht spielfähig, Spielwertung 0:2/2:0) = `false`; wird vor den Spielen jedes Tages neu gesetzt. Datei `SaveGame.Migration8.cs`, Test: `HeimspielStatistikTests.SchemaEightSave_IsMigrated_ForfeitFlagFalse`. |
| 9 → 10 | Spur boerse-start (#169) | `Stock`: `BasePrice`, `Trend`, `Exact` entfallen; neu `Base` (Basiswert in Hundertstel-DM = alter Mittelwert · 100), `Direction` (1 = keine Tendenz), `Countdown` (0 = am nächsten Tag neu); Verlauf auf die letzten 36 Tage gekürzt. Datei `SaveGame.Migration9.cs`, Test: `BoerseStartTests.Migration_FromSchema9_OldStockModel`. Nummer vorläufig (Leitstelle nummeriert in der Integration). |

Hinweis: Das Finanzbuch speichert je Kategorie nur ein Feld nach dem Index von `FinanceCategory`. Eine Änderung dieser
Aufzählung ändert den Schemaabdruck **nicht** (die Aufzählung kommt in keinem Feldtyp vor) und braucht trotzdem
eine Migration.

**Haltepunkte:** Gesichert wird zwischen zwei Aufrufen von `GameState.Continue()`. Die WM läuft nach dem Ende der
Vereinssaison in einem einzigen Schritt; der letzte Haltepunkt davor ist `SeasonPhase.ClubSeasonOver`.

## Dialog und automatisches Speichern (Teil `-dialog`)

Code: `src/EishockeyManager.UI/Screens/SaveLoad/`, Bildschirmfotos: `emtool screens … speichern`, Tests: `SaveLoadScreenTests`.
Das Dateiformat ändert der Dialog nicht (bei Einreichung Schema 2, nach Integration mit `wettbewerbe-weltkugel` Schema 3); der Zähler des automatischen Speicherns gehört nicht zum Spielstand.

**Bild [ORIGINAL]** (Referenzbilder Video „Oberfläche“ 1:00–1:10): Titelfeld, Dateiliste in 3 Spalten × 16 Zeilen mit
Trennbalken, Seitenpfeile, „VERZEICHNIS:“, „FILENAME :“, Laufwerksknöpfe „A:“–„G:“, „LÖSCHEN“. Spielstände gelb,
sonstiges grau. Maße stehen als Konstanten in `SaveLoadScreen` (Rahmen, Balken, Knöpfe auf den Pixel gemessen).
Texte aus `em.exe` (DGROUP): „Laden“ 0x3787, „Speichern“ 0x377D, „VERZEICHNIS: “ 0x26EE, „FILENAME      :“ 0x26FC,
„SEITE: “ 0x270C, „LÖSCHEN“ 0x2714, „Die Datei … kann nicht geladen werden.“ 0x40CD, „Achtung ! Fehler beim
Diskettenzugriff ! Vorgang abgebrochen.“ 0x3EB0.

**Automatisches Speichern [ORIGINAL]** (`em.exe`, Overlay-Funktion bei Dateioffset 0x44E22, nach Deutung das Hauptmenü
eines Spieltags): Byte-Zähler `DGROUP 0x5148`, Anfangswert 1. Steht er beim Aufruf auf 10, wird mit der Speicherfunktion
(`0140:005C`, dieselbe wie für `ERROR.HOK`) „autosave.hok“ (`0x5231`) geschrieben und der Zähler auf 0 gesetzt; danach
zählt er um 1 hoch, aber nur für den Manager `DGROUP 0xA70E == 0`. Folge: erster Spielstand beim 10. Hauptmenü, dann alle 10.

**[APPROX]:**

| Punkt | Entscheidung |
|---|---|
| Dateiendung, Ordner | `*.ems` (Format `SaveGame`) in einem Ordner (`%APPDATA%/EishockeyManagerRedone/Spielstaende`), statt `*.HOK`. Der Dialog kann den Ordner über „..“, die Verzeichnisse der Liste und (unter Windows) die Laufwerksknöpfe verlassen und merkt sich das Ziel bis zum Programmende; automatisches Speichern bleibt im Spielstandordner. Namen wie in DOS: höchstens 8 Zeichen, `A–Z 0–9 _ -`. |
| Bedienung | Klick wählt, Enter oder zweiter Klick führt aus; Sichern auf vorhandenen Namen und Löschen fragen nach (Texte „Mach schon!“/„Lieber nicht.“). Das Video zeigt keine Bedienung. |
| Speichern-Bild | gleicher Aufbau wie Laden, Titel „Speichern“. |
| Pfeile ▲▼ | nach Pixeln des Referenzbilds gezeichnet, keine Grafik im Original gefunden. |
| Laufwerksknöpfe, „.“/„..“ | wechseln Laufwerk (nur Windows) bzw. Verzeichnis wie im Original (0x5E786, 0x5E59A); fehlt das Laufwerk, kommt eine Meldung. Das Namensfeld ist mit dem zuletzt benutzten Namen vorbelegt (0x5DDC6). |
| „Hauptmenü-Aufruf“ | jeder neue Zug (Saison, Tag, Manager); Rückkehr aus einer Kachel zählt nicht. „Erster Manager“ = erster nicht entlassener. |
| Kein Sichern | in `SeasonOver`/`GameOver` (kein Hauptmenü); Schreibfehler werden nicht gemeldet. |
| Einstellung | „Automatisch speichern“ ist neu (Standard an); das Original sichert immer. |

Geschrieben wird atomar (Zwischendatei `*.tmp`, dann umbenennen) und nie während `GameState.Continue()`.
