# Erstreview PR #1158 – Spur `abgleich-dosbox-22c` (Runde 29, R29-E3 = C)

Reviewer: Claude Opus 5.5 (geplanter Lauf, eigene Sitzung ohne Implementierungskontext). Base `d55158c`, Head `76b3ef6`
(`git rev-parse HEAD` = `76b3ef629a8f…`, `git status --porcelain` leer). Originaldaten und Spielstände aus
`kaaasi/eishockey-manager-referenz` (HEAD `fbe6a34`, Merge #47).

## 1. Merge-Empfehlung

**Ja** für Head `76b3ef6`. N1 und N2 sind am Original belegt (Spielstände und Ablauf 0x5ACA0 selbst gelesen) und durch Tests
abgesichert, die bei Rückmutation rot werden. Die Klassen je ID sind begründet. Alle drei Läufe von `tools/pruefen.sh` sind grün,
die CI auf dem Head auch. Offen bleiben nur zwei P3: die Begründung eines angepassten fremden Tests stimmt nicht, und eine
Teilregel von N1 sichern nur Abdrücke.

## 2. Befunde

**P3-1 – `MarketPoolTests`: die angepasste Probe bleibt wirkungslos, die Begründung im PR stimmt nicht.**
[MarketPoolTests.cs:369–371](https://github.com/kaaasi/eishockey-manager-redone/blob/76b3ef6/tests/EishockeyManager.Core.Tests/Transfer/MarketPoolTests.cs#L369-L371).
PR und Bericht sagen, die Menge `renamed` wäre mit dem alten Kriterium leer; das neue Kriterium (`Talent == 0`) stelle die Probe
wieder her. Probe: In einer temporären Kopie wurde vor `renamedClashes` die Zeile
`Assert.True(change < 3 || renamed.Count > 0, …)` eingefügt, danach lief
`EM_REQUIRE_GAMEDATA=1 dotnet test tests/EishockeyManager.Core.Tests -c Release --filter "FullyQualifiedName~OriginalDatabase_FourChanges_NamesUniqueAndIdsDistinct"`.
Ergebnis auf Head und auf Base `d55158c`: rot mit `renamed 0` nach 4 Saisonwechseln. Die Menge war also schon vorher leer
(vorbestehend), und die Anpassung ändert daran nichts. Die Zusicherung `renamedClashes.Count == 0` gilt dadurch immer.
Folge: keine Fehlfunktion, aber ein falscher Wirksamkeitsnachweis nach R15-E2 = C. Vorschlag: In der Begründung „Probe war schon
leer“ schreiben, oder `renamed` richtig erkennen und `Assert.NotEmpty(renamed)` ergänzen. Die Ursache (Kriterium oder
Reihenfolge) ist nicht untersucht.

**P3-2 – N1: Talent 0 bei Plätzen ohne neuen Namen sichern nur Abdrücke.**
[Transfer.Pool.cs:727](https://github.com/kaaasi/eishockey-manager-redone/blob/76b3ef6/src/EishockeyManager.Core/Transfer.Pool.cs#L727).
Mutation M2: `Talent = 0` nur nach `Rename(game, slot, name)` bzw. `Exchange` statt für jeden bearbeiteten Platz. Mit dem Filter
`AbgleichDosbox22c|MarketPoolTests|RngTwinProbe|SpielberechnungAnschluss|GameModeTests` werden nur 3 interne Abdrücke rot
(`RngTwinProbeTests` 2×, `GameModeTests.Mode4_ReferenceValues_Unchanged`). Alle `AbgleichDosbox22cTests` bleiben grün, auch die
Mehrsaisonprobe. Das Verhalten selbst stimmt (siehe Punkt 2 unten). Vorschlag: ein Test mit einem freien Platz, dessen Spieler
`Games > 0` hat (A217), oder ohne freien Namen; nach dem Umbenennen muss das Talent 0 sein. Mitnehmen in `pruefung-karte` oder
in einen ohnehin laufenden Fixlauf.

**Gegenbeispiele erneut ausgeführt**

- `python3 -I tools/reverse-engineering/abgleich/r22s2_kader.py` und `r22s2_pool.py --rule` liefern dieselben Zahlen wie der
  Bericht:
  - FILE77 Satz 0: 21 Plätze belegt, Platz 29 nur `+0A=1`; FILE78: LOTH auf Platz 21, Gehalt 8.174 DM.
  - Pool 22/28/5/144; Talent 0 bei 142 umbenannten plus 2 gleichnamigen freien Plätzen.
  - In allen 7 Paaren haben alle umbenannten Plätze Talent 0; Datenbank Byte 18 = 0 bei 1.321 Spielern.
- **N1, eigene Probe:** Skript über alle Paare mit Besitzer 6 vor oder nach dem Wechsel. FILE22/44/77/92: alle freien Plätze
  Talent 0.
  - Ausnahme FILE84 → 85 Platz 12: Verein 16 = Managerverein (Vereinssatz `+0x16` ≠ 0). Er wird übersprungen, in em.exe wie im
    Remake (`IsManaged`).
  - Ausnahme FILE16A → 17, 5 Plätze: FILE16A liegt auf Tag 148 (nicht am Saisonende), und der Manager wechselt den Verein
    (23 → 0). Damit ist das kein sauberes Wechselpaar, kein Gegenbeleg.
- **N1, Ablauf em.exe** (`disasm.py gamedata/em.exe 0x5ACA0 0x5AF40`):
  - Übersprungen werden nur Plätze mit `+0x1A` ≠ 6 und Plätze, deren Verein einen Manager hat (`+0x1D` ≠ 0xFF, Vereinssatz
    `+0x16` ≠ 0; Datei 0x5AD22–0x5AD6E).
  - Alle übrigen Plätze ziehen so lange neu, bis ein Name angenommen wird (Datei 0x5AED3 → 0x5AD71). Danach kopiert em.exe immer
    0x14 Byte (0x5AED6–0x5AEFC).
  - Das Remake setzt genau diese Menge auf Talent 0. Das beantwortet Prüfpunkt (2), siehe unten.
- **N2:** Eigene Suche über alle 97 Spielstände nach Kaderplätzen mit Poolindex 0, aber mit Inhalt:
  - In den Managersätzen gibt es Platz 29 nur in FILE77/78.
  - Weitere Treffer stehen nur in Satz 1 von FILE36–46 und FILE84A (`+0x03`/`+0x22`), ohne Manager (FILE44: nur Verein 2 hat
    einen Manager).
  - Der neue Filter `+0x0F ≠ 0` ändert dort nichts Spielwirksames.
- **Rückmutation** (Zeile `Talent = 0` entfernt, Import wie auf Base mit 30 Plätzen und ohne Filter): 7 rot, nämlich
  `N1_NewGame…`, `N1_SeasonChange…`, `N2_Import…`, `A629…`, `MultiSeason…` (beide Fälle) und
  `PlayoffSemifinalTests.Import_CarriesPerCompetition_AllStands`.

**Prüfpunkte der Anfrage**

1. **Klassen.**
   - A629 → X: belegt (Kaderdump FILE78 Platz 21, Test grün; Marker jetzt `[ORIGINAL]`).
   - A128/A131/A132/A630 → E statt V ist gerechtfertigt. Computervereine haben im Original keine Kaderplätze. Die Werte der
     Remake-Talente erreichen Pool und Manager nicht:
     - `Exchange` tauscht Talent, Alter und Stärken mit, der Poolplatz behält seine Werte.
     - Vertragslose aus Computerkadern gehen nur an Computerkader (`Sign`) und kommen nicht auf die Liste (R204).
     - Das ist eine Stichprobe durch Codelesen, kein vollständiger Pfadnachweis.
   - Die einzige belegte Abweichung im Pool (N1) ist umgesetzt, wie R29-E3 = C verlangt.
   - A706 bleibt D: der Fall ist in der Aufnahme nicht eingetreten (Augsburg 27 + 1).
   - A450/A472: Bestätigung per Video. Ich habe die Videos nicht angesehen; die Klasse war schon vorher X.
2. **N1 bei Plätzen, die das Remake nicht umbenennt:** Darin liegt keine Abweichung beim Talent. em.exe benennt jeden bearbeiteten
   Platz um, Talent 0; das Remake setzt dieselbe Menge auf 0. Abweichend bleibt nur der Name: Spieler mit Laufbahn behält ihn, ohne
   freien Namen bleibt der Platz. Das sind die bestehenden E-Einträge A217 und A861 (Entscheidung Nutzer 01.11.2026), keine neue
   V-Abweichung vor v1.0. Testlücke: P3-2.
3. **Fremde Tests (R15-E2 = C / R21-D2 = A):** Jeder Test hat eine Begründung mit Fundstelle und eine Rückschaltprobe.
   - `PlayoffSemifinalTests.OccupiedSlots` ist inhaltlich richtig (wie N2) und wird bei Rückmutation rot.
   - Die drei Abdrücke sind als „kein Originalsollwert“ gekennzeichnet und reagieren auf M2.
   - `MarketPoolTests`: P3-1.
4. **Mehrsaisonprobe:** `MultiSeason_FourChanges_PoolTalentAndSquadSlots` (passiv und aktiv) macht 4 Wechsel ab FILE77, jeweils
   mit Export und Reimport (Kadernamen gleich) und Abbruchzähler (`day < 3000`). Grün; bei Rückmutation rot.

**Erwartet offen (bestätigt):**
- A706 (D, Fall nicht eingetreten).
- Pool `+0x13` (Ausländerkennung): kein Schreiber im Export (`grep` in `OriginalExport*.cs` nur Kaderplatz `+0x13` = Belastung),
  Lesart im Original unbelegt.
- #1120, #1121, #1130, #1149, #1150: offen, Labels `befund`/P2 bzw. P3 (`pruefung-karte`).

## 3. Ausgeführte Prüfungen

- SDK 10.0.402 (`tools/claude/setup-workspace.sh`), `tools/pruefen.sh` (alle drei Läufe) auf `76b3ef6`:

| Lauf | bestanden | fehlgeschlagen | übersprungen |
|---|---:|---:|---:|
| Mit Originaldaten (`EM_REQUIRE_GAMEDATA=1`) | 4271 | 0 | 0 |
| Ohne Originaldaten (`EM_SKIP_GAMEDATA=1`) | 2927 | 0 | 718 |
| Pflichtlauf ohne Daten (scheitert wie gewollt) | 2928 | 1343 | 0 |

- CI auf `76b3ef6`: `build` success.
- Skripte `r22s2_kader.py` und `r22s2_pool.py --rule`, eigene Proben (Pool über 7 Paare, Managervereine aus Vereinssatz `+0x16`,
  Kaderplätze mit Poolindex 0 über 97 Spielstände) und `disasm.py` 0x5ACA0–0x5AF40. Ausgaben nur im Scratch, nicht im Repo.
- Mutationen in einer temporären Kopie: Rückmutation N1+N2 (7 rot), M2 (3 Abdrücke rot), Wirksamkeitsprobe `renamed` (P3-1).
- **Akzeptierte `[APPROX]`:** keine neuen. Bestehend und unverändert: `Exchange` tauscht die Werte, `Rename` behält Spieler mit
  Laufbahn (A217). **Annahmen** ohne eigenen Beleg: Videos A450/A472 nicht angesehen; E-Begründung „ohne Wirkung“ nur per
  Codestichprobe.
