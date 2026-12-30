# P5 – Module als eigene Klassen: Inventur, Varianten, Spurschnitt

Entscheidungsvorlage R34-E1 der Spur `p5-konzept` (Runde 34, R34-D2 = D, R34-D3 = A), ergänzt nach dem
[Erstreview](../reviews/2026-12-22-p5-konzept.md). Nur Doku. Zahlen zu `main` `f1ab25a` (auf `2d0183a`: 270 statt 269 fremde
Schreibstellen). Tabelle: [p5-module.csv](p5-module.csv). Modulkarte: Spur `p5-schnitt` in [arbeitspakete.md](../arbeitspakete.md).

## 0. Kurzfassung
- **Der Zustand ist schon fast getrennt, die Aufrufe sind es nicht.** Auf die 93 Felder in `GameState` schreiben fremde Module (ohne
  Import/Export) an nur 28 Stellen. Dagegen rufen sich 38 von 66 Modulpaaren gegenseitig auf, zehn der zwölf Module bilden einen einzigen
  Zyklus. Klassen mit Bezug über den Rahmen gehen deshalb, eine strenge Schichtung nicht.
- **Der Umbau ist weitgehend maschinell.** Die Probe löst `Statistik` mit 170 maschinellen und 4 Änderungen von Hand heraus. Das
  Spielstandformat bleibt **bytegleich**, wenn der Schreiber Modulfelder flach neben die des Rahmens schreibt. Gegenprobe mit acht von
  neun Modulen: 6.983 maschinelle Änderungen, 62 Zeilen von Hand, die Verläufe bleiben bytegleich.
- **Was R34-D2 = D damit im Kern erreicht:** 211 der 269 fremden Schreibstellen (78 %, ohne Import/Export) treffen `Player` (155), `Club`
  (37) und `Manager` (19). Diese Klassen bleiben bei F2 A ganz; dort trennt nur ein Test, nicht der Compiler. Die Modulklassen kapseln
  den Zustand, auf den 28 Stellen zielen. `Ablauf`, `Spielstand` und `Zufall` bekommen keine Modulklasse: Es entstehen acht Klassen
  (Statistik, Spiel, Kader, Transfer, Finanzen, Wettbewerbe, Nationalmannschaft, Saison) und der Rahmen, nicht „alle zwölf Module“.
- **Empfehlungen des Berichts,** in Klammern die **Entscheidung R34-E1 (Nutzer 22.12.2026):** F1 A, Modulklasse mit Rückverweis (**A**);
  F2 A, Klassen bleiben ganz, mit Compilerschutz E (**E**); F3 A, Tagesablauf im Rahmen (**A**); F4 B, flaches Format, Schema 74 (**B**);
  F5 A, ein Namensraum (**A**); F6 A, Aufrufer umstellen (**A**); F7 B, Import/Export je Modul, auf dem Weg D (**D**); F8 A, Katalog
  `actions.<Modul>.<Aktion>` (**A**); F9 A, mit F7 D folgt E, vier Modulspuren (**E**).
- **Grenze:** Das Werkzeug öffnet 92 private Mitglieder auf `internal`; was wieder zugeht, entscheiden F7 und `p5-sperre`.

## 1. Inventur
### 1.1 Methode und Zählregel
- **Quelle:** `EishockeyManager.Core.dll` (Release): Mitglieder aus den Typen, Zugriffe aus dem IL, Dateien aus PDB und Syntaxbaum.
  Programme: Branch `probe/p5-konzept`, `tools/p5`, zusätzlich als Kommentar in PR #1402.
- **Mitglied** ist jede Zeile der Metadatentabellen Field und MethodDef, also auch Rückfelder, `get_`/`set_`, Konstruktoren und Lambdas.
  Eine CSV-Zeile fasst Rückfeld und Zugriffsmethoden einer Eigenschaft, Überladungen und die erzeugten Mitglieder je Typ und Datei
  zusammen; die Spalte `Anzahl` nennt die Mitglieder.
- **Modul eines Mitglieds** ist das Modul seiner Datei. Feldvorbelegungen im gemeinsamen Konstruktor zählen je Befehl zu ihrer Datei.
- **Zustandsfeld** ist ein Instanzfeld eines Typs, den `SaveGame` von `GameState` aus erreicht (476 Felder, davon 93 in `GameState`).
- **Lesen, Schreiben, Aufruf** sind Stellen im IL. Zugriffe auf automatische Eigenschaften zählen als Feldzugriff. Schreiben umfasst auch
  `Add`, `Clear`, Indexzuweisung usw. auf ein Feld, das eine Sammlung hält.
- **Grenze:** Wird eine Sammlung als Argument übergeben und dort geändert (`Series.Enter(club.SeriesCurrent, …)`), zählt das nur als
  Lesen. Reflexion sieht die Auswertung nicht. Stichprobe über acht Felder (u. a. `_headToHead`, `TeamValues`, `RelegationGroups`): alle
  Schreibstellen der Textsuche sind enthalten.

