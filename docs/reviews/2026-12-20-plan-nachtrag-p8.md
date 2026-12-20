# Review PR #1351 – Plan-Nachtrag Runde 33: P8-Spuren (nur Doku)

Reviewer: Claude Sonnet 5.5, frische Sitzung (geplanter Lauf, unbeaufsichtigt), 20.12.2026. Geprüft: Base `9185f5e`, Head
`cc8cca9cea26656ff3c4addad8fce8343627eea3` (`git rev-parse HEAD` gleich, `git status --porcelain` leer). Kein Anteil an der
Erstellung des Plans. Reiner Doku-PR: `tools/pruefen.sh` entfällt (Auftrag), kein Testnachweis. Der Bericht
`docs/analyse/p8-session.md` liegt nur auf `origin/paket/p8-konzept` (`9c3ae62`, PR #1348, offen); dagegen geprüft (erwartet offen,
nur bestätigt).

## 1. Merge-Empfehlung

**Nein** für genau diesen Head, bis P2-1 berichtigt ist (zwei Zeilen Tabelle, ein Satz Folgetext; danach Delta-Prüfung der
Leitstelle genügt). `zusammenarbeit.md` §6 Nr. 5 verlangt behobene P2. Sonst stimmen Inhalt und Zuschnitt: F1 B, F2 D, F3 B, F4 A,
F5 A sind in den Spurabschnitten wie im Bericht (Abschnitt 2, Empfehlungen) wiedergegeben; die Dateigrenzen der vier Welle-3-Spuren
sind disjunkt und lückenlos (unten).

## 2. Befunde

