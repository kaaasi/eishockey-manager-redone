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

Umsetzung: `src/EishockeyManager.Session/Spielstand/`. Endung `.ems`, Inhalt UTF-8-JSON mit Einrückung.

**Warum Text (JSON):** lesbar und vergleichbar (Fehlersuche, Diff zweier Spielstände), ohne zusätzliches Paket
(`System.Text.Json` gehört zu .NET). Größe 1 bis 3 MB je Spielstand, unkritisch.
**Warum feldweise statt eigener Datenklassen:** Der Zustand ist über viele `private`-Felder in den Dateien anderer
Spuren verteilt. Gesichert wird deshalb jedes Instanzfeld per Reflexion – neue Felder sind automatisch dabei, und der
Wächter (unten) erzwingt bei jeder Änderung eine neue Stufe mit Umstellungsschritt. Die Dateinamen der Felder sind damit Teil
des Schemas. Heißt ein Feld im Code anders als in der Datei (etwa der Schreibzugriff `WritablePlayers` zur Lesesicht `Players`),
nennt `[StateName]` den Namen in der Datei.

```json
{
  "kennung": "EISHOCKEY-MANAGER-REDONE-SPIELSTAND",
  "schema": 81,
  "pruefsumme": "3517AAC5…",                   // SHA-256, 64 Hexziffern
  "spiel":   { …Felder von GameState… },
  "vereine": [ { …Felder von Club… }, … ],     // Reihenfolge = GameState.Clubs
  "manager": [ { …Felder von Manager… }, … ],  // Reihenfolge = GameState.Managers
  "spieler": [ { …Felder von Player… }, … ]    // nach Player.Id sortiert
}
```

- **Prüfung vor dem Lesen:** zuerst `kennung`, dann `schema`, dann `pruefsumme`. Fremde Datei → „Die Datei ist kein Spielstand
  dieses Spiels.“; höhere Version → „Der Spielstand stammt aus einer neueren Version …“; Schema vor der ersten Stufe (unter 81) →
  „Spielstände mit Schema … können nicht mehr geladen werden.“; Prüfsumme falsch oder fehlend → „beschädigt“. Aktuell ist
  Schema 83 (`SaveGame.SchemaVersion`).
- **Prüfsumme:** SHA-256 über alle Bytes der Datei außer ihren eigenen 64 Ziffern. Jede Änderung fällt auf, auch eine an Leerraum oder
  Zeilenenden. Sie schützt vor beschädigten Dateien, nicht vor absichtlicher Änderung. Wer in einem Test den Inhalt ändert, trägt sie
  mit `SaveGame.Seal` neu ein (`SaveText.Sealed`).
- **Doppelte Namen** in einem Objekt gelten als beschädigt.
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

