# Review: PR #1274 (Spur `zufall-regeln`, Erstreview) und Prozess-PR #1281

Base `ba35cf0238e1d231af58a67acd58e1190b178dd6` · Head #1274 `02b1c423f000cf52ea5558374dfcd0778fba023c` · Head #1281
`0b1cde621823d01f5403122875cad9e5daf9f242` · Reviewer: Claude Code (geplanter Lauf, Opus 5.5), nicht an der Spur beteiligt.
Checkout nachgewiesen: `git rev-parse HEAD` = Head, `git status --porcelain` leer.

## 1. Merge-Empfehlung

- **#1274: Nein** für genau diesen Head – ein P2 (Z-01): Die Einträge in die Bestenliste beim Saisonwechsel (em.exe 0x56647)
  ziehen im Original aus dem gemeinsamen rand-Strom; das Remake zieht dort nichts und markiert das nicht. R31-E1 = D deckt
  nur das Öffnen der Bestenliste ab. Ansonsten belastbar: alle Gegenbeispiele und Rückschaltproben rot, Stichproben der
  Zugstellen stimmen mit em.exe, Schema 70 verlustfrei, alle drei Läufe von `tools/pruefen.sh` grün.
  Behebung klein: entweder Leitstelle/Nutzer dehnen R31-E1 = D auf 0x56647 aus (dann nur `[APPROX]` am Aufruf, Delta-Prüfung
  der Leitstelle) oder der Eintrag wird Kernereignis des Saisonwechsels aus `GameState.OriginalRandom`.
- **#1281: Ja.** Der Wortlaut deckt R31-E1 = D (Kommentar der Leitstelle in #1274) und passt zum Code von #1274:
  `GameState.OnDebCupDrawLive` zieht nur mit „Aber klar“, `LiveClock.ForGame` zieht erst in `Minute`/`ReporterWinks`, Öffnen
  zieht nicht (`DebCupDrawFlowTests`: „Kein Gedanke“ und Öffnen ohne Änderung des Fingerabdrucks). Das Endspiel-Aufdecken
  (`CupDrawStep.Reveal`) ist keine Benutzerwahl, sondern Teil des Saisonablaufs, und braucht keine Ausnahme. Nur zusammen mit
  #1274 mergen.

## 2. Befunde

