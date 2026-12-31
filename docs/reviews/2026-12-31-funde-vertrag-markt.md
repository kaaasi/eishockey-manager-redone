# Review PR #1591 – Spur `funde-vertrag-markt`

Base `556c670bb2a2eed17eba311153c50b407f0c6245` · Head `1d51d2f81b12af9af733e0359ba22299ee42e49e` · Erstreview, Checkout nachgewiesen (`git rev-parse HEAD` = Head,
Arbeitsbaum leer) · Reviewer: Claude Code (Opus 5.6), frische Sitzung ohne Mitarbeit am PR.

## 1. Merge-Empfehlung: **ja**

Alle zehn Nummern und der Zeilenklick sind umgesetzt (Soll 10 und Beifang, Ist gleich). Der Poolaufbau zieht in 220 eigenen Spielstarts wie em.exe, auf `main` nur in 80.
Listen in „Verträge“ und Transferliste stimmen mit den Original-Bildern in Farbe und Strich überein. `tools/pruefen.sh` besteht mit allen drei Läufen.
Die zwei P3 halten den Merge nicht auf: eine Testlücke und ein schon vorher vorhandener Unterschied, den die Übergabe selbst nennt.

## 2. Befunde

P0, P1, P2: keine.

### P3-1 – Zwei Bedingungen der Marktfarben ohne Test

