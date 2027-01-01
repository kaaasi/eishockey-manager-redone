# Nachprüfung Gesamtreview Runde 36 · maus-loslassen (#1619)

Agent **Claude Code (Modell laut Auftrag Claude Opus 5.6)** · 01.01.2027 · frische Sitzung ohne Implementierungskontext

Base `23f152ee7efc74b068d67a9bbd0dd90a8215564c` · Head `37a4e9eeaf97713f2d5200ab55764ed0332ffba0` · geprüft: Delta des PRs und R36-1, R36-2, Testlücke
aus [2027-01-01-gesamtreview-runde-36.md](2027-01-01-gesamtreview-runde-36.md).

## 1. Merge-Empfehlung

**Ja für diesen Head.** R36-1 (P1), R36-2 (P2) und die Testlücke (P3) sind behoben. In 300 000 zufälligen Läufen stimmt der Linksklick ohne
Ausnahme mit dem Modell überein, gleich wie die Ereignisse auf Bilder fallen. Neu sind zwei P3; beide Verhalten gibt es schon auf `main`.

## 2. Befunde

**Frühere Befunde**

- **R36-1 behoben, R36-2 behoben.** Kurzprobe des Berichts, Soll `0, 1, 0, True`: auf `main` `1, 0, 1, False`, auf dem Head `0, 1, 0, True`. Dazu
  muss sie das Bild mit `InputFrame.CopyMouseTo` übertragen, wie jetzt auch `DesktopGame.ReadInput`. **Wörtlich unverändert** liefert sie auf dem
  Head weiter `1, 1, 0, False`: Sie kopiert die Felder von Hand und lässt das neue `LeftTrail` weg. Das ist kein Fehler des Spiels, die Übertragung
  im Fenster ist die geänderte Stelle; der PR weist selbst darauf hin.
- **Testlücke geschlossen:** `MausereignisseKnopfTests` (72 Fälle) deckt beide Folgen und die Datei im Löschdialog ab, Rückmutationen unten.

**Neue Befunde**

