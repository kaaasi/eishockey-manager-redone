# Review PR #1208 – Plan Runde 30, Nachtrag 4 `windows-tests` (nur Codelesen, Doku)

Base `4442179`, Head `bce690542f2e4a19d89575062ee472f728f1737c`; nur `docs/arbeitspakete.md` (+23). Prüfer: Claude (Sonnet 5.5), frische Sitzung.

## 1. Merge-Empfehlung
**Ja.** Spur ist nach `zusammenarbeit.md` §2 übernahmefähig (Ziel, Dateien, Abnahme, Modell, Kurzaufruf, Bearbeiter), kein Widerspruch zu #1191.
P2-1/P2-2 als Hinweis an die Spur; P2-3 vor Start von `dosbox-d-reste` klären.

## 2. Befunde
- **P2-1 – Test statt Spiel korrigieren?** Plan: „bevorzugt den Test korrigieren (Kultur festlegen)“. #1191 verlangt zuerst zu prüfen, ob
  es ein Spielfehler ist (Ergebnis je Land verschieden = Fehler im Remake; mit `DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=1` grün, Ursache offen).
  Vorschlag: Ursache zuerst im Spielcode suchen; Test nur anpassen, wenn dieser nachweislich kulturfrei ist, sonst roter Test (AGENTS.md §2 Nr. 6).
- **P2-2 – Zählung.** Plan: „9 aus #1191 (Spracheinstellung)“; laut #1191 sind es 8 Kultur-Tests und 1 Zeilenendefall
  (`SaveGameTests.DamagedFile_IsRejected_RunningGameUnchanged`, `\r\n`), der eine andere Korrektur braucht. Abnahme besser: „alle 12 Tests aus Teil 1 grün“.
- **P2-3 – `dosbox-d-reste` fehlt im Plan.** Nur Erwähnung in der neuen Spur; Suche in `docs/` und Branches ohne Treffer → Dateigrenzen nicht prüfbar.
  Spur vor dem Start eintragen oder Erwähnung streichen.
- **P3-4 – Testpfade offen** („betroffene Testdateien“). Verdacht, kein Beleg: `tests/…Formats.Tests/SpielordnerTests.cs`, `…UI.Tests/SpielordnerMeldungTests.cs`;
  Grep dort zeigt keine Groß-/Kleinschreib-Annahme (ggf. in Hilfsmethoden). Pfade nach Teil 1 im PR festhalten.

## Dateigrenzen
- `statistik-tabelle` (`Screens/Statistics/`, `GameOptions.cs`, zugehörige UI-Tests): kein Überschnitt mit den Spielordner-/Persistenztests → unkritisch.
- `kommentare` ist in `main` (`tools/kommentarpruefung.py` vorhanden): kein Konflikt an `tools/pruefen.sh`; Änderung dort braucht drei Läufe (Abnahme nennt sie).
- Gemeinsame Dateien (AGENTS.md §2 Nr. 5) unberührt.

## 3. Ausgeführte Prüfungen
`gh api` PR #1208 (Dateien, Diff, Beschreibung), Issue #1191 gelesen, `grep` nach `dosbox-d-reste`, Dateicheck `tools/kommentarpruefung.py`, Grep in zwei Testdateien.
Nicht ausgeführt: Build, Tests, `tools/pruefen.sh` (entfällt, Doku). Keine `[APPROX]` betroffen.