**Abgleich Summe = Assembly:** 2.772 Felder + 5.485 Methoden = **8.257**; Summe der Spalte `Anzahl` = **8.257** (8.099 mit Modul, 158 in
Compilertypen ohne Namensraum). Nachprüfen mit `dotnet run zaehlung.cs -- <Core.dll> <p5-module.csv>`:

```csharp
#:property PublishAot=false
using System.Reflection.Metadata; using System.Reflection.PortableExecutable;
using var pe = new PEReader(File.OpenRead(args[0])); var m = pe.GetMetadataReader();
var csv = File.ReadLines(args[1]).Skip(1).Sum(z => int.Parse(z.Split(';')[7]));
Console.WriteLine($"{m.FieldDefinitions.Count} + {m.MethodDefinitions.Count} = {m.FieldDefinitions.Count + m.MethodDefinitions.Count}, CSV {csv}");
```
### 1.2 Module
`GameState`: Felder und Methoden des Moduls, die heute in `GameState` stehen. Schreibstellen: auf Zustand des Moduls von außen; in
Klammern ohne `Originalstand` (Import/Export). Konstruktoren zählen hier nicht, in 1.3 schon. Aufrufer: Stellen in UI, Werkzeugen
(`emtool`) und den beiden Testprojekten.

| Modul | Mitglieder | Zustandsfelder | `GameState` Felder / Methoden | Schreibstellen von außen | UI | Werkzeuge | Tests |
|---|---:|---:|---:|---:|---:|---:|---:|
| Ablauf | 310 | 50 | 18 / 82 | 132 (89) | 634 | 217 | 10.120 |
| Saison | 674 | 48 | 15 / 82 | 22 (4) | 146 | 67 | 5.900 |
| Spiel | 1.264 | 9 | 0 / 10 | 24 (22) | 241 | 20 | 3.414 |
| Kader | 1.011 | 97 | 2 / 17 | 237 (134) | 244 | 46 | 5.393 |
| Transfer | 1.399 | 34 | 3 / 45 | 35 (8) | 105 | 16 | 3.000 |
| Finanzen | 892 | 82 | 2 / 115 | 67 (5) | 230 | 36 | 2.568 |
| Wettbewerbe | 603 | 42 | 4 / 23 | 23 (1) | 240 | 61 | 1.947 |
| Nationalmannschaft | 489 | 48 | 18 / 65 | 35 (0) | 140 | 34 | 2.069 |
| Statistik | 346 | 29 | 4 / 18 | 24 (2) | 87 | 0 | 483 |
| Originalstand | 598 | 32 | 26 / 115 | 3 (3) | 31 | 17 | 945 |
| Spielstand | 317 | 0 | 0 / 0 | 0 | 291 | 12 | 1.637 |
| Zufall | 196 | 5 | 1 / 2 | 2 (1) | 5 | 30 | 1.493 |

`Club` hat 20 Zustandsfelder (Ablauf 7, Kader 7, Finanzen 3, Statistik 2, Spiel 1), `Manager` 14 (Ablauf 8, Kader 2, Statistik 2, Saison
1, Originalstand 1), `Player` 58 (Kader 53, Ablauf 3, Originalstand 2). 14 Typen verteilen sich über mehrere Module.

