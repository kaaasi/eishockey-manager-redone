# P5, zweiter Schnitt – Unter-Namensräume und eigene Projekte

Entscheidungsvorlage R35-E1 der Spur `p5-konzept-2` (Runde 35, nur Doku). Stand der Zahlen: `main` `baf2dc4`. Vorgänger:
[p5-module.md](p5-module.md) (dort F5 und „Folgt nach Runde 34“). Messprogramm und Probeskripte: Branch `probe/p5-konzept-2`, `tools/p5-2`
(wird nie gemergt); **M** = `dotnet run -- <repo> typen` in `tools/p5-2/messung`, **N** = `dotnet run -- <repo> count` in `tools/p5-2/namensraum`.

## 0. Zusammenfassung in einfacher Sprache
- **Worum es geht:** Der Spielkern ist ein Projekt mit zwölf Modulordnern. Zwei Dinge könnten die Module stärker trennen: eigene **Namensräume**
  (ein Etikett am Namen, sperrt nichts) und eigene **Projekte** (der Compiler verbietet Zugriffe in die falsche Richtung).
- **Jedes Modul als eigenes Projekt geht heute nicht.** Projekte dürfen nicht im Kreis voneinander abhängen. 116 der 278 Typen, in denen 86 %
  des Codes stehen, bilden aber einen einzigen Kreis: Spieler, Vereine, Spielrechnung, Transfers, Finanzen und Saison brauchen sich gegenseitig.
- **Zwei Teile lassen sich sauber abtrennen.** Oben die **Sitzung** (Speichern, Laden, Aktionen der Oberfläche): Der Kern braucht sie nicht. Unten die
  **Grundlagen** (Zufall, Aufzählungen, kleine Datentypen): Sie brauchen den Kern nicht. Beides ist erprobt, das Spiel verhält sich gleich.
- **Für den Spieler ändert keine der Möglichkeiten etwas.** Es geht nur um Ordnung im Code.
- **Empfehlung:** Projekte **P-B** (nur die Sitzung abtrennen: 15 Dateien ziehen unverändert um), Namensräume **N-A** (nichts tun: viel
  Umbau, sperrt nichts). **P-A** (gar nichts) ist ebenso vertretbar; vor 0.91 fehlt dann nichts.

## 1. Messung
### 1.1 Zählregel
Quelle ist der Quelltext mit Semantikmodell (Programm M). Ein Typ hängt von einem anderen ab, wenn er ihn nennt, ein Mitglied benutzt oder ein
Ausdruck diesen Typ hat; genau das verlangt auch ein Projektverweis. Verschachtelte Typen zählen zum äußeren, Verweise in Kommentaren nicht. Die
Tabelle zählt jede Benutzung eines Mitglieds, auch Konstanten und berechnete Eigenschaften. `ModulzugriffeTests` zählt enger (Aufrufe und
Zustandsfelder im IL) und kommt deshalb auf 5.748 statt 8.259 Stellen.

### 1.2 Benutzte Mitglieder je Modulpaar (M; Zeile benutzt Spalte)
| von \ nach | Abl | Sai | Spi | Kad | Tra | Fin | Wet | Nat | Sta | Ori | Sps | Zuf |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| Ablauf | – | 37 | 30 | 25 | 41 | 70 | 57 | 38 | 5 | 10 | 16 | 31 |
| Saison | 545 | – | 25 | 37 | 38 | 18 | 80 | 29 | 7 | 7 | 9 | 51 |
| Spiel | 344 | 17 | – | 206 | 12 | 27 | 43 | 70 | 10 | 12 | 9 | 25 |
| Kader | 335 | 14 | 17 | – | 126 | 8 | 12 | 67 | · | 5 | 19 | 10 |
| Transfer | 544 | 39 | 26 | 371 | – | 38 | 23 | 16 | 1 | 10 | 14 | 49 |
| Finanzen | 432 | 27 | 8 | 61 | 52 | – | 44 | 1 | 3 | 4 | 21 | 26 |
| Wettbewerbe | 172 | 60 | 43 | · | · | 2 | – | 8 | · | 14 | 7 | 22 |
| Nationalmannschaft | 246 | 14 | 63 | 150 | 39 | 2 | 85 | – | 3 | 10 | 13 | 17 |
| Statistik | 134 | 30 | 20 | 27 | 20 | 8 | 31 | 4 | – | 4 | 3 | · |
| Originalstand | 902 | 99 | 26 | 345 | 145 | 264 | 400 | 227 | 97 | – | · | 27 |
| Spielstand | 39 | 2 | 7 | 10 | 1 | 2 | 1 | 6 | · | · | – | · |
| Zufall | 2 | · | · | · | 2 | · | · | · | · | · | · | – |

**Summe:** 8.259 Stellen, 114 von 132 möglichen Richtungen, 51 Paare benutzen sich gegenseitig.