**Z-01 (P2) – Bestenliste beim Saisonwechsel zieht im Remake nicht aus dem gemeinsamen Strom, ohne `[APPROX]`.**
[`SeasonEndSummaryScreen.cs:129`](https://github.com/kaaasi/eishockey-manager-redone/blob/02b1c423f000cf52ea5558374dfcd0778fba023c/src/EishockeyManager.UI/Screens/SeasonEndSummaryScreen.cs#L129),
[`Highscore.cs:374`](https://github.com/kaaasi/eishockey-manager-redone/blob/02b1c423f000cf52ea5558374dfcd0778fba023c/src/EishockeyManager.Core/Highscore.cs#L374), `:401`.
Original (Nachbildung über die Bytes, `python3 tools/reverse-engineering/disasm.py em.exe 0x56636 0x56672` und `… 0x5D90D 0x5D9C0`):
```
0056644 b001 mov al,0x1 / 0056647 call 0x140:0x7a ; -> 0x5d90d   (je Manager, Schleife [0xa70e] < [0x386])
0056650 call 0x100:0x5c ; -> 0x3fb47
005D915 cmp word [0x256],0 ; jnz → 005D958 … call 0x5d4c2 (Eintrag je Manager) ; call 0x5d73d ; Schleife bis [0x386]
005D97A cmp byte [bp+0x6],0 ; jz … (Argument 1 → zurück ohne Anzeige)
```
Bei aktiver Bestenliste (`[0x256]` ≠ 0) baut der Saisonwechsel also M × M Einträge; jeder rechnet die Punkte 0x5D04F mit der
Werbebewertung 0x3F833 (Zugkarte: `random` 0x3F8F3, 0x3F909 „immer“, weitere bedingt) und den Spielerwerten 0x4A0F9 – alles
aus dem rand-Strom (Zugkarte Teil 3, Schritt 15 „Highscore 0x5D90D“; Teil 4 A061). Remake: erfolglose Codesuche
`grep -rn "HighscoreRules\.\(Update\|Entry\|Inputs\|Score\)" src/EishockeyManager.Core` → nur Highscore.cs selbst; einziger
Saisonwechsel-Aufrufer ist der Bildschirm (`SeasonEndSummaryScreen.cs:129` → `HighscoreStore.Record` → `HighscoreRules.Inputs`),
der mit `OriginalRandom.FromState((uint)club.Index)` eigene Ströme nimmt. Ab dem ersten Saisonwechsel mit Bestenliste laufen
Original und Remake damit zugverschieden (Ziel R31-D2 = A, Verlaufsvergleich). Das `[APPROX]` in `Highscore.cs:370–373` nennt
nur das Öffnen (0x5D90D über die Kachel), R31-E1 = D ebenso. Der Protokolltest kann fehlende Züge nicht sehen (Z-02).

**Z-02 (P3) – `ZugprotokollTests` prüft die Zugfolge im Saisonwechsel und innerhalb eines Schritts nicht.**
[`ZugprotokollTests.cs:47–64`](https://github.com/kaaasi/eishockey-manager-redone/blob/02b1c423f000cf52ea5558374dfcd0778fba023c/tests/EishockeyManager.Core.Tests/Random/ZugprotokollTests.cs#L47).
Rückschaltprobe „einen Zug vertauschen“: Ligamischung vor Ländermischung in `SeasonFlow.cs` (beide lrandom, 0x35EDD) →
`ZugprotokollTests` und `SaisonwechselSatzfolgeTests` **grün** (10/10); rot nur die Abdrücke in
`SpielberechnungAnschlussTests` (3 Fälle). Der Saisonwechsel-Test prüft nur Bereich = „Saisonwechsel“ (ganzer Aufruf liegt darin)
und Strom/Grenzen gegen die CSV. Vorschlag: Unterbereiche nach Schritt 15 der Zugkarte (Ranglisten, 0x56275, Highscore,
Wanderung, Mischung, Saisonende, Sommerpause, Wettbewerbe …) mit Reihenfolgeprüfung wie `DayOrder`. Schrittvertauschung im
Tag (Wanderung hinter Takt) wird erkannt (rot).

**Z-03 (P3) – veralteter Klassenkommentar** [`ScreensOpenNoRandomTests.cs:12–15`](https://github.com/kaaasi/eishockey-manager-redone/blob/02b1c423f000cf52ea5558374dfcd0778fba023c/tests/EishockeyManager.UI.Tests/ScreensOpenNoRandomTests.cs#L12):
„Der Zufall der Darstellung (A061, A271, A274, A438, A452) zieht nicht aus dem Strom“ – nach R31-E1 = D gilt das nur noch für
A061 (und für das bloße Öffnen). Beleg: `DebCupDrawFlowTests.AnswerYes_…_DrawsOnlyRevealOrder`,
`LiveGameReporterUiTests.MatchDayThroughLiveScreen_WinkDrawsShiftState` (beide grün, ziehen).

**Erwartet offen – bestätigt:**
- `[APPROX]` Computerkader-Ströme (`ComputerSquadRandom`, `SquadSetup.ComputerSquadSource`) und Promille-Würfe
  (`ComputerSquadChance`); im Protokoll als `ComputerSquadScope` ausgenommen.
- `[APPROX]` Zeitpunkt der Aufdeckzüge (Original hinter der Ziehung, Remake mit der Antwort; Endspiel im Kern wie Original) und
  Reporter-Zwinkern nach statt in der Minutenrechnung (`LiveClock.ReporterWinks`).
- Bestenliste eigene Quelle beim Öffnen (A061, R31-E1 = D) – aber siehe Z-01 für den Saisonwechsel.
- **#1272 nicht erledigt:** P3-1 besteht weiter in neuer Form (`BorlandRandom.Next` kürzt Grenzen stumm auf 16 Bit,
  [`Rng.Original.cs:42`](https://github.com/kaaasi/eishockey-manager-redone/blob/02b1c423f000cf52ea5558374dfcd0778fba023c/src/EishockeyManager.Core/Rng.Original.cs#L42));
  P3-2 weiter über Saatwechsel statt Beschränkung auf Vereinsspiele (`SpielberechnungAnschlussTests.cs:321` „Saat 9 statt 6“);
  P3-3 Spanne in `LeaguePenaltyMinutesTests` unverändert. Issue bleibt offen.
- `SaisonendeVertragsablaufPoolTests` Saat 4: nicht untersucht (Wechsel auf Saat 3 mit Begründung im Test).

Weitere Beobachtung (kein Befund): `SpielberechnungTests.cs:178` senkt die Untergrenze von 0,090 auf 0,085 mit Begründung
(aufeinanderfolgende Borland-Züge korreliert); vertretbar.

## 3. Ausgeführte Prüfungen

Umgebung: SDK 10.0.402 aus Release `claude-werkzeuge`, Originaldaten aus `kaaasi/eishockey-manager-referenz` (`ls-remote` ok).

`tools/pruefen.sh` (alle drei Läufe, Head `02b1c42`, Ergebnis: bestanden; Build mit Warnungen als Fehler und
`kommentarpruefung.py` ohne Treffer):

| Lauf | bestanden | fehlgeschlagen | übersprungen |
|---|---:|---:|---:|
| Mit Originaldaten (`EM_REQUIRE_GAMEDATA=1`) | 4524 | 0 | 0 |
| Ohne Originaldaten (`EM_SKIP_GAMEDATA=1`) | 3018 | 0 | 780 |
| Pflichtlauf ohne Daten (scheitert wie gewollt) | 3019 | 1505 | 0 |

Gegenbeispiele und Rückschaltproben (je Mutation eigener Build in einer Kopie des Heads, `dotnet test … --filter`,
`EM_REQUIRE_GAMEDATA=1`; danach zurückgesetzt):

| Probe | Mutation | Ergebnis |
|---|---|---|
| #1261 Meldung 0x073AB | `game.NotifyAbout(seller, …)` in `AdvanceBids` entfernt | rot: `Gebot_LegtMeldungBeimVerkaeuferAn`, `Verfall_LoeschtGebotUndMeldung` |
| #1261 Datumswurf 0x4B33E | `RollMessageDate()` in `Post` entfernt | rot: `Nachricht_ZiehtDatumswurf_AuchBeiVollemSpeicher` |
| #1268 Gruppe ab 30 (0x30906) | `TableGoals` ohne Abzug | rot: 5 von 7 `GruppenToreMarkeTests` |
| `SpielkernQuellenTests` Core | Feld `System.Random` in `HighscoreRules` | rot: 2 von 3 (Typen, Quelltext) |
| `SpielkernQuellenTests` UI | `new Random(1)` in `PlayerDataWindow.cs` | rot: 1 von 3 (Quelltext) |
| `ZugprotokollTests` Schritt | Wanderung hinter Takt | rot: Spieltage-Test |
| `ZugprotokollTests` Zug | Liga- vor Ländermischung (0x35EDD) | **grün** (Z-02); rot nur Abdrücke `SpielberechnungAnschlussTests` |
| N6 Auslosung live | `OnDebCupDrawLive` aus eigener Quelle | rot: `DebCupAufdeckenTests` 1, `DebCupDrawFlowTests` 3 |
| N6 Zwinkern | `LiveClock.ForGame` mit `new LRandom()` | rot: `MatchDayThroughLiveScreen_WinkDrawsShiftState` |
| N6 Bestenliste nicht | `Highscore.Inputs` aus `game.OriginalRandom` | rot: `ScreensOpenNoRandomTests` |
| Schema 70 / Laden | `_contractRandom` nach dem Laden verworfen | rot: `SharedStreamMultiSeasonTests` (passiv und aktiv) |

Stichprobe Zugstellen (ndisasm/`disasm.py` auf em.exe gegen Remake):
- 0x35EDD: Länder 0x35F02/0x35F1D vor Ligen 0x36013/0x3602E, alle lrandom (32-Bit-Argumente) – `SeasonFlow.cs`, `CupsWorld.Mix(…, LRandom)`.
- 0x4B33E: `random(0, 3)` als erster Zug von 0x4B2F6, vor der Speicherprüfung – `FinanceInbox.Post`.
- 0x072FD–0x073C2: (Schalter 0x4860, nie gesetzt) `random(0, 180)` < Wert/10000, `random(0, 2)` ≠ 0, dann Pool +0x1E = 0, Bit 0x80,
  Verein 0x059B8, Meldung 0x073AB – Reihenfolge wie `BidRoll` → `HasOpenNotice` → `Bidder` → `NotifyAbout`.
- 0x30906: `TableGoals` vor Tabelle, Begegnung (0x50283) und Tagesform – `CupGroup`, `CupsWorld.cs`, `SeasonFlow.cs` (Aufstiegsrunde).
- 0x544C0 (`MatchGate.cs`) und 0x341AB (`CupsDeb.DrawFirstRound`/`DrawNextRound`): nur Typwechsel auf `OriginalRandom`, Folge unverändert.

Bildschirmregel: Öffnen von Kacheln (inkl. Bestenliste) zieht nicht (`ScreensOpenNoRandomTests`, Mutation rot);
`PlayerDataWindow.Create` mit eigener Quelle; Auslosung ohne „live“ ohne Änderung; `DebCupDrawFlow.Create` ohne
Anzeigeschalter zeigt nichts (`DebCupDrawShown`, 0x33BAB) wie das Original. Gemeinsame Dateien (`SeasonFlow.cs`,
`GameState.Integration.cs`, `GameState.HotSeat.cs`) nur Bereiche des Zugprotokolls und Typwechsel. Angepasste fremde Tests und
Saaten: Begründung je Stelle im Test vorhanden (Stichprobe `SpielberechnungAnschlussTests`, `SaisonwechselSatzfolgeTests`,
`A1050KaderlaufTests`, `TagestaktHauptwegTests`, `SpielberechnungTests`). Mehrsaisonprobe: `SharedStreamMultiSeasonTests` (4
Saisonwechsel, passiv/aktiv, Speichern/Laden), `DebCupDrawFlowTests.MultiSeason_…`. Regel 2.8: `kommentarpruefung.py` in
`tools/pruefen.sh` ohne Treffer. CI auf dem Head: `build` success.

**Akzeptierte `[APPROX]`:** siehe „Erwartet offen“. **Annahmen:** Stub-Auflösung von `disasm.py` und die Zugkarte
(`re-zufall`, Review 2026-12-11) als Grundlage der Stichproben.