**Korrekturen an der Modulkarte (Felder, nicht Dateien):** In den Dateien von `Ablauf` stehen Felder anderer Module, die mit ihrem Modul
umziehen sollten: `_stocks`, `FinanceDay`, `_dayRunMonth` (Finanzen), `_contractTurnFactor` (Transfer), `_tacticsBlock` (Kader),
`_debCupRunnerUp`, `_shownRowHome`, `Results`, `Schedules`, `PlayedMatchDays` (Wettbewerbe), `_worldCupOptionSaved`,
`_worldCupOptionBackup` (Nationalmannschaft). Im Rahmen bleiben `Setup`, `Clubs`, `Managers`, `Season`, `CurrentDay` (heute `Saison`),
`CurrentManager`, `_readyManagers`, `OriginalRandom` und die Methode `Continue()` (AGENTS.md §4). `Continue` und `CurrentDay` allein haben
742 Stellen außerhalb des Kerns, die dann unverändert bleiben. Die zwölf umziehenden Felder sind in der Probe nicht umgezogen: 463
Zugriffe von außerhalb ihres heutigen Moduls (Tests 359, Kern 78, UI 18, Werkzeuge 8) kommen zu den 6.983 Änderungen aus Abschnitt 3
hinzu, 2 in `p5-module-1`, 461 in `p5-module-2`. Zielmodul je Feld: CSV, Spalte `Ziel`.
### 1.3 Zugriffe je Modulpaar (Aufrufe / lesen / schreiben)
| von \ nach | Abl | Sai | Spi | Kad | Tra | Fin | Wet | Nat | Sta | Ori | Sps | Zuf |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| Ablauf | – | 9/16/0 | 21/0/0 | 16/8/3 | 22/15/1 | 49/1/3 | 17/7/0 | 26/6/0 | 5/0/0 | 10/1/0 | · | 13/9/0 |
| Saison | 41/173/36 | – | 7/5/11 | 23/4/4 | 13/17/4 | 12/4/2 | 34/19/0 | 17/4/0 | 2/6/2 | 2/0/0 | · | 21/17/1 |
| Spiel | 30/191/5 | 9/4/0 | – | 92/79/27 | 3/4/0 | 11/8/0 | 15/7/0 | 28/24/0 | 3/1/0 | 5/0/0 | · | 13/9/0 |
| Kader | 6/187/20 | 6/4/0 | 8/0/0 | – | 59/39/0 | 1/0/0 | 2/5/0 | 7/14/0 | · | 0/1/3 | · | 8/2/0 |
| Transfer | 20/278/8 | 18/14/0 | 4/16/5 | 128/99/73 | – | 30/0/0 | 1/0/0 | 10/4/0 | 1/0/0 | 6/0/0 | · | 9/40/0 |
| Finanzen | 86/116/9 | 3/5/0 | 4/4/0 | 44/7/4 | 22/12/2 | – | 19/2/0 | · | 1/2/0 | 3/0/0 | · | 0/25/0 |
| Wettbewerbe | 9/90/1 | 17/24/3 | 10/0/0 | · | · | 2/0/0 | – | 7/1/0 | · | 8/0/0 | · | 12/8/0 |
| Nationalmannschaft | 19/72/7 | 8/5/1 | 24/5/6 | 49/23/23 | 8/17/0 | · | 26/26/1 | – | 1/0/0 | 7/0/0 | · | 10/5/0 |
| Statistik | 5/55/0 | 5/6/0 | 3/1/0 | 2/24/0 | 4/15/0 | 7/2/0 | 18/6/0 | 1/0/0 | – | · | · | · |
| Originalstand | 64/397/43 | 26/57/18 | 7/6/2 | 93/126/103 | 19/84/27 | 38/119/62 | 99/122/25 | 63/98/35 | 5/45/22 | – | · | 16/5/1 |
| Spielstand | 2/18/3 | 3/0/0 | 6/0/0 | 3/6/0 | · | · | · | 1/4/0 | · | · | – | · |
| Zufall | · | · | · | · | 0/1/1 | · | · | · | · | · | · | – |

- **Summe:** 1.782 Aufrufe, 2.988 Lese- und 607 Schreibstellen über Modulgrenzen; `·` = kein Zugriff.
- **Zyklen:** Aufrufe belegen 95 von 132 möglichen Richtungen, 38 Paare rufen sich gegenseitig. Bis auf `Spielstand` und `Zufall` liegen
  alle Module in einem Zyklus. Beim **Schreiben** ohne Import/Export bleiben 28 Richtungen; im Zyklus stehen dann nur noch Ablauf, Spiel,
  Kader, Transfer und Finanzen, und zwar über Felder von `Club`, `Manager` und `Player`.
- **Fremde Schreibstellen ohne Import/Export nach Typ:** `Player` 155 (Transfer 80, Spiel 27, Nationalmannschaft 22, Kader 16¹, übrige
  10), `Club` 37, `GameState` 28, `Manager` 19. ¹ Name, Rolle und Nationalität stehen heute in `GameState.cs`.
- **Private Mitglieder** mit Zugriff aus anderen Modulen: 132 (94 in `GameState`), 307 Stellen; 54 davon nutzt nur Import/Export.
- **Statischer veränderlicher Zustand** außerhalb des Spielstands: 11 Felder (Spiel 6, Saison 2, Transfer, Wettbewerbe, Zufall je 1).

- **Stand nach `p5-sperre`** (Zählung `ModulzugriffeTests`, gleiche Regel; Module sind jetzt Klassen, deshalb nicht direkt mit der Tabelle
  vergleichbar): vorher 1.886 Aufrufe, 3.271 Lese- und 653 Schreibstellen, nachher 1.918, 3.232 und 593. Obergrenzen je Paar im Test.

## 2. Varianten
### F1 – Form einer Modulklasse (Entscheidung Nutzer 22.12.2026: A)
- **A) Klasse mit eigenem Zustand und Rückverweis auf den Rahmen** (`game.Statistics.EternalTable`, im Modul `_game.Transfers…`). +
  eigener privater Zustand, maschinell umstellbar, `partial` über mehrere Dateien möglich; − Abhängigkeiten bleiben im Code verstreut.
- **B) Zustandsobjekt je Modul, Regeln als statische Klassen** mit `GameState` als Parameter (heute `TransferMarket`, `MatchEngine`). +
  Regeln leicht einzeln testbar; − die Zustandsfelder müssen für die Regelklasse `internal` sein, 574 Methoden bekommen einen Parameter.
- **C) Abhängigkeiten im Konstruktor**, gegen Schnittstellen. + Richtung sichtbar; − bei 38 gegenseitigen Paaren erst nach Auflösen des
  Zyklus möglich, je Modul eine Schnittstelle.
