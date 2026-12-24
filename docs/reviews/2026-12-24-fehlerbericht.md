# Erstreview PR #1442 – Spur `fehlerbericht`: Fehler im Spiel melden (F12)

Claude Code (Opus 5.6), frische Sitzung ohne Implementierungskontext, geplanter Lauf 24.12.2026.

- Base `be1541b92ec7703363e3f5fa82f7482b81644bb3` (= `main`), Head `372ef1d52285cdfc14a400f29d7287bd71b16cdc` (= Head des PR und der
  Übergabe; Checkout: `git rev-parse HEAD` = Head, `git status --porcelain` leer).
- Referenz-Repo erreichbar (`git ls-remote … HEAD` = `9e2df6d`). Mutationen und Proben nur in getrennten Arbeitskopien.

## 1. Merge-Empfehlung

**Nein** für Head `372ef1d`, wegen zweier P2 bei `tagesanfang.ems`: Ein verlangter Abnahmepunkt (Nachstellen führt zum selben Bildschirm)
scheitert an Tagen mit Nachrichtenleiste, und nach dem Start eines neuen Spiels liegt der Tagesanfang des alten Spiels im Bericht. Beides
führt beim Nachstellen in die Irre. Der übrige Teil hält: Das Fenster ändert weder Spielstand noch Zufall, keine Eingabe erreicht den
Bildschirm darunter, Ablage und Fehlerfälle stimmen. Kein P0/P1; nach dem Fixlauf genügt die Delta-Prüfung der Leitstelle.

## 2. Befunde

### FB-01 (P2) – Tagesanfang ohne Nachrichtenleiste: Nachstellen endet auf einem anderen Bildschirm

