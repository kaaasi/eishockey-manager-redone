# Review PR #1082 – hok-patch-tabellen (Erstreview)

Geprüft: Head `19194bf` (Base `9f53b08`), Checkout nachgewiesen (`git rev-parse HEAD` = `19194bf0982…`, `git status --porcelain`
leer), SDK 10.0.402. Reviewer: Claude Opus 5.5, geplanter Lauf ohne Implementierungskontext (andere Sitzung als die Umsetzung).

## 1. Merge-Empfehlung

**Ja für genau `19194bf`** – unter dem im Plan festgelegten Vorbehalt: **Merge erst nach der Pflichtprobe des Nutzers in DOSBox.**
Alle Gegenbeispiele reproduziert, beide Lesarten von em.exe mit Nachbildung über die Bytes bestätigt, sieben Mutationen am Patcher
werden rot, keine Wirkung auf Spielkern oder Remake-Laden. Ein Befund P3 (Doku), kein P0–P2.

## 2. Befunde

**P3-1 (Doku, veraltete Remake-Aussage zu A671).**
[dosbox-aufnahme.md:306](https://github.com/kaaasi/eishockey-manager-redone/blob/19194bf/docs/vorlagen/dosbox-aufnahme.md#L306) und
[hok-tabellen.md:172](https://github.com/kaaasi/eishockey-manager-redone/blob/19194bf/docs/analyse/hok-tabellen.md#L172) sagen „das
Remake lässt das Konto (A671)“. Das stimmt schon auf der Base nicht mehr:
[SeasonFlow.cs:463](https://github.com/kaaasi/eishockey-manager-redone/blob/19194bf/src/EishockeyManager.Core/SeasonFlow.cs#L463)
setzt im Modus „nur Weltkugel“ `Managers[0].Money = OberligaKeptMoney` (400.000 DM).
Beleg: Test `SquadDetailRulesTests.WorldOnly_ManagerClubKeptInOberliga_AccountSetTo400k` ist grün (Teil des Laufs mit Daten,
4100/0/0 unten). Er prüft genau Fall 10: Satz 35 ist Oberliga-Letzter, das Konto steht danach auf 400.000 DM.
Folge: Wer FILE93 auswertet, erwartet eine Abweichung beim Konto, die es nicht gibt. Offen bleibt nur, ob das Remake „beide
Pfeile“ zeigt; die Schleife der Saisonereignisse läuft bei `WorldOnly` nicht (Zeile 465). Das gehört in die Auswertung der
Aufnahme.
Vorschlag: Satz in beiden Dateien ersetzen durch „Remake setzt das Konto ebenfalls (A671); Pfeile prüfen“.
Nebenbei: [fixpunkt.py:3](https://github.com/kaaasi/eishockey-manager-redone/blob/19194bf/tools/reverse-engineering/hok/fixpunkt.py#L3)
nennt `OriginalSavePatcher.LeagueSortFixedPoint`. Die Methode heißt `SortLeague`.

## 3. Ausgeführte Prüfungen

**Gegenbeispiele** (Kopien in einem eigenen Ordner, `emtool` = Release-Build des Heads). Bytevergleich je Block nach der
Blocktabelle aus `hok dump`:

| Probe | Ergebnis |
|---|---|
| FILE44 `--manager 0 konto=-1000000 startliga=1` | Prüfsummen gültig. Geändert sind nur Kopf-ID 0xB4/B5, `0118`+2, Konto `965B` und die beiden Prüfsummenbytes. `hok dump`: Start-Liga 1, −1.000.000 DM |
| FILE18 (Modus 1) `startliga=2 --manager 0 konto=…` | dieselben Bytegruppen, sonst bytegleich |
| FILE44 `ligaplaetze=0:…` (BL-Plätze 9/10 getauscht) | angenommen. Nur 2 Byte in `5CCB` und die ID geändert, Dump zeigt die Liste, `hok import` läuft |
| FILE18 `ligaplaetze=2:` umgekehrt | angenommen. Nur 12 Byte `5CCB` und die ID geändert, `hok import` läuft |
| FILE44 BL-Plätze 11/12 bzw. 2.-Liga-Plätze 1/2 bzw. Oberliga 1/2 getauscht | abgewiesen (Aufstiegsrunde Gruppe 0 bzw. 1, `CFFC` 0,3,16,15 / 17,23,33,34) |
| FILE44 BL-Plätze 1/8 getauscht | abgewiesen (Play-offs `5D3B`) |
| FILE44 fremder Satz, doppelter Satz, 11 Werte, Liga 3 | abgewiesen |
| FILE44 `spieltag=10 ligaplaetze=0:…` | abgewiesen (kein Fixpunkt 0x50B45), d. h. `spieltag` im selben Aufruf zählt |
| `fixpunkt.py` FILE05/13/18/22/36/44 (`--n 40`) | 756/756 Folgen Modell = 0x50B45 aus den Bytes (PR: 396/396 mit kleinerem `--n`), alle gespeicherten Listen Fixpunkt |
| `zwangsabstieg.py` Fälle 0–11, `--check17` | FILE17: erste Paarungszeile gleich, Satz 23 → BL, Satz 9 → OL |
| `zwangsabstieg.py --hok FILE44 --add 3:0:… --add 16:1:…` | gleich der Erwartung in Sitzung 5 Schritt 5 (15 → OL, 3 → 2L, 16 → BL, 23 → OL) |

**Besonders geprüft:**
- **DGROUP 0x11A:** `disasm.py --xref --imm em.exe 0x110 0x11F` zeigt alle direkten und indizierten Zugriffe (`[0x11a]`,
  `[bx+0x118]`) nur in 0x28165, dazu 0x5AF50 (Datei 0x5B289). Die übrigen Treffer mit `0x118` sind Sichern/Laden (0x5B9DD,
  0x5C3E3: `push ds; mov ax,0x118`, Länge 4), Multiplikatoren (0x59084: `imul`) oder Ziele von `call`/`jmp`. Lesart bestätigt.
- **`5CCB` als Nachbildung über die Bytes:** `fixpunkt.py` lässt 0x50B45 im Emulator laufen (`ligatabelle.resort`). Das erfüllt §5
  Punkt 7. Setzung 0x319AC–0x319D4 (Platz i und 7 − i) gegen FILE44 `5D3B` = 1,6,7,11,9,10,5,8 nachgelesen; das passt zu den
  BL-Plätzen 1–8.
- **Fall 3 gegen das Remake:** Wegwerf-Test (nicht eingecheckt) über `InsertForcedRelegation`, `RelegationExchange` und
  `ResolveDoubleMoves`. Ausgabe `BL+ 13 2L- 11 2L+ 24,25 OL- 12,23`, gleich `zwangsabstieg.py` Fall 3.
- **Fall 10 gegen das Remake:** Doppeltausch (`ExchangeOberliga`: Managerverein bleibt) und 400.000 DM (siehe P3-1) passen zur
  Nachbildung.
- **Anleitung Sitzung 5 / Sitzung 7 Nr. 6 Teil 2** ausführbar. Satz 3 ist Platz 12 der BL, Satz 16 ist Erster der 2. Liga und
  Platz 2 der Gruppe 0 (`CD94` 15,16,0,3). Die Befehle für FILE84A/B/C und FILE92A laufen syntaktisch gleich auf FILE44/FILE18
  (oben). Modus 1: alle Schlüssel 0, jede Folge ist Fixpunkt.
- **Neues `[APPROX]`** (Regeln 3/4 als Vorsicht bei Altwerten in `CFFC`/`5D3B` nach dem 44. Spieltag) ist begründet und
  akzeptiert. Abgewiesen wird nur, nichts wird erfunden.
- **Keine Wirkung auf Spielkern/Remake-Laden:** `git diff --stat 9f53b08 19194bf` ändert nichts in Core oder UI. In
  `OriginalSaveGame.cs` kommen nur Konstanten und drei Lesehelfer dazu. Im Patcher sind nur die neuen Felder und der Text für
  „liga“ neu.

**Mutationen** (temporärer Worktree, `OriginalSavePatcherTests` mit Daten). Alle wurden rot:
- Spiele-Vergleich umgedreht: 1 rot
- Play-off-Prüfung aus: 2 rot
- Aufstiegsrunden-Prüfung aus: 2 rot
- `LastSortedMatchDay` 44 → 45: 3 rot
- Dauer-Prüfung `startliga` aus: 1 rot
- Fixpunkt-Prüfung aus: 3 rot
- Tore-Vergleich umgedreht: 2 rot

**`tools/pruefen.sh` (alle drei Läufe), Commit `19194bf`:**

| Lauf | bestanden | fehlgeschlagen | übersprungen |
|---|---:|---:|---:|
| Mit Originaldaten (`EM_REQUIRE_GAMEDATA=1`) | 4100 | 0 | 0 |
| Ohne Originaldaten (`EM_SKIP_GAMEDATA=1`) | 2825 | 0 | 678 |
| Pflichtlauf ohne Daten (scheitert wie gewollt) | 2826 | 1274 | 0 |

CI auf `19194bf`: build success.

**Erwartet offen (bestätigt, nicht prüfbar ohne Original):**
- Pflichtprobe des Nutzers in DOSBox (Merge erst danach)
- „Neuer“ am 14.04.
- Start-Liga im Modus „nur Weltkugel“
- Konto −1.000.000 DM übersteht die Buchungen bis zum 29.04.

**Annahmen (nicht geprüft):** Die Hinzufügen-Sperre des Reglers (Datei 0x286DA) und die Platzwahl bei „Neuer“ (Datei
0x29C3B–0x29CCC) habe ich nur gelesen, nicht nachgebildet. Beides deckt die Pflichtprobe ab.
