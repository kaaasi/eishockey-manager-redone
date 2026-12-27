# Erstreview PR #1476 – Spur `taktik-live`: Taktik im Spiel bei Nationalteam und Verein

Claude Code (Opus 5.6), frische Sitzung ohne Implementierungskontext, geplanter Lauf 27.12.2026.

- Base `2d7a32834113129c2436c136f3e48695f2426241` (= `main`), Head `e242c5125db3b7343c1375405df17850f0f2430f` (= Head des PR und der Übergabe;
  Checkout: `git rev-parse HEAD` = Head, `git status --porcelain` leer).
- Referenz-Repo erreichbar (`git ls-remote … HEAD` = `4ffe890`). Mutationen und Proben nur in getrennten Arbeitskopien.

## 1. Merge-Empfehlung

**Ja** für Head `e242c51`. Beide Punkte aus #1448 treffen am em.exe zu, unabhängig nachgerechnet, und das Remake folgt dem Original in allen geprüften Fällen, die es
darin gibt. Der Eingriff ändert nur das angeklickte Team. Kein P0 bis P2, zwei P3: Die Aussage „im Spiel immer MANUELL“ ist zu weit gefasst (heute ohne Wirkung), und eine Testlücke.

## 2. Befunde

### TL-01 (P3) – „Im Spiel immer MANUELL“ stimmt im Original nicht für live gezeigte Freundschaftsspiele des Bundestrainers