- **D) Verschachtelte Klassen in `GameState`.** + sehen private Mitglieder des Rahmens; − keine Kapselung, `GameState` bleibt über alle
  Dateien verteilt.
- **E) Ereignisse über den Rahmen**, Module kennen einander nicht. + lose Kopplung; − 1.782 Aufrufe umzuschreiben, die Reihenfolge der
  Zufallszüge wird unsichtbar.
- **Empfehlung A.** Beleg: Die Form trägt acht Module im selben Bau; C und E scheitern an 38 gegenseitigen Paaren und 1.782 Aufrufen.
  Namen der Eigenschaften: `Statistics`, `Transfers`, `Finances`, `Cups`, `National`, `Squads`, `Matches`, `Seasons` (`Season` und
  `Competitions` sind in `GameState` vergeben); `Original` entfällt, siehe F7.
### F2 – `Club`, `Manager`, `Player` (Entscheidung Nutzer 22.12.2026: E)
- **A) Klassen bleiben ganz, jedes Feld hat genau ein Modul als Besitzer** (Ort der Datei). `Player` gehört ganz zu `Kader`. Ein Test
  zählt fremde Schreibstellen je Modulpaar, die Zahl darf nur sinken. + kein Umbau der Aufrufer; − für 211 der 269 fremden Schreibstellen
  (78 %) trennt nur der Test, nicht der Compiler; R34-D2 = D ist im Kern nur für den Zustand der acht Modulklassen erreicht.
- **B) Teilobjekt je Modul** (`club.Finances.TableRank`). + Kapselung je Verein; − `Club` zerfiele in 5, `Manager` in 5 Teile mit 1 bis 8
  Feldern; die acht Verlaufsabdrücke lesen die Eigenschaften dieser Klassen direkt und ändern sich, sobald eine umzieht.
- **C) Tabellen in den Modulen**, Schlüssel Vereins- oder Spielernummer. + Zustand liegt ganz im Modul; − jeder Zugriff wird eine Suche,
  die Satztausche des Originals (`SwapPlaceFields`) träfen jedes Modul.
- **D) Klassen bleiben ganz, Schreiben nur über Methoden im `partial`-Teil des Besitzers, Setter `private`.** + der Compiler trennt,
  Abdrücke und Format bleiben; − bis zu 211 Stellen von Hand (`Manager` 19, `Club` 37, `Player` 155), dazu der Import (10, 13, 107) und
  Tests, die direkt schreiben; innerhalb der Klasse trennt weiter nur der Test (28 der 211 Stellen: `Club` 11, `Player` 17).
- **E) A beim Umzug, am Ende der Runde D für `Manager` (19) und `Club` (37), `Player` (155) später.** + die Modulspuren bleiben
  maschinell, zwei der drei Klassen sind in Runde 34 geschützt; − 58 % der fremden Stellen bleiben vorerst ohne Compilerschutz.
- **Aufwand E:** Von den 56 Stellen sind 13 Anfangswerte (`init`), 9 ändern die Liste `Players` (hilft nur die Leseansicht aus
  `p5-sperre`), 10 stehen in `Club` selbst; umzustellen sind 24, dazu 9 im Import und 15 im eigenen Modul. Tests schreiben an 260 Stellen,
  davon 90 `init` und 89 `Players`. `ClubIndex` ist `required` und verträgt keinen privaten Setter.
- **Empfehlung A,** wenn der Test als Schranke genügt; soll schon in Runde 34 der Compiler trennen, **E.** Beleg: 53 von 58 Feldern des
  Spielers gehören schon einem Modul; ohne `Player` bleiben 56 fremde Schreibstellen.
### F3 – Tageslauf und Zufall (Entscheidung Nutzer 22.12.2026: A)
- **A) Reihenfolge ausgeschrieben im Rahmen** (`GameState.Integration.cs`, 44 Aufrufe in zehn Module), ein gemeinsamer `OriginalRandom`. +
  Reihenfolge an einer Stelle lesbar; − der Rahmen kennt alle Module.
- **B) Module melden sich mit Schrittnummer an** (`IDayStep`). + Rahmen kennt nur die Schnittstelle; − ein Modul hat mehrere Schritte je
  Tag, die Reihenfolge verteilt sich auf Nummern in neun Klassen.
- **C) Tabelle der Schritte als Daten** im Rahmen. + prüfbar gegen em.exe; − bedingte Wege (WM-Schleife, nur Weltkugel) passen schlecht.
- **Empfehlung A.** Beleg: Acht der neun Module (alle außer Statistik) lesen `OriginalRandom` (Transfer 40, Finanzen 25 Stellen); jede
  Umordnung verschiebt die Zugfolge. Die vier `partial void On…` werden `internal`-Methoden des Rahmens.
