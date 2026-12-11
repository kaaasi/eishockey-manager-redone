# Zufall des Originals – Nachbildung (Spur `re-zufall`)

Ergebnisse und Zugkarte: [docs/analyse/zufall-zugkarte.md](../../../docs/analyse/zufall-zugkarte.md). Die Skripte lesen `em.exe`
(Referenz-Repo `original/gamedata/em.exe`) und geben nur Zahlen und die bereits dokumentierten Wörter der Handbuchfrage aus.

| Skript | Zweck |
|---|---|
| `cpu.py` | Kleiner 8086-Interpreter: lädt das Programmbild von `em.exe` unverschoben bei Adresse 0 und führt einzelne Funktionen der C-Bibliothek direkt aus den Bytes aus (DOS-Datum/-Uhrzeit über einen Haken für INT 21h). Unbekannte Befehle brechen ab. |
| `zufall.py` | Nachbildung von `rand`/`srand`, `random(lo, hi)`, `lrandom(lo, hi)`, `time(0)` und der Züge des Startpfads. |
| `zugkarte.py` | Alle Aufrufstellen der Generatoren mit Funktion, Bereich, Grenzen und Remake-Dateien (`--csv docs/analyse/zufall-zugkarte.csv`), Aufrufbaum unter einer Funktion (`--pfad 0x437D5`); nutzt `../funktionskarte.py`, braucht `ndisasm`. |

Aufrufe (Python 3, ohne Zusatzpakete):

```bash
E=gamedata/em.exe
python3 tools/reverse-engineering/zufall/zufall.py $E pruefen            # Original-Bytes gegen Nachbildung (Rückgabe 1 bei Abweichung)
python3 tools/reverse-engineering/zufall/zufall.py $E start --zeit 08:00:00          # Handbuchfrage beim Start in DOSBox
python3 tools/reverse-engineering/zufall/zufall.py $E start --zeit 08:00:00 --versatz 0..5
python3 tools/reverse-engineering/zufall/zufall.py $E folge --seed 0x6c3f --zuege 1000   # rand()-Folge nach srand
python3 tools/reverse-engineering/zufall/zufall.py $E folge --seed 0x6c3f --lrandom      # lrandom(0, 1) nach dem Aufwärmen
```

`start` nimmt die mit `time hh:mm:ss` in DOSBox gesetzte Uhr; DOSBox liest sie eine Sekunde früher zurück (`--ohne-dosbox` nimmt die
Uhrzeit unverändert). `folge` liefert die Vergleichswerte für die Abnahme von `zufall-kern` (erste 1.000 Züge je Uhrzeit).