[`TacticsScreen.AutoSetting`](https://github.com/kaaasi/eishockey-manager-redone/blob/e242c5125db3b7343c1375405df17850f0f2430f/src/EishockeyManager.UI/Screens/Team/TacticsScreen.cs#L104-L113)
und `docs/spielberechnung.md` (Zeile 834) sagen ohne Einschränkung, 0x37F sei im Spiel immer 0. Das gilt für die Spiele des Tageslaufs. Freundschaftsspiele startet aber das
Hauptmenü im offenen Zug (0x44E22 → 0x457D9 → 0x3B8F7 → 0x3C05E → 0x30365 → 0x36B5D → 0x37A62). Dort steht 0x37F noch auf der Einstellung aus 0x5559C.

- **Beleg (Nachbildung):** 0x55599–0x555A3, 0x3C054–0x3C073, 0x30365–0x303A7, 0x47F38–0x47F57 nacheinander mit 0x380 = 1: „0x30365: 0xD0C2 = 0xd, 0x37F beim Spiel = 1; Taktik Zug 5:
  Index 0, AUTOM.“ In 0x36B5D, 0x37A62, 0x30365, 0x3B8F7 und 0x44E22 greift kein Befehl auf 0x37F/0x380 oder 0x375/0x376 + 2 · Zug zu.
- **Live im Original:** Bild `bundestrainer_00125` (Deutschland – USA, 01:01, Reporter); `docs/referenz-videos.md` Zeile 71. Das Wappen ist anklickbar, 0x38E5F prüft nur Vereinsfeld 0x16.
- **Wirkung heute: keine.** Das Remake rechnet Freundschaftsspiele ohne Live-Bildschirm (`NationalModule.PlayFriendly` → `MatchEngine.PlayWithEvents`; `PlayFriendly` hat in der
  Oberfläche nur den Aufruf in `FriendliesScreen`), das feste „MANUELL“ ist also bei jedem erreichbaren Eingriff richtig.
- **Vorschlag:** Kommentar und Doku auf „Spiele des Tageslaufs“ einschränken und das Freundschaftsspiel nennen. Kommt das Live-Freundschaftsspiel einmal dazu, muss dort die
  Einstellung des Zugs stehen; ein Eingriff in der Aufstellung schaltet sie dann dauerhaft ab (0x40ADE/0x40DE4, danach 0x555C2).

### TL-02 (P3) – Kein Test hält fest, dass das Verlassen im Spiel Vereinsfeld 0x26 nicht schreibt

[`TacticsScreen.Close`](https://github.com/kaaasi/eishockey-manager-redone/blob/e242c5125db3b7343c1375405df17850f0f2430f/src/EishockeyManager.UI/Screens/Team/TacticsScreen.cs#L138)
überspringt im Spiel `LeaveTactics`; der Kommentar darüber führt das als `[APPROX]` (0x26 schreibt erst das Spielende).

- **Beleg:** Mutation `actions.HasGame && !InMatch` → `actions.HasGame`, dann `dotnet test tests/EishockeyManager.UI.Tests` mit Originaldaten: 1427 von 1427 grün.
- **Vorbestehend:** Dieselbe Mutation auf der Base (`LeaveTacticsInMatch` → `LeaveTactics`) macht in den Taktiktests ebenfalls keinen zusätzlichen Test rot.
- **Vorschlag:** bei Gelegenheit ein Test, der Feld 0x26 vor und nach dem Eingriff vergleicht. Kein eigener Lauf.

### Gegenbeispiele – behoben

1. **#1448 Punkt 1:** WM-Spiel, Verein auf „AUTOM.“, Rechtsklick auf das Wappen: „MANUELL“; Verlassen ändert weder Verein noch Nationalteam. Auf der Base rot.
2. **#1448 Punkt 2:** drei Manager mit verschiedenen Blöcken: Der Vereinsbildschirm im Spiel liest und schreibt den Block des Managers des angeklickten Vereins, der
   des Bundestrainers bleibt. Auf der Base rot.

### Erwartet offen – bestätigt

- **T1:** Das Original setzt 0x375 + 2 · Manager vor den Spielen für alle Manager auf 0 (Nachbildung C), der Verein zeigt dort also auch „MANUELL“. Das Remake zeigt die
  Einstellung des Managers; als `[APPROX]` richtig markiert.
- **T2:** jetzt nachgestellt: Verein auf „AUTOM.“, im Spiel einen Platz der Aufstellung geleert → `AutoLineupEnabled` danach `False`, dauerhaft. Beim Nationalteam bleibt die
  gesicherte Einstellung erhalten. Die Meldung folgt aus `LineupScreen` Zeile 147–151 (nur gelesen). Im Original entfällt sie, weil das Byte schon 0 ist (0x40DD5, 0x40ACF).

## 3. Ausgeführte Prüfungen

**`tools/pruefen.sh`, alle drei Läufe** (SDK 10.0.402, „bestanden“); CI `build` auf dem Head grün:

| Lauf | bestanden | fehlgeschlagen | übersprungen |
|---|---:|---:|---:|
| Mit Originaldaten (`EM_REQUIRE_GAMEDATA=1`) | 5563 | 0 | 0 |
| Ohne Originaldaten (`EM_SKIP_GAMEDATA=1`) | 3400 | 0 | 1008 |
| Pflichtlauf ohne Daten (scheitert wie gewollt) | 3401 | 2162 | 0 |

**em.exe, Nachbildung** (Originalbytes in einem 8086-Emulator (`unicorn`), Fernaufrufe durch `retf` ersetzt; Startwerte alle 1):

| | Bytes | Ergebnis |
|---|---|---|
| A | 0x47CA0, Feld 0, Zug 0–5 | 0x375, 0x377, 0x379, 0x37B, 0x37D, **0x37F** |
| B | 0x5434C mit Zug 1 und 5, vorher Zug 3 | beim Aufruf 0x48E28 ist 0xA70E = 1 bzw. 5, Kennwert 1, danach wieder 3 |
| C | 0x54F9C–0x55003, drei Manager | aktuell/gesichert je `0/1` für Satz 0–2 und 5; ohne Bundestrainer (0x9EDA = 0xFD) bleibt Satz 5 `1/1` |
| D | 0x555B7–0x555DD | 0x37F/0x380 = `0/1`; 0x426BC wird mit 0x37F = 0 gerufen |
| E | 0x47F38–0x47F57, dann 0x49042–0x49076 | Wert 0 zeigt Index 1 („MANUELL“); 0x426BC nur bei „aus beim Öffnen, an beim Verlassen“; ohne Klick nie |
| F | 0x48324–0x4832E, 0x48560–0x48570, Zug 0–5 | jeder Zug liest und schreibt nur 0xCAE3 + Zug |

**Ist 0x37F bei jedem Live-Spiel des Nationalteams 0?** Bei allen Spielen des Tageslaufs und der WM ja, bei Freundschaftsspielen nein (TL-01). Wege in 0x54C9F:

- Hauptweg an Ereignistagen: 0x54FE8 liegt vor den Aufrufen der Spiele (ab 0x55039). An Tagen mit Tagesbyte 0, 9 oder 0xFF springt 0x54D5C/0x54D65 an ihnen vorbei.
- WM-Schleife, auch „nur Weltkugel“ (0x54D38 → 0x553FF): 0x55587–0x55597 überspringt das Menü nur ohne Bundestrainer oder bei Tagesbyte 0; dann gibt es auch keine Spiele
  (0x555E4–0x555ED). Nach dem Menü führt Tagesbyte 0x10 zu 0x555C5, jedes andere über 0x54EDC zu 0x54FE8.
- Der Startwert 1 erreicht deshalb kein Spiel des Tageslaufs. Laden setzt im Menü fort (0x54E3F, 0x55332), davor liegt dieselbe Strecke.
- Schreiber einer 1 im Spiel: nur das Kippen 0x47F4E, das 0x49058 beim Verlassen aufhebt. Feld 0 ist gesperrt (0x486F1 beginnt bei Kennwert 1).

**Zugriffe** (`disasm.py --xref --imm 0x375 0x380` und `0xCAE3 0xCAE8`): Die Liste des PR stimmt bei allen Schreibern. Als Leser fehlt dort 0x42873 (Vergleich mit 4 in 0x42838); bei
Werten 0/1 ohne Wirkung, kein Befund. 0xCAE3 haben nur Taktikbildschirm, Laden (0x5C3A0) und Sichern (0x5CD91).

**Eigene Proben** (7 Fälle, alle grün; auf der Base die beiden Vereinsfälle rot):

- Bundestrainer ist Manager 0, 1 oder 2 von dreien, nach einer vollen Vereinssaison im WM-Spiel (`GameMode.Full`), dazu „nur Weltkugel“ mit Verein auf „AUTOM.“ und „MANUELL“; am
  Zug war jeweils ein anderer Manager, soweit vorhanden. Taktik, Block gewechselt, Aufstellung, zurück zur Taktik, Einsatz geändert, verlassen: Aufstellung, eingesetzte
  Spieler, Taktik und Einstellung **aller Vereine** unverändert, nur Block und Taktik des Bundestrainers geändert, Manager am Zug wieder der alte.
- Umgekehrt Ligaspiel mit drei Managern: Eingriff beim Verein lässt Aufstellung, Taktik und Einstellung des Nationalteams und der übrigen Vereine gleich.
- Außerhalb des Spiels: durch die Tests des PR abgedeckt (`Block_JeZug`, `Nationalteam_ImSpiel_ZeigtManuell`), von mir gegen M5 geprüft.

**Neue Tests:** auf der Base 7 von 13 rot (Teil 1: 5 von 8, Teil 2: 2 von 5), wie im PR angegeben. Mutationen am Head:

| Mutation in `TacticsScreen` | Ergebnis |
|---|---|
| M1 Nationalteam im Spiel zeigt den Verein | 5 rot |
| M2 … zeigt die gesicherte Einstellung | 5 rot |
| M3 Vereinsblock im Spiel aus Zug 5 gelesen | 2 rot |
| M4 … nach Zug 5 geschrieben | 2 rot |
| M5 Nationalteam liest den Block des Managers | 2 rot |
| M6 Verlassen im Spiel wie außerhalb | **grün** (TL-02) |
| M7 Verlassen im Spiel stellt den Verein neu auf | 1 rot |
| M8 … stellt das Nationalteam neu auf | 1 rot (vorhandener Test) |

**Umbau-Nachweis** (`nachweis.py 2d7a328 e242c51`): Rückgabe 0; Schema 77 gleich, Verlauf 28 von 28, Bilder 469 von 469 gleich. Kein Ablauf zeigt die geänderten Fälle, deshalb kein
Unterschied, wie im PR erklärt. Zusätzlich `--struktur`: Core 1 Unterschied (`SquadActions.LeaveTacticsInMatch` entfällt), UI 10, alle in `TacticsScreen`, `emtool` 0.

**Zufall, Speichern, Schema:** nicht berührt. Kein neues Feld, keine Änderung unter `Spielstand/` und `Originalstand/`; Zufallszüge im Verlauf bytegleich. Laden älterer Stände
decken die vorhandenen Tests im vollen Lauf ab.

**Dateigrenzen und Sperre (#1451):** eingehalten. Im Core nur `Kader/SquadActions.cs` (Aktion entfernt) und ein Kommentar in `Ablauf/GameState.MatchDayFields.cs`. Kein Mitglied
geöffnet, `SperreTests` und `ModulzugriffeTests` unverändert und grün. `LeaveTacticsInMatch` war schon auf der Base ohne Wirkung: Der Knopf ist im Spiel gesperrt, `_autoAtOpen`
bleibt null. Der Entfall samt Katalogtest ist richtig; keine Verwendung mehr im Repo.

**Akzeptierte `[APPROX]`:** Verein zeigt im Spiel die Einstellung des Managers (T1, Entscheidung des Nutzers offen); Feld 0x26 im Spiel erst am Spielende (vorbestehend).
**Annahmen:** keine.
