# Nachprüfung PR #1609 – Spur `funde-knoepfe`, Commit zur Mausstelle beim Loslassen

Base `74239d50f0f4abf7d284fa2a9e69ca58b7f78f04` · Head `92a7c3166c28c08a4a186b1beb208cddec512ccd` · Checkout nachgewiesen (`git rev-parse HEAD` = Head, Arbeitsbaum leer) ·
Reviewer: Claude Code (Opus 5.6), „Prüflauf E“, ohne Mitarbeit am PR. Umfang: nur der letzte Commit (`InputQueue.cs`, `SdlEvents.cs`, `DesktopGame.cs`, Tests); das
[Erstreview](2027-01-01-funde-knoepfe.md) kennt ihn nicht, sein „ja“ für die übrigen Commits bleibt. **Nicht geprüft:** der gleichzeitige Fixlauf zu P3-2 und P3-3.

## 1. Merge-Empfehlung: **nein**

Der Commit behebt den Befund der Windows-Probe nicht: Springt die Maus gleich nach dem Loslassen weg, gehen in der Nachbildung mit dem echten Spielfenster genauso viele Klicks
verloren wie vorher. Rückschritte habe ich keine gefunden. Es fehlt eine kleine Änderung an `InputQueue.Next`.

## 2. Befunde

P0, P1, P3: keine.

### P2-1 – Der Klick geht weiter verloren, weil das Loslassen verworfen wird