[`TransferScreen.cs` Zeile 504–506](https://github.com/kaaasi/eishockey-manager-redone/blob/1d51d2f81b12af9af733e0359ba22299ee42e49e/src/EishockeyManager.UI/Screens/Team/TransferScreen.cs#L504-L506).
Der Code ist richtig, aber zwei Rückbauten bleiben grün (`dotnet test tests/EishockeyManager.UI.Tests --filter "FullyQualifiedName~VertragMarktFundeTests"`, je 49 von 49):
- `l.Seller == game.ActiveManager` → `l.Seller is not null`: Der Spieler eines **anderen** Managers mit Gebot stünde in Farbe 0. Zweig 0x4608D, Fall „anderer Manager mit
  Gebot“ in `r36_vertrag_markt.py` Abschnitt 6 (Name und Werte in 0x09).
- `HasNationRecord(l)` → `IsNationalPlayer(l)`: Der Buchstabe eines Spielers vom Poolplatz 179 stünde in der Farbe der Art. Der Kommentar in
  [`VertragMarktFundeTests.cs` Zeile 221](https://github.com/kaaasi/eishockey-manager-redone/blob/1d51d2f81b12af9af733e0359ba22299ee42e49e/tests/EishockeyManager.UI.Tests/VertragMarktFundeTests.cs#L221)
  nennt den Platz 179, der Aufbau stellt ihn aber nicht her.

Eine eigene Probe (zwei Manager, Gebot für den Spieler des zweiten; Platz 179 auf der Liste) ist am Head 3 von 3 grün und mit jedem der beiden Rückbauten rot.
Vorschlag: beide Fälle in `Transferliste_MarktFarben` aufnehmen.

### P3-2 – „Verträge“, Spalte STATUS: „RESERVE“ statt leer (nicht durch den PR entstanden)

[`ContractsScreen.cs` Zeile 360](https://github.com/kaaasi/eishockey-manager-redone/blob/1d51d2f81b12af9af733e0359ba22299ee42e49e/src/EishockeyManager.UI/Screens/Team/ContractsScreen.cs#L360)
zeigt bei nicht eingesetzten, gesunden Spielern „RESERVE“, das Original nichts. Die Übergabe nennt den Unterschied als nicht behoben; hier bestätigt:
- *Original (gelesen):* 0x422A4–0x422C3 wählt nach Kaderplatz +0x0A zwischen zwei Texten.
- *Bild:* FILE41 im Remake gegen `file40_11_vertraege_uebersicht` (x 0–263, y 0–215): 513 abweichende Pixel, **alle** in der Spalte STATUS (x 120–159), außerhalb 0.
- *Zweigliste:* 0x422AC steht auf `umgesetzt` und nennt nur `LineupScreen.cs:Draw`; für „Verträge“ stimmt das nicht.

Vorschlag: Issue anlegen und einer noch offenen Spur geben, den Zweig bis dahin auf `fehlt` stellen. Ohne Zuteilung geht der Punkt verloren.

## 3. Ausgeführte Prüfungen

`tools/pruefen.sh` am Head (alle drei Läufe, SDK 10.0.402, Ergebnis: bestanden); CI `build` auf dem Head grün.

| Lauf | bestanden | fehlgeschlagen | übersprungen |
|---|---:|---:|---:|
| Mit Originaldaten (`EM_REQUIRE_GAMEDATA=1`) | 6373 | 0 | 0 |
| Ohne Originaldaten (`EM_SKIP_GAMEDATA=1`) | 3842 | 0 | 1175 |
| Pflichtlauf ohne Daten (scheitert wie gewollt) | 3843 | 2530 | 0 |

**Z1-02, Z1-03** – eigenes Skript: 0x5AF50 mit allen Unterfunktionen aus den Bytes (`emu16.py`, Datenbank `kb\23`) gegen `NewGame.Create`. Verglichen sind Grenzen und
Ergebnis jedes Zugs (im Mittel 2.193 je Start) sowie Name und Verein der Poolplätze 1–178 ohne Managerkader. Eigene Startwerte; Vereine 1, 4, 9, 11 (Bundesliga), 14, 20
(2. Liga), 27, 33 (Oberliga) je 25-mal in ihrer Liga, dazu 2 + 27 und 0 + 5 + 26 (mehrere Manager) je 10-mal:

| Stand | Starts | gleich | zuletzt ein doppelter Name (0x5ABA9) | zuletzt ein leerer Platz (0x5ABBC) |
|---|---:|---:|---:|---:|
| Base | 220 | 80 | 121 | 19 |
| Head | 220 | **220** (auch alle Namen und Vereine) | 0 | 0 |

Die Spalten nennen den letzten Neuversuch des Originals vor der ersten Abweichung. Von den 200 Prüfsummen in `PoolaufbauZugfolgeTests` habe ich 32 (vier je Verein) mit diesem
Skript nachgerechnet: 32 gleich.

**Übrige Funde am em.exe** – `r36_vertrag_markt.py` ausgeführt, Ausgabe gegen die Erwartungen der Tests gelesen; die Farbzweige 0x41F5D–0x4205E, 0x4229E–0x422E7 und
0x4606B–0x4610B zusätzlich im Listing. „aus“ und „von“ hängen im Original am Index über 179 (0x46BDD), der Buchstabe am Satz: Die zwei Abfragen im Remake sind richtig getrennt.

**Bildvergleich** (Stände importiert, Remake gegen Original-Bild, Farben auf 6 Bit; abweichende Pixel im ganzen Bild):

| Bild | Stand | Base | Head | Rest am Head |
|---|---|---:|---:|---|
| `pixel_transfer` | FILE85 | 320 | 306 | nur Kontoleiste ab y 216 |
| `pixel_vertraege` | FILE85 | 1 | 1 | Zeigerspitze |
| `file40_03` | FILE40 | 367 | 352 | Mauszeiger, Kontoleiste |
| `file05_5` | FILE05 | 352 | 342 | Mauszeiger, Kontoleiste |
| `file40_10` | FILE41 | 670 | 626 | Mauszeiger, Kontoleiste, je 1 Pixel an Trennlinien (auch auf Base) |
| `file40_11` | FILE41 | 591 | 524 | STATUS (P3-2), Mauszeiger |

Behoben sind genau Strich bei x 5, Artbuchstaben in 0x10 und 0x16, ART des Geliehenen in 0x13 und „VERL.“ in 0x10. Für die Zeilenfarben 0x10, 0x11 und 7 und das Gebot in
Farbe 0 habe ich kein Bild verglichen; dort trägt die Nachbildung.

**Rückbauten** (je ein Rückbau in eigener Kopie, betroffene Testklasse): 22 geprüft, 20 rot, 2 grün (P3-1).
- Rot: Gehalt 7 Ziffern; „Spiele“ einspaltig; Tendenz · 94 / 99; Namensspalte ab 34 und bis 96; Verlassen bei y < 15; Zeile um 1 verschoben; Klick ohne rechte Grenze;
  Farben für Sperre, Angebot, Angebot am Saisonende, Vorrang des fremden Angebots, Leihe, „VERL.“, eigenes Gebot; Strich bei x 4; Linie in 17 und um 1 kürzer;
  Pool ohne Doppelprüfung (8 von 8 Zeilen); Lücke zusammengerückt.

**Geänderte Abdrücke** (alter `Transfer.Pool.cs`, neue Tests): rot `PoolaufbauZugfolgeTests` 8 von 8, `TransferMultiSeasonTests` 4 von 4, `LiveSessionUmbauTests`,
`SpielberechnungAnschlussTests` passiv, „torszene-dauer“, `ModulzugriffeTests`; grün `SpielberechnungAnschlussTests` aktiv und `SlotPoolValuesMultiSeasonTests`. Das ist genau die
Tabelle im PR. Saatwechsel 1 → 4 in `SpielberechnungAnschlussTests`: Unter 1–10 bestehen am Head passiv und aktiv nur Saat 4, auf Base 1, 4 und 7. Die Begründung stimmt.

**Spielstände der Stufe 81:** Schema und eingefrorene Stände unverändert, `StufenTests` grün. Zusätzlich fünf auf Base geschriebene Stände (Vereine 1, 20, 27, 33; Tag 0 bis
420) am Head geladen: Sichern ergibt dieselben Bytes, danach je zwei Saisonwechsel ohne Fehler, Spieler-IDs gültig, kein „POOLSPIELER“.

**Mehrsaisonprobe:** `TransferMultiSeasonTests` (vier Saisonwechsel, passiv und aktiv, Vereine 20 und 27) grün. **Zweigliste:** `zweige.py em.exe pruefen` Rückgabe 0 ohne Meldung,
offen 0, `fehlt` 173 wie im PR; 0x0BCBA und 0x4205C bleiben mit Grund auf `fehlt`.

**Erwartet offen, bestätigt:** Managername (0x0BCBA, 0x0BCFA) bei `funde-bedienung`, ART in den Aufstellungen (0x4205C) bei `funde-mannschaft`.

**Akzeptierte `[APPROX]`:** `TeamUi.ContractRowColor` (am Saisonende noch offenes Angebot in der Farbe der Art), `PlayerInfoPopup.TrendBarPixels` (Spieler ohne Kaderplatz).

**Annahmen und Grenzen:** Der Emulator ist der des Repos; der Vereinssatz folgt wie im Remake dem Datenbankindex, nicht der Ligamischung (bekannt, `zweigabdeckung-36-1.md`
„Beifang“). Nicht nachgeprüft: die 39 Tage `verlauf-tag` aus der PR-Beschreibung, die stehen gebliebenen Markierungslinien bei offenem Transferfenster (Übergabe) und die
Saatangabe in `SlotPoolValuesMultiSeasonTests`. Skripte und Wegwerftests sind nicht eingecheckt.