### 1.3 Kreise (M)
| Gruppe | Typen | Zeilen | Inhalt |
|---|---:|---:|---|
| **darüber** – brauchen den Kreis, werden von ihm nicht gebraucht | 16 | 1.998 | `SaveGame`, `GameSession`, `GameActions` und die acht Aktionsklassen, `LiveRun` u. a. |
| **Kreis** – jeder hängt über andere von jedem ab | 116 | 30.379 | `GameState`, acht Modulklassen, `Club`, `Manager`, `Player`, `MatchEngine`, `TransferMarket`, Import und Export … |
| **darunter** – brauchen den Kreis nicht | 146 | 3.135 | Zufall (alle 16 Typen), Aufzählungen, Ergebnis- und Datentypen aus allen Modulen |

- **Der Kreis hängt nicht nur an `GameState`.** Größter Rest ohne `GameState`: 109 Typen; auch ohne die Modulklassen: 87; auch ohne `Club`,
  `Manager` und `Player`: 60 Typen mit 13.325 Zeilen. Schnittstellen allein für den Rahmen lösen ihn also nicht auf.
- `GameState` wird im Kreis an 1.723 Stellen aus 43 Typen benutzt.

### 1.4 Geteilte Typen (M, Abschnitt „Geteilte Typen“)
22 Typen liegen in mehreren Modulordnern (Ende Runde 34 kamen Import und Export in die Modulklassen; vorher 14). 17 haben einen klaren Besitzer: die
acht Modulklassen, `DebCup`, `EuropeanCup`, `Playoffs`, `RelegationGroup`, `WorldCup`, `Tactics`, `Sponsoring`, `TransferMarket`, `FinanceRules`. Wirklich
geteilt sind `GameState`, `Club`, `Manager`, `Player` und `ManagerFinance`. Ein Typ kann nur in einem Projekt und einem Namensraum liegen.

### 1.5 Mitglieder, die ihre Sichtbarkeit verlören (M)
`internal` gilt nur im eigenen Projekt. Setter zählen mit, wenn über die Grenze geschrieben wird.

| Grenze | Mitglieder | Stellen |
|---|---:|---:|
| jedes Modul ein eigenes Projekt | 582 | 2.477 |
| nur „darunter“ abgetrennt | 79 | 311 |
| nur „darüber“ abgetrennt | 107 | 113 |

Ausweg ist eine Freigabe für das Nachbarprojekt (`InternalsVisibleTo`, heute schon für Tests und `emtool`). Sie öffnet immer alle
`internal`-Mitglieder; der Gewinn eines Projekts ist deshalb die **Richtung**, nicht die Kapselung.

## 2. Möglichkeiten
### 2.1 Projekte (P)
- **P-A) Nichts tun.** Aufwand keiner. + keine Unruhe vor 0.91; − dass keine Regel die Sitzung benutzt, sichert nichts ganz ab: Die Aktionsklassen liegen im Ordner
  ihres Moduls, einen Zugriff aus demselben Modul sieht `ModulzugriffeTests` nicht.
- **P-B) Projekt „Sitzung“ über dem Kern** (`EishockeyManager.Session`: Speichern und Laden, `GameSession`, acht Aktionsklassen, `TransferReferences`).
  Aufwand klein: 15 Dateien (2.145 Zeilen) ziehen unverändert um, 5 Projektdateien, höchstens neun Testdateien. + der Compiler verbietet, dass
  eine Spielregel speichert, lädt oder eine Aktion der Oberfläche ruft; − ein Projekt mehr, die Aktionen liegen nicht mehr beim Modul. Risiko
  klein, eins ist zu beachten: Prüfungen, die nur die Kern-Assembly ansehen, prüfen das neue Projekt sonst still nicht mehr mit (Abschnitt 3).
- **P-C) P-B und dazu Projekt „Grundlagen“ unter dem Kern** (`EishockeyManager.Basics`). Aufwand mittel: dazu 144 Typen, 8 Dateien ganz, 56 zu
  teilen. + Zufall und Datentypen können den Spielstand nie benutzen; − Typen stehen getrennt von den Regeln, zu denen sie gehören (`TrainingKind`
  nicht mehr bei `TrainingRules`), jeder neue kleine Typ braucht eine Ortsentscheidung. Risiko: `SaveGame` erkennt Zustand an der Assembly;
  wird die neue dort vergessen, bricht Speichern ab (in der Probe sofort sichtbar).
- **P-D) Jedes Modul ein eigenes Projekt.** Aufwand sehr groß, nicht erprobt: Der Kreis aus 116 Typen müsste von Hand über Schnittstellen
  aufgelöst werden, 582 Mitglieder würden öffentlich oder freigegeben. + volle Trennung; − die Reihenfolge der Zufallszüge wird schwerer lesbar, hohes
  Risiko für die Originaltreue, mehr als eine Runde. Vor v1.0 nicht vertretbar.
