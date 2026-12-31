# Review PR #1597 – Spur `ordnerdialog-lage`

Base `556c670bb2a2eed17eba311153c50b407f0c6245` · Head `047cb3b66748ecc6acc44e283a6fd1d37b743c87` · Erstreview, Checkout nachgewiesen (`git rev-parse HEAD` = Head,
Arbeitsbaum leer) · Reviewer: Claude Code (Opus 5.6), frische Sitzung ohne Mitarbeit am PR.

## 1. Merge-Empfehlung: **ja**

Der Dialog wird nach jedem späteren Setzen wieder mittig gerückt, ohne Endlosschleife und ohne den Nutzer beim Ziehen zu stören. Das ist mit den
Messwerten aus #1588 und mit der unveränderten `WindowsFolderDialog.cs` des Heads unter Wine belegt (Base rot, Head richtig). Offen ist ein P3, der den
Merge nicht aufhält. Die Probe am echten Windows-Dialog macht der NUC (erwartet offen, bestätigt); bis dahin ist das Verhalten unter Windows 11 nicht belegt.

## 2. Befunde

P0, P1, P2: keine.

### P3-1 – Maximiert geöffneter Dialog springt beim Wiederherstellen auch nach langer Zeit in die Mitte

[`WindowsFolderDialog.cs` Zeile 46](https://github.com/kaaasi/eishockey-manager-redone/blob/047cb3b66748ecc6acc44e283a6fd1d37b743c87/src/EishockeyManager.Desktop/WindowsFolderDialog.cs#L46):
Die Frist von 2 s beginnt erst, wenn `read()` einen sichtbaren Zustand liefert. Für einen maximierten Dialog liefert es null. Öffnet der Dialog
maximiert, läuft die Frist deshalb nicht an, und das erste Wiederherstellen gilt noch als „Öffnen“. Das widerspricht dem Klassenkommentar („danach
bleibt er, wo er ist“). Ob Windows den Ordnerdialog maximiert öffnet, ist nicht geprüft. Folge: ein Sprung in die Mitte, sonst nichts.

Beleg (temporäre Kopie, Test rot: erwartet `(40, 50)`, tatsächlich `(838, 391)`):

```csharp
[Fact] public void MaximiertGeoeffnet_NachEinerMinuteWiederhergestellt_BleibtDort()
{
    var p = new DialogPlacement(new Rect(708, 281, 960, 720));
    var b = new Rect(-8, -8, 1936, 1048);
    bool max = true, vis = false;
    long now = 0;
    void N() => p.Changed(() => max ? null : new DialogState(b, new Rect(0, 0, 1920, 1032), vis), (x, y) => b = b with { X = x, Y = y }, now);
    N(); vis = true; N();
    now = 60000; max = false; b = new Rect(40, 50, 700, 500); N();
    Assert.Equal((40, 50), (b.X, b.Y));
}
```

Vorschlag: die Sichtbarkeit auch bei maximiertem Dialog melden, damit die Frist anläuft.

## 3. Ausgeführte Prüfungen

`tools/pruefen.sh` (alle drei Läufe) auf dem Head, SDK 10.0.402, Ergebnis: bestanden. CI auf dem Head grün.

| Lauf | bestanden | fehlgeschlagen | übersprungen |
|---|---:|---:|---:|
| Mit Originaldaten (`EM_REQUIRE_GAMEDATA=1`) | 6328 | 0 | 0 |
| Ohne Originaldaten (`EM_SKIP_GAMEDATA=1`) | 3849 | 0 | 1167 |
| Pflichtlauf ohne Daten (scheitert wie gewollt) | 3850 | 2478 | 0 |

**Mutationen** in `DialogPlacement` (temporäre Kopie, `dotnet test … --filter FullyQualifiedName~OrdnerdialogLage`, 14 Fälle, ohne Mutation grün):

| Mutation | Ergebnis |
|---|---|
| Nur einmal zurechtrücken (Verhalten ohne Fix) | 8 rot, darunter alle vier Messwertfälle aus #1588 |
| `Release` wirkungslos | 1 rot (`VomNutzerVerschoben`, 100 ms) |
| Keine Frist / Frist schon ab dem Anlegen | je 1 rot |
| Nur ein Zug je Änderung | 1 rot (`AndereSkalierung`) |
| Sperre gegen den eigenen Aufruf entfernt | Testlauf bricht mit Stack Overflow ab |
| Solange unsichtbar nicht eingreifen | 4 rot |
| `_moving` nicht zurückgesetzt | 8 rot |

**Probe unter Wine 9** (Xvfb 1920 × 1080): Ein Probeprogramm bindet `WindowsFolderDialog.cs` des jeweiligen Standes unverändert ein, ruft `Show` auf und
setzt den echten Dialog von einem zweiten Thread aus mit `SetWindowPos`. Die Windows-Laufzeit stammt aus dem Release v0.91. Wine setzt eine Mindestgröße
von 640 × 480 durch, daher weicht die Größe im ersten Fall von der Messung ab. Spiel bei 708 \| 281, 960 × 720.

| Fall | Base | Head |
|---|---|---|
| Vor dem Anzeigen auf 19 \| 2 gesetzt | bleibt 19 \| 2 | 868 \| 401, mittig |
| Nach dem Anzeigen 856 \| 386, 960 × 540 | bleibt 856 \| 386 | 708 \| 371, mittig |
| Dialog größer als das Spiel (320 × 240) | 19 \| 2 | 480 \| 150, mittig |
| Dialog größer als der Bildschirm | 19 \| 2 | 0 \| 0, Titelzeile sichtbar |
| Spiel am Rand | 19 \| 2 | 960 \| 540, ganz im Bildschirm |
| 144 dpi, drei Lagen mit ungeraden Maßen | – | mittig, höchstens 98 ms je Setzen |
| Echtes Ziehen mit der Maus unter 2 s nach dem Erscheinen | – | bleibt 8 s lang bei 494 \| 159 |
| Gesetzt 2,3 s nach dem Erscheinen | bleibt | bleibt |
| 40 Abbrüche 0 bis 120 ms nach dem Öffnen | 0 Fehler | 0 Fehler, kein Dialog offen |

**Zu den besonders zu prüfenden Punkten**
- **Reihenfolge der Nachrichten:** `HCBT_ACTIVATE` erkennt den Dialog vor dem ersten Anzeigen, danach meldet `WM_WINDOWPOSCHANGED` jedes Setzen
  synchron im Dialogthread. `WM_ENTERSIZEMOVE` kommt vor der ersten Bewegung durch den Nutzer (Probe „Ziehen“).
- **Hooks und Delegaten:** Beide Hooks werden im `finally` entfernt, auch bei Abbruch und Ausnahme aus `Show`; sie gelten nur für den Dialogthread, der
  danach endet. `GC.KeepAlive` steht nach dem Entfernen; eine erzwungene Speicherbereinigung bei offenem Dialog blieb folgenlos.
- **Mehrere Bildschirme:** nur rechnerisch geprüft, zweiter Bildschirm rechts und links (negative Koordinaten), je mittig im richtigen Arbeitsbereich. Wine
  erkannte den zweiten Xvfb-Bildschirm nicht. Verschiedene Skalierung je Bildschirm ist nur durch den nachgestellten Test `AndereSkalierung` gedeckt.
- **„Beenden“:** Der Weg über `WM_CLOSE` ist unverändert. Unter Wine dauert das Schließen bei Base und Head meist etwa 2 s. Im Fenster
  960 × 720 verdeckt ein Dialog von 960 × 540 den Knopf, das tat er mit der gemessenen Lage 856 \| 386 aber auch vorher (Knopf 498 bis 888 \| 564 bis 624, Dialog
  relativ ab 148 \| 105). Esc im Spiel beendet ebenfalls (`GameFolderNotice.Update`). Keine Verschlechterung.

**Akzeptierte `[APPROX]`:** keine neuen.

**Annahmen, nicht geprüft:** Windows 11 setzt den Dialog höchstens 2 s nach dem Erscheinen zuletzt (gemessen war: noch vor dem Erscheinen). Tastenkürzel wie Windows + Pfeil
lösen kein `WM_ENTERSIZEMOVE` aus; in den ersten 2 s würde der Dialog zurückgerückt. Das ist im Test `NachDemOeffnenKeinEingriffMehr` als Grenze beschrieben und vertretbar.