[`InputRecorder.cs`, Zeile 125–140](https://github.com/kaaasi/eishockey-manager-redone/blob/372ef1d52285cdfc14a400f29d7287bd71b16cdc/src/EishockeyManager.UI/BugReport/InputRecorder.cs#L125-L140)
sichert erst, wenn das Hauptmenü schon aufgebaut ist. `GameState.OnMainMenu` hat das Kennzeichen „neue Nachricht“ dann gelöscht
(`TakeNewMessage`). Nach dem Laden von `tagesanfang.ems` fehlt deshalb die Nachrichtenleiste, und ein protokollierter Klick darauf geht ins Leere.

Beleg, rot am Head (Test in `FehlerberichtTests`, mit dessen Hilfsmethoden `Loop`, `NextDay`, `ToMenu`, `Replay`):

```csharp
var host = NewGame(); var loop = new Loop(this, host); loop.Frame();
do { NextDay(loop); ToMenu(loop, host); loop.Frame(); } while (!((MainMenuScreen)host.Current!).NewsBarVisible);
for (var x = 10; x < 310 && host.Current is MainMenuScreen; x += 20) { loop.Click(x, 220); loop.Frame(); }
var dir = loop.Submit();
var replay = new ScreenHost(new Assets(TestGameData.Load()));
replay.Start(SaveGame.Load(File.ReadAllBytes(Path.Combine(dir, "tagesanfang.ems"))).Game!);
replay.Show(new MainMenuScreen(replay));
Replay(replay, Read(dir, "eingaben.txt"));
Assert.Equal(host.Current!.GetType(), replay.Current!.GetType()); // Expected: InboxScreen, Actual: MainMenuScreen
```

Schon der erste Tag mit Leiste genügt (Tag 21, ein Klick bei 10 | 220). In allen Bildschirmfoto-Abläufen zusammen wich das Bild
nach dem Laden an 87 von 836 Tagesanfängen ab, jedes Mal fehlte die Leiste. Auch `vortag.ems` ist betroffen. Der Bericht weist nicht darauf hin.
Der Spielstand selbst ist nach dem Laden gleich. Lösung offen, z. B. den Stand vor dem Aufbau des Menüs sichern; ein Hinweis allein erfüllt
die Abnahme nicht.

### FB-02 (P2) – Nach neuem Spiel enthält der Bericht Tagesanfang und Vortag des alten Spiels

[`BugReportCapture.cs`, Zeile 38–39](https://github.com/kaaasi/eishockey-manager-redone/blob/372ef1d52285cdfc14a400f29d7287bd71b16cdc/src/EishockeyManager.UI/BugReport/BugReportCapture.cs#L38-L39)
übernimmt `Today`/`Yesterday` ungeprüft. Verworfen werden sie erst im ersten Hauptmenü des neuen Spiels; die Frage zur
DEB-Pokal-Auslosung und die Auslosung selbst kommen davor.

Beleg, rot am Head:

```csharp
var d = FlowTests.CreateDriver(); var loop = new Loop(this, d.Host);
d.StartNewGame("Altspiel"); loop.Frame();
d.StopAtDebCupDraw = true;
d.StartNewGame("Neuspiel"); loop.Frame(); // DebCupDrawLiveScreen
var file = Path.Combine(loop.Submit(), "tagesanfang.ems");
Assert.True(!File.Exists(file) || SaveGame.Load(File.ReadAllBytes(file)).Game!.Managers[0].Name == "Neuspiel"); // „Altspiel“
```

Probe mit drei Spieltagen im alten Spiel: `spielstand.ems` = Neuspiel, Tag 0; `tagesanfang.ems` = Altspiel, Tag 10; `vortag.ems` =
Altspiel, Tag 7. `bericht.md` nennt das „Anfang des laufenden Tages (Saison 1993, Tag 10)“ neben „Datum … (Tag 0)“ und schickt den Leser
damit ins falsche Spiel. Gleiche Ursache auf dem Titelbild nach dem Spielende: „Spiel: keines geladen“, trotzdem „Anfang des laufenden Tages“.
Laden ist nicht betroffen, weil es im selben Bild ins Hauptmenü führt.

### P3

- **FB-03 – „Weiter mit einer Taste“ gilt nicht für Buchstaben.**
  [`BugReportWindow.cs`, Zeile 80](https://github.com/kaaasi/eishockey-manager-redone/blob/372ef1d52285cdfc14a400f29d7287bd71b16cdc/src/EishockeyManager.UI/BugReport/BugReportWindow.cs#L80)
  prüft nur `input.Keys` und Mausklicks. Nach dem Absenden `Q` gedrückt: Das Fenster bleibt stehen (Desktop unter Xvfb und Probe mit `Text = "a"`).
- **FB-04 – Schreibfehler ohne Ursache.** Zeile 212 zeigt höchstens zwei Zeilen. Bei „Access to the path 'C:\Program Files\Eishockey Manager
  Redone\Fehlerberichte\…' is denied.“ endet die Meldung nach „…Eishockey Manager“, „is denied“ fehlt (gerendert). Im Textfeld erscheinen
  außerdem `\`, `€`, `[` und `„` als „?“, `_` und `%` als Lücke; in `bericht.md` stehen sie richtig.
- **FB-05 – Ordner mit Apostroph bleibt teilweise stehen.**
  [`BugReportText.cs`, Zeile 81](https://github.com/kaaasi/eishockey-manager-redone/blob/372ef1d52285cdfc14a400f29d7287bd71b16cdc/src/EishockeyManager.UI/BugReport/BugReportText.cs#L81)
  schließt `'` aus: `Anonymize(@"Could not find 'D:\Spiele\Max's Ordner\em.exe'.")` ergibt `.../Max's Ordner\em.exe`. Programmordner,
  Arbeitsordner, Benutzerprofil und der angemeldete Name werden vorher ersetzt; betroffen sind nur andere Ordner.
- **FB-06 (Testlücke) – rechte Maustaste nach dem Schließen.** Mutation in `BugReportControl.cs`, Zeile 71 (`input.LeftDown || input.RightDown`
  → `input.LeftDown`): `FehlerberichtTests` bleibt 24/24 grün. Der Code selbst ist richtig.
- **FB-07 (Verdacht, nur gelesen) – Datei ablegen bei offenem Fenster.** `Window.FileDrop` in `DesktopGame.cs` füllt `_dropped` weiter. In der
  Meldung „Spielordner fehlt“ wirkt ein abgelegter Ordner deshalb nach dem Schließen des Berichtsfensters.

**Erwartet offen, bestätigt:** Ausreißer am Tageswechsel (Messung unten); Windows nicht ausprobiert, auch hier nicht.

## 3. Ausgeführte Prüfungen

`tools/pruefen.sh` (alle drei Läufe, SDK 10.0.402, Commit `372ef1d52285cdfc14a400f29d7287bd71b16cdc`): **bestanden**

| Lauf | bestanden | fehlgeschlagen | übersprungen |
|---|---:|---:|---:|
| Mit Originaldaten (`EM_REQUIRE_GAMEDATA=1`) | 5254 | 0 | 0 |
| Ohne Originaldaten (`EM_SKIP_GAMEDATA=1`) | 3236 | 0 | 940 |
| Pflichtlauf ohne Daten (scheitert wie gewollt) | 3237 | 2017 | 0 |

| Schwerpunkt | Eigene Prüfung und Ergebnis |
|---|---|
| (1) Keine Wirkung | Alle Bildschirmfoto-Abläufe, 1887 Stichproben auf 52 Bildschirmen (auch Live-Spiel, Torszene, WM, Spielende): F12, Tippen mit Klick, Absenden, ESC. Zustandsabdruck, Bild und Palette danach überall gleich, keine Ausnahme |
| (2) Bedienung | Desktop-Programm unter Xvfb mit echten Tasten und Klicks bis ins Hauptmenü: ESC schließt nur das Fenster (die Frage zur Auslosung darunter bleibt), keine Datei; Klick aufs Logo unter dem Fenster wirkt nicht; Enter, Strg+Enter richtig. Umlaute und 4000 Zeichen per Probe (4 ms je Bild) |
| (3) Ablage | Programmordner und Ausweichordner im Desktop-Programm; volle Platte (tmpfs 1 MB): keine Reste, dann Ausweichordner, ohne diesen `IOException`, die das Fenster meldet |
| (4) Inhalt | In allen Stichproben laden die `.ems` und ergeben erneut gesichert dieselben Bytes; `spielstand.ems` = direkt gesicherter Stand und `bild.png` ohne Fenster per Test und Mutation. Ausnahmen: FB-02 |
| (5) Personenbezug | Berichte aus Desktop und Proben gelesen: keine Benutzer-, Rechner- oder Pfadangaben; elf Pfadformen: FB-05 |
| (6) Nachstellen | Tests für Training und Live-Spiel grün; FB-01 rot |
| (7) Dauer | 300 Tageswechsel, Release, ohne Nebenlast: Median 26 ms, 95 % unter 58 ms, höchstens 155 ms, 22 über 50 ms; größter Stand 4,3 MB |
| (8) Grenzen | `git diff be1541b 372ef1d -- src/EishockeyManager.Core` leer; `Fehlerberichte/` in `.gitignore`; keine Bilder oder Spielstände im Baum |

**Mutationen** (`--filter FullyQualifiedName~FehlerberichtTests`): 15 von 16 rot – Stummschaltung nach dem Schließen, Schließbild an den
Bildschirm, Protokoll bei offenem Fenster, Ausweichordner, Aufräumen nach Schreibfehler, gleiche Sekunde, Fehlerbehandlung beim Senden,
Palette in `bild.png`, Vortag über Spielwechsel, Tagesanfang je Tag, Mausweg, Anonymisierung, Strg beim Absenden, Spieloption vor bzw. nach der
Sicherung geändert. Grün blieb nur FB-06.

**Nicht selbst geprüft:** Umbau-Nachweis (Schema, Verlauf, 445 Bilder) – Angabe aus dem PR; der Spielkern ist laut Diff unverändert.

**Akzeptiert:** keine neuen `[APPROX]`, alles `[REMAKE]`. Der Tag beginnt mit seinem ersten Hauptmenü (dokumentiert, Frage an den Nutzer in der
Übergabe). Im Modus „nur Weltkugel“ setzt der Laden-Dialog wie im Original zwei Felder der WM-Option neu (`_worldCupOptionSaved`,
`_worldCupOptionBackup`); das gilt für jedes Laden und ist kein Befund.
