# Review PR #1082 – hok-patch-tabellen, Delta Weg C (`tausch`)

Reviewer: Claude Code (Opus 5.5), geplanter Lauf ohne Implementierungskontext. Base `9f53b08`, Head `ae4fdc8`; geprüft das Delta
`19194bf..ae4fdc8` (Vorgänger: `2026-11-29-hok-patch-tabellen.md`, PR #1089, Ja für `19194bf`). Checkout nachgewiesen:
`git rev-parse HEAD` = `ae4fdc8fe2c5…`, `git status --porcelain` leer, Merge-Base = `9f53b08`.

## 1. Merge-Empfehlung

**Ja für `ae4fdc8`** – unter der im PR selbst gesetzten Bedingung: Merge erst nach der Pflichtprobe des Nutzers in DOSBox
(Sitzung 5). Das Feld `tausch` bildet 0x36169(v, r, 0x80) bytegleich nach (594/594 Paare, Gegenprobe ≠), die Abweisungen
greifen, fünf Mutationen werden rot, kein Produktcode außerhalb von Patcher/`hok dump` berührt. Ein Befund P3 (Doku), kein P0–P2.

## 2. Befunde

**P3-1 (Doku, Zustand überzeichnet).**
[dosbox-aufnahme.md:258](https://github.com/kaaasi/eishockey-manager-redone/blob/ae4fdc8/docs/vorlagen/dosbox-aufnahme.md#L258):
„Das ist derselbe Zustand, den „Neuer“ mit Satz 3 erzeugt.“ Gleich ist nur die Wirkung von 0x36169 auf die Sätze. „Neuer“ mit
r = 3 setzt einen **neuen** Manager (Index 1, neuer Kader, Preise/Gehalt ab Datei 0x29DA4) auf Satz 3; Köln bliebe Manager 0
auf Satz 2. Weg C setzt **Manager 0 mit Kölns Kader und Verlauf** auf Satz 3, Satz 2 trägt danach Verein 3. Beleg: `hok dump`
des gepatchten Stands „Manager 0: … Verein 3 KÖLNER EC, Liga 0 Platz 12, Poolspieler 26“ (unten). Die Tabelle in
`hok-tabellen.md` („Weg C“, Spalte Risiko) sagt es richtig („bzw. den der Spielstart für Manager 0 erzeugen kann“; Abweichung
nur in Werten, die der 29. April nicht liest). Vorschlag: Satz 258 auf „gleiche Satzwirkung wie „Neuer“ mit Satz 3, aber für
Manager 0“ ändern. Für A667 ohne Folgen.

Sonst nichts. Geprüft und in Ordnung:

- **Tausch über die Bytes** ([OriginalSaveGamePatcher.cs:235](https://github.com/kaaasi/eishockey-manager-redone/blob/ae4fdc8/src/EishockeyManager.Formats/OriginalSaveGamePatcher.cs#L235)):
  selbst gelesen `disasm.py em.exe 0x36169 0x36300`: Pool-Schleife ab 1 bis `< 0xC8`, Feld `[es:bx+0x1d]`, Satzlänge 0x21
  (Datei 0x36173–0x361E2); Manager `m < [0x386]`, DGROUP 0x966F + 0x1AF · m (0x361E4–0x3624B); Titel nur bei `si & 0x7F`
  (0x3624D); `test si,0x80` → Namenspfad 0x36298 (Länge 0x16 …). Feldbereiche 0x00–0x16, 0x34, 0x3B–0x3C bestätigt durch
  `neuer.py --swap 2 3` (geänderte Bytes nur Vereinssatz an diesen Offsets, Pool +0x1D, Managerverein; Tabellensätze bleiben).
  Konstanten `ManagerClubField` 0x14 (= 0x966F − 0x965B) und `PoolClubField` 0x1D stimmen.
- **Abweisung:** v = r, > 35 (Bereich 0–35), andere Zeile von `5CCB`, Syntax; Liga nach Zeile der Platzliste, nicht nach
  Satzindex (Test `UsesLeagueRowOfPlaceList`). Die Einschränkung auf eine Liga ist strenger als 0x36169 selbst, aber begründet
  (Liga-Stufe 0x9746/Kopfbyte 0x10 bleiben stimmig) und dokumentiert.
- **Beobachtungen des Nutzers** (Kommentar 29.11.2026 13:43 in #1082) in
  [hok-tabellen.md:213](https://github.com/kaaasi/eishockey-manager-redone/blob/ae4fdc8/docs/analyse/hok-tabellen.md#L213)
  schlüssig erklärt: `neuer.py --verein 40 --verein 3` → neu gezogen bei Satz 0, 2, 8 (Satz 0 = Platz 11 über die Nullen in
  Zeile 1, 32 geprüfte Einträge), 9 angenommene Sätze inkl. Platz 1; auch gewählter Satz 3 wird gezogen. „Nie Platz 12“ ehrlich
  als unwahrscheinlich (≈ 9,5 %), nicht als erklärt eingeordnet.
- **Anleitung Sitzung 5** ausführbar: Schritt 1 und die Probe aus Schritt 3 laufen auf FILE44 wie beschrieben; `neuer.py --liga 1
  --verein 16` → „behalten (kein Wurf) → 2L Platz 1“ (Schritt 2).
- **P3-1 aus #1089 behoben:** `hok-tabellen.md` Fall 10 und `dosbox-aufnahme.md` Sitzung 7 nennen `SeasonFlow.cs`
  (`OberligaKeptMoney`), offen nur die Pfeile.
- **Keine Wirkung auf Spielkern oder Remake-Laden:** Delta in `src/` nur `OriginalSaveGamePatcher.cs` (neues Feld),
  zwei Konstanten in `OriginalSaveGame.cs`, Ausgabe in `HokDump.cs`; `ApplySwap` nur aus `Patch` erreichbar
  (`grep -rn "OriginalSavePatcher\|ManagerClubField\|PoolClubField" src`: sonst nur `OriginalSaveWriter.cs` für `Encode`,
  unverändert). `src/EishockeyManager.Core` unverändert.

## 3. Ausgeführte Prüfungen

Gegenbeispiele (`S=~/referenz/original/spielstaende`, `emtool` = `src/EishockeyManager.Tools/bin/Release/net10.0/emtool`):

| Probe | Ergebnis |
|---|---|
| alle Paare derselben Liga in FILE44, FILE09, FILE75: `emtool hok patch F g tausch=v:r`, dann `neuer.py --hok F --swap v r --vergleich g` | **594/594** ohne Abweichung, 0 Änderungen außerhalb der geladenen Blöcke |
| Gegenprobe `neuer.py --hok FILE44 --swap 2 3 --vergleich FILE44.HOK` (ungepatcht) | 87 Abweichungen ab Datei 0x00E9B |
| `emtool hok patch FILE44.HOK F84A --manager 0 konto=-1000000 tausch=2:3 startliga=1`; `hok dump` | beide Prüfsummen gültig, Start-Liga 1, Manager 0 Verein 3 KÖLNER EC, Liga 0 Platz 12, Poolspieler 26, −1.000.000 DM |
| Rücktausch `tausch=3:2` auf F84A, Klartext gegen FILE44 | 9 Byte verschieden: ID 0xB4–0xB5, Start-Liga 0xE4, Konto 0x1016–0x1019, Prüfsummen |
| `zwangsabstieg.py --hok F84A --add 16:1:-3000000` | Status 0x04 bei beiden; 3 → Satz 15 (2L), 15 → OL, 16 → BL (Fall 3) |

Mutationen in temporärer Kopie (`dotnet test tests/EishockeyManager.Formats.Tests --filter Tausch`, 11 Tests; jede rot):
Pool ab 0 statt 1; Feld 0x34 entfernt; Ligaprüfung entfernt (3 rot); Managerschleife `m < 4`; v = r-Prüfung entfernt.

`tools/pruefen.sh` (alle drei Läufe, Commit `ae4fdc8`, SDK 10.0.402, Ergebnis bestanden):

| Lauf | bestanden | fehlgeschlagen | übersprungen |
|---|---:|---:|---:|
| Mit Originaldaten (`EM_REQUIRE_GAMEDATA=1`) | 4111 | 0 | 0 |
| Ohne Originaldaten (`EM_SKIP_GAMEDATA=1`) | 2835 | 0 | 679 |
| Pflichtlauf ohne Daten (scheitert wie gewollt) | 2836 | 1275 | 0 |

**Erwartet offen (bestätigt):** Pflichtprobe des Nutzers in DOSBox (Sitzung 5, Merge erst danach); Weg in 0x28165 vor Datei
0x29C3B nicht nachgebildet (`hok-tabellen.md` Punkt 3 nennt es).

**Akzeptiert:** keine neuen `[APPROX]` im Delta; `ApplySwap` als `[ORIGINAL]` mit Fundstellen, durch Vollvergleich belegt.
**Annahmen:** Der Vollvergleich lädt nur die Blöcke `far:9657`, `far:8253`, `965B`, `8257`, `0386`, `D0E6` in den Emulator;
dass 0x36169 mit Schalter 0x80 nichts anderes liest, folgt aus dem gelesenen Code bis 0x36300 und dem Sprung 0x364AE, die
Strecke 0x36300–0x363F6 habe ich nicht selbst gelesen.
