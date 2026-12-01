# Abschlussprüfung vor v1.0 · Teil 6 von 7 · Live-Spiel

## 1. Merge-Empfehlung

**Ja für das Live-Spiel auf `7677ccf6d38efc1a2ecbeca942c7f356db0ec592`** (Base `b2705c5`, unabhängiges Review von Codex).
Der Eingriff bei MAYR reproduziert den gespeicherten Pokaleinsatz und den Positionswechsel. Die ungewöhnliche Spielrechnung
für falsch aufgestellte Spieler stimmt in den geprüften Fällen mit der Originalroutine überein. Für Nationalteam-Strafen,
Szenenwiederholung und Penaltyentscheidung ergab sich kein neuer Freigabehinderungsgrund.

## 2. Befunde

Keine neuen P0–P3 im geprüften Umfang. Der bekannte Versatz der Knopfnummer ist auch bei MAYR sichtbar.
Beide Bilderpaare zeigen beim Rechtsklick dieselbe Ziffer 4 aus zehn geänderten Pixeln. Im Remake steht sie bei
x = 283–286, im Original bei x = 285–288, jeweils y = 206–210 (Bildvergleich unten).

## 3. Ausgeführte Prüfungen und akzeptierte Abweichungen

`git rev-parse HEAD` ergab den oben genannten Head, `git status --porcelain` war vor dem Review leer.
Grundlage waren die Abschluss-Checkliste und die Auswahlregel aus Prozessanhang C. Die festen Kriterien wurden übernommen.

| Gegenprobe | Ergebnis auf dem geprüften Stand |
|---|---|
| `python3 tools/reverse-engineering/abgleich/a899_tor.py gamedata/em.exe` | Im Spiel setzt rechts den Verteidiger in die freie Torzelle (Reihe 4, Zelle 4, Wert 1). Bei besetztem Tor erscheint „Kein Platz mehr !“. Beim Stürmer bleibt der Klick ohne Wirkung. Links erscheint die Rollenmeldung. |
| `python3 tools/reverse-engineering/abgleich/a899_spiel.py gamedata/em.exe` und `RechtsklickSpielrechnungTests` | Mit Feldspieler im Tor zählt die Routine 0 Torhüter, 3 Verteidiger und 3 Stürmer. Das Torhüter-abgezogen-Bit ist gesetzt. In Minute 20 sind die geprüften Reihenwerte null, in Minute 60 hat der Sturm 60/68/52 (Kondition/Technik/Form). Beim Torhüter in Abwehrreihe 1 ergibt die Abwehr in Minute 20 regulär 53/59/43. In Reihe 2 zählt die Neuzählung weiterhin einen Torhüter, die Reihenrechnung meldet aber keinen Torhüter auf dem Eis. Die zugehörigen Remake-Tests sind grün. |
| `python3 tools/reverse-engineering/abgleich/a899_zaehler.py "$EM_SAVEGAMES"/FILE{89,90}.HOK` | Originalvergleich für Platz 4 MAYR ergibt Pokal, Verein Pokal, +0x15 und Bit 7 jeweils 0 → 1. Bei HEISS geht +0x0A von 1 auf 0. |
| `File89_MayrPerRechtsklickInsTor_PokalspielUndPlatzEins` und Szenario `live-rechtsklick` | FILE89 importiert, HEISS ausgesetzt, Pokalspiel begonnen, Torhüterreihe gewählt und MAYR rechts angeklickt. Der Core-Test bestätigt nach Übernahme Pokal 1, Position 1 und „hat gespielt“. Separater Import von FILE90 liefert bei MAYR ebenfalls `CupGames = 1`. |
| `python3 tools/reverse-engineering/abweichungen/a912_verletzungsmerker.py gamedata/em.exe` | Eine Strafe für das Land mit Vereinsfeld 6 setzt den Merker auf 5. Mit Satz 5 = 100 bricht die Verletzungsprüfung ab, mit Satz 0 = 100 und Satz 5 = 0 läuft sie weiter. `ReDResteTurnManagerTests`, `TurnManager_WrittenByEnergyAndPenalty` und `Injuries_UseTurnManagerValue` bestätigen die Teilstrecken im Remake. |
| Strafhöhe und Spielerwahl | Der Zuschlag beim Auswürfeln der Strafe liest separat über Feld 6 die Heimtore der sechsten Paarung des 13. Bundesliga-Spieltags. `NationalPenaltyManagerValue_IsHomeGoalsOfBundesligaDay13Pairing6` und `NationalTeam_PenaltiesPickPlayerFromCoachSquad` sind grün. |
| Torszenen | `Scene7at_Frame33_MatchesVideo` prüft die vermessenen Bildstellen. `Replay_AtMostThreeTimes_SameScene_EqualsWithoutDisplay` vergleicht bei Wiederholung Kamera, Puck, Ton, Kopfzeile und gespeicherten Spielzustand. Maximal drei Abspielvorgänge je Chance, ohne neuen Zufallszug (R19-E1 = A). |
| Penalty-Anzeige und Penaltyschießen | `LivePenaltyUiTests` prüfen drei Farbstreifen, Ankündigung und Endergebnis. `Shootout_LiveScreenShowsEveryShot` prüft die Trefferfolge in Darstellung 0, `Shootout_OwnRinkWithShots` den Ablauf für 0/1/2 einschließlich eigenem Eis. `PenaltyShootoutTests` prüfen den Sieger nach Gleichstand im K.-o.-Spiel und den Ligaweg ohne Penaltyschießen. |

**Bildvergleich.** Mit `dotnet run -c Release --no-build --project src/EishockeyManager.Tools -- screens gamedata <ziel> live-rechtsklick`
entstanden die Aufstellungsbilder 01/02. Deren RGB-Differenz im Ausschnitt (276,200) bis (300,215), rechte und untere Kante exklusiv,
wurde mit derselben Differenz der DOSBox-Bilder `file90_1`/`file90_3` verglichen. Das Szenario verwendet einen Ersatzgegner.
Der Vergleich gilt für den Eingriff und die Torzelle. Ein vollständiger Nachlauf des damaligen Pokalspiels und eine neue
Vermessung der Penalty-Anzeige gegen Video waren nicht Teil der Prüfung.

**Prüflauf.** `tools/pruefen.sh --schnell`, SDK 10.0.402, Release-Build mit Warnungen als Fehler.
Der erste Lauf griff auf einen älteren Spielstandordner zu (10 Fehlschläge). Mit `EM_SAVEGAMES` auf
`original/spielstaende` des Referenzstands `7a9dfd37` ergab die Wiederholung auf demselben Head:

| Lauf | bestanden | fehlgeschlagen | übersprungen |
|---|---:|---:|---:|
| Mit Originaldaten (`EM_REQUIRE_GAMEDATA=1`) | 4212 | 0 | 0 |

**Erwartet offen.** #1100, #1120 und #1121 auf GitHub als offen bestätigt. F076 ist als Penalty-Bildschirm umgesetzt,
die überholte Beschreibung ist in #1121 erfasst. Für die acht D-Einträge gilt „offen nach v1.0“ (R28-D3 = B).

**Akzeptierte `[APPROX]`.** Für diesen Prüfteil gilt der dokumentierte Stand aus
[`abweichungen-v1-stand-r28.md`](../analyse/abweichungen-v1-stand-r28.md), insbesondere der belegte sechste Platz
(A1038/A1039), die Wiederholung (A439/A470), die getrennten Penaltytore (A1017), der ausbleibende Torschützenzug
(A1018) und der Anzeigeweg ohne Szenendaten (A1033/A1034).
