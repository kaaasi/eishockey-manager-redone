# Review: PR #1267 – Drittel-DM (Spur `drittel-dm`, Erstreview)

Geprüfter Stand: Base `e2488293df789199f691effe63cdd71afa74f29c` · Head `792343685f7a8d075e3c6f2f9865bd134f0534aa`
(vollständige SHA per REST geprüft, `git rev-parse HEAD` = Head, `git status --porcelain` leer). Reviewer: Claude Code (geplanter
Lauf, eigene Sitzung ohne Implementierungskontext). `main` steht noch auf der Base – kein Rebase nötig.

## 1. Merge-Empfehlung

**Ja, für genau diesen Head.** Alle drei Läufe von `tools/pruefen.sh` grün; die Gegenbeispiele #1240 (A706 = 745.479 DM) und
EXPORT84 (−1.554.918 DM) sind grün und werden mit beiden Rückschaltungen (getrennt geteilter Tageszins, DM-Rundung des
Unterhalts) rot. Die Stichproben in em.exe (Tageszins, Eintritt, Anzeige) bestätigen die Formeln. Gesicherte Felder sind die
`…Thirds`-Felder, die DM-Sichten haben kein Hintergrundfeld (SaveGame liest Felder) – Sichern/Laden ist verlustfrei, auch über
vier Saisonwechsel geprüft. Keine Zugstellen geändert. Befunde nur P3 (Testabdeckung, Kommentar).

