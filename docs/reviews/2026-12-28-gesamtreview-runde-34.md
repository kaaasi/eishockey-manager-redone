# Gesamtreview Runde 34

Base `aa3787ef137c2cbc1cca7fe8a6a0bf619cd4361b` · Head `4e4ebfaac91d1247e6c9c5f80c41c9f86c258b3d` (`main`) · Umfang R34-D5 = B.

## 1. Merge-Empfehlung

**Ja** für diesen Head. Die geforderten Gegenproben und der Prüflauf mit Originaldaten sind grün. Die P3-Testlücke betrifft die Absicherung der Werbebuchungen in Folgesaisons.

## 2. Befunde

In den Gegenproben und in der Eingrenzung der Verhaltensänderungen wurde kein neuer Produktfehler festgestellt.

**P3 · Testlücke bei der Werbebuchung in Folgesaisons.**
In einer temporären Kopie bewirkte `_game.Season > GameState.FirstSeason ? 2 * income : income` als Buchungsbetrag eine Doppelbuchung ab der zweiten Saison.
Mit der mutierten Core-DLL im kopierten Testverzeichnis blieb `dotnet vstest EishockeyManager.Core.Tests.dll /TestCaseFilter:FullyQualifiedName~FourSeasonChanges_SponsoringStaysConsistent` in allen drei Fällen grün.
Die zusätzliche Sollbetragsprobe meldete in Saison 1994 ab Tag 17 dagegen 268.798 statt 153.524 Drittel-DM. Auf dem geprüften Head bleibt diese Probe grün.
[Buchung](https://github.com/kaaasi/eishockey-manager-redone/blob/4e4ebfaac91d1247e6c9c5f80c41c9f86c258b3d/src/EishockeyManager.Core/Finanzen/FinanceSponsors.cs#L498-L503) · [Mehrsaisontest](https://github.com/kaaasi/eishockey-manager-redone/blob/4e4ebfaac91d1247e6c9c5f80c41c9f86c258b3d/tests/EishockeyManager.Core.Tests/FinanceWerbungTests.cs#L332-L373)

**Erwartet offen, auf GitHub bestätigt** — #1407–#1412, #1414, #1428–#1430 und #1437.

## 3. Ausgeführte Prüfungen

Getrennter, sauberer Checkout des Heads, Base als Merge-Base bestätigt. SDK 10.0.402, Restore aus lokalem Paketcache (`NuGetAudit=false`).
Originaldaten aus dem Referenz-Repo bei `4ffe890941bb0d503b4b1bae177e37e88362a280`. Build Release mit Warnungen als Fehler.

| Gegenprobe | Ablauf und Ergebnis |
|---|---|
| #1379 — FILE84 Tag 1 | `VerlaufFile84ZuegeTests.Tag1_GanzerSaisonwechsel_AlleZuegeGleich`, mit Börsentag je Manager, Originallistenrunden und Meisterschaftsrest für Manager 1. 15.838 rand- und 2.425 lrandom-Züge gleich. Endzustand `0x0311BF45` / `1.277.975`. |
| #1390, #1394 — WM-Kader | `WmTagMitschnittTests.Tag07_Auto_WmTag_ZuegeUndFelderWieAuto08` und `WmKandidatenlisteTests.Auto_OhnePoolplaetzeAb180` (FILE44, FILE77). Dazu `WeltkugelZweiteSaisonTests.Auto_KaderWieImOriginal`. Der Mitschnitt stimmt in 1.848 rand- und 11.260 lrandom-Zügen überein. PURVES in der Auto-Aufstellung, Poolsätze ab 180 ausgeschlossen. Original-AUTO08 mit `emtool hok import` → `hok export` → erneut importiert und exportiert. `hok diff --alle` ohne Feldabweichung zum Original, die beiden Exporte mit `cmp` bytegleich. |
| #1462 — Schema 76 | `ScrollingOptionTests.StandDesVorgaengerschemas_LaedtMitAn` mit zwei Managern. Die Zusatzprobe lädt vier echte EMS aus `fehlerberichte/2026-12-25_*/` mit Scrolling an und prüft die bytegleiche EMS-Rundreise in Schema 77. |
| Rücksprung einer UI-Aktion | `TeamManagerSessionTests.Taktik_VerlassenSpringtBeiFehlerGanzZurueck` verlässt die Nationalteam-Taktik per Rechtsklick und löst den Fehler in der zweiten Teilaktion aus. Verworfener Stand war verändert, wiederhergestellter Stand bytegleich, genau ein Rücksprung. |
| #1480 — zwei Manager | `OptionsverfallHinweisTests.MehrereManager_JederSeineEineFrage` und `OptionsverfallTests.MehrereManager_JederNurAmEndeSeinesZugs` bestätigen je Hinweis und Zugende die eigenen Optionen. |

Die Tests liefen je Projekt mit `EM_REQUIRE_GAMEDATA=1 dotnet test <Testprojekt> -c Release --no-build --filter FullyQualifiedName~<Testname>`. Die Zusatzproben liefen mit den Release-Assemblies des Heads.

- **Saison und Weltkugel** — Saisonschleife je Manager, Rückkehr aus Leihe/Markt und WM-Übergang gegen die Verlaufstests. In „nur Weltkugel“ entfallen die Vereinsprämien, die Konto-Setzung für Satz 0 am Tabellenende bleibt an die Oberliga-Bedingung gebunden. Ladeproben prüfen den einmaligen WM-Etat. [Saisonabschluss](https://github.com/kaaasi/eishockey-manager-redone/blob/4e4ebfaac91d1247e6c9c5f80c41c9f86c258b3d/src/EishockeyManager.Core/Saison/SeasonFlow.SeasonFinish.cs#L95-L124)
- **Aktionskatalog** — Stichprobe vor/nach #1447 in Werbung, Finanzen, Transfer, Aufstellung und Taktik. Gleiche Kernaufrufe, Verweise werden am laufenden Stand aufgelöst. `Katalog*`, `AktionskatalogTests`, `SperreTests` und UI-Rücksprungproben decken Transaktionsgrenze, Spielstandwirkung, Verweise nach Rücksprung und Schreibwegsperre ab. Hauptmenüaufbau und Live-Tageslauf nutzen die vorgesehenen Session-Ereignisse. [GameSession](https://github.com/kaaasi/eishockey-manager-redone/blob/4e4ebfaac91d1247e6c9c5f80c41c9f86c258b3d/src/EishockeyManager.Core/Spielstand/GameSession.cs#L59-L138)
- **Laden/Speichern** — HOK-Modulaufrufe und Reihenfolge geprüft, darunter Spielwerte, Kader/Pool, WM, Wettbewerbe, Saison, Statistik, Finanzen und Meldungen. `OriginalExportRoundTripTests` und `WmPoolfelderTests` ergänzen den konkreten AUTO08-Rundlauf. EMS vor Schema 76 mit Versionsmeldung abgelehnt. [HOK-Import](https://github.com/kaaasi/eishockey-manager-redone/blob/4e4ebfaac91d1247e6c9c5f80c41c9f86c258b3d/src/EishockeyManager.Core/Originalstand/OriginalImport.cs#L373-L423) · [HOK-Export](https://github.com/kaaasi/eishockey-manager-redone/blob/4e4ebfaac91d1247e6c9c5f80c41c9f86c258b3d/src/EishockeyManager.Core/Originalstand/OriginalExport.cs#L197-L229) · [EMS-Lader](https://github.com/kaaasi/eishockey-manager-redone/blob/4e4ebfaac91d1247e6c9c5f80c41c9f86c258b3d/src/EishockeyManager.Core/Spielstand/SaveGame.Reader.cs#L39-L49)
- **Werbung und Geld** — Banden feldweise nach Betrag sortiert, Eistafel 2 mit eigener Angebotsreihe, Monatsabrechnung nach dem Verfall am Zugende. Zusatzprobe über je vier Saisonwechsel, mit und ohne Annahme von Trikotangeboten. Je 26 einzeln erreichte Monatsabschlüsse mit exakter Übereinstimmung von Buchungsdelta und vorgemerkten Einnahmen in Drittel-DM (Zinsertrag 0, Testkontostand vor jedem Zug gestützt), je 193 Schritte ohne Monatsabschluss und ohne Sponsorenbuchung. [Werbeverträge](https://github.com/kaaasi/eishockey-manager-redone/blob/4e4ebfaac91d1247e6c9c5f80c41c9f86c258b3d/src/EishockeyManager.Core/Finanzen/FinanceSponsors.cs#L431-L464) · [Zugende](https://github.com/kaaasi/eishockey-manager-redone/blob/4e4ebfaac91d1247e6c9c5f80c41c9f86c258b3d/src/EishockeyManager.Core/Ablauf/GameState.HotSeat.cs#L31-L39) · [Monatsabschluss](https://github.com/kaaasi/eishockey-manager-redone/blob/4e4ebfaac91d1247e6c9c5f80c41c9f86c258b3d/src/EishockeyManager.Core/Ablauf/GameState.Manager.cs#L270-L330)
- **Aufstellautomatik** — `AutomatikSpieltagTests` und `AutomatikImSpielTests` prüfen beide Schalterstellungen, Live-Eingriff, EMS-Laden im Spieltag, Abbruch und Wirkung danach. Im Spiel zeigt die Taktik „MANUELL“ und die Eingriffe lassen die gesicherte Einstellung bestehen. [Aufstellung im Spiel](https://github.com/kaaasi/eishockey-manager-redone/blob/4e4ebfaac91d1247e6c9c5f80c41c9f86c258b3d/src/EishockeyManager.Core/Kader/Squad.Lineup.InMatch.cs#L34-L38)
- **Berichte und rollende Werte** — `FehlerberichtTests`, `AbsturzberichtTests`, `WerteRollenTests` geprüft. F12 unterbricht die Eingabe, Berichte serialisieren den Stand lesend, der Rücksprungstand entspricht dem Bericht. Aufgeschobene Klicks greifen nach der Walze, links vor rechts. Bandenpfeile separat geprüft. [F12](https://github.com/kaaasi/eishockey-manager-redone/blob/4e4ebfaac91d1247e6c9c5f80c41c9f86c258b3d/src/EishockeyManager.Desktop/DesktopGame.cs#L145-L158) · [Absturzbericht](https://github.com/kaaasi/eishockey-manager-redone/blob/4e4ebfaac91d1247e6c9c5f80c41c9f86c258b3d/src/EishockeyManager.UI/BugReport/CrashReport.cs#L134-L155) · [Walze](https://github.com/kaaasi/eishockey-manager-redone/blob/4e4ebfaac91d1247e6c9c5f80c41c9f86c258b3d/src/EishockeyManager.UI/ValueRoll.cs#L85-L111)

`NuGetAudit=false UseSharedCompilation=false DOTNET_PROCESSOR_COUNT=2 tools/pruefen.sh --schnell` am exakten Head.
Gefilterte Läufe zusätzlich 396 Core- und 162 UI-Fälle, jeweils vollständig grün.

| Lauf | bestanden | fehlgeschlagen | übersprungen |
|---|---:|---:|---:|
| Mit Originaldaten (`EM_REQUIRE_GAMEDATA=1`) | 5645 | 0 | 0 |

**Akzeptierte `[APPROX]` im Prüfbereich** — ausgelassene Poolschleifen nach der letzten Saison, HOK-Vorgaben für unbelegte Felder sowie Klickmerker des Bandenpfeils bei losgelassenem und erneut gedrücktem Knopf.
Beschlossene Abweichungen im Ablauf berücksichtigt, darunter kein neuer WM-Etat beim Laden, eigene Reihe der zweiten Eistafel und Verfallhinweis.

**Grenzen** — reiner Dateischnitt, vollständiger Pixel-/DOS-Eingabevergleich und Einzelprüfung sämtlicher HOK-Restfelder außerhalb des engen Umfangs.
Die zusätzliche Sollbetragsprobe bewertet Schritte mit höchstens einem Monatsabschluss.