### F4 – Aufbau des Spielstands, Vorbereitung auf P7 (Entscheidung Nutzer 22.12.2026: B)
- **A) Verschachtelt:** je Modul ein Objekt in der Datei. + Datei zeigt die Module; − neues Schema je Modulspur, Objektnummern (`$id`)
  verschieben sich, `tag.ems` ist nicht mehr vergleichbar.
- **B) Flach:** Schreiber und Leser behandeln Modulfelder wie Felder des Rahmens, sortiert nach Name. + Datei bytegleich, Schema bleibt
  74; Umzüge von Feldern zwischen Modulen ändern die Datei auch nach v1.0 nicht; − Feldnamen müssen über alle Module eindeutig bleiben
  (`SaveGame.Fields` bricht bei doppelten ab), die Datei zeigt die Module nicht; nach v1.0 darf ein
  entfallener Feldname in keinem Modul mit neuer Bedeutung wiederkehren, sonst übernimmt der Leser still den alten Wert (Regel für P7; bei
  A nur je Modul). **Bedingung:** `GameModule` trägt nur den Rückverweis; ein Zustandsfeld dort geht beim Speichern still verloren, alle 41
  `SaveGameTests` bleiben grün (Erstreview).
- **C) Eigene Abbildung** (Datenklassen je Schemaversion). + Format unabhängig vom Code; − 476 Felder doppelt gepflegt.
- **D) Flach im Umbau, vor v1.0 einmal auf A umstellen.** + beides; − Schemawechsel ohne Nutzen für den Spieler; danach ändert jeder Umzug
  das Format.
- **Empfehlung B.** Beleg: Probe `tag.ems` und `zuege.txt` bytegleich für alle 14 Verlaufstage (FILE52 Tag 1–8, FILE84 Tag 1–6);
  Schemaabdruck `B3BD5B16A71DA261` unverändert. P7 (neue Felder mit Vorgabewert, entfallene ignorieren) arbeitet auf Feldnamen.
### F5 – Namensräume (Entscheidung Nutzer 22.12.2026: A)
- **A) Ein Namensraum bleibt.** + `partial`-Teile dürfen in mehreren Ordnern liegen; − Modulgrenze nur an Ordner und Klasse sichtbar.
- **B) Unter-Namensraum je Modul**, `global using` in allen Projekten. + sichtbar; − 14 Typen liegen über mehreren Modulen und müssten
  vorher geteilt werden; Namensräume sperren keinen Zugriff.
- **C) Unter-Namensräume nur für modulinterne Hilfstypen.** + kleine Fläche; − zwei Regeln nebeneinander.
- **Empfehlung A.** Beleg: 14 geteilte Typen, darunter `Club` und `Player`. B bleibt später möglich; das Format enthält keine Namensräume.
### F6 – Umstellung von Tests und Aufrufern (Entscheidung Nutzer 22.12.2026: A)
- **A) Alle Aufrufer umstellen**, keine Weiterleitungen in `GameState`. + ein Weg, `GameState` wird wirklich klein; − große Diffs.
- **B) Weiterleitungen, als veraltet markiert, später entfernen.** + kleinere Schritte; − zwei Umbauten, Warnungen sind Fehler.
- **C) Weiterleitungen nur für Tests** (Erweiterungsmethoden im Testprojekt). + Tests unverändert; − Tests zeigen eine Schnittstelle, die
  es nicht gibt; Eigenschaften mit Setter brauchen Sonderwege.
- **Empfehlung A mit Umbauwerkzeug.** Beleg: Von 6.983 maschinellen Änderungen in acht Modulen liegen 4.837 in Tests. Reflexion über
  Mitgliedsnamen steht an 14 Stellen; neun meldet das Werkzeug, fünf zeigt erst der Testlauf.
### F7 – Import und Export der Originalstände (`Originalstand`) (Entscheidung Nutzer 22.12.2026: D)
- **A) Eigenes Modul, das den Zustand der anderen sieht.** + Import bleibt zusammen; − 63 private Mitglieder anderer Module müssen
  `internal` bleiben.
- **B) Import- und Exportmethoden gehören als `partial`-Teil zur Klasse des Moduls, dessen Zustand sie schreiben;** die Dateien bleiben im
  Ordner `Originalstand`. Restfelder (`*Residue`) ziehen zum fachlichen Modul. Im Rahmen bleibt die Reihenfolge des Imports. + Zustand
  bleibt privat; − elf Methoden müssen geteilt werden, 51 private Import- und Exportmethoden werden als Einstieg `internal`.
- **C) Übergabeobjekt je Modul** (`ImportState`/`ExportState`). + saubere Grenze; − 338 Schreibstellen doppelt formuliert.
- **D) Während des Umbaus A, danach B als eigene Spur `p5-original` nach Saison.** + `main` bleibt nach jeder Spur vollständig, Handarbeit
  und Saison sind getrennt; − eine Spur mehr, die 54 nur für Import/Export geöffneten Mitglieder schließen sich eine Spur später.