Erwartet offen, bestätigt: C313 Fernseh-Angebote Platz 5–9 (Rückschaltprobe R3 unten: genau FILE09, FILE29–31, z. B.
`C313+0xFA: Original 0x46, Export 0x00`) an `hok-felder`; Kastenanzeige „/M.“ der Bank-/Mitmanagerkästen
(`FinanceScreen.cs` 630/644) rundet in DM, nicht belegt; Schema 67 – `paket/zufall-kern` (#1266, Head `823e5e9`) setzt ebenfalls
`SchemaVersion = 67` und muss nach diesem Merge auf 68 rebasen.

## 2. Befunde

**P3-1 – Drittel-Rest des Gehalts in der HOK-Rundreise ungeschützt.** Kein Original-Stand (FILE01–FILE84A, 55 Stände) enthält
ein Managerkader-Gehalt mit Drittel-Rest (Probe: Import aller Stände, `MonthlySalaryThirds % 3 != 0` → überall 0; Konto-Reste
dagegen in 17 Ständen). Die verengte Regel `5DC3 +0x28–0x2F`
([OriginalExportRoundTripTests.cs#L164](https://github.com/kaaasi/eishockey-manager-redone/blob/792343685f7a8d075e3c6f2f9865bd134f0534aa/tests/EishockeyManager.Core.Tests/OriginalExportRoundTripTests.cs#L164))
ist damit richtig, schützt aber nichts: Mutation Import
[OriginalImport.cs#L688](https://github.com/kaaasi/eishockey-manager-redone/blob/792343685f7a8d075e3c6f2f9865bd134f0534aa/src/EishockeyManager.Core/OriginalImport.cs#L688)
`… / 3 * 3` → `OriginalStand_ExportMatchesOriginal_ExceptAllowedFields` 55/55 grün; Mutation Export
[OriginalExport.Squads.cs#L254](https://github.com/kaaasi/eishockey-manager-redone/blob/792343685f7a8d075e3c6f2f9865bd134f0534aa/src/EishockeyManager.Core/OriginalExport.Squads.cs#L254)
`MonthlySalaryThirds / 3 * 3` → `OriginalExportRoundTripTests|OriginalExportTests|HokRundreise` 100/100 grün (die zweite
Rundreise ist bei symmetrischem Verlust idempotent). Die gefüllte Forderung erzeugt solche Gehälter im Spiel
(`DrittelVerhandlungTests`: 64.627 Drittel). Vorschlag (Folgepaket, kein Merge-Hindernis): synthetischer Test Remake →
HOK → Remake mit Gehalt/Prämie ≢ 0 (mod 3), der `MonthlySalaryThirds` vor und nach vergleicht.

**P3-2 – veralteter `[APPROX]`-Text.**
[Player.Contract.cs#L444](https://github.com/kaaasi/eishockey-manager-redone/blob/792343685f7a8d075e3c6f2f9865bd134f0534aa/src/EishockeyManager.Core/Player.Contract.cs#L444)
`InsuranceOffer`: „[APPROX] Ganze DM (Datenmodell des Remakes, abgerundet …)“. Das Datenmodell führt jetzt Drittel; nach
`docs/analyse/drittel-dm.md` ist Wert/2 ein Vielfaches von 3 Drittel, abgerundet wird nichts. Offen bleibt nur „mindestens
1 DM“. Text anpassen (Kommentar, kein Verhalten).

Geprüft ohne Befund:
- **Drittel an allen Rechenstellen / `Book`:** `Book` = `BookThirds(· 3)`, `FinanceBook` führt Drittel; im Spielkern kein
  `Money +=/-=` mehr (Suche `\.Money\s*(\+=|-=)` in `src/` leer; übrig nur Zuweisungen `OberligaKeptMoney` und Tool-Abläufe,
  beide ganze DM). Lesende DM-Vergleiche (`offer > Money`, Zwangsabstieg `Money * 3 < −2.000.000`) sind für die vorkommenden
  Werte gleichwertig zum Drittel-Vergleich des Originals (0x55F22: `cmp` gegen 0xFFE17B80).
- **Tageszins 0x3ED4F–0x3EE6B:** je Darlehenseintrag `(e · k) / 100` (k = 2, Bank 1) abgeschnitten, Kreditzinsen 0x57768 →
  0x57C64 je Eintrag `e · 25 / 1000` bzw. Bank `· 4 / 100`, alles in `[bp-4]` summiert und einmal geteilt – wie
  `AccrueDailyInterest`. Der getrennte Anteil „Manager-Kredite“ (`[APPROX]`, Z. 169) verschiebt nur zwischen Kategorien, die
  Summe bleibt `InterestAccrualThirds`.
- **Eintritt 0x3F7DE–0x3F824:** `z · p · [0x79D] / [0x7A1]` auf 965B+0x18F; **Anzeige** 0x99F:0x02D8: `x · [0x7A1] / [0x79D]` mit
  0x0:0x047C (vorzeichenbehaftet) – C#-Division gegen null passt.
- **Verhandlung:** „gefüllt“ nur bei `demandFilled && years != 0 && d / 3 == salary`; die angezeigte Forderung
  (`DemandAfterYears` mit `p.MonthlySalary · 3`) und die Feldforderung (mit `MonthlySalaryThirds`) ergeben über
  `max(s, current)` dieselbe DM-Zahl, der Vergleich trifft also immer. Kauf (`purchase.Salary · 3`) in Anzeige und Feld gleich.
- **Fremde Dateien:** keine Änderung an Zufallszügen (Diff ohne `Random`/`Next(`); neuer Zug nur bei getippter, nicht
  gefüllter Forderung nach dem Saisonende (0x49A3B, dokumentiert). Regel 2.8: Kommentarprüfung in `tools/pruefen.sh` grün.

## 3. Ausgeführte Prüfungen

`tools/pruefen.sh` (alle drei Läufe, Release, Warnungen = Fehler, Kommentarprüfung grün), Commit `7923436`, SDK 10.0.402:

| Lauf | bestanden | fehlgeschlagen | übersprungen |
|---|---:|---:|---:|
| Mit Originaldaten (`EM_REQUIRE_GAMEDATA=1`) | 4460 | 0 | 0 |
| Ohne Originaldaten (`EM_SKIP_GAMEDATA=1`) | 2992 | 0 | 772 |
| Pflichtlauf ohne Daten (scheitert wie gewollt) | 2993 | 1467 | 0 |

Gegenproben in temporärer Kopie (je `dotnet test tests/EishockeyManager.Core.Tests --filter …`, `EM_REQUIRE_GAMEDATA=1`):

| Probe | Mutation | Ergebnis |
|---|---|---|
| Ohne Mutation | – | A706 2.236.439 Drittel = 745.479 DM, EXPORT84 −1.554.918 grün |
| M1 Tageszins getrennt geteilt | `(r − d)/days + (bank + overdraft)/days` | rot: A706 2.236.423 (745.474), Zinsen 8.984 statt 9.000, 299 statt 300 |
| M2 DM-Rundung Unterhalt | `−3 · ((Grund + Unterhalt) / 3)` | rot: A706 2.236.441 (745.480), EXPORT84/FILE84 −1.554.917 |
| R1/R2 entfernte Regeln zurück | Konto `965B +0x18F` (Sätze 0–3, 5) und `C15B +0–3` wieder in `Allowed` | rot: „Regeln ohne Treffer: 965B +0x18F–0x192; C15B +0x0–0x3“ |
| R3 neue C313-Regel entfernt | Regel „hinter der Partnerliste“ gestrichen | rot genau FILE09, FILE29, FILE30, FILE31 (C313+0xFA, Export 0) |
| R4 Import Gehalt `/ 3 * 3` | `OriginalImport.cs` 688 | grün 55/55 → P3-1 |
| E1 Export Gehalt `/ 3 * 3` | `OriginalExport.Squads.cs` 254 | grün 100/100 → P3-1 |
| N1 gefüllte Forderung abgerundet | `? d / 3 * 3` | rot: `DrittelVerhandlungTests` (64.626 statt 64.627), `CompetitionWiringTests` (48.744 statt 48.745) |
| N2 Vergleich in DM | `salaryThirds / 3 >= currentSalaryThirds / 3` | rot: `DrittelVerhandlungTests` (kein Zug 0x49A3B) |

Mehrsaisonprobe (temporärer Test, nicht eingecheckt): neues Spiel Verein 4, Seed 7, Originaldaten, vier Saisonwechsel, passiv
und aktiv (Sparbuch 12.345 DM, Aktien kaufen/verkaufen); alle 37 Schritte Sichern → Laden: `MoneyThirds`, Finanzbuch in Drittel
und Speicherbytes gleich, Fortsetzung nach dem Laden deterministisch. Konto in Drittel je Saisonende – passiv:
−1.331.470 / −19.580.219 / −83.700.892 / 1.200.000 (Oberliga-Regel 400.000 DM); aktiv: −1.371.415 / −19.690.741 / −84.023.834 /
1.200.000; Schritte mit Drittel-Rest 146 bzw. 127 (Reste werden also wirklich geführt). Grün.

em.exe (`ndisasm -b16`): 0x3ED4F–0x3EE37, 0x57768–0x57849, 0x57C64–0x57CFA, 0x3F7DE–0x3F824, 0x99F:0x02D8 (Datei 0xBAC8),
0x55F22.

**Akzeptierte `[APPROX]`:** Anteil „Manager-Kredite“ im Finanzbuch mit eigener Teilung (nur Aufteilung, Summe exakt);
`InsuranceOffer` mindestens 1 DM (unverändert). **Annahmen (nicht selbst belegt):** „exakt in DM“ für Start-/Pool-/Kauf-/
Talent-/Leihgehalt, Prämien, Freundschaftsspiele, Kurse (Vielfache von 3 Drittel laut Analysedokument) – nur stichprobenhaft
über die grünen Original-Rundreisen gestützt.
