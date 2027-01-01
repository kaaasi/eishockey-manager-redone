# Pixelabgleich der Bildschirme mit DOSBox-Bildern (Spur `dosbox-pixel`, 10.12.2026)

Ziel: Darstellung (Klasse K, `[APPROX]`) gegen pixelgenaue Bilder des Originals prüfen statt gegen verschobene Videobilder.
Beide Teile lokal auf JK-NUC6CAY (Claude Code, Nutzer 08.12.2026). Keine Originalbilder in diesem Repo (Regel 2.1).

## Vorgehen

1. **Original:** `tools/dosbox/ablauf.ps1` (DOSBox Staging 0.83.1, feste DOS-Uhr 09/10/1993 08:00:10, kein Klicken von Hand),
   Abläufe `tools/dosbox/ablaeufe/pixel-*.txt` je große Kachel, dazu `spieltag-ergebnisse-tabelle` und `pixel-saisonende`.
   Stand FILE85 (Sonntag 10.09.1994, vor dem 1. Spieltag, NeuerSpieler/ES WEISSWASSER am Zug; Manager 0 Joerg/KÖLNER EC hat
   schon abgegeben), Saisonende aus A706. 60 Bilder 320 × 240 im Referenz-Repo
   (`original/spielstaende/bilder/pixel_*.png`, Namensliste mit Ablauf und SHA-256 in `original/spielstaende/README.md`,
   kaaasi/eishockey-manager-referenz#53).
2. **Remake:** `emtool screens <gamedata> <ziel> pixel-file85 pixel-file85-spieltag pixel-a706-saisonende`
   (`src/EishockeyManager.Tools/Scenarios/PixelAbgleich.cs`): Stand über den Laden-Dialog importieren, dieselben Klicks an
   denselben Spielkoordinaten, Bild erst, wenn es 60 Bilder lang ruhig ist, Zeiger unten rechts wie im DOSBox-Foto.
   Spielstände aus `EM_SAVEGAMES` (hier `C:\Github-Repos\eishockey-manager-referenz\original\spielstaende`).
3. **Vergleich:** `tools/pixelvergleich.py <original> <remake>` (nur Standardbibliothek): Farben je Kanal auf 6 Bit,
   abweichende Pixel, Bereiche im Raster 8 × 8; Pixel (319 | 239) (Zeigerspitze im DOSBox-Foto) zählt nicht. Je Bereich
   zusätzlich geprüft, ob eine Verschiebung um bis zu ±6 Pixel ihn erklärt, und Original/Remake vergrößert gesichtet.

**Änderungen an den DOSBox-Werkzeugen:** Erkennung „Hauptmenü“ an Punkten, die nicht von der gewählten großen Kachel abhängen
(vorher scheiterte sie, sobald die Kachel „Manager“ gelb umrandet war). Rechtsklick in die Ecke unten rechts schaltet im
Stadion die Anzeige um; die Abläufe verlassen deshalb per Rechtsklick in die Bildmitte, „Mannschaft“ unter der Liste
(Rechtsklick auf eine Spielerzeile verlässt die Aufstellung nicht, Datei 0x40D6B), „Neuer“ über „Los jetzt!“. Zwischen den
Saisonende-Fenstern steht kurz ein leerer Hintergrund still: ein Rechtsklick darin schließt das nächste Fenster ungesehen,
`pixel-saisonende` wartet deshalb nach jedem Rechtsklick 2,5 s.

**Grenzen:** Ergebnisse, Oberliga-Aufsteiger und andere Zufallswerte unterscheiden sich auch zwischen zwei Original-Läufen mit
derselben DOS-Uhr (Übersicht Saisonende: einmal Weiden/Königsbrunn, einmal Straubing/Miesbach) und sind keine Abweichung.
Laden/Sichern: Verzeichnis und Dateiname sind nicht vergleichbar. Unterseiten, die nur per Linksklick im Bildschirm
erreichbar sind (z. B. Spieler-Statistik andere Kategorie, Werbung im Vertragsmodus), sind nicht aufgenommen.

## Ergebnis je Bildschirm

Pixel = abweichende Pixel (6 Bit) von 76 800. „gleich“ = pixelgleich.

| Bildschirm (Datei `pixel_…`) | Pixel | Ergebnis | Fundstelle (x, y) | K-ID | Issue |
|---|---:|---|---|---|---|
| hauptmenue, kachel_manager … kachel_gemischtes (7) | 3360 | nur Infoleiste: Kopfzeile ohne Schatten, linke Rahmenkante; Kachelreihen und Auswahlrahmen gleich | 0–319, 21–76 | – | #1231 |
| finanzen | 9263 | Kurskästen (8,8,8) gegen 9–13; Knopf „Buch“ (Remake, der einzige Rest: 288 Pixel); Kurslinien (Verlauf, erledigt: `LineDrawing`) | 47–141, 104–236; 4–33, 58–69 | A314/A317 (Linie) | #1241 |
| werbung | 621 | „Saldo :“ ohne Abstand; Textfarbe (0,1,9) statt 0 | 95–302, 219–232 | – | #1241 |
| stadion | 2076 | Beschriftung „Verkehrsanb.:“, Lage der Werte in der Textleiste | 0–319, 168–239 | – | #1241 |
| jugend | 4528 | Achse ohne Teilstriche; „n.Platz m.Liga“ farbig statt dunkel schattiert | 31–270, 25–135 | A329, A330 | #1241 |
| neuer | 38 | Spalte x = 307 der Pfeilfelder | 307, 82–174 | – | #1241 |
| highscore | 550 | Zeilenhintergrund (32,52,56) gegen (20,40,48); Punkte 1516/904 gegen 1511/843 | 56–271, 150–165 | A870; Punkte A061 (E) | #1241 |
| aufstellung | 3891 | Zahlenspalten und Kopf 1 px links (Rest 0 nach Verschiebung) | 97–164, 29–159; 6–57, 19–25 | – | #1232 |
| taktik | 6580 | Taktikwerte 0 statt 40/20/20/15/20/0 bzw. 0/4/5/6/7/4; Reiter 2–4 abgeblendet | 151–304, 78–196; 182–280, 36–49 | – | #1237, #1233 |
| vertraege | 2996 | Zahlenspalten 1 px links (Rest 0) | 86–258, 29–159 | – | #1232 |
| transfer | 4038 | linke Liste 1 px links; Markierung „T“ rot im Original; Kontoleiste | 83–152, 19–159; 181–183, 40–76; 0–106, 209–239 | A820 (Kontoleiste) | #1232, #1241 |
| training | 29 | Linie y = 238 | 56–84, 238 | – | #1241 |
| totale | 60 | Umlautpunkte „Ö“; „0 DM“ rund 5 px rechts | 231–234, 42–43; 222–243, 199–203 | – | #1241 |
| frueher (Ewige Tabelle) | 4583 | Remake alle Werte 0; Liga/Markierung von KÖLNER EC statt ES WEISSWASSER | 65–254, 58–220 | – | #1236 |
| verein | 1657 | Remake ohne Vorsaison („Im ersten Jahr …“), ohne Balken | 46–250, 0–229 | – | #1236 |
| spieler | 982 | Remake zeigt drei Scorer vor dem 1. Spieltag; Knopfkanten | 43–267, 50–68; 54–268, 182–206 | – | #1238, #1233 |
| fairplay | 0 | gleich | – | – | – |
| wm_statistik | 828 | Remake 0 P. ohne Flaggen der letzten WM | 33–83, 37–106 | – | #1236 |
| tabelle_1liga/2liga/oberliga | 4219/4273/4260 | Zeilenfarbe (48,60,56) gegen Weiß; Reihenfolge bei Gleichstand; Knopfreihe | 33–298, 69–150; 30–290, 164–175 | A508 (Reihenfolge) | #1234, #1235, #1233 |
| tabelle_debpokal / paarungen_debpokal | 163 / 163 | Datum „22.9.“ 2 px rechts | 150–181, 41–48 | – | #1241 |
| tabelle_europapokal / paarungen_europapokal | 0 / 0 | gleich | – | – | – |
| tabelle_wm | 5132 | Flaggenrahmen, Linien | 26–293, 6–222 | – | #1241 |
| paarungen_1liga/2liga/oberliga | 3489/3267/3344 | Heimvereine 1 px links; Kopf „1.Spieltag 10.9.“ rund 6 px links; Platzangaben (Gleichstand) | 31–135, 24–156; 149–259, 24–32 | A508 (Platz) | #1232, #1241, #1235 |
| paarungen_wm | 1 | ein Pixel | 292, 33 | – | – |
| staerken_1liga/2liga | 305 / 305 | nur Knopfreihe (Beschriftung 2 px links, Kanten schwarz, abgeblendet) | 43–259, 212–223 | – | #1233 |
| staerken_oberliga | 631 | Knopfreihe; Reihenfolge bei 45/45 (Wolfsburg/Kassel) | 63–257, 30–53 | A508 | #1233, #1235 |
| staerken_laender | 623 | Knopfreihe; Reihenfolge gleich starker Länder | 59–255, 105–128 | – | #1233, #1235 |
| laden / sichern | 1545 / 1647 | Titelschatten schwarz statt grau, 1 px; „.“/„..“ fehlen; Verzeichnis nicht vergleichbar | 120–207, 14–34; 48–87, 56–74 | – | #1241 |
| einstellungen (auch spieltag_einstellungen_*) | 805 | RAM-Zeile fehlt, Knopf „Gerät“, „Ganzer Tag“ (Remake-Erweiterungen) | 62–155, 12–17; 4–41, 222–233; 221–277, 221–230 | A295, A469, A516 (alle E) | – |
| tschuess | 14366 | Infoleiste; Kachelreihe „Gemischtes“ verschwindet im Remake | 3–319, 183–239 | – (A783 nur Eingabe) | #1231, #1241 |
| spieltag_seite1–3 (Ergebnisse) | 2840/2570/2739 | Ergebnisse (Zufall); Heimvereine 1 px links; Platzangaben (Gleichstand) | 28–207, 42–156 | – | #1232, #1235 |
| spieltag_seite4–6 (Tabellen) | 4480/4476/4283 | wie Tabellen vor dem Spieltag, dazu Ergebnisse (Zufall) | 30–298, 69–175 | A508 | #1234, #1235 |
| saisonende_hauptmenue_vorher | 3255 | Infoleiste | 0–319, 21–76 | – | #1231 |
| saisonende_zug_spieler2 | 4572 | Infoleiste; Nachricht „TEV MIESBACH ist an BURKHARD interessiert.“ fehlt im Remake | 3–316, 207–238 | – (A608) | #1239 |
| saisonende_weltmeister | 0 | gleich | – | – | – |
| saisonende_uebersicht | 3083 | Fensteroberkante und Titel 1 px tiefer (Rest 0); Oberliga-Aufsteiger (Zufall) | 4–315, 1–45 | – | #1241 |
| saisonende_ereignisse_spieler1/2 | 4397/4420 | Infoleiste; Kontostand Spieler1 745.479 DM (Original) gegen 745.474 DM | 0–319, 4–76 | – (A195?) | #1231, #1240 |
| saisonende_frage_pokal | 0 | gleich | – | – | – |

**Ablauf (kein Bild):** FILE85: Im Original läuft der Spieltag nach einem Klick auf das Vereinslogo, im Remake kommt nach dem
Import erst Manager 0 an die Reihe (#1239). Das Szenario klickt deshalb ein zweites Mal (Bild `remake_zug_manager0`).

## Zusammenfassung

**Beleg der `[ORIGINAL]`-Marker mit Bildname:** Lagen (Spaltenkanten, Linien, Fensterrand) sind am DOSBox-Bild des Originals vermessen, die em.exe-Adresse ist unbekannt; Beleg ist das pixelgleiche Bild bzw. die Zahl in diesem Bericht (nur ein Spielstand FILE85/A706).

- **Stand nach `pixel-darstellung` (PR #1245, 11.12.2026):** 20 von 60 Bildern pixelgleich, abweichende Pixel 160 853 → 58 895
  (mit der Schwankung von Laden/Sichern, y 188–193); Tabelle vorher/nachher unten.
- **Pixelgleich vor `pixel-darstellung` (Stand Base; 5 Bilder, dazu 1 Bild mit 1 Pixel):** Fairplay, Tabelle/Paarungen Europapokal, Weltmeister, Pokalfrage,
  dazu Paarungen WM bis auf 1 Pixel (Zählung berichtigt, Review #1242); Kachelreihen und Auswahlrahmen des Hauptmenüs abseits der Infoleiste.
- **Darstellung (K):** Infoleiste ohne Schatten (#1231), Spalten 1 px links (#1232), Knopfreihen (#1233), Tabellenfarbe
  (#1234), Sammelbefund (#1241, enthält A329/A330, A870).
- **Inhalt nach HOK-Import (eher V, sichtbar):** Reihenfolge bei Gleichstand (#1235, A508), Verlaufswerte (#1236), Taktikwerte
  (#1237), Scorer (#1238), Zugfolge/Nachricht (#1239), Kontostand (#1240).
- **Erwartet (E):** A295, A469, A516 (Einstellungen), A061 (Highscore-Punkte), Finanzen-Knopf „Buch“ (Remake-Erweiterung).

## Wiederholen

```powershell
foreach ($g in 'manager','mannschaft','statistiken','tabellen','paarungen','staerken','gemischtes') { powershell -NoProfile -ExecutionPolicy Bypass -File tools\dosbox\ablauf.ps1 -Ablauf "pixel-$g" -SaveGame C:\Github-Repos\eishockey-manager-referenz\original\spielstaende\FILE85.HOK -OutDir "$env:LOCALAPPDATA\em-dosbox\pixel\$g" }
```

```bash
EM_SAVEGAMES=<referenz>/original/spielstaende dotnet run --project src/EishockeyManager.Tools -- screens gamedata <ziel> pixel-file85 pixel-file85-spieltag pixel-a706-saisonende
tools/pixelvergleich.py <referenz>/original/spielstaende/bilder <ziel-mit-allen-pixel_*.png> --muster 'pixel_*.png' --maske <ordner>
```

## Ergebnis nach Umsetzung (Spur `pixel-darstellung`)

Gleicher Ablauf wie oben (Cloud, Linux; Spielstände aus dem Referenz-Repo). „vorher“ = Spalte „Pixel“ dieses Berichts (identisch
mit einem Lauf auf Base `de14b4a`, außer Laden/Sichern: dort steht ein zufälliger Verzeichnisname in der Zeile y 188–193; ohne
diese Zeile vorher wie nachher 757 bzw. 859 Pixel). Kein Bild steigt.

### Teil 1 – Infoleiste (#1231) und Knopfreihen (#1233)

- **Infoleiste** (`MainMenuScreen.DrawInfoBar`): Rahmen aus Linien statt kb\2-Rahmen (em.exe Datei 0x43EB5–0x43F9B), erhabene
  Kästen nach 0x43C38 (neuer Baustein `UI/RaisedBox.cs`), Texte mit Schatten 0 über 0x902:0x885 (Datei 0x444D9–0x4456B,
  0x44138–0x443F5), Jahr mit Ziffernbreite statt zweier Leerzeichen (0x43B1F, DGROUP 0x374 = 5). Hauptmenü und alle sieben
  Kachelbilder pixelgleich.
- **Saisonende – Ereignisse** (`SeasonEndSummaryScreen`): 0x43E21 mit 0xFE ohne Titelleiste (Zeile 21 Hintergrund), ohne
  Warnlampen, Achsen der Tabellenkurve; Titel „Saisonende“ Farbe 0x1E (Datei 0x26DAA–0x26DDE). Spieler 2 pixelgleich, Spieler 1
  bis auf den Kontostand (#1240).
- **Knöpfe** (`Widgets.Button` = 0x4BFF2): Eckpunkte bleiben Hintergrund, Beschriftung Farbe 0x1D mit Schatten 1, zentriert
  zwischen x und x + 59, gedrückt nicht versetzt. Tabellen: x = 30 + 102 · i, alle ungedrückt (Datei 0x4F85A–0x4F899).
  Spieler-Statistik nutzt denselben Knopf. Taktik-Reiter als erhabener Kasten (Form 0x43C38, Kante und Füllung 4), Schrift 0x1D,
  gewählt 0x1E, Schatten 2 (vermessen an `pixel_taktik`). Stärken 1./2. Liga pixelgleich.
- **Aus #1231:** Die Tabellenkurve ist pixelgleich (Linie nach 0x11935, `LineDrawing`; `saisonende_hauptmenue_vorher` 0 Pixel), ebenso Taktik und Aufstellung
  aus FILE85. Dieselbe Datumsformatierung zeigt der Posteingang
  (`InboxScreen`, ohne Bild). „und tschüß“: Rest ist die Kachelreihe (#1241, Teil 3).

### Teil 2 – Zahlenspalten (#1232) und Zeilenfarbe (#1234)

- **Ursache #1232:** nicht `Surface.TextRight`/`TextCentered` (unverändert), sondern einzelne Ankerwerte. Aufstellung, Verträge,
  Transfer: rechte Kanten je Spalte an den Bildern vermessen (NR und 5m der Aufstellung, Stärke der Verträge stimmten schon), „-“
  der Torhüter 1 Pixel links der Ziffernkante; Kopfzeile der Aufstellung 1 Pixel rechts, Linien x 7–232 auf y 25/209; Transfer
  Kopfzeile y 19, Linien ab x 7. Ligapaarungen: Heimverein zentriert zwischen 0 und 0xA0 (Datei 0x4ED24), nicht 159.
- **#1234:** Tabellenzeilen Farbe 0x1E (Datei 0x4FB9D), Vereine der Manager 0x18 (0x4FBD2); vorher Farbe 7.
- **Rest:** Aufstellung 271 Pixel (Blockknöpfe rechts, Ziffern in den Knöpfen), Transfer 454 (Transferliste rechts, Knopfreihe
  unten), Tabellen und Seiten 4–6 nach dem Spieltag: Reihenfolge bei Gleichstand (#1235); Paarungen: Platzzahlen (#1235).

### Teil 3 – Einzelpunkte (#1241)

- **Kopfzeile Ligapaarungen:** Spieltag mit der Mindestbreite DGROUP 0x374 vom vorigen Zeichnen, aus dem Hauptmenü 5
  (Infoleiste 0x43BC1), nach dem Blättern 2/1 (Datei 0x4EEA4/0x4EB4F); vorher immer 1/2.
- **DEB-Pokal (Paarungen, Tabelle):** Rundenname mit eigenem Leerzeichen + „   “ (DGROUP 0x4E67, Datei 0x332C6); ohne Namen
  (ab der zweiten Saison) nur drei Leerzeichen. Beide Bilder pixelgleich.
- **Saisonende-Übersicht:** Fenster y 1–209, Linien x 11–307 auf y 27/129, Wappen ab y 34 (vermessen). Rest: Auf-/Absteiger
  Oberliga (Spielstand, #1235 ff.).
- **Werbung:** Summenzeilen nach Datei 0x2AED2–0x2AFF7/0x2A5F5 (Farbe 0, „:“ bei 0x89, Beträge rechtsbündig bis 0xC6, Saldo
  linksbündig ab 0xFE). Pixelgleich.
- **Laden/Sichern:** Titel zentriert 0x5C … 0xEA, Grundlinie 0x1D, Schatten 1 (Datei 0x5BA46/0x5C448). Ohne die Zeile mit dem
  Zufallsnamen: Laden 757 → 424, Sichern 859 → 335. Rest: Verzeichnisliste („.“/„..“, zur Entscheidung im PR), Infofeld.
- **Stadion:** Bezeichnungen ab x 1, „:“ bei x 55 (deckt den Punkt von „Verkehrsanb.“). Rest: Hintergrund der Tribüne.
- **Finanzen:** Aktienfelder mit 0x30:0x800 in Farbe 8 gefüllt (Datei 0x581EE). Rest: Knopf „Buch“ (Remake-Erweiterung),
  Abstände in den Aktientexten, Partnerfelder.
- **Nicht umgesetzt:** WM-Tabelle (Flaggenrahmen), Jugend (A329/A330), Highscore (A870, Sitzungskennung), Totale („0 DM“:
  DGROUP 0x374 an der Stelle nicht verfolgt; „Ö“), Neuer (Spalte x 307), Training (Zeile y 238); Verhaltenspunkte „und tschüß“ und
  „.“/„..“ zur Entscheidung im PR.

| Bild `pixel_…` | vorher | nach Teil 1 | Teil 1 | nach Teil 2/3 | Teil 2/3 |
|---|---:|---:|---|---:|---|
| aufstellung | 3891 | 3891 |  | 271 | #1232 |
| einstellungen | 805 | 805 |  | 805 |  |
| fairplay | 0 | 0 (gleich) |  | 0 (gleich) |  |
| finanzen | 9263 | 9263 |  | 2569 | #1241 |
| frueher | 4583 | 4583 |  | 4583 |  |
| hauptmenue | 3360 | 0 (gleich) | #1231 | 0 (gleich) |  |
| highscore | 550 | 550 |  | 550 |  |
| jugend | 4528 | 4528 |  | 4528 |  |
| kachel_gemischtes | 3360 | 0 (gleich) | #1231 | 0 (gleich) |  |
| kachel_manager | 3360 | 0 (gleich) | #1231 | 0 (gleich) |  |
| kachel_mannschaft | 3360 | 0 (gleich) | #1231 | 0 (gleich) |  |
| kachel_paarungen | 3360 | 0 (gleich) | #1231 | 0 (gleich) |  |
| kachel_staerken | 3360 | 0 (gleich) | #1231 | 0 (gleich) |  |
| kachel_statistiken | 3360 | 0 (gleich) | #1231 | 0 (gleich) |  |
| kachel_tabellen | 3360 | 0 (gleich) | #1231 | 0 (gleich) |  |
| laden | 1545 | 1541 | Verzeichniszeile (Zufallsname) | 1205 | #1241 (Zeile y 188–193 Zufallsname) |
| neuer | 38 | 38 |  | 38 |  |
| paarungen_1liga | 3489 | 3489 |  | 115 | #1232, #1241 |
| paarungen_2liga | 3267 | 3267 |  | 132 | #1232, #1241 |
| paarungen_debpokal | 163 | 163 |  | 0 (gleich) | #1241 |
| paarungen_europapokal | 0 | 0 (gleich) |  | 0 (gleich) |  |
| paarungen_oberliga | 3344 | 3344 |  | 104 | #1232, #1241 |
| paarungen_wm | 1 | 1 |  | 1 |  |
| saisonende_ereignisse_spieler1 | 4397 | 16 | #1231 | 16 |  |
| saisonende_ereignisse_spieler2 | 4420 | 0 (gleich) | #1231 | 0 (gleich) |  |
| saisonende_frage_pokal | 0 | 0 (gleich) |  | 0 (gleich) |  |
| saisonende_hauptmenue_vorher | 3255 | 28 | #1231 | 28 |  |
| saisonende_uebersicht | 3083 | 3083 |  | 475 | #1241 |
| saisonende_weltmeister | 0 | 0 (gleich) |  | 0 (gleich) |  |
| saisonende_zug_spieler2 | 4572 | 1306 | #1231 | 1306 |  |
| sichern | 1647 | 1643 | Verzeichniszeile (Zufallsname) | 1116 | #1241 (Zeile y 188–193 Zufallsname) |
| spieler | 982 | 962 | #1233 | 962 |  |
| spieltag_einstellungen_nachher | 805 | 805 |  | 805 |  |
| spieltag_einstellungen_vorher | 805 | 805 |  | 805 |  |
| spieltag_seite1 | 2840 | 2840 |  | 352 | #1232 |
| spieltag_seite2 | 2570 | 2570 |  | 264 | #1232 |
| spieltag_seite3 | 2739 | 2739 |  | 319 | #1232 |
| spieltag_seite4 | 4480 | 3862 | #1233 | 2024 | #1234 |
| spieltag_seite5 | 4476 | 3858 | #1233 | 2073 | #1234 |
| spieltag_seite6 | 4283 | 3665 | #1233 | 1551 | #1234 |
| stadion | 2076 | 2076 |  | 1488 | #1241 |
| staerken_1liga | 305 | 0 (gleich) | #1233 | 0 (gleich) |  |
| staerken_2liga | 305 | 0 (gleich) | #1233 | 0 (gleich) |  |
| staerken_laender | 623 | 318 | #1233 | 318 |  |
| staerken_oberliga | 631 | 326 | #1233 | 326 |  |
| tabelle_1liga | 4219 | 3601 | #1233 | 1568 | #1234 |
| tabelle_2liga | 4273 | 3655 | #1233 | 1741 | #1234 |
| tabelle_debpokal | 163 | 163 |  | 0 (gleich) | #1241 |
| tabelle_europapokal | 0 | 0 (gleich) |  | 0 (gleich) |  |
| tabelle_oberliga | 4260 | 3642 | #1233 | 1536 | #1234 |
| tabelle_wm | 5132 | 5002 | #1233 | 5002 |  |
| taktik | 6580 | 5879 | #1233 | 5879 |  |
| totale | 60 | 60 |  | 60 |  |
| training | 29 | 29 |  | 29 |  |
| transfer | 4038 | 4038 |  | 454 | #1232 |
| tschuess | 14366 | 11006 | #1231 | 11006 |  |
| verein | 1657 | 1657 |  | 1657 |  |
| vertraege | 2996 | 2996 |  | 0 (gleich) | #1232 |
| werbung | 621 | 621 |  | 0 (gleich) | #1241 |
| wm_statistik | 828 | 828 |  | 828 |  |
| **Summe** | 160863 | 109542 | | 58889 | |

Pixelgleich nach Teil 1: 16 Bilder (vorher 5), nach Teil 2/3: 20 Bilder, dazu Paarungen WM mit 1 Pixel. Kein Bild steigt
(Laden/Sichern ohne Zufallszeile, siehe oben).

**Stand Runde 35 (Spur `zusagen-35`, Ablauf `pixel-file85`):** `tschuess` 11006 → 0 (pixelgleich). `laden`: Dateiliste pixelgleich, „.“ und
„..“ vorhanden (Bereich 48–87, 56–74: 178 → 0). `sichern`: dort bleiben 88 Pixel, weil `*.HOK` beim Sichern grau ist (Remake). Rest beider
Bilder: Verzeichnis, Dateiname und je zwei Pixel an den Pfeilen.

**Stand Runde 35 (Spur `funde-anzeige`, Ablauf `pixel-file85`):** `laden` 1046 → 330: Beschriftung, Name und „\“ pixelgleich, übrig der andere Ordner in der
Verzeichniszeile (326) und vier Pixel an den Pfeilen. `sichern` 1046 → 423: dazu graue `*.HOK` (88) und die Endung `.EMS` statt `.HOK` (Remake).

**Stand Runde 35 (Spur `anzeige-reste`, Ablauf `pixel-file85`):** `sichern`: `*.HOK` gelb wie im Original, Dateiliste pixelgleich (88 → 0). `transfer` 454 → 319:
Schatten des Titels „Transferliste“ (135 → 0). Ablauf `transfer-kauffenster-file40`: Kauf- und Leihfenster (x 0–170, y 26–73) pixelgleich mit
`file40_08` und `file40_09`.