- **Empfehlung B als Endstand, auf dem Weg D.** Beleg: 51 von 59 schreibenden Importmethoden schreiben in höchstens ein anderes Modul; mit
  der Zuordnung unten werden 46 der 54 Mitglieder wieder `private` (es bleiben sieben Methoden und das Array `PowerPlayCounts`).
- **Zuordnung Methode → Modul:** CSV, Spalte `Ziel`, für alle 598 Mitglieder (`A+B`: Hauptteil A, Teil nach B; `eigener Typ` bleibt, etwa
  `OriginalImport`, `Highscore*`). Aus dem IL abgeleitet, nicht erprobt. Zehn der 40 Dateien haben mehrere Ziele (`OriginalImport.cs`
  sechs) und werden zuerst geteilt. Neu auf `2d0183a`: `WriteBeforeFirstSlot` (Kader), `WriteMessageText` (Finanzen).
- **Zu teilen sind elf Methoden** (schreiben Zustand mehrerer Module oder lesen privaten Zustand eines fremden; `Player` = Kader, Felder aus
  1.2 umgezogen): `CreateImported`, `ApplyOriginalRest`, `ApplyPoolAndMarket`, `ApplyNationalSquad`, `ApplyTeamTables`,
  `ApplyInterpretedFields`, `KeepSavedLoadOffset`; Export: `WriteEternalStatistics`, `WriteClubRecords`, `WriteHeaderAndSetup`,
  `WriteOriginal`. Ein Ziel haben damit `SubstituteLeagueResults`, `ApplyManager` und `ApplySquad`.
- **Die 26 Zustandsfelder in `GameState`** (einzeln in der CSV): Wettbewerbe 9, Kader 7, Nationalmannschaft 4, Finanzen 2, Statistik 1,
  Spiel 1; im Rahmen bleiben `LoadCounterOffset` und `_importedHighscoreKey`.
- **Klasse `Original`:** nach `p5-original` keine, das folgt aus B. **Empfehlung: auch vorher keine,** die Teile samt 26 Feldern bleiben so
  lange in `GameState`. Eine Klasse nach dem Wortlaut von A änderte 841 Stellen zweimal, und das Werkzeug löst nur aus `GameState`
  heraus. **Offen:** Die Leitstelle legt den Zwischenstand im Nachtrag fest.
### F8 – Form des Aktionskatalogs (R34-D3 = A) (Entscheidung Nutzer 22.12.2026: A)
- **A) Je Modul eine kleine Struktur an `GameActions`:** `actions.Transfers.Offer(player)`; jede Methode ist genau ein `Session.Do` und
  löst Spieler und Verein im aktuellen Stand auf. + kurz, Compiler prüft Namen und Parameter; − 66 Methoden von Hand.
- **B) Befehlsobjekte** (`actions.Run(new Offer(id))`). + aufzeichenbar; − 66 Typen samt Behandlung, dafür gibt es keinen Bedarf.
- **C) Schnittstelle je Modul, Umsetzung erzeugt** (Quelltextgenerator). + kein Schreibaufwand; − Generator als neues Bauteil, mehrteilige
  Aktionen passen nicht hinein.
- **Empfehlung A.** Verteilung der 66 Aufrufe von `Do` (IL, 22 Dateien): Transfer 19, Finanzen 11, Kader 10, Nationalmannschaft 10, Ablauf
  9, Saison 5, Wettbewerbe 1, Spiel 1 (`LiveIntervention`, allgemeiner Eingriff).
- **Zeitpunkt nach den Modulen:** Katalog und seine 66 Tests entstehen dann einmal gegen die endgültigen Klassen. Vorher ginge auch (das
  Werkzeug zöge nach), je Modul mitlaufend träfe `GameActions` in jeder Spur.

## 3. Probe (Branch `probe/p5-konzept`, wird nie gemergt)
**Statistik** (vier Dateien `Statistics*.cs`) als `StatisticsModule`:

| Schritt | Aufwand |
|---|---|
| Umbauwerkzeug (Semantikmodell über sechs Projekte) | 26 Mitglieder, 31 Dateien (Kern 11, UI 5, Tests 15), 170 Änderungen, 3 Mitglieder geöffnet |
| Von Hand | einmalig `GameModule` (53 Zeilen), flaches Format (`SaveGame*`, 3 Dateien), `HokCompareSnapshot`; Tests: 4 Stellen mit Reflexion |

- **Fehler, den nur die Tests zeigten:** `HokCompareSnapshot` (Werkzeuge) bildet `SaveGame.Fields` nach und kannte die Module nicht: 129
  rote Tests im ersten Lauf. Die erste Modulspur legt die Feldliste deshalb an eine gemeinsame Stelle.
- **Ergebnis:** `tools/pruefen.sh --schnell` mit Originaldaten 5.082 bestanden, 0 fehlgeschlagen, 0 übersprungen (Commit `276ac66`);
  `tag.ems` und `zuege.txt` an 14 Verlaufstagen bytegleich zur Base.
