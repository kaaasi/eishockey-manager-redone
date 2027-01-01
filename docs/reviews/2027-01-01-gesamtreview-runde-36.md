# Gesamtreview Runde 36 · Testversion 0.92

Agent **ChatGPT (GPT-6.2 Sol laut Auftrag)** · 01.01.2027

Base `33304764e5d0d47831f14f82fa5e862c462f114d` · Head `5026f1069d25fccfad7c2f9f299cadf58ed3343f` (`main`).

## 1. Merge-Empfehlung

**Nein für diesen Head.** Eine Rückfrage kann einen Spielstand löschen, obwohl der Spieler die Bestätigung durch Herausziehen abgebrochen hat. Außerdem kann die rechte Maustaste einen Linksklick verschlucken oder auslösen. Beide Fälle betreffen die Eingabekette aller grauen Knöpfe, einschließlich der Rückfragen beim Sichern.

## 2. Befunde

- **P1 · R36-1 · Herausziehen kann einen Spielstand löschen.** Bei gedrückter linker Taste werden zwei aufeinanderfolgende Bewegungen zusammengefasst. Zieht man aus „Mach schon!“ heraus und vor dem nächsten Update wieder hinein, bestätigt Loslassen trotz des Abbruchs. Im Laden-Dialog eine Kopie `WEG.ems` wählen, „LÖSCHEN“ öffnen, „Mach schon!“ drücken, dann die Ereignisse *raus → zurück → links los* im selben Update einspeisen. Mit `ScreenDriver` und der unten gezeigten Eingabeübertragung gemessen: Datei nach dem Drücken vorhanden, nach dem abgebrochenen Klick gelöscht. Soll: Datei und Rückfrage bleiben. [InputQueue.cs:77](https://github.com/kaaasi/eishockey-manager-redone/blob/5026f1069d25fccfad7c2f9f299cadf58ed3343f/src/EishockeyManager.UI/InputQueue.cs#L77-L81) · [SaveLoadScreen.cs:772](https://github.com/kaaasi/eishockey-manager-redone/blob/5026f1069d25fccfad7c2f9f299cadf58ed3343f/src/EishockeyManager.UI/Screens/SaveLoad/SaveLoadScreen.cs#L772-L787)
- **P2 · R36-2 · Rechtes Loslassen ersetzt die linke Klickposition.** `Next` übernimmt beide Loslassereignisse in dasselbe `ReleaseAt`. Links auf dem Knopf loslassen, Maus wegbewegen, rechts draußen loslassen → 0 statt 1 Klick. Links draußen loslassen, rechts innen loslassen → 1 statt 0 Klick. [InputQueue.cs:154](https://github.com/kaaasi/eishockey-manager-redone/blob/5026f1069d25fccfad7c2f9f299cadf58ed3343f/src/EishockeyManager.UI/InputQueue.cs#L154-L162) · [DesktopGame.cs:169](https://github.com/kaaasi/eishockey-manager-redone/blob/5026f1069d25fccfad7c2f9f299cadf58ed3343f/src/EishockeyManager.Desktop/DesktopGame.cs#L169-L182)
- **P3 · Testlücke · Beide Ereignisfolgen fehlen in der Knopfprüfung.** Der Rückkehrtest verteilt Bewegung und Rückkehr auf getrennte Updates. Die Tests zum Wegspringen nach dem Loslassen verwenden nur links. Beide Folgen auf der Ebene `InputQueue → ButtonField` abdecken und für R36-1 die Datei im Löschdialog prüfen. [KnoepfeLoslassenTests.cs:89](https://github.com/kaaasi/eishockey-manager-redone/blob/5026f1069d25fccfad7c2f9f299cadf58ed3343f/tests/EishockeyManager.UI.Tests/KnoepfeLoslassenTests.cs#L89-L107) · [Wegspringen](https://github.com/kaaasi/eishockey-manager-redone/blob/5026f1069d25fccfad7c2f9f299cadf58ed3343f/tests/EishockeyManager.UI.Tests/KnoepfeLoslassenTests.cs#L299-L322)

Ausführbare Kurzprobe für beide Folgen. Vom Repo aus `dotnet new console -o /tmp/r36-klick --no-restore` und `dotnet add /tmp/r36-klick reference src/EishockeyManager.UI/EishockeyManager.UI.csproj` ausführen. Den folgenden Inhalt als `/tmp/r36-klick/Program.cs` speichern und `NuGetAudit=false dotnet run --project /tmp/r36-klick -c Release -- "$PWD/gamedata"` ausführen. Ausgabe auf dem Head `1, 0, 1, False`, Soll `0, 1, 0, True`.

```csharp
using EishockeyManager.Core;
using EishockeyManager.Formats;
using EishockeyManager.UI;
using EishockeyManager.UI.Screens.SaveLoad;
using EishockeyManager.UI.Testing;
foreach (var fall in new[] { 0, 1, 2 })
{
    var q = new InputQueue<char>();
    var buttons = new ButtonField();
    buttons.Add(new Rect(20, 30, 57, 12));
    var innen = (25, 35);
    var aussen = (200, 200);
    if (fall != 0) { q.ButtonDown(MouseButton.Right, 25, 35); Bild(false, true); }
    q.ButtonDown(MouseButton.Left, 25, 35);
    var klicks = Bild(true, fall != 0);
    if (fall == 0) { q.Move(200, 200); q.Move(25, 35); }
    if (fall == 2) q.Move(200, 200);
    q.ButtonUp(MouseButton.Left, fall == 2 ? aussen : innen);
    if (fall == 1) { q.Move(200, 200); q.ButtonUp(MouseButton.Right, aussen); }
    if (fall == 2) { q.Move(25, 35); q.ButtonUp(MouseButton.Right, innen); }
    Console.WriteLine(klicks + Bild(false, false) + Bild(false, false));

    int Bild(bool links, bool rechts)
    {
        var f = q.Next(true, links, rechts);
        var (x, y) = f.Position(aussen);
        var i = new InputState { MouseX = x, MouseY = y, LeftClick = f.LeftClick,
            LeftDown = f.LeftDown, RightClick = f.RightClick, RightDown = f.RightDown };
        buttons.Filter(i);
        return i.LeftClick ? 1 : 0;
    }
}

var ordner = Directory.CreateTempSubdirectory("em-r36-");
try
{
    var d = ScreenDriver.Create(GameData.Locate(args[0]));
    SaveContext.For(d.Host).Directory = ordner.FullName;
    SaveContext.For(d.Host).AutoSaveOverride = false;
    d.StartNewGame();
    var datei = Path.Combine(ordner.FullName, "WEG.ems");
    SaveFiles.WriteAtomic(datei, SaveGame.Save(d.Game));
    d.OpenTile("Laden");
    d.Type("weg");
    d.Click(SaveLoadScreen.DeleteButton.X + 5, SaveLoadScreen.DeleteButton.Y + 5);
    if (d.Host.Current is not SaveLoadScreen { IsConfirming: true })
        throw new InvalidOperationException("Löschfrage fehlt");
    var (x, y) = (OriginalDialog.LeftButton.X + 5, OriginalDialog.LeftButton.Y + 5);
    var q = new InputQueue<char>();
    q.ButtonDown(MouseButton.Left, x, y);
    Bild(true);
    if (!File.Exists(datei))
        throw new InvalidOperationException("Datei schon beim Drücken gelöscht");
    q.Move(200, 235);
    q.Move(x, y);
    q.ButtonUp(MouseButton.Left, (x, y));
    Bild(false);
    Console.WriteLine(File.Exists(datei));

    void Bild(bool links)
    {
        var f = q.Next(true, links, false);
        d.Frame(i => { (i.MouseX, i.MouseY) = f.Position((200, 235));
            (i.LeftClick, i.LeftDown) = (f.LeftClick, f.LeftDown); });
    }
}
finally { ordner.Delete(recursive: true); }
```

## 3. Ausgeführte Prüfungen, Entscheidungen und Restbereiche

- Exakter Head im separaten, vor dem Test sauberen Worktree. SDK 10.0.402, Originaldateien und DOS-Stände aus dem Referenz-Repo `6e5bcf26`. Online-Restore meldete `NU1900`. Offline-Restore mit lokalem Paketcache und `NuGetAudit=false`, danach `NuGetAudit=false tools/pruefen.sh --schnell`. Build und Kommentarprüfung grün.
- Gezielt `EM_REQUIRE_GAMEDATA=1 dotnet test tests/EishockeyManager.Core.Tests -c Release --no-build --filter 'FullyQualifiedName~MannschaftFundeTests|FullyQualifiedName~StufenTests|FullyQualifiedName~VerlaufFile94Tests|FullyQualifiedName~ShootoutReporterDrawsTests|FullyQualifiedName~PlayoffAufstiegGemeinsamerTerminTests|FullyQualifiedName~PlayoffShootoutScoreTests|FullyQualifiedName~TorhueterwertTests|FullyQualifiedName~TransferMultiSeasonTests|FullyQualifiedName~TagesabschlussStadionTests|FullyQualifiedName~FinanceWerbungTests'`.
- UI ebenso mit `tests/EishockeyManager.UI.Tests` und Filtern `KnoepfeLoslassenTests`, `FensterBedienungTests`, `SaveLoadScreenTests`, `SaveLoadZeilenTests`, `SetupNurWeltkugelTests`, `VertragMarktFundeTests`, `TaktikImSpiel`, `FundeResteUiTests` und `VereinsbildschirmeOriginalTests`. Zusätzlich `Replay_AtMostThreeTimes_SameScene_EqualsWithoutReplay`.

| Lauf | bestanden | fehlgeschlagen | übersprungen |
|---|---:|---:|---:|
| Mit Originaldaten (`EM_REQUIRE_GAMEDATA=1`) | 6803 | 0 | 0 |
| Gezielter Kernlauf | 198 | 0 | 0 |
| Gezielter Oberflächenlauf | 320 | 0 | 0 |
| Torszenen-Wiederholung | 1 | 0 | 0 |

**Vier Gegenbeispiele**

- **Training:** Eigener gemischter Plan und 28× „Special“ auf Level 5 bleiben je 60 Trainingstage erhalten. Dazu Mehrsaisonprüfung mit aktivem und passivem Manager.
- **Taktik:** `Blockreiter_DannSemi_BehaeltEigeneWerte` prüft Einsatz und Angriff mit Reiterwechsel, Rückkehr und Spielstand. `Automatik_ImHalt_WirktErstImNaechstenSpiel` und `GewaehlterBlock_ErreichtDasLaufendeSpiel` prüfen den Live-Eingriff an `FILE73.HOK`. Die Zusatzprobe führte „AUTOM.“ → Block 2 → „SEMI“ im selben Halt aus. Einsatz und Angriff blieben auch nach der nächsten Spielminute erhalten.
- **Spielstand:** Eingefrorene Stufe 81 `saisonmitte` und `weltkugel` entpackt und geladen, per `GameSession.Continue` über den Tageswechsel, per `SaveFiles.WriteAtomic` gesichert, mit Stufe 82 geladen und bei jeweils einem weiteren `Continue` bytegleich zum ununterbrochenen Lauf. `StufenTests` prüfen vier Saisonwechsel und leere/belegte Reiter je Manager und Bundestrainer.
- **Knöpfe:** Loslassen mit sofortigem Wegspringen wirkt in den Einzelklick-Proben genau einmal. Ziehen und Loslassen außerhalb bricht ab. Für schnelle kombinierte Ereignisse siehe R36-1 und R36-2.

**Risikoproben und Entscheidungen**

- `VerlaufFile94Tests` prüft mit DOS-Ständen beide Zufallsströme und Zustandsblöcke, insbesondere Marktpreise/-gehälter (TAG05/07), gemeinsame Minuten von Play-offs und Aufstiegsrunden (TAG55/57), Penaltyschießen (TAG56) und Satznummern am Saisonwechsel (TAG60). Mehrsaisonproben decken Finanzen, Stadion und Kader-/Marktwechsel ab.
- `python3 tools/reverse-engineering/abgleich/r36_regeln.py gamedata/em.exe "$EM_SAVEGAMES"` bestätigt u. a. Ergebnisbytes des Penaltyschießens inklusive Tore, Rechtsklick in „nur Weltkugel“ und den Gegentorzähler (Sättigung 255). `python3 tools/reverse-engineering/abweichungen/r36_funde_live.py gamedata/em.exe` bestätigt im geprüften Fall mit Darstellung 0 und Tempo unter 70 die 4/3 Reporter-Züge je Manager-/Computerschuss und die Neuzählung des Managerwerts nach gezeigten Ligapaarungen.
- `emtool screens gamedata <Ziel> speichern`: Listenrahmen, Spalten und Knopfleiste visuell gegen `pixel_laden.png` geprüft. Die Auswahl bleibt bei der Ladefehlermeldung hervorgehoben. Die Dialogtests prüfen Abbruch, Überschreibschutz, atomaren Schreibfehler und bestätigtes Löschen.
- **R36-E1** im Code bestätigt: kein Stadionausbau bei negativem Konto, Anzeige aller gespielten Pokalendspiele, Tendenz je Tabellenansicht und Schutz eigener Taktikwerte bei Reiterwechsel und „2 Reihen“. **E2** bestätigt durch Dialog- und Bildprobe. **E3** durch Szenenwiederholung mit unverändertem Zufallszustand. **E4** durch Originalnachbildung und Test der gezielt geleerten Zeile.
- **R36-E5** bestätigt durch `TorhueterwertTests`: Gegentore bleiben gespeichert und beeinflussen weder Preis noch Gehalt im Spiel. Die Originalformel ist über den internen Vergleichsimport erreichbar, normaler HOK-Import und Laden verwenden die Remake-Regel. Bekannte Testlücke für `ListPrice`/`PriceWithOffer` siehe #1604. **E6** Vertragsfelder beim Herausziehen unverändert. **E7** Fremdendungen in Laden/Sichern gesperrt. [Entscheidungen](../arbeitspakete.md) · [#1588](https://github.com/kaaasi/eishockey-manager-redone/issues/1588) · [#1604](https://github.com/kaaasi/eishockey-manager-redone/issues/1604) · [#1614](https://github.com/kaaasi/eishockey-manager-redone/pull/1614)
- **Erwartet offen bestätigt:** #1276, #1361, #1414, #1604, #1605 sowie „nach v1.0“ (#1148, #1169–#1172). NUC 9 meldet den Einfluss der Leertaste im Remake und Original. Der Einfluss von Taktik auf/zu ohne Eingabe bleibt im Original unklar und ist Gegenstand der Folgemessung Optiplex 4 in #1588.
- **Bekannte `[APPROX]`** u. a. Anzeigereihen-Merker und Sonder-Ergebnisbytes im Live-Spiel, Tendenz-Ersatzwert im Spielerkader, DOS-Pfadanzeige und Zufallssaat beim HOK-Import.
- **Ausstehende Praxisproben:** native Windows-Ereignisse, echter voller USB-Datenträger und hörbarer Ton. Die Mausfolgen oben speisen die vom Desktop verwendete Warteschlange direkt; die Dateisystemfehler laufen als Simulation.