- **P2-1 – Tabelle „Spur | Welle …“ und Folgetext widersprechen den neuen Spurabschnitten.** Der Nachtrag ersetzt nur den
  Abschnitt „Spurgruppe P8“, nicht die Tabelle und den Satz davor
  ([Tabelle](https://github.com/kaaasi/eishockey-manager-redone/blob/cc8cca9cea26656ff3c4addad8fce8343627eea3/docs/arbeitspakete.md?plain=1#L111-L116),
  [Folge](https://github.com/kaaasi/eishockey-manager-redone/blob/cc8cca9cea26656ff3c4addad8fce8343627eea3/docs/arbeitspakete.md?plain=1#L98-L100)):
  1. `p8-rest` führt dort „… Titel, **Hauptmenü**, Saisonende …“; `MainMenuScreen.cs` gehört nach dem Nachtrag `p8-kern`. In der
     Tabelle beansprucht also dieselbe Datei zwei Spuren (Regel 2.5 „nur eigene Dateien“).
  2. `p8-kern` heißt dort „Tageswechsel **auf Kopie**“; F1 = B ist ein Rückfallpunkt, ausdrücklich keine Arbeitskopie (Bericht F1 B,
     Nachteil „Kein Arbeiten auf der Kopie“). Ein Übernehmer, der die Tabelle liest, baut Variante A.
  3. Z. 99 „Gruppenspuren parallel (**Vorschlag unten, endgültig nach dem Konzept**)“ und Z. 98 „Nach `p8-konzept` legt die
     Leitstelle dem Nutzer die Varianten vor (R33-E…)“ sind mit R33-E1 überholt; die Überschrift der Tabelle nennt Modelle „(Vorschlag)“.
  4. Z. 38 nennt als gemeinsame Bausteine nur `Screen.cs`, `Widgets.cs`, `MenuTiles.cs`, `MainMenuScreen.cs`; der Nachtrag
     (Z. 208–209) und der Bericht Abschnitt 3 nehmen `ScreenTransition.cs` auf.
  Beleg: `git show cc8cca9:docs/arbeitspakete.md | grep -n 'Hauptmenü\|auf Kopie\|Vorschlag unten'` → Z. 115, 111, 99.
  Vorschlag: Tabelle Z. 111/115 an die Abschnitte angleichen (`p8-kern`: „Session, Rückfallpunkt, Lesesicht, Hauptmenü, Muster“;
  `p8-rest`: Hauptmenü streichen), Z. 38/98/99 anpassen.

- **P3-1 – Startbedingung von `p8-kern` widerspricht Z. 98.** Z. 98: „Welle 2 nach Merge **aller Welle-1-Code-Spuren**“ (das sind
  `p3-reste`, `laden-zuege-2` Teil 1); Z. 206: „startet nach Merge von `p8-konzept` und `p3-reste`“. `laden-zuege-2` Teil 1 ändert
  Züge nach dem Laden und Sollwerte fremder Tests (Z. 137); `p8-kern` fordert „kein geänderter Abdruck“ und fasst `OriginalImport*.cs`
  an. Ein Merge von Teil 1 nach Kernstart verschiebt die Vergleichsbasis. Entweder Z. 206 ergänzen oder bewusst abweichen und
  sagen, wer rebaset.

- **P3-2 – `p8-abschluss` verliert den Abbruch-Test.** Bericht Abschnitt 3 und der ersetzte Plantext verlangen für `p8-kern`
  **und** `p8-abschluss` den Test „Abbruch mitten im Tageswechsel lässt den Spielstand unverändert“. Im Nachtrag steht er nur in
  `p8-kern`; `p8-abschluss` hat nur „alle drei Läufe“. Nach dem Einschalten von `internal` ist er die Probe, dass der Rückfallpunkt
  noch greift. Ergänzen oder die Streichung begründen.

- **P3-3 – Übernahmefähigkeit nach `zusammenarbeit.md` §2 nur teilweise.** Je Spur fehlen: Abhängigkeiten (stehen gesammelt in
  „Folge“, nicht im Abschnitt), Modell der Spur (nur „Erstreview Opus 5.5“; Umsetzung nur in der Tabelle, dort veraltet, P2-1),
  Befundnummern (nur `p8-kern`: #1349). Zudem nicht geregelt, **wann `ScreenHost.Game` verschwindet**: `p8-kern` Teil 4 nennt
  `ScreenHost.Session` und „Übergangsweg“ nur für die Signaturen; 53 Dateien nutzen `.Game` bis Welle 3, `p8-abschluss` nennt nur
  „Übergangsweg der alten Signaturen“. Ein Satz „`ScreenHost.Game` bleibt bis `p8-abschluss`“ genügt. Kurzaufrufe liefert die
  Leitstelle erst beim Start (wie bei den übrigen Spuren, kein Befund).

- **P3-4 (Verdacht) – „Tests dazu“ ist nicht disjunkt.** `tests/EishockeyManager.UI.Tests/BildschirmeFreipruefungTests.cs` nennt
  `NationalLineupScreen`, `NationalSquadScreen` (`p8-wettbewerbe`), `MatchDayScreen`, `LiveMatchScreen` (`p8-live`);
  `BildschirmeOeffnenZustandTests.cs` `MatchDayScreen`. Gemeinsame Testdateien haben keinen Eigner (Beleg:
  `grep -oE '\w+Screen\b' tests/EishockeyManager.UI.Tests/BildschirmeFreipruefungTests.cs`). Ohne Verlaufsprobe, ob die
  Signaturänderung sie trifft; Vorschlag: Eigner `p8-kern` oder Meldung per `spur-wartet`.

## 3. Ausgeführte Prüfungen

Zuordnung der Dateien unter `src/EishockeyManager.UI/Screens` am Stand `main` `9185f5e` (Skript über `os.walk`, Regeln wörtlich
aus den Spurabschnitten: `p8-kern` die sieben benannten Dateien, `p8-team` `Team/**`+`Manager/**` ohne Muster, `p8-wettbewerbe`
`Competitions/**`+`Statistics/**`+`TableScreen.cs`, `p8-live` `Live/**` ohne `LiveSession.cs` + `MatchDayScreen.cs`, `p8-rest`
`SaveLoad/**`, vier benannte Dateien, `SeasonEnd*.cs`, übrige oberste Ebene):

| Spur | Dateien |
|---|---:|
| `p8-kern` | 7 (`InfoBarWindows`, `Live/LiveSession`, `MainMenuScreen`, `Manager/YouthScreen`, `MenuLamps`, `MenuTiles`, `Team/TrainingScreen`) |
| `p8-team` | 19 |
| `p8-wettbewerbe` | 32 |
| `p8-live` | 11 |
| `p8-rest` | 26 |
| **Summe** | **95** = alle Dateien unter `Screens`; keine doppelt, keine ohne Spur |

Außerhalb `Screens`: `Screen.cs`, `ScreenTransition.cs`, `Widgets.cs` → `p8-kern`; die übrigen UI-Bausteine (`UI/*.cs`) schreiben nicht
(Bericht 1.2: 0 schreibende Stellen); `Tools/**`, `Testing/ScreenDriver.cs` → `p8-abschluss` (die Tools-Klasse `DialogScreen` in
`Scenarios/Meldungen.cs` erbt von `Screen`, fällt unter dessen Grenze). Abgleich mit dem Bericht Abschnitt 3: Dateigrenzen,
Zahlen je Aktion (15/10/7/4/6/3/3/2; 10/2/1/1) und Abnahme je Gruppe stimmen; Abweichung nur gewollt (`ScreenTransition`,
`Widgets`, `MenuTiles` in `p8-kern`, Bericht nennt sie im Text). F1 B, F2 D, F3 B (`Update(InputState, GameActions)`,
`Draw(Surface, GameView)`, `ScreenHost.Session`), F4 A (Getter werfen, `Playoffs.Prepare` im Tageswechsel), F5 A im Nachtrag wie im
Bericht. Abläufe der Abnahme: alle 19 genannten Namen sind Dateien in `src/EishockeyManager.Tools/Scenarios/` (z. B. `Mannschaft.cs`,
`TabellenOriginal.cs`); `RngTwinProbeTests` liegt in `tests/EishockeyManager.Core.Tests`; genannte Core-Dateien existieren auf `main`;
#1349 offen. Der Ordner `tests/EishockeyManager.UI.Tests/Architektur/` fehlt auf `main` (neu, wie erwartet).

Akzeptierte `[APPROX]`: keine (Doku). Annahmen: Der Bericht wurde nur auf `paket/p8-konzept` gelesen, nicht gebaut; Zählungen
darin (257 Stellen) nicht nachgerechnet; Rundenzahlen der Dateizeilen stammen aus dem Bericht.