- **Laufzeit** (Stand FILE84 Tag 6, Median): `SaveGame.Save` 20–24 ms gegen 18–22 ms, `Load` 50–59 ms gegen 46–54 ms.

**Gegenprobe Größe:** auf derselben Grundlage nacheinander herausgelöst, je Modul gebaut.

| Modul | Mitglieder | Dateien | maschinell | geöffnet | von Hand (Zeilen) |
|---|---:|---:|---:|---:|---|
| Statistik | 26 | 31 | 170 | 3 | 8 (Reflexion) |
| Transfer | 63 | 169 | 1.105 | 9 | 0 |
| Finanzen | 135 | 161 | 983 | 19 | 8 (Objektinitialisierer, im Werkzeug behoben; verschachtelter Typ) |
| Wettbewerbe | 40 | 106 | 395 | 8 | 0 |
| Nationalmannschaft | 127 | 213 | 1.472 | 32 | 7 (Reflexion) |
| Kader | 25 | 87 | 261 | 3 | 0 |
| Spiel | 23 | 23 | 94 | 1 | 0 |
| Saison | 132 | 381 | 2.503 | 17 | 21 (`partial void`, verschachtelter Typ, Reflexion) |
| Testhelfer, vom Werkzeug nicht gemeldet | | 5 | 0 | 0 | 18 (Name als Parameter oder `nameof`) |
| **Summe** | **571** | | **6.983** | **92** | **62** |

`Originalstand` (159 Mitglieder, Zählung 841 Änderungen) wurde nicht umgebaut, weil F7 B je Methode zuordnet. Alle acht Module
zusammen: `tag.ems` und `zuege.txt` an 14 Verlaufstagen bytegleich. `--schnell`: 5.073 bestanden, 9 fehlgeschlagen; alle neun sind
Reflexion mit Namen, die das Werkzeug nicht sieht. Nach Anpassung der fünf Testdateien (Commit `4171edc`) hat das Erstreview den vollen
Lauf nachgeholt: 5.082 bestanden, 0 fehlgeschlagen, 0 übersprungen.

## 4. Spurschnitt
### 4.1 Abdrücke und Nachweis
| Abdruck | hängt am Format? | mit F4 B | Nachweis |
|---|---|---|---|
| `SaveGameTests` Schemaabdruck `B3BD5B16A71DA261` | ja | unverändert | Test |
| `LiveSessionUmbauTests` `Sollabdruck` (SHA-256 von `SaveGame.Save`) | ja | unverändert | Test |
| `RngTwinProbeTests` (6), `SpielberechnungAnschlussTests` (2) | nein, liest Eigenschaften von `Manager`, `Club`, `Player` | unverändert mit F2 A, D und E | Test |
| `tag.ems` der Verläufe (`nachweis-umbau`) | ja | bytegleich | Laufvergleich ohne den schemaunabhängigen Schalter |

### F9 – Spuren und Reihenfolge (Entscheidung Nutzer 22.12.2026: E)
- **A) Drei Modulspuren nacheinander, dann Aktionen, dann Sperre** (Tabelle unten), alles in Runde 34. + `main` ist nach jeder Spur
  vollständig, Abbruch nach jeder Spur möglich; − fünf Reviews nacheinander nach `p5-schnitt`.
- **B) In Runde 34 nur `p5-module-1` und `-2`,** Saison und Originalstand später. + kürzer; − `GameState` behält 48 der 93 Felder, die
  Sperre bleibt offen, und Runde 35 hat P7, 0.91 und #1276.
- **C) Je Modul eine Spur.** + kleine Reviews; − neun Umläufe für Änderungen, die zu über 99 % vom Werkzeug kommen.
- **D) Eine Spur für alle Module.** + ein Umlauf; − ein Review über rund 600 Dateien, kein Zwischenstand.
- **E) Vier Modulspuren (`p5-module-1` bis `-3`, `p5-original`), dann wie A.** + Saison und `Originalstand` getrennt; − sechs Reviews.
- **Empfehlung A; mit F7 D folgt E.** Beleg: acht Module in einem Lauf umgebaut, 62 Zeilen von Hand. Für `Originalstand` gilt er nicht.