**Prüfung des Formats:** `SaveGame.SchemaDescription()` ist die Feldliste: alle erreichbaren Typen, Felder, Feldtypen und
Aufzählungsnamen. Ein „?“ steht an jedem Verweis, der leer sein darf, auch an Einträgen (`Message.Player: Player?`,
`Lineup._forwards: Player?[,]`); eine Struktur hat zusätzlich die Zeile `Typ : struct`, denn sie steht ohne `$id` in der Datei. `CheckSchemaCoverage()` meldet Felder, deren Typ das Format nicht kennt (z. B. Delegaten), und – über
`SaveGame.CoverageProbe()` – jedes Feld, das der Writer nicht schreibt oder der Reader nicht zurückliest. Die Probe
schreibt für **jeden** erreichbaren Typ ein leeres Objekt, auch für Typen, die in keinem Beispielspielstand vorkommen (#81).

**Haltepunkte:** Gesichert wird zwischen zwei Aufrufen von `GameState.Continue()`. Die WM läuft nach dem Ende der
Vereinssaison in einem einzigen Schritt; der letzte Haltepunkt davor ist `SeasonPhase.ClubSeasonOver`.

## Alte Spielstände laden (Stufen)

Jede Version ab 0.91 lädt alle Spielstände seit 0.91 (R35-D2 = A). Eine **Stufe** ist eine Schemanummer; die erste ist 81. Stände aus
früheren Versionen (0.9: Schema 65) laden nicht.

- **Ablauf:** Hat die Datei eine ältere Stufe, bringen die Schritte aus `SaveGame.Stages` ihren Inhalt vor dem Lesen Stufe für Stufe auf die
  aktuelle (`SaveStages.cs`). Danach gilt dieselbe strenge Prüfung wie für neue Stände: Fehlende oder unbekannte Felder sind „beschädigt“.
  Laden ändert die Datei nicht; erst Sichern schreibt die aktuelle Stufe.
- **Typen in der Datei:** Die Datei nennt den Typ eines Objekts nicht. Die Schritte finden „alle Vereine“ oder „alle Werbeverträge“ über die
  Feldliste ihrer Stufe. Sie wird aus der aktuellen berechnet, indem die Schritte rückwärts angewendet werden (`SaveSchema.cs`).
- **Objektnummern:** Nach jedem Schritt werden `$id` und `$ref` neu vergeben. Entfällt ein Feld, dessen Objekt später noch gebraucht wird,
  zieht das Objekt an die erste Stelle um, die darauf verweist (`SaveTree.cs`).
- **Wächter** (`tests/…/Spielstand/StufenTests.cs`): Die berechnete Feldliste jeder Stufe muss gleich der eingefrorenen sein. Eine Änderung ohne
  passenden Schritt macht ihn rot; er nennt Stufe und Feld.
- **Aufzählungen als Zahl:** Neun Aufzählungen stehen in keinem Feldtyp, ihr Zahlenwert steckt aber als Index im Spielstand, z. B.
  `FinanceCategory` im Finanzbuch. Sie sind in `SaveGame.IndexedEnums` aufgeführt und stehen so mit Namen und Reihenfolge in der Feldliste. Eine
  neue Aufzählung im Kern muss dort oder in der Liste „nicht gespeichert“ des Tests stehen.
- **Eingefrorene Dateien** (`tests/EishockeyManager.Core.Tests/Spielstand/Stufen/`, Brotli-gepackt, nur erfundene Daten): je Stufe die Feldliste, zwei
  Spielstände (`saisonmitte`, `weltkugel`) und zu jedem der Abdruck aller Werte. Jeder Stand muss laden, alle Werte behalten, gleich
  sichern und vier Saisonwechsel spielen. Dateien einer veröffentlichten Stufe werden nie geändert.

### Format ändern: Was ist zu tun?

Betroffen ist jede Änderung an einem Zustandsfeld (neu, entfallen, umbenannt, anderer Typ oder andere Bedeutung, Verweis darf leer sein oder
nicht mehr), an einer gespeicherten Aufzählung, am Namen einer Zustandsklasse und der Wechsel zwischen Klasse und Struktur. Der Wächter meldet alle außer einer: Ändert sich nur die **Bedeutung** eines Werts,
nicht sein Typ, muss die Spur selbst daran denken.

1. **Stufe:** `SaveGame.SchemaVersion` um 1 erhöhen und in `SaveGame.Stages` die Stufe ergänzen, z. B. für 81 → 82:

   ```csharp
   internal static readonly SaveStages Stages = new(SchemaVersion, SchemaDescription,
       new SaveStage(81,
           new AddField("Club", "Mascot", 0),
           new RenameField("Stadium", "Seats", "Places")));
   ```

   Ist die aktuelle Stufe noch nicht veröffentlicht, kommt der Schritt in die vorhandene Stufe; die Nummer bleibt. Vor der ersten
   Stufe 81 gibt es keine ältere: Bis 0.91 erscheint, genügt es, sie neu einzufrieren.
2. **Schritte** (`SaveStep.cs`), in der Reihenfolge, in der sie auf den alten Inhalt wirken:

   | Änderung | Schritt |
   |---|---|
   | neues Feld | `AddField`: Der Anfangswert steht immer da, auch eine 0. Er kann vom Objekt abhängen; Listen über `tree.NewItems()`. |
   | entfallenes Feld | `RemoveField` mit dem alten Feldtyp; entfallen damit auch Typen, dazu deren alte Zeilen der Feldliste. |
   | umbenanntes Feld | `RenameField` |
   | anderer Typ oder andere Bedeutung | `ConvertField` mit Umrechnung |
   | Verweis darf leer sein oder nicht mehr (`Player?` ↔ `Player`) | `ConvertField` mit dem alten Feldtyp samt „?“; ein leerer Wert braucht einen Ersatz |
   | Klasse wird Struktur oder umgekehrt | eigener Schritt: Zeile `Typ : struct` ergänzen oder entfernen, `$id` und `$ref` der Objekte umstellen |
   | Aufzählung geändert | `ChangeEnum` mit allen alten Namen; steht sie als Zahl im Stand, zusätzlich `ConvertField` je Feld |
   | Klasse umbenannt | `RenameType` |
   | neue Klasse einer Schnittstelle | `AddImplementation` |

   Werte stehen in der Datei wie unter „Datei“ beschrieben (Kommazahlen als Zeichenkette, Aufzählungen als Name). Ein geerbtes Feld braucht den
   Schritt für jede Klasse, die der Wächter nennt. Passt kein Schritt, eine eigene Klasse von `SaveStep` ableiten.

   Wer mit `ConvertField` eine Liste mit Objekten umrechnet, verwendet deren ursprüngliche Knoten weiter (aus der alten Liste lösen, dann
   `tree.NewItems`). Mit `DeepClone` kopierte Objekte haben dieselbe Objektnummer wie das Original, und kein alter Stand lädt mehr
   („Objektnummer … doppelt“); Beispiel: `KuenstlicheStufenTests.UmgerechneteListeMitObjekten_BrauchtDieUrspruenglichenKnoten`.
3. **Wächter grün:** `dotnet test tests/EishockeyManager.Core.Tests --filter Spielstand`. Für die neue Stufe schreibt der Wächter einen Entwurf aller
   Dateien und nennt den Ordner; prüfen und nach `Spielstand/Stufen/` kopieren. Bei einer unveröffentlichten Stufe
   ersetzt er deren Dateien.
4. **Abweichungen benennen:** In `EingefroreneStaende.Abweichungen` für die alte Stufe eintragen, was die Schritte an den Werten ändern, je Feld
   einzeln, z. B. `[81] = [WertAbdruck.NeuesFeld("Club.Mascot", "0")]`. Alles andere muss gleich bleiben.
5. **Doku:** Zeile in der Tabelle unten, Feldkarte in `spielstand-original.md` (samt Schemanummer in der Überschrift) und Klasse in `HokCompareClasses.cs`.

| Stufe | Version | Änderung |
|---|---|---|
| 81 | 0.91 | erste Stufe; gegenüber Schema 80 nur die Prüfsumme neu |
| 82 | 0.92 | `Tactics._tabLoaded`: Blockreiter seit der letzten Automatik geklickt, Anfangswert falsch; `GameState._tacticsBlock`: gewählter Reiter ohne eigenen Einsatz wird Reiter 1 (bisher zählte immer Block 1); `ScorerRegister.AssistSlot`: Kaderplatz der letzten Vorlage, Anfangswert 0 |
| 83 | 0.92 | `GameOptions.ManagerDayMinuteLoop` („Ganzer Tag“) entfallen: An Tagen mit Managerverein laufen alle Spiele gemeinsam, gleich wie der Schalter stand. Stufe 82 steckt in den Entwürfen von 0.92 und bleibt deshalb ladbar |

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
