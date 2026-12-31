# Review PR #1572 – fenster-bedienung (Erstreview)

Reviewer: Claude Opus 5.6 (frische Sitzung, geplanter Lauf) · Base `c7fe2fb0ed17dace91f981fa6a03161dd3ff79e1` · Head
`75d2a7af1dfe991f2bdc3f0da6e36760f485c15f` (gleich Übergabe und PR-Head; `git rev-parse HEAD` geprüft, `git status --porcelain` leer) ·
Referenz-Repo `91e9139d`. Mutationen und Proben nur in Wegwerfkopien.

## 1. Merge-Empfehlung: **nein**

Einziger Grund ist P2-1: Der Verfall nach 250 ms greift nicht, wenn MonoGame mehrere `Update` hintereinander nachholt. Ein Klick während des
Rechnens löst dann auf dem neuen Bildschirm aus; mit dem alten Programm ging er folgenlos verloren. Die Änderung dafür ist klein und erprobt.
Alles andere hält: Die drei Gegenbeispiele sind bestätigt, alle drei Läufe grün, keine hängenden Tasten, keine Doppelauslösung.

## 2. Befunde

**P2-1 – Klicks und Tasten aus einem langen Bild treffen den nächsten Bildschirm.**
[`DesktopGame.cs:133–135`](https://github.com/kaaasi/eishockey-manager-redone/blob/75d2a7af1dfe991f2bdc3f0da6e36760f485c15f/src/EishockeyManager.Desktop/DesktopGame.cs#L133-L135)

Die Prüfung misst den Abstand zum vorigen `Update`. MonoGame holt Ereignisse aber nur einmal je Durchlauf ab und führt danach bei Rückstand
mehrere `Update` ohne neues Abholen aus. Rechnet nicht das letzte davon lange, leert das folgende `Update` eine noch leere Warteschlange und setzt
`_lastUpdate` neu. Erst danach kommen die Klicks an und gelten als frisch. Das passiert, wenn
- das Zeichnen länger als 1/60 s dauert (langsamer Rechner; nach demselben Ablauf auch bei Bildschirmen unter 60 Hz, nicht gemessen), oder
- zwei lange Bilder aufeinander folgen, auch auf einem schnellen Rechner.

*Beleg:* Kopie des Heads, in `Update` nach `ReadInput` bei `frame.RightClick` 400 ms `Thread.Sleep`, dazu Ausgabe von Bildnummer und Eingaben;
in `Draw` wahlweise 20 ms `Thread.Sleep`. Xvfb 1920 × 1080, openbox, Eingaben über XTest. Je 20 Durchgänge; gezählt sind kurze Linksklicks, die ganz
in der Rechenzeit lagen. Die Taste „Pfeil ab“ verhielt sich im ersten Ablauf genau wie der Klick.

| Ablauf | altes Programm | Head | Head mit Vorschlag |
|---|---:|---:|---:|
| ein langes Bild, Zeichnen ohne Zusatzlast, + 5 ms oder + 10 ms | 0 | 0 | 0 |
| ein langes Bild, Zeichnen + 20 ms | 0 | **11** | 0 |
| zwei lange Bilder nacheinander (Taste über das Ende des ersten gehalten), Zeichnen ohne Zusatzlast | 0 ¹ | **20** | 0 |

¹ Das alte Programm wertete den zweiten Rechtsklick nicht, dort gab es nur das erste lange Bild.

Protokoll des Heads aus dem letzten Ablauf, der Klick öffnet einen nie gesehenen Bildschirm („Laden“):

```text
upd=565 draw=560 Rechtsklick, 400 ms, TitleScreen -> SetupScreen
upd=567 draw=561 Rechtsklick (gehalten), 400 ms
upd=591 draw=562 Linksklick wirkt, SetupScreen -> SaveLoadScreen      (24 Update zwischen zwei Bildern)
```

*Vorschlag (sinngleich mit einem Bildzähler erprobt):* Den Stillstand merken und erst im ersten `Update` nach einem `Draw` auswerten; nur dort liegen neu abgeholte Ereignisse vor:

```csharp
_stalled |= Stopwatch.GetElapsedTime(_lastUpdate) > StallLimit;
if (_drawn)            // in Draw auf true gesetzt
{
    if (_stalled)
        _queue.DropCompleted();
    _stalled = _drawn = false;
}
```

Für den roten Test gehört diese Entscheidung aus `DesktopGame` heraus (etwa in eine kleine Klasse neben `InputQueue`), sonst bleibt sie ungeprüft.

**P3-1 – Unter 250 ms gilt der Schutz nicht, viele Bildschirmwechsel liegen dort.** Dieselbe Probe mit 200 ms: 20 von 20 Klicks wirken danach,
mit dem alten Programm 0. Gemessen im echten Ablauf (Kopie mit Zeitausgabe, Rechner unter Testlast): „Los jetzt!“ 229 ms, „Tag weiter“ 66 bis 227 ms.
Die Grenze steht offen im PR und ist kein Umsetzungsfehler. Die Begründung dort („Bildschirm, den der Spieler noch nicht gesehen hat“) trifft aber auch
hier zu. *Vorschlag:* zusätzlich verfallen lassen, wenn das vorige Bild den Bildschirm gewechselt hat, oder die Grenze bewusst so lassen.

**P3-2 – Maus und Tastatur kommen nicht in der Reihenfolge der Eingabe an.**
[`InputQueue.cs:32`](https://github.com/kaaasi/eishockey-manager-redone/blob/75d2a7af1dfe991f2bdc3f0da6e36760f485c15f/src/EishockeyManager.UI/InputQueue.cs#L32)
verspricht sie. Maustasten meldet der `EventWatch` schon beim Einsammeln durch SDL, Tasten erst MonoGame beim Abholen danach.
- *Beleg:* „Pfeil ab“ und 30 ms später ein Linksklick innerhalb eines Bilds von 150 ms: in 10 von 10 Durchgängen wirkt der Klick zuerst, die Taste ein Bild später.
- *Vorschlag:* Kommentar einschränken (Reihenfolge gilt je Gerät) oder auch die Tasten aus dem `EventWatch` nehmen.

**P3-3 – „Höchstens ein Klick je Bild“ hat keinen Test.**
[`InputQueue.cs:106`](https://github.com/kaaasi/eishockey-manager-redone/blob/75d2a7af1dfe991f2bdc3f0da6e36760f485c15f/src/EishockeyManager.UI/InputQueue.cs#L106)
- *Beleg:* `clickAt is not null ||` entfernt, `FensterBedienungTests` und `FehlerberichtTests` bleiben grün (79 von 79). In `LinksUndRechtsInEinemBild_…` trennt schon
  das Loslassen der linken Taste die Bilder.
- *Vorschlag:* Fall „links ab, rechts ab, rechts auf, links auf“ ergänzen. Im Programm stimmt er: zwei Bilder, jeder Klick einmal.

## 3. Ausgeführte Prüfungen

`tools/pruefen.sh` auf dem Head (SDK 10.0.402), Ergebnis „bestanden“. CI auf dem Head grün, darunter `publish (win-x64)`.

| Lauf | bestanden | fehlgeschlagen | übersprungen |
|---|---:|---:|---:|
| Mit Originaldaten (`EM_REQUIRE_GAMEDATA=1`) | 6257 | 0 | 0 |
| Ohne Originaldaten (`EM_SKIP_GAMEDATA=1`) | 3796 | 0 | 1156 |
| Pflichtlauf ohne Daten (scheitert wie gewollt) | 3797 | 2460 | 0 |

**Gegenbeispiele** (unverändertes Programm, Xvfb und openbox, XTest ohne Haltezeit, gezählt in `eingaben.txt`):

| Probe | Base | Head |
|---|---:|---:|
| 20 sehr kurze Rechtsklicks | 0 | 20 |
| 20 sehr kurze Tastendrücke | 0 | 20 |
| Fenster 1300 × 900 nach jeder von 6 Rückkehren | 960 × 720 | 1300 × 900 |

Einfügen im F12-Fenster: Umlaute, vier Zeilen mit CRLF, Tabulator, Emoji und typografische Zeichen stehen richtig in `bericht.md`. Von 5001 Zeichen
bleiben 4000 (3000 „ä“, Zeilenende, 999 „x“) mit Hinweis. Eine leere Zwischenablage ändert nichts, bei 3 Millionen
Zeichen läuft das Programm weiter, eingefügt war nach 3 Sekunden noch nichts (Ursache nicht geprüft, `xclip` überträgt so viel in Teilen).

**Eingaben im laufenden Programm, alle richtig:** zwei und fünf Linksklicks ohne Pause (jeder einmal, je mit Loslassen dazwischen); links gehalten
und rechts geklickt; Taste 1,5 s gehalten (einmal); Pfeiltaste, Strg und Maustaste bei Fokusverlust gehalten und außerhalb losgelassen (nichts hängt, der
nächste Druck wirkt, Enter danach ohne Strg); Klick, der das Fenster nach vorn holt (einmal); Klick neben dem Fenster (nichts).

**Fenster:** Start im Vollbild und zurück 960 × 720; Klick auf die Mitte im Vollbild und im Fenster an der richtigen Stelle; maximiertes Fenster behält seine Größe;
Meldung „Spielordner nicht gefunden“ mit F11 und zurück 1300 × 900.

**Mutationen** (15, dazu ein Lauf ohne Änderung, grün): 13 rot. Grün blieben P3-3 und eine gleichwertige (in `DropCompleted` das erste statt das zugehörige Loslassen
entfernen; übrig bleibt in beiden Fällen ein Loslassen derselben Taste).

**`SdlEvents` und Hook** (gelesen, soweit nicht anders vermerkt):
- `SdlEvents`: Der Delegat liegt in einem Feld und wird in `Dispose` vor `base.Dispose` abgemeldet, also solange SDL noch läuft. Schließen des Fensters, auch unter
  300 laufenden Klicks: Ende mit Code 0 (ausgeführt). Fehlt SDL oder ist es eine andere, bleibt die Abfrage je Bild.
- Hook: gilt nur für den Dialogthread, wird im `finally` im selben Thread ausgehängt, `GC.KeepAlive` hält den Delegaten bis dahin; scheitert das Einhängen, öffnet der
  Dialog ohne Verschiebung. Unter Linux wird die Klasse nicht aufgerufen (`OperatingSystem.IsWindows()`).

**Erwartet offen, bestätigt:** Probe unter Windows nach der Prüfliste der Übergabe (Hook, Auflösung, SDL unter Windows). #1565 bleibt offen.

**Akzeptierte `[APPROX]`:** keine neuen. **Annahme:** Der Ordnerdialog hat bei `HCBT_ACTIVATE` schon seine endgültige Größe; das zeigt erst die Probe.