- **P-E) Test statt Projekt:** Ein Architekturtest hält fest, welche Typen darüber und darunter liegen und dass der Kreis nicht wächst. Aufwand klein,
  nur Tests. + schützt beide Grenzen ohne Umzug; − eine Liste ist zu pflegen, der Fehler zeigt sich erst im Testlauf statt beim Bauen.
- **Empfehlung P-B.** Beleg: Die Grenze besteht schon, der Umzug ändert keine Quelldatei; P-C kostet das Vielfache für 9 % des Codes.

### 2.2 Namensräume (N)
Ein Namensraum sperrt keinen Zugriff. Er zeigt nur, wohin ein Typ gehört; das zeigen heute Ordner und Modulklasse.
- **N-A) Nichts tun.** + kein Umbau; − im Code sieht man das Modul eines Typs nur über den Ordner.
- **N-B) Alle Module, mit `global using` in allen Projekten.** Aufwand mittel, fast ganz maschinell: 265 von 278 Typen, 169 von 183 Dateien des Kerns, 42 davon zu
  teilen, 56 neue Dateien (N), dazu 110 ausgeschriebene Namen in 44 Dateien; zusammen 261 Dateien. + einheitlich; − durch `global using`
  sieht man im Code davon fast nichts, Typen einer Datei werden auseinandergerissen (sechs Dateien `Player.*`).
- **N-C) Wie N-B, ohne `global using`.** Aufwand groß: allein im Kern 408 `using`-Zeilen in 156 Dateien (M), dazu UI, `emtool` und Tests
  (nicht gezählt). + jede Datei zeigt, welche Module sie braucht; − ein ständiger Pflegepunkt, viele Konflikte zwischen Spuren.
- **N-D) Nur ein Modul als Muster** (Statistik: 18 Typen, 7 Dateien, 4 zu teilen; N mit `Statistik`). + klein; − zwei Regeln nebeneinander.
- **N-E) Namensraum je Projekt:** nur mit P-B oder P-C, z. B. `EishockeyManager.Session`. + Name und Projekt passen zusammen; − `using` in UI und
  Tests, sonst ohne Wirkung. Aufwand nicht gezählt.
- **Empfehlung N-A.** Beleg: 261 geänderte Dateien ohne eine einzige neue Sperre.

## 3. Probe in Wegwerfkopien
Skripte `oben.sh`, `unten.sh`, `namensraum.sh`, je in einem eigenen Klon; Nachweis mit `tools/umbau-nachweis/nachweis.py <base> <head>` im vollen
Vergleich (Schema 77 mit 518 Zeilen, 28 Verlaufsläufe samt `tag.ems`, 472 Bilder). Den Bau prüft der Compiler: Ein übersehener Kreis bricht ihn ab.

| Probe | Bau | Umbau-Nachweis | Tests mit Originaldaten |
|---|---|---|---|
| Base, unverändert | grün | – | 5.645 bestanden, 0 fehlgeschlagen |
| **P-B Sitzung (empfohlen, Modul `Spielstand` und Aktionen)** | grün, keine Quelldatei geändert | kein Unterschied | 5.643 bestanden, 2 fehlgeschlagen ¹ |
| Grundlagen allein | grün | kein Unterschied ² | nur Architektur (UI): 99 bestanden, 3 fehlgeschlagen ¹ |
| P-C beide Projekte | grün | kein Unterschied ² | nur Architektur (UI): 99 bestanden, 3 fehlgeschlagen ¹ |
| N-D Statistik | grün | kein Unterschied | nicht gelaufen |
| N-B alle Module | grün nach 110 Namen | kein Unterschied | 5.645 bestanden, 0 fehlgeschlagen |

¹ Erwartet: `RuecksprungVerweiseTests` und `SperreTests` suchen Typen nur in der Kern-Assembly und finden die umgezogenen nicht. **Wichtiger sind die
Prüfungen, die grün bleiben, aber weniger sehen,** etwa `SetterDesKerns_NichtOeffentlich` oder `Core_ohneSystemRandom_Typen`. Neun Testdateien nennen
Assembly oder Ordner des Kerns:
`grep -rlE 'typeof\((GameState|OriginalRandom)\)\.Assembly|"EishockeyManager\.Core"' tests --include=*.cs`.
² Nach Ergänzen der neuen Assembly in `SaveGame` (zwei Stellen); ohne sie bricht der Teil „Schema“ ab.

**Grenzen:** Der Nachweis liest das Schema aus der Kern-Assembly und sucht `EishockeyManager.Core.SaveGame`; für P-B, P-C und N-B ist je eine Zeile angepasst
(steht in den Skripten). Den Inhalt neuer Projekte vergleicht er nicht als Struktur, nur über Läufe und Bilder.