[`InputQueue.cs:122`](https://github.com/kaaasi/eishockey-manager-redone/blob/92a7c3166c28c08a4a186b1beb208cddec512ccd/src/EishockeyManager.UI/InputQueue.cs#L122) und
[`:139`](https://github.com/kaaasi/eishockey-manager-redone/blob/92a7c3166c28c08a4a186b1beb208cddec512ccd/src/EishockeyManager.UI/InputQueue.cs#L139).
Neuer als die Ereignisse ist nicht nur die abgefragte **Stelle**, sondern auch die abgefragte **Taste**. Ablauf:

1. Bild N: Die Maus ist losgelassen und weg, beides noch nicht gemeldet. Abfrage: Taste los, Stelle außerhalb. `HeldAt` hält die Stelle jetzt richtig, danach nimmt Z. 122
   (`_held[0] &= leftDown`) die Taste aber zurück.
2. Bild N + 1: Das Loslassen kommt an. `case Kind.ButtonUp when _held[button]` greift nicht mehr, `ReleaseAt` bleibt leer, `HeldAt` auch. Es gilt die Abfrage, also die Stelle nach dem Sprung:
   `ButtonField.Filter` bricht ab.

Der neue Test `SprungNachDemLoslassen_KlickWirkt`
([Z. 245](https://github.com/kaaasi/eishockey-manager-redone/blob/92a7c3166c28c08a4a186b1beb208cddec512ccd/tests/EishockeyManager.UI.Tests/KnoepfeLoslassenTests.cs#L245))
meldet in Bild N „Taste unten, Stelle schon weg“. Das gibt es hier nicht: `Mouse.PlatformGetState` (MonoGame 3.8.6, IL gelesen) holt Taste und Stelle mit einem einzigen Aufruf von
`SDL_GetGlobalMouseState`. Den Abstand zu den Ereignissen schafft `Game.Tick`: Es schläft zwischen dem Abholen und `Update`, bis das Bild fällig ist.

*Beleg 1, roter Test:* derselbe Test, in Bild N `Next(false, (200, 200))` statt `Next(true, …)`: beide Fälle rot, erwartet `[(25, 35)]`, erhalten `[]`.

*Beleg 2, echtes Spiel:* `DesktopGame` in einer Kopie mit einem Probebildschirm (ein Knopf) unter Xvfb, Maus über XTest, Taste 60–77 ms gehalten, je 100 Klicks. SDL merkt sich unter X11 die
Abfrage bis zum nächsten Ereignis; die Kopie fragt deshalb mit `XQueryPointer` frisch ab, so wie SDL unter Windows (`GetCursorPos`, `GetAsyncKeyState`).

| Bewegung nach dem Loslassen | ohne den Commit | Head | Head mit Gegenprobe |
|---|---:|---:|---:|
| Sprung sofort | 65 | 53 | 100 |
| Sprung nach 1 ms | 62 | 54 | 100 |
| Sprung nach 20 ms | 78 | 63 | 100 |
| kein Sprung | 100 | 100 | 100 |

Der Unterschied zwischen den ersten beiden Spalten ist Streuung; im Zeitmodell mit gleichen Zufallszahlen (je 3.000 Klicks, neun Fälle) sind beide exakt gleich, zum Beispiel 1.661 und 1.661.
Protokoll eines verlorenen Klicks am Head: `gehalten=True HeldAt=(76, 106) Abfrage=(601,601) Released -> (76,106)`, im Bild danach Abbruch.
Mit der Abfrage von SDL selbst tritt der Fehler unter X11 nicht auf (100 von 100 mit und ohne Commit); ein Linux-Lauf ohne frische Abfrage belegt also nichts.

*Folge:* wie vom NUC gemeldet, rund ein Drittel der Klicks bei sofortigem Sprung; mit der Hand nur bei sehr schnellem Wegziehen.

*Vorschlag (Gegenprobe):* Zeigt die Abfrage die Taste los, ohne dass ein Loslassen gemeldet ist, `_held` erst im nächsten Bild zurücknehmen, falls auch dann keines gekommen ist.
Damit sind Beleg 1 und alle 76 Fälle von `KnoepfeLoslassenTests` und `FensterBedienungTests` grün, auch `VerlorenesLoslassen_ZaehltDieAbgefragteStelle`. Den Test auf die echte Abfrage umstellen,
den Kommentar an `InputFrame.Position` um die Taste ergänzen und danach die Probe auf dem NUC wiederholen („Heim“, Soll 30 von 30).

### Besonders geprüft (am Head, kein Befund)

| Punkt | Ergebnis |
|---|---|
| Reihenfolge, doppelt, verloren | 4.000 zufällige Folgen beider Tasten, mit und ohne gemeldete Bewegungen: Klicks, Halten, `ClickAt` und `ReleaseAt` je Bild gleich, auch bei `DropCompleted` und Fokuswechsel. In den 2.000 Folgen ohne beides 20.546 Drücken, 20.546 Klicks |
| Ziehen | Spielfenster: jede Stelle kommt an, auch außerhalb des Fensters (SDL fängt die Maus beim Halten ein). Regler, Training und Aufstellung nutzen dieselbe Stelle, nicht einzeln gefahren |
| Rechte Taste, Doppelklick, Rad | Spielfenster: 10 von 10; 20 von 20 bei 10 Doppelklicks ohne Pause; je 5 von 5 hoch und runter |
| Hinaus, zurück, loslassen | bricht ab; ebenso Loslassen außerhalb des Fensters |
| Fokusverlust beim Halten | keine Wirkung, der nächste Klick geht |
| Skalierung und Rand | Fenster 1284 × 861: 10 von 10; Ereignis und Abfrage rechnen in denselben Fensterpixeln |
| Vollbildwechsel beim Halten | nur gelesen: Bis zur nächsten gemeldeten Bewegung gilt die alte Fensterstelle; ohne Beleg für eine falsche Wirkung |
| SDL-Rückruf | Lebensdauer unverändert: Delegat in `_watch`, Abmelden in `Dispose` vor `base.Dispose`. X und Y liegen in `SDL_MouseMotionEvent` an derselben Stelle wie im Tastenereignis (Byte 20 und 24), im Spielfenster bestätigt |
| Ohne SDL-Ereignisse | Ersatzweg erzwungen: Ziehen, Abbruch, rechte Taste, Rad und Skalierung wie oben. Ganz kurze Klicks gehen dort verloren, wie im Kommentar vermerkt und schon vor dem Commit |
| Klick-Regeln aus #1572 | `FensterBedienungTests` grün |

## 3. Ausgeführte Prüfungen

**Rückmutationen** (`KnoepfeLoslassenTests`, `FensterBedienungTests`, 76 Fälle): `HeldAt` in `Position` übergangen: 3 rot; `HeldAt` auch ohne gehaltene Taste: 2; Stelle beim Drücken nicht
gemerkt: 2; Bewegungen verworfen: 1; Bewegungen nicht zusammengefasst: 0 (ändert nur die Länge der Schlange, nicht das Ergebnis).

`tools/pruefen.sh --schnell`:

| Lauf | bestanden | fehlgeschlagen | übersprungen |
|---|---:|---:|---:|
| Mit Originaldaten (`EM_REQUIRE_GAMEDATA=1`) | 6722 | 0 | 0 |

Ergebnis: bestanden (SDK 10.0.402). CI auf dem Head grün. Kein Pixelvergleich: Es ändert sich keine Darstellung.
**`[APPROX]`:** keine neuen. **Annahme:** Unter Windows selbst nicht gemessen. Dass SDL dort frisch abfragt, folgt aus seinem bekannten Aufbau und den importierten Funktionen der mitgelieferten `SDL2.dll`;
Verlustrate und Umstände passen zur Messung des NUC (18 bis 20 von 30).
