# Erstreview Spur `live-tempo` (#1623)

Agent **Claude Code (Modell laut Auftrag Claude Opus 5.6)** · 02.01.2027 · frische Sitzung ohne Implementierungskontext

Base `3c9a1c638f414cf4775b32251477d84131589218` · Head `c54063d5ae530aaf935e4f70c2cc72834b8afe01` · Grundlage: R36-E8 = A mit Ergänzung,
O6-1, O6-2, O8-1 und „Auftrag Optiplex 8“ aus #1588, Ergänzung der Leitstelle am PR, nur Kommentare von `kaaasi`.

## 1. Merge-Empfehlung

**Ja für diesen Head.** Tempo, Uhr in Minute 20/40, Ereignisse ohne Namen und die eigenen Meldungen stimmen mit em.exe und der Messung überein.
Spielverlauf und beide Zufallszustände sind bytegleich zur Base. Zwei P3: Nach einer Torszene steht die Uhr noch auf der vorigen Minute, und
kein Test prüft, welche Minute der Bildschirm zeichnet. Unter Windows ist dieser Head nicht geprüft (Auftrag Optiplex 7 offen).

## 2. Befunde

- **P3 · LT-1 · Nach einer Torszene zeigt die Uhr die vorige Minute (Darstellung 1).** Im Original baut der Abspieler 0x567C8 den Live-Bildschirm
  am Ende neu auf (Datei 0x56EB4) und zeichnet dabei die Uhr mit der laufenden Minute. Das Remake setzt `ClockMinute` erst **nach** der
  Meldung des Reporters. Während „Chance: … TOR! …“ steht deshalb noch n − 1. Vor diesem PR stand dort n. Beispiel: erster Ligaspieltag,
  Darstellung 1, Stufe 0, 15 Szenen: 657 Bilder (rund 11 s) mit alter Uhr.
  [LiveMatchScreen.cs](https://github.com/kaaasi/eishockey-manager-redone/blob/c54063d5ae530aaf935e4f70c2cc72834b8afe01/src/EishockeyManager.UI/Screens/Live/LiveMatchScreen.cs#L839-L842)

  Beleg em.exe (in `tools/reverse-engineering/abweichungen/` ausführen), Ausgabe `['Aufbau', 'Uhr 17', 'Uhr 17']`:

  ```python
  import emu16, r35_verletzung as base
  c = base.prepare((0x567C8, 0x56EDD), (0x5353C, 0x53BF9), (0x52BD6, 0x53234)); c.max_steps = 50_000_000
  for o, v in ((0x386, 1), (0xA762, 1), (0xA75C, 1), (0x5CFB, base.CLUB), (0x5CFC, 6), (0x5A56, 1), (0x226, 1), (0xE19E, 17)): c.sdb(o, v)
  for k in (base.CLUB, 6): c.wb(emu16.FAR_HEAP_SEG, base.CLUBS + 0x3D * k + 0x34, 0x80 | k)
  log = []
  c.hooks[0x0C17D] = lambda cc: (0, emu16.FAR_HEAP_SEG)
  c.hooks[0x51E90] = lambda cc: log.append(f"Uhr {cc.arg(1) & 0xFF}") or 0
  c.pre[0x5353C] = lambda cc: log.append("Aufbau")
  base.frame(c, 0x56E9F, 0x40, (0,) * 16)
  c.ww(c.s["ss"], (c.r["bp"] + 0x1C) & 0xFFFF, 1)
  base.run(c, 0x56EB9); print(log)
  ```

  Beleg Remake, als `[GameDataFact]` in `tests/EishockeyManager.UI.Tests`: rot mit „Expected: 3, Actual: 2“. Mit `ClockMinute = minute;` vor
  `var key = player.FirstKey;` in `GoalScene` grün.

  ```csharp
  var d = FlowTests.CreateDriver(); var setup = new GameSetup();
  setup.Managers.Add(new ManagerSetup { Name = "M0", Head = 0, ClubIndex = 2 });
  var game = Core.NewGame.Create(d.Host.Assets.Database, setup, 5);
  d.Host.Start(game); d.Host.Show(new MainMenuScreen(d.Host)); d.Frame();
  var (scenes, minute) = (0, 0);
  for (var i = 0; i < 200_000; i++)
  {
      (game.Options.MatchSpeed, game.Options.LiveMode) = (0, 1);
      if (d.Host.Current is MainMenuScreen) d.NextDay(); else d.Frame();
      if (d.Host.Current is not LiveMatchScreen live) continue;
      if (live.ScenesShown.Count != scenes) (scenes, minute) = (live.ScenesShown.Count, live.DisplayMinute);
      if (scenes == 0 || minute != live.DisplayMinute || minute is 1 or 21 or 41 || !live.ReporterState.Busy) continue;
      Assert.Equal(live.DisplayMinute, live.ClockMinute);
      if (scenes > 5) return;
  }
  Assert.Fail("keine Szene");
  ```

- **P3 · LT-2 · Die Uhr auf dem Bildschirm ist nicht durch Tests gesichert.** Die Tests lesen nur `ClockMinute`. Zeichnet
  [Zeile 897](https://github.com/kaaasi/eishockey-manager-redone/blob/c54063d5ae530aaf935e4f70c2cc72834b8afe01/src/EishockeyManager.UI/Screens/Live/LiveMatchScreen.cs#L897)
  wieder `DisplayMinute`, ist Minute 20/40 im Spiel falsch, und alles bleibt grün (199 von 199). Ebenso ungesichert sind die drei Zeilen, die die Uhr
  nach Optionen (274), Eingriff (726) und Chance (770) nachziehen: einzeln entfernt je 199 von 199 grün. Befehl:
  `dotnet test tests/EishockeyManager.UI.Tests -c Release --filter "FullyQualifiedName~Live|FullyQualifiedName~Penalty|FullyQualifiedName~Injury|FullyQualifiedName~TaktikImSpiel|FullyQualifiedName~MatchDay|FullyQualifiedName~GoalScene"`.

**Hinweis:** Die offene Uhr bei „Spiele laufen“ steht nur in `live-spieltag.md` §13 und im PR, noch nicht in `docs/arbeitspakete.md`
(`zusammenarbeit.md` §6 Nr. 6).

## 3. Ausgeführte Prüfungen

Checkout nachgewiesen (`git rev-parse HEAD` = Head, Arbeitsbaum leer). `tools/pruefen.sh`, alle drei Läufe, Ergebnis bestanden:

| Lauf | bestanden | fehlgeschlagen | übersprungen |
|---|---:|---:|---:|
| Mit Originaldaten (`EM_REQUIRE_GAMEDATA=1`) | 6961 | 0 | 0 |
| Ohne Originaldaten (`EM_SKIP_GAMEDATA=1`) | 4146 | 0 | 1279 |
| Pflichtlauf ohne Daten (scheitert wie gewollt) | 4147 | 2814 | 0 |

- **Testdauer** mit Originaldaten, längstes Testprojekt: Base 19,0 min (insgesamt 6926 Tests), Head 19,0 min (6961). `markerliste.py` und
  `zweige.py <em.exe> pruefen`: Rückgabe 0. CI-Build auf dem Head grün.
- **Dauer je Minute** (Bilder zu 1/60 s, Median ohne / mit Zwinkern, nach der gezeichneten Uhr gezählt): Stufe 0 1,05 / 0,85 · 10 0,95 / 0,73 ·
  20 0,83 / 0,63 · 30 0,78 / 0,57 · 40 0,67 / 0,47 · 50 0,57 / 0,35 · 60 0,50 / 0,30 · 70 0,23 s. Größter Abstand zum Original 0,05 s. Minute 20
  steht auf jeder Stufe 0,30 s, Spiel bei 70 14,6 s, Uhr auf jeder Stufe ohne Lücke von 1 bis 60. Lampe: durch `FastLamp_LastsAsFullSpeed` belegt.
- **Echtes Programm** (`DesktopGame` unter Xvfb, gebremst): Stufe 70 mit 30 / 60 / 144 Bildern pro Sekunde 0,22 / 0,24 / 0,23 s, Stufe 0 mit 30 / 144
  1,07 / 1,05 s, Stufe 40 mit 30 0,68 s. Nach 1,5 s Stockung bei 70 wird jede Minute gerechnet; eine wurde nicht gezeichnet, weil MonoGame bis zu
  0,5 s nachholt. Leertaste öffnet die Optionen nach 19 ms, genau eine Minute fällt aus; F11 schaltet einmal um; Fensterschließen beendet das Programm.
- **Leser von 0x262** selbst gesucht (Bytefolge `62 02` in der ganzen Datei, 31 Treffer): 28 Zugriffe, alle in der Liste §13; die übrigen drei sind
  Daten bzw. ein Sprungziel. 0x52382–0x52B74 gegen `LiveReporter` gelesen: Pausen und Zweige je Stufe gleich, `LiveClock` im PR unverändert.
- **Minute 20/40 und O8-1** mit eigenen Nachbildungen (`emu16.py`) bestätigt: Uhr in der Pause von n zeigt n − 1, außer in Minute 1, 21, 41.
  Ohne Spieler ist der Kasten in der letzten Pause leer (15 Ticks, bei 50 11 Ticks), bei 60 steht der große Text.
- **Spielverlauf:** zehn Abläufe auf allen acht Stufen, 40 bis 330 Tage, Darstellung 0, 1 und 2, mit Leertaste, Lampe, Einsatz, Angriff, Aufstellung und
  Taktik im Spiel, Torszenen, Verlängerung und Penaltyschießen. Je Tag verglichen: SHA-256 des Spielstands, `rand`, `lrandom`, Meldungen, Szenen.
  1790 Zeilen, Base und Head identisch. Eingriffe an derselben gerechneten Minute ausgelöst. In der Taktik wurde nur ein fester Punkt angeklickt;
  dass der Klick dort einen Wert ändert, ist nicht nachgewiesen.
- **O6-2:** Eigene Texte in Laden/Sichern stehen nicht in em.exe; die Meldungen mit Originaltext nutzen weiter `Warn` (nur Klick). Eine gehaltene
  Taste zählt einmal (`InputQueue.KeyDown`).
- **Gegenproben** (Mutation in temporärer Kopie, 40 Tests der geänderten Klassen): Rechenzeit ein Bild → 22 rot · Drittelwechsel ein Bild → 3 · Uhr
  sofort → 3 · Leertaste beendet die Rechenzeit nicht → 1 · Leertaste wirkt auf dem Eisfeld → 1 · Eisfeld ohne Rechenzeit → 1 · Tasten ohne Wirkung → 6 ·
  Kaufmeldung ohne Tasten → 2 · Laden/Sichern ohne Tasten → 2 · alte Zusammenfassung → 6. Grün geblieben: siehe LT-2.

**Akzeptierte `[APPROX]`:** A1429 (fester Wert 0,235 s; ein Spiel bei 70 ist 1,4 s kürzer als im Original), A1434 (Drittelwechsel 0,3 s ohne Überblendung).

**Annahmen, nicht geprüft:** Messwerte des Originals aus #1588 übernommen, nicht selbst aufgenommen. Dauer-Eisfeld und Verlängerung am Original
nicht gemessen. Kein Pixelvergleich mit Videobildern; der PR ändert nur die gezeigte Minute und die Zeilen im Reporterkasten.