## 4. Spurschnitt für `p5-schnitt-2`
Immer: Welle 4, allein (keine andere Spur ändert `src/**` oder `tests/**`), ein PR, Umzug und Handarbeit in getrennten Commits, Modell und Erstreview
Opus 5.6. Abnahme: Umbau-Nachweis ohne Unterschied, eingefrorene Spielstände aus `spielstand-stufen` laden unverändert, alle drei Läufe von `tools/pruefen.sh`.
Zahlen und Dateilisten vorher neu messen, weil Welle 1 bis 3 den Kern ändern.

| Wahl | Teile | Dateien | Abnahme zusätzlich |
|---|---|---|---|
| P-A, N-A | Spur entfällt, R35-E1 wird vermerkt | – | – |
| **P-B** | 1. Prüfungen auf beide Assemblies und Ordner erweitern, solange alles im Kern liegt. 2. Umzug der 15 Dateien, Projekt, Verweise. 3. `nachweis.py` (Schema, Strukturvergleich) und `AGENTS.md` §4 | neues Projekt, Ordner `Spielstand`, `*Actions.cs`, `TransferReferences.cs`, Projektdateien, neun Testdateien, `tools/umbau-nachweis/**` | jede der neun Testdateien einzeln im PR: betroffen oder nicht, mit Grund; Gegenproben: ein Aufruf von `SaveGame` im Kern baut nicht, ein öffentlicher Setter im neuen Projekt macht `SperreTests` rot |
| P-C | P-B, dann 4. Grundlagen maschinell abtrennen, 5. `SaveGame` und Prüfungen für das dritte Projekt | dazu alle Modulordner | dazu: jeder Zustandstyp im Schema, Zahl der Typen und Dateien Soll und Ist |
| P-D | keine Spur in Runde 35; zuerst ein eigenes Konzept, wie der Kreis aufgelöst wird | – | – |
| P-E | 1. Test mit Liste der drei Gruppen | `tests/**/Architektur/**` | Gegenprobe: ein Zugriff von unten nach oben macht den Test rot |
| N-B, N-C | 1. gemischte Dateien teilen. 2. Namensräume maschinell. 3. ausgeschriebene Namen, Werkzeuge, Doku | ganzer Kern, `using` in UI, `emtool`, Tests | Zahl der Typen je Namensraum Soll und Ist; kein Typ des Kerns im falschen Namensraum (Test) |
| N-D, N-E | wie N-B für ein Modul bzw. als letzter Teil von P-B oder P-C | entsprechend | wie N-B |

P und N sind unabhängig wählbar. Werden beide gewählt, zuerst P, dann N; diese Verbindung ist nicht erprobt.

**Entscheidung Nutzer (28.12.2026, R35-E1): P-C und N-A.**

**Zusatz zu P-C** (aus dem Erstreview `docs/reviews/2026-12-28-p5-konzept-2.md`, dort Belege und Zahlen):
- **Hilfsklassen:** `IlFlow.cs`, `StateWrites.cs` und `ModuleAccesses.cs` (samt Symboldatei) kennen nur eine Assembly und gehören zu den zu ändernden Dateien. Die Liste der
  Assemblies steht an einer Stelle, alle Prüfungen benutzen sie. `ModuleAccesses` legt Stellen nach Modul **und** Token ab. `AllowedWrites` bleibt unverändert.
- **Gegenproben:** je Zeile der Verstoßtabelle (P5K2-01) in „Grundlagen“ und, wo möglich, in „Sitzung“: heute rot, nach dem Umzug weiter rot.
- **Modulordner:** Beide Projekte behalten die Modulordner des Kerns (`Basics/Finanzen/…`, `Session/Kader/…`); eine Datei liegt in genau einem Modul, `ModulordnerTests` prüft
  alle drei Projekte. Die Obergrenzen in `ModulzugriffeTests` bleiben unverändert, Soll = Ist in allen zwölf Zeilen.
- **`SaveGame` zuerst:** Die Liste der Assemblies kommt schon in Teil 1 hinein, für `IsStateAssembly` und `PolymorphicTypes` aus derselben Quelle; so ist jeder Commit lauffähig.
- **Abnahme:** Zustandstypen je Projekt Soll = Ist (vor Welle 1: 45 Grundlagen, 37 Kern, 0 Sitzung; neu messen).
- **Weitere Dateien:** `tools/umbau-nachweis/gegenproben.py`, `README.md`, `docs/formate/spielstand.md`. Den `[REMAKE]`-Kommentar der Projektdatei nicht verdoppeln. Auch
  die Architekturtests und Wächter aus `p5-spieler` und `spielstand-stufen` müssen alle drei Assemblies sehen.