- **P3 · N36-1 · Herausziehen während des Zwischenbilds bricht nicht ab.** Liegen Drücken, Verlassen und Loslassen ganz vor dem ersten Bild
  eines neuen Bildschirms (Zwischenbild, 150 ms), wirkt der Klick an der Stelle des Drückens: *L+ (25,35) | raus (200,200) | L- draußen* → 1 Klick, ebenso
  *raus | zurück | L-*; Soll 0. Mit gezeichnetem Bildschirm jeweils 0. Auf `main` genauso. Nur P3, weil der Knopf in dieser Zeit noch nicht zu sehen ist und die
  Wirkung „als ganzer Klick“ im Code dokumentiert ist. Der Satz im PR, das Verlassen zähle auch „vor dem ersten Bild eines neuen Bildschirms“,
  gilt nur, wenn die Taste beim ersten Bild noch gehalten wird.
  Beleg: im Aufbau der Probe unten `host.Show(s)` ohne folgendes `host.Draw`, die drei Ereignisse auf drei Bilder verteilt, danach zeichnen.
  [ButtonField.cs](https://github.com/kaaasi/eishockey-manager-redone/blob/37a4e9eeaf97713f2d5200ab55764ed0332ffba0/src/EishockeyManager.UI/ButtonField.cs#L103-L116)
- **P3 · N36-2 · Rechtsklick nach dem Herausziehen hängt von der Bildgrenze ab.** *L+ (45,37) | raus (43,49), R+ (43,50)*: Fallen
  Verlassen und rechtes Drücken in dasselbe Bild, geht der Rechtsklick verloren, in getrennten Bildern wirkt er. 1647 von 300 000 Läufen weichen
  von „ein Ereignis je Bild“ ab, auf `main` sind es 81 148. Der PR verbessert das also deutlich; der Linksklick ist nicht betroffen.
  [ButtonField.cs](https://github.com/kaaasi/eishockey-manager-redone/blob/37a4e9eeaf97713f2d5200ab55764ed0332ffba0/src/EishockeyManager.UI/ButtonField.cs#L117-L124)

**Zufallsprobe** (Konsolenprojekt mit Verweis auf `src/EishockeyManager.UI/EishockeyManager.UI.csproj`, `dotnet run -c Release`): drei aneinanderliegende
Knöpfe, Fensterumrechnung dreifach mit Rand, sechs Aufteilungen je Folge, Abfrage der Maus neuer als die Ereignisse, Updates ohne Zeichnen.
Ausgabe auf dem Head: `Läufe 300000, Klicks im Modell 130847, Abweichungen 0`. Mit Rückmutation „`Move` ohne Rechteck“ 3025 Abweichungen, mit
„`ReleaseAt` auch rechts“ 21 284.

```csharp
using EishockeyManager.Core; using EishockeyManager.UI;
Rect[] B = [new(20, 30, 57, 12), new(77, 30, 57, 12), new(20, 42, 57, 12)];
(int X, int Y) Ras((int X, int Y) w) => ((w.X - 40) / 3, (w.Y - 7) / 3); // dreifaches Fenster mit Rand
int runs = 0, bad = 0, soll = 0;
for (var seed = 0; seed < 50000; seed++)
{
    var z = new Random(seed); var ev = new List<(char K, (int X, int Y) P)>(); var model = new List<(int, int)>();
    bool l = false, r = false; Rect? held = null; (int X, int Y) p = (175, 115);
    for (var n = z.Next(3, 40); n > 0; n--)
    {
        p = z.Next(6) switch { 0 => (z.Next(600), z.Next(400)), 1 or 2 => (z.Next(94, 280), z.Next(91, 175)), _ => (p.X + z.Next(-4, 5), p.Y + z.Next(-4, 5)) };
        var k = z.Next(10) switch { < 4 => 'M', < 8 => (l = !l) ? 'L' : 'l', _ => (r = !r) ? 'R' : 'r' };
        ev.Add((k, p)); var q = Ras(p);
        if (held is { } h && !ButtonField.Hits(h, q.X, q.Y)) held = null;                       // verlassen
        if (k == 'L' && !B.Any(b => ButtonField.Hits(b, q.X, q.Y)) && !B.Any(b => b.Contains(q.X, q.Y))) model.Add(q); // daneben
        if (k == 'L' && B.Any(b => ButtonField.Hits(b, q.X, q.Y))) held = B.Last(b => ButtonField.Hits(b, q.X, q.Y));
        if (k == 'l' && held is not null) { model.Add(q); held = null; }
    }
    soll += model.Count;
    for (var part = 0; part < 6; part++, runs++) if (!Play(ev, part, new Random(seed * 31 + part)).SequenceEqual(model)) bad++;
}
Console.WriteLine($"Läufe {runs}, Klicks im Modell {soll}, Abweichungen {bad}");

List<(int, int)> Play(List<(char K, (int X, int Y) P)> ev, int part, Random z)
{
    var host = new ScreenHost(null!); var surface = new Surface(); var s = new Probe(host, B); host.Show(s); host.Draw(surface);
    var q = new InputQueue<char>(); var input = new InputState(); bool l = false, r = false; (int X, int Y) m = (0, 0);
    for (int i = 0, rest = 50; rest > 0; rest -= i < ev.Count ? 0 : 1)
    {
        for (var n = part switch { 0 => 99, 1 => 1, 2 => z.Next(3), 3 => z.Next(6), 4 => z.Next(1, 12), _ => z.Next(4) == 0 ? z.Next(20) : 0 }; n > 0 && i < ev.Count; n--)
        {
            (var k, m) = ev[i++]; (l, r) = (k is 'L' || l && k is not 'l', k is 'R' || r && k is not 'r');
            if (k == 'M') q.Move(m.X, m.Y);
            else if (k is 'L' or 'R') q.ButtonDown(k == 'L' ? MouseButton.Left : MouseButton.Right, m.X, m.Y);
            else q.ButtonUp(k == 'l' ? MouseButton.Left : MouseButton.Right, m);
        }
        input.Reset(); q.Next(true, l, r).CopyMouseTo(input, i < ev.Count ? ev[i].P : m, Ras); host.Update(input); // Abfrage ist neuer als die Ereignisse
        if (z.Next(4) > 0) host.Draw(surface);
    }
    return s.L;
}
sealed class Probe(ScreenHost h, Rect[] b) : Screen(h)
{
    public List<(int, int)> L = [];
    public override void Update(InputState i, GameActions a) { if (i.LeftClick) L.Add((i.MouseX, i.MouseY)); }
    public override void Draw(Surface s, GameView v) { foreach (var x in b) s.Buttons.Add(x); }
}
```

## 3. Ausgeführte Prüfungen

Head per `git rev-parse` bestätigt, Arbeitsbaum sauber, SDK 10.0.402, Originaldateien aus dem Referenz-Repo `6e5bcf26`. CI-Build auf dem Head grün.

| Lauf (`tools/pruefen.sh --schnell`) | bestanden | fehlgeschlagen | übersprungen |
|---|---:|---:|---:|
| Mit Originaldaten (`EM_REQUIRE_GAMEDATA=1`) | 6875 | 0 | 0 |

- **Tests nicht gelockert:** Unter `tests/` kommt nur die neue Datei hinzu (+396, −0 Zeilen); 6803 + 72 = 6875.
- **Rückmutationen** (getrennter Worktree, `MausereignisseKnopfTests`, unverändert grün):

| Befund | Rückmutation | rote Fälle |
|---|---|---:|
| R36-1 | `Move` ohne Rechteck · `Leaves` immer `false` · `CopyMouseTo` ohne `LeftTrail` | 16 · 20 · 20 |
| R36-1 | keine Prüfung im Bild des Drückens · `_earlyTrail` nicht übernommen | 8 · 2 |
| R36-2 | `ReleaseAt` auch vom rechten Loslassen | 6 |
| R36-2 | R+ im Bild von L- · L- im Bild von R+ | 6 · 3 |

  Ohne roten Fall bleibt nur `trail = null` beim linken Drücken; es wirkt allein nach einem nie gemeldeten Loslassen. Kein Befund.
- **Viele Bewegungen:** 10 000 Bewegungen je Bild über 1000 Bilder: 392 ms gesamt, Warteschlange höchstens 1 Eintrag, nach jedem Bild leer. Beide Tasten mit
  je 10 Wechseln/s und 20 Bewegungen je Bild über 100 000 Bilder: höchstens 1 Eintrag Rest, am Ende 0.
- **Verhalten wie bisher** (kurze Klicks, Listen, Schieber, Halten, Tasten, Text): je 20 000 Zufallsfolgen nur links bzw. nur rechts mit Tasten, Fokusverlust und
  `DropCompleted`, Eingabebilder von `main` und Head verglichen. Links bytegleich. Rechts gleich bis auf die Mausstelle im Bild des rechten Loslassens: Sie
  kommt jetzt aus der Abfrage statt aus dem Ereignis, gewollt nach R36-2.
- **Fokusverlust und `DropCompleted` mit Knöpfen:** 300 000 Läufe mit beidem zufällig eingestreut; kein Linksklick, den das Modell nicht kennt.
- **Gelesen:** `DesktopGame` überträgt nur noch mit `CopyMouseTo`; `Poll` entspricht dem bisherigen `QueueMouseChanges`; `SdlEvents.cs` und `InputExpiry.cs` unverändert.
- **Akzeptierte `[APPROX]`:** keine neuen. **Nicht geprüft:** echte Windows-Ereignisse im Fenster (Cloud ohne Bildschirm).
