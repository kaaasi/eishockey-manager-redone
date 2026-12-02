# Review PR #1165 (Spur `pruefung-karte`, Runde 29)

Geprüft: Base `1cba2f7`, Head `2ff99a66719449d83c2f5ff3850b3d7829e8a03b` (`git rev-parse HEAD` = Head, `git status --porcelain` leer).
Reviewer: Claude Code (Sonnet 5.5, frische Sitzung, geplanter Lauf), SDK 10.0.402, Originaldaten aus dem Referenz-Repo.

## 1. Merge-Empfehlung

**Ja** für Head `2ff99a6`. Alle Gegenbeispiele und die drei „Besonders prüfen“-Punkte sind belegt, `--schnell` ist grün (4275/0/0).
Kein Befund P0–P2; ein P3 (Doku). Offen wie erwartet: A1050 (D) und die Kopfzeile Runde 29 (beides Leitstelle/Nutzer).

## 2. Befunde

**P3-1 – `abschluss-checkliste.md` Zeile 2 nennt noch „Klasse D = 8“.**
[Zeile 13](https://github.com/kaaasi/eishockey-manager-redone/blob/2ff99a66719449d83c2f5ff3850b3d7829e8a03b/docs/analyse/abschluss-checkliste.md?plain=1#L13)
zählt A128, A131, A132, A629, A630 als D; der Nachtrag (Zeile 74) und die CSV sagen D = 4 (A095, A625, A706, A1050).
Beleg: `python3 -I -c` über `restliste-v1-klassen.csv` → `D = ['A095','A625','A706','A1050']`. Folge: nur ein veralteter Stand
der Ursprungstabelle (Kopf der Datei sagt, sie gelte für den `main`-Stand), keine Verhaltenswirkung. Beim nächsten Berühren
der Datei Zeile 2 mit „(Stand Runde 28; jetzt D = 4, siehe Nachtrag)“ ergänzen.

Keine weiteren Befunde. Belege der Prüfpunkte:

## 3. Gegenbeispiele und Prüfpunkte

| Punkt | Ergebnis | Beleg |
|---|---|---|
| #1120 A613, A667, A707, A713 → `[ORIGINAL]` mit Fundstelle | ok | Diff der vier Dateien; Fundstellen existieren: `abgleich-a667.md` (EC KASSEL → Oberliga, KÖLNER EC bleibt, `file85_01`), `abgleich-dosbox-22b.md` (A707, Tabelle Z. 27), `abgleich-dosbox-22.md`, `a707_grundstaerken.py`, `a713_poolgruppen.py`, Tests `ReDRestePoolTests.A713_*` |
| #1121 F068/F076 | ok | CSV: beide X mit Fundstellen (`LivePages.cs`, `LivePenaltyScreen.cs`); A1000 bleibt K nur für die Komfort-Taste |
| #1121 Abgleichsskript | ok | `funktionskarte.py gamedata/em.exe --csv` → `funktionskarte-abgleich.py`: 55 / 39 / 15, **Befunde 0**; Mutation (F068 zurück auf „fehlt im Remake“, in Scratch-Kopie) → „Befund: F068 … Klassenliste sagt ‚fehlt im Remake‘“ |
| #1130 Teil 1 A449 / A292 | ok | A449 E mit R26-D2 = A, Leertaste umgesetzt; A292 X, Marker in `WorldCupKnockoutScreen.cs` `[ORIGINAL]` (`MatchEngine.LivePages`, `LivePageScreens`); beide Texte in `abweichungen-v1-stand-r29.md` |
| #1149 | ok | `LinuxSysfsFact` setzt `Skip` ohne Linux/`/sys/kernel`; im Lauf Übersprungen = 0, also wird der Test unter Linux ausgeführt |
| #1163 / #1164 | ok | Mutation: `Transfer.Pool.cs:729` (`slot.Player.Talent = 0`) auskommentiert → `N1_SeasonChange_FreeSlotsWithoutNewName_HaveTalentZero` rot (6/6, Actual 5). Test hat `kept.Count > 100` und `stayed.Count > 0` als Machbarkeitsprüfung, keine Endlosschleife |
| Generatorlauf `markerliste.py` | ok | in Scratch-Kopie des Heads `--write`: kein Diff in `docs/`; Tabelle V 0, D 4, E 280, K 199, X 0, unklassifiziert 0; `--abweichungen` gleich `abweichungen-v1-stand-r29.md` (Abweichung nur stderr-Zeilen) |

**(1) A198 / N1 / N2 / A629.** A198 steht in der CSV als X („Keine … E1 = C“), kommt in der Abweichungsliste r29 nicht mehr vor
(`grep A198` leer). A629 X mit Beleg FILE77 → FILE78 und Test `A629_…LikeFile78`, deckungsgleich mit dem Review `2026-12-02-abgleich-dosbox-22c.md`
(A629 → X; A128/A131/A132/A630 → E; A706 bleibt D). N1 ist als Test umgesetzt (A128/A131/A132/A630 nennen N1 im Beleg), N2 hat
keine eigene ID und ist im Review als Test (`N2_Import…`) erledigt; es entsteht keine V-Zeile, wie dort gefordert.

**(2) `SeasonEndScreen.cs` Koordinaten.** Messung im Originalbild `file85_01.png` (320×240, Palette) per numpy:
Farbe 30 Zeilen 44–63 → x 10–304, y 47–61, 926 Pixel; Farbe 30 Zeilen 130–145 → x 22–286, y 137–144, 545; Farbe 7 Zeilen 4–27 →
x 107–210, y 9–24, 579. Genau die Sollwerte des neuen Tests. Rückschaltprobe: alter `SeasonEndScreen.cs` (Base) in die Arbeitskopie →
`Headings_PositionsMatchDosBoxPicture` 3/3 rot; Head grün. Grenze: Der Test vergleicht Umrandung und Pixelzahl je Farbband,
kein Pixel-für-Pixel-Bild; Ligaköpfe-Mitten 53/159/265 sind damit nur über die Umrandung (22/286) gestützt, das genügt für ±1 Pixel.

**(3) `tests/**/Support/`:** nicht geändert (Diff-Liste: nur vier Testdateien, davon keine unter `Support/`); `LinuxSysfsFactAttribute`
liegt in der Testklasse. Dreifachlauf daher nicht nötig, `--schnell` genügt.

## 4. Ausgeführte Prüfungen

`git diff --stat 1cba2f7 2ff99a6` (17 Dateien; Kernänderungen: Kommentare in 5 `src`-Dateien, `SeasonEndScreen.cs` Koordinaten, Tests, Doku/CSV).
Koordinaten sind die einzige Verhaltensänderung in `src`; Kommentare ändern nichts (Marker-Wechsel ohne Codeänderung).

| Lauf | bestanden | fehlgeschlagen | übersprungen |
|---|---:|---:|---:|
| `tools/pruefen.sh --schnell` (Originaldaten, `EM_REQUIRE_GAMEDATA=1`; Warnungen = Fehler) | 4275 | 0 | 0 |

Mutationen: siehe oben (SeasonEnd 3/3 rot, N1 rot, Abgleichsskript F068 rot). Den Lauf ohne Daten übernimmt die CI (nicht lokal geprüft).
Mehrsaisonprobe: entfällt (keine Regeländerung), nicht nachgeprüft. `git status --porcelain` nach den Mutationen leer.

**Akzeptierte `[APPROX]`:** keine neuen; entfernt wurden die vier X-Marker (A613, A667, A707, A713) und der veraltete A292-Marker, jeweils mit
Beleg im Repo.

**Annahmen / nicht geprüft:** A1050 (D) nicht gegen das Original geprüft (Entscheidung Leitstelle/Nutzer, erwartet offen); Kopfzeile Runde 29 in
`docs/arbeitspakete.md` Z. 14 nennt noch `abweichungen-v1-stand-r28.md` (bestätigt, Leitstelle). Fremde Videos nicht angesehen.
