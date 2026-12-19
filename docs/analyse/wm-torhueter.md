# WM-Lauf: Torhüterminuten und Gegentore des Nationalkaders im Original (#1326)

Beleg zu R32-E6 = C (Nutzer 16.12.2026): Zählt das Original im WM-Lauf des Bundestrainers Minuten und Gegentore des
Torhüters? **Nein.** Feldspieler bekommen dagegen Tore und Vorlagen.

## Lauf

- Ausgangsstand FILE18 (Bundestrainer „fsdfsd“, Deutschland, nur Weltkugel, Samstag 14.04.1994, WM-Kader „auto“, vor dem
  ersten WM-Spieltag). DOSBox Staging 0.83.1, feste DOS-Uhr `09/10/1993 08:00:10`, `ablauf.ps1` mit eigener Schrittliste:
  Statistik-Kacheln → Flagge („Tag weiter“) → Tagesablauf und Seiten → Statistik-Kacheln → Sichern (18.12.2026, 169 s).
- Gespielt wurde WM Gruppe 1, Tag 1 (Montag 16.04.1994): **Deutschland – Tschechien 5:6**, Schweiz – Norwegen 1:7,
  USA – Frankreich 5:1 (Bild `tag_01`). Deutschland = Tabellensatz `8257` Satz 54 (Tore 5, Gegentore 6, Spiele 1,
  Niederlage 1).
- Vergleich `emtool hok diff FILE18.HOK TAG01.HOK` und Rohbytes von `5DC3` Satz 5 und `far:8253` (`emtool hok dump … 5DC3 far:8253`).

## Ergebnis

Torhüter des Nationalkaders (Satz 5), vor → nach dem Tag:

| Platz | Pool | Spieler | Reihe | Satz 5 `+0x03` (Tore/Gegentore) | Satz 5 `+0x08` (Spiele) | Pool `+0x1B` (Tore/Gegentore) | Pool `+0x1F` (Vorlagen/Minuten) | Pool `+0x19` |
|---|---:|---|---|---|---|---|---|---|
| 0 | 17 | HEISS | 1 (eingesetzt) | 0 → **0** | 0 → 1 | 0 → **0** | 0 → **0** | 0 → 1 |
| 1 | 11 | MERK | – | 0 → 0 | 0 → 0 | 0 → 0 | 0 → 0 | 0 → 1 |
| 2 | 3 | KÜNAST | – | 0 → 0 | 0 → 0 | 0 → 0 | 0 → 0 | 0 → 1 |

- HEISS stand im Tor (Satz 5 `+0x15` = 1, danach eingespielte Reihe `+0x02` = 1, Spiele `+0x08` und `+0x20` = 1, Sperre
  `+0x1A` = 0x80 wie bei allen Eingesetzten). Trotz 6 Gegentoren und 60 Minuten bleiben Satz 5 `+0x03` sowie Pool `+0x1B` und
  `+0x1F` 0. Kein Vereinsplatz (Satz 0–4) ändert `+0x03`/`+0x22`.
- Feldspieler im selben Spiel: Satz 5 Platz 13–17 `+0x03` und `+0x22` je 0 → 1 (fünf Tore), Pool `+0x1B` 0 → 1 (LEDLIN,
  SCHINKO, DRAISAITL, ZERWESZ, JOORIS) und `+0x1F` 0 → 1 (J.MEYER, SCHINKO, ZERWESZ, JOORIS, DEISENBERGER). Torzähler und
  Vorlagen laufen also, der Torhüterzweig nicht.
- Das passt zur Disassembly aus `hok-tore` (#1324): Der WM-Lauf ruft 0x36B5D mit Ligamaske 0 (Datei 0x30F58–0x30F65,
  0x3101C–0x3102B), die Minuten zählt 0x874D nur im Ligateil (0x37F8B), 0xA3F7 nur bei Code 7.
- Im Spiel: Die Kachel „Spieler“ unter Statistiken ist im Bundestrainer-Modus ausgegraut (Bilder `nach_spieler_01`,
  `vor_spieler_01`); „WM-Statistik“ zeigt vor und nach dem Tag nur die Länderübersicht (`vor_wm_01`, `nach_wm_01`). Die
  Aufstellung des Nationalkaders aus TAG01 zeigt HEISS mit SP 1 (`tag01_aufstellung_01`; Spalte TO beim Torhüter immer „-“).

**Folge für das Remake:** `NationalCountersTests.WorldCup_CreditsTheNationalLineup` (A412) verlangt Torhüterminuten ≥ 60 nach
einem WM-Spiel. Das widerspricht dem Original; `MatchEngine.National.cs` (A906) sollte im WM-Lauf weder `GoalieMinutes` noch
`GoalsAgainst` des Torhüters buchen. Umsetzung als eigener Fix-PR nach Entscheidung des Nutzers (#1326).

## Daten

Stände, Bilder, Diff und Auswertung im Referenz-Repo unter `original/spielstaende/verlauf/wm-torhueter/` (`TAG01.HOK`,
SHA-256 `2876446b…9751`; `LIESMICH.txt`), abgelegt mit kaaasi/eishockey-manager-referenz#61 (gemergt). Namen und Spielinhalt nur dort (Regel 2.1).

## Werkzeug: DOSBox-Start aus der Sitzung

Der Abbruch „Fokus verloren“ (#1330) hat eine zweite Ursache neben der Vordergrundsperre: `dosbox.exe` öffnet ein
Konsolenfenster für das Log. Mit Windows Terminal als Standardterminal liegt es vorn; mit dem Konsolenhost liefert
`MainWindowHandle` das Konsolenfenster statt des Spielfensters (Zeitüberschreitung am Titelbild). Für diesen Beleg lief eine
Arbeitskopie von `EmDosBox.psm1` mit drei Änderungen: `--noconsole` beim Start, Fenster per `WindowOf(pid)` (sichtbar, mit
Titel, Klasse `SDL_app`) statt `MainWindowHandle`, 2,5 s Wartezeit vor der Suche (SDL legt das Fenster beim Start neu an). Damit
fand der Start aus der Sitzung das Fenster; vorn bleibt es nur, wenn der Nutzer den Lauf aus seinem eigenen PowerShell-Fenster
startet. Die Änderung gehört als kleiner Werkzeug-PR nach `tools/dosbox/` (Vorschlag, nicht Teil dieses PRs).
