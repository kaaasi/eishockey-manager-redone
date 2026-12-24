# Umbauwerkzeug – ein Modul aus `GameState` herauslösen

Macht aus den `GameState`-Teilen eines Modulordners in `src/EishockeyManager.Core` eine eigene Klasse (`docs/analyse/p5-module.md`, F1 A):
Klassenköpfe, Zugriffe in beide Richtungen in allen Projekten, Kommentarverweise (`cref`), Sichtbarkeit (`private` → `internal`, wo jetzt
eine andere Klasse zugreift) und der Eintrag in `Ablauf/GameModule.cs`. Braucht nur das .NET-SDK (benutzt dessen Compiler, keine Pakete).

```bash
source ~/claude-tools/env.sh
dotnet build tools/umbau-modul/werkzeug -c Release
W=tools/umbau-modul/werkzeug/bin/Release/net10.0/umbau-modul
$W Finanzen .                # nur Zahlen und Meldungen
$W Finanzen . --schreiben    # schreibt die Änderungen
```

Module, Klassen- und Eigenschaftsnamen stehen in `werkzeug/Program.cs`. Umgezogen wird, was in `GameState`-Teilen des Ordners steht;
ein Feld, das ins Modul gehört, muss vorher in einer Datei dieses Ordners liegen. Ein Modul läuft einmal; Mitglieder in eine bestehende
Modulklasse umziehen kann das Werkzeug noch nicht (Spur `p5-original`). Dauer rund eine Minute.

| Rückgabe | Bedeutung |
|---:|---|
| 0 | Ergebnis übersetzt ohne Fehler (im Speicher geprüft), Meldungen von Hand abarbeiten |
| 2 | Abbruch, **nichts geschrieben** |
| 3 | wie 0, aber das Ergebnis übersetzt erst nach den Änderungen von Hand (`HAND Übersetzung`) |

**Abbruch vor dem Schreiben:** Der Ausgangsstand baut nicht, das Semantikmodell hat Fehler, der Name eines umziehenden Mitglieds lässt sich
irgendwo nicht auflösen (auch in einem `cref`), die Klasse gibt es schon, zwei Änderungen treffen dieselbe Stelle. Tote Kommentarverweise
berichtigt ein eigener Commit vor dem Werkzeuglauf; der Abbruch nennt sie alle.

**Meldungen (`HAND …`), berichtigt im zweiten Commit:**

- `Zeichenkette`, `nameof` – jede Zeichenkette und jedes `nameof` mit dem Namen eines umziehenden Mitglieds, wo auch immer (Reflexion über
  Variable oder Parameter sieht das Semantikmodell nicht). Schemafelder (`"GameState._eternal"`) bleiben: Der Spielstand kennt keine Module.
- `Kommentar` – `GameState.<Mitglied>` in reinem Kommentartext.
- `Objektinitialisierer`, `Teilmethode`, `Sichtbarkeit ohne Schlüsselwort` – nicht umgestellt.
- `Kommentarverweis läuft ins Leere` – ein `cref`, das im Ergebnis kein Symbol mehr findet und vorher eines fand.
- `Übersetzung` – Fehler, die das Ergebnis noch hätte.

**Review:** Vorgänger des ersten Modul-Commits auschecken, Werkzeug mit `--schreiben` laufen lassen; `git diff <erster Commit>` muss leer sein.
**Rebase:** Werkzeug neu laufen lassen, keine Konflikte lösen.

## Gegenproben

`tools/umbau-modul/gegenproben.py` baut in eine Kopie des Stands je eine Störung ein: Übersetzungsfehler und nicht auflösbarer Name (Abbruch,
keine Datei geändert), Name in Zeichenkette über eine Variable, als Parameter und in `nameof`, Kommentartext (gemeldet), Kommentarverweis auf ein
Mitglied eines verschachtelten Typs (umgestellt), dazu die fünf Testdateien, die das Werkzeug der Probe übersah. Rund acht Minuten; nach jeder Änderung am Werkzeug ausführen. Die Proben brauchen Module, die
noch in `GameState` stehen, und laufen deshalb am festen Stand `2d20e2e` (vor `p5-module-2`), nicht am aktuellen; das Werkzeug selbst ist
immer das der Arbeitskopie. `--stand <commit>` wählt einen anderen Stand. In einem flachen Klon vorher `git fetch --unshallow origin`.