| Nr. | Spur | Inhalt | Dateigrenzen | Abnahme zusätzlich zur gemeinsamen |
|---:|---|---|---|---|
| 1 | `p5-schnitt` | wie im Plan; keine Datei mit `GameState`-Teilen zweier Module; Felder aus 1.2 in Dateien ihres Moduls | `Core/**` (nur Ort), drei Quelltexttests, Doku | wie im Plan |
| 2 | `p5-module-1` | `GameModule`, flaches Format, gemeinsame Feldliste, Werkzeug (4.2); Statistik, Spiel, Kader, Transfer (1.630 Änderungen) | Ordner dieser Module, `GameModule.cs`, `Spielstand`, `HokCompareSnapshot.cs`, `tools/umbau-modul/`; Aufrufer nur durch das Werkzeug | Test: `GameModule` trägt nur den Rückverweis; doppelter Feldname bricht ab; Gegenproben zu 4.2 |
| 3 | `p5-module-2` | Finanzen, Wettbewerbe, Nationalmannschaft (2.850, dazu 461 aus 1.2) | Ordner dieser Module, `GameModule.cs`; Aufrufer wie 2 | die zwölf Felder aus 1.2 stehen in ihrem Modul |
| 4 | `p5-module-3` | Saison (2.503) | Ordner `Saison`, `Ablauf`, `GameModule.cs`; Aufrufer wie 2 | `GameState` hat nur Felder des Rahmens und die 26 aus F7 |
| 5 | `p5-original` | F7 B: 1. zehn Dateien und elf Methoden teilen, 2. Methoden und 26 Felder nach CSV umziehen, 3. Mitglieder schließen | `Originalstand`, `GameModule.cs`, Sichtbarkeit in allen Modulordnern; Aufrufer wie 2 | `GameState` hat nur Felder des Rahmens; Zuordnung = CSV, Abweichungen begründet; 46 Mitglieder wieder `private`; HOK jedes Ausgangsstands nach Import und Export bytegleich zur Base |
| 6 | `p5-aktionen` | Katalog nach F8 A: 1. Transfer und Kader (29), 2. Finanzen (11), 3. Rest (26) | wie im Plan | wie im Plan |
| 7 | `p5-sperre` | wie im Plan; F2 D für `Manager` und `Club`; geöffnete Mitglieder schließen, Obergrenzen aus 1.3 als Test, Werkzeug entfernen | wie im Plan, dazu Schreibstellen auf `Manager` und `Club` (auch Tests) | wie im Plan; kein Setter von `Manager` und `Club` von außen erreichbar (`init` ausgenommen) |

**Regeln für die Modulspuren:**
- Je Modul zwei Commits: erst nur die Ausgabe des Werkzeugs, dann die Änderungen von Hand. Das Review lässt das Werkzeug auf dem Vorgänger
  laufen, vergleicht mit dem ersten Commit und liest nur den zweiten.
- Rebase heißt: Werkzeug neu laufen lassen, nicht Konflikte lösen. Während einer Modulspur ändert keine andere Spur `src/**` oder
  `tests/**` (Transfer 169, Nationalmannschaft 213, Saison 381 Dateien).
- Keine Umbenennung, keine Verhaltensänderung, kein neues Schema. Modell Opus 5.6 (`p5-schnitt` Sonnet 5.6), Erstreview Opus 5.6.

**Gemeinsame Abnahme (Nr. 2 bis 5):** feste Abnahme P5, `nachweis-umbau` im **vollen** Vergleich (mit F4 B ohne `--schemaunabhaengig`, im
Plan zu ändern); Rundreise `*.ems` und HOK; Mehrsaisonprobe; Test „`GameState` hat kein Zustandsfeld eines herausgelösten Moduls“; Zahl der
geöffneten Mitglieder im PR. Zugriffe auf `private` von außen sind allein kein Maß (`internal` umgeht sie), dafür Obergrenze in `p5-sperre`.

### 4.2 Anforderungen an das Werkzeug (`tools/umbau-modul/`, Teil 1 von `p5-module-1`)
- **Abbruch:** Fehler im Semantikmodell oder ein nicht aufgelöster Name eines umziehenden Mitglieds beenden den Lauf mit Rückgabe ≠ 0,
  bevor eine Datei geschrieben ist. Die Probefassung schreibt trotzdem und endet mit 0 (Erstreview: 213 Dateien).
- **Reflexion:** jede Zeichenkette und jedes `nameof` mit dem Namen eines umziehenden Mitglieds melden, auch als Parameter oder Variable,
  nicht nur direkt in `Get(Field|Method|Property)(…)`. Gegenprobe: die fünf in der Probe übersehenen Testdateien.
- **Kommentare:** `GameState.<umgezogenes Mitglied>` in reinem Kommentartext melden (92 Stellen auf `4171edc`), berichtigt von Hand.
- **`p5-original`:** Dateien in eine bestehende Modulklasse umziehen (in der Probe je Klasse nur ein Lauf).

**Folgt nach Runde 34** (kein Hindernis für 0.91): F2 D für `Player` (155 Stellen, dazu Import und Tests), die 11 statischen Felder auflösen,
Unter-Namensräume (F5 B), eigene Projekte je Modul (R34-D2 E).

**Stand nach `p5-spieler`:** Setter von `Player` privat; 338 Schreibziele des Kerns außerhalb der Klasse (103 im Import und Export, 92 im eigenen
Modul, 143 in anderen Modulen) und 26 im fremden Ordner innerhalb der Klasse gehen über Methoden des Besitzers, danach 0. Von den 11
statischen Feldern sind 2 aufgelöst (`s_startMix`, `s_startDrawsAtOriginalPlace`); die übrigen 9 stehen mit Grund in `StatischeFelderTests`.
