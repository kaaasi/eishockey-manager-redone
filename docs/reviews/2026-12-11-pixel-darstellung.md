# Review PR #1245 `pixel-darstellung` (Erstreview, 11.12.2026)

Base `de14b4a`, Head `9e7b656ee5e98a31afc101ae3514128fed123039` (`git rev-parse HEAD` gleich Head, `git status --porcelain` leer).
Reviewer: Claude (Sonnet 5.5), frische Sitzung ohne Mitarbeit am PR. Originaldaten und Referenz-Repo (nur lesend) waren erreichbar.

## 1. Merge-Empfehlung

**Ja** für genau diesen Head. Alle drei Läufe grün, Pixeltabelle auf 60 Bildern exakt nachgerechnet (Summe 160 853 → 58 895,
5 → 20 Bilder pixelgleich, **kein Bild steigt**), Dateigrenzen eingehalten, Gegenprobe rot. Nur P3-Hinweise, nicht blockierend.
Die Entscheidungen E1/E2 und die neuen `[APPROX]` sind unverändert offen für den Nutzer (siehe 3).

## 2. Befunde

- **P3 – `[ORIGINAL]` nur mit Bildname** (u. a. `Screens/Team/LineupScreen.cs`, `TransferScreen.cs`, `ContractsScreen.cs`,
  `Statistics/…`, `Manager/StadiumScreen.cs`, `SeasonEndSummaryScreen.cs`, `TacticsScreen.cs`; rund 10 Stellen, Suche:
  `git diff de14b4a 9e7b656 -- src | grep '^+' | grep ORIGINAL | grep -v -E '0x[0-9A-Fa-f]{3,}|Datei'`). Frage 2 der Anfrage: für
  **vermessene Lagen** (Spaltenkanten, Linien, Fensterrand) ist das DOSBox-Bild des Originals ein tragfähiger Beleg – es ist die
  Ausgabe von em.exe selbst, und das Ergebnis ist pixelgleich bzw. mit Zahl im Bericht belegt. Formal verlangt `AGENTS.md` §2 Nr. 7 eine
  Fundstelle; hier genügt „vermessen an `pixel_x` (nur ein Spielstand FILE85/A706)“. Empfehlung: Marker unverändert lassen, im Bericht
  einen Satz „Lagen vermessen, em.exe-Adresse unbekannt“ ergänzen. Kein `[APPROX]` nötig. Kein roter Beleg möglich → P3.
- **P3 – Schichtung:** `Widgets.Button` (`UI/Widgets.cs`) ruft nun `Screens.Competitions.CompetitionWidgets.Centered`; ein
  Basisbaustein hängt von einem Bildschirm-Namensraum ab. Kompiliert, nur Stil. Besser `Centered` nach `Widgets`/`Surface` heben (späteres Paket).
- **P3 – Bericht:** Abschnitt „Zusammenfassung“ in `docs/analyse/dosbox-pixel.md` nennt weiter „5 Bilder pixelgleich“ (Stand Base);
  „Ergebnis nach Umsetzung“ steht darunter und nennt 20. Einen Hinweis „Stand Base“ ergänzen.
- **P3 – Summe:** Bericht 58 889, Nachlauf 58 895 und Base 160 853 statt 160 863: genau die 3 + 3 (Laden/Sichern) bzw. 10 Pixel der
  Zeile y 188–193 mit zufälligem Verzeichnisnamen. Ohne diese Zeile exakt wie im Bericht (siehe 3). Kein Fehler.
- Sonst keine Befunde. `Surface.cs` unverändert; `MainMenuScreen.cs` nur `DrawInfoBar` und Helfer (3 Hunks); `Widgets.cs` nur `Button`,
  zwei Konstanten, eine Hilfsmethode; `RaisedBox.cs` neu und im PR genannt. Drei fremde Tests (`SeasonEnd*`) wegen jetzt
  pixelgleicher Lage angepasst, im PR begründet. Keine Originaldaten oder Bilder im Diff; keine Prozesshistorie in den Kommentaren
  (`tools/pruefen.sh` Schritt „Kommentare“ grün).

## 3. Ausgeführte Prüfungen

`source ~/claude-tools/env.sh && tools/pruefen.sh` (alle drei Läufe, SDK 10.0.402, Originaldaten per `gamedata` → Referenz-Repo):

| Lauf | bestanden | fehlgeschlagen | übersprungen |
|---|---:|---:|---:|
| Mit Originaldaten (`EM_REQUIRE_GAMEDATA=1`) | 4359 | 0 | 0 |
| Ohne Originaldaten (`EM_SKIP_GAMEDATA=1`) | 2974 | 0 | 749 |
| Pflichtlauf ohne Daten (scheitert wie gewollt) | 2975 | 1384 | 0 |

Ergebnis „bestanden“, Commit gleich Head. Build mit Warnungen als Fehler grün.

**Pixelstichprobe (alle 60 Bilder, nicht nur fünf):** `EM_SAVEGAMES=~/referenz/original/spielstaende dotnet run --project
src/EishockeyManager.Tools -- screens gamedata <ziel> pixel-file85 pixel-file85-spieltag pixel-a706-saisonende`, danach
`tools/pixelvergleich.py ~/referenz/original/spielstaende/bilder <ziel> --muster 'pixel_*.png'`, einmal auf Base (`de14b4a`, eigener
Worktree) und einmal auf Head. Spalte „Nachher“ stimmt für alle Bilder mit dem Bericht überein, außer Laden/Sichern (Zufallsname).

| Bild | Base | Head | Bericht |
|---|---:|---:|---:|
| aufstellung | 3891 | 271 | 271 |
| vertraege | 2996 | 0 | 0 |
| werbung | 621 | 0 | 0 |
| paarungen_1liga | 3489 | 115 | 115 |
| tabelle_1liga | 4219 | 1568 | 1568 |
| transfer | 4038 | 454 | 454 |
| spieltag_seite4 | 4480 | 2024 | 2024 |
| taktik | 6580 | 5879 | 5879 |
| finanzen | 9263 | 2569 | 2569 |
| laden, y 188–193 ausgeblendet | 757 | 424 | 424 |
| sichern, y 188–193 ausgeblendet | 859 | 335 | 335 |
| Summe / pixelgleich | 160 853 / 5 | 58 895 / 20 | 58 889 / 20 (+Zufallszeile) |

Zusätzlich über alle 60 Bilder: `Head ≤ Base` ohne Ausnahme (Skript über beide Läufe, Liste der steigenden Bilder leer).

**Gegenprobe:** `Widgets.ButtonTextColor` 0x1D → 1 in temporärer Kopie des Heads: `dotnet test tests/EishockeyManager.UI.Tests
--filter KnopfreihenTests` → 2 von 3 rot (Tabelle_KnopfreiheWieOriginal u. a.). Kopie danach entfernt.

**Breite Wirkung (Frage 3):** `Widgets.Button` wird von 7 Bildschirmen genutzt; außerhalb der 60 Bilder sind das Posteingang, WM-Gruppen
(`WorldCupScreen`) und Nationalkader. Szenarien `posteingang`, `nationalteam`, `wm` auf Base und Head gerendert und je Bild
verglichen: Unterschiede nur in den Knopf-Rechtecken (WM y 211–222, Nationalkader y 165–176, je 103–130 Pixel) und in der Infoleiste
des Posteingangs (y 21–76, beabsichtigt, #1231). Sichtprüfung des Knopfs „Gruppe 2“ vergrößert: dunkle Schrift mit Schatten, Eckpunkte
im Hintergrund, wie die Knöpfe der Originalbilder – keine sichtbare Verschlechterung. Nicht geprüft: Knöpfe im Posteingang mit
Nachricht (Szenario zeigt in `04_posteingang` keine Ja/Nein-Knöpfe) und alle übrigen Bildschirme außerhalb der Szenarien.

**Akzeptierte `[APPROX]`:** Werbung (Mindestbreite 0x374 = 7 der Geldausgabe nicht nachgebaut, trifft nur kurze Saldi; im Bild
pixelgleich); Paarungen (Breite 5 nach Rückkehr von „Play-Off Spiele“/„Aufstieg“; sonst nach dem Blättern 2/1; Start 5 aus dem Hauptmenü
an den Bildern pixelgleich). Beide begründet, nichts als Original behauptet.

**Erwartet offen, nur bestätigt:** E1 „und tschüß“ (11 006 Pixel, Kachelreihe; Base 14 366) und E2 „.“/„..“ in Laden/Sichern bleiben
zur Entscheidung des Nutzers (A = wie Original, B = so lassen); im Code nicht umgesetzt. Der PR-Abschnitt „Restlücken“ deckt sich
mit der Restliste im Bericht (WM-Tabelle 5 002, Jugend 4 528, Highscore 550, Totale 60, Neuer 38, Training 29 Pixel; Zahlen stimmen).

**Annahmen / nicht geprüft:** Fundstellen `em.exe` (Dateiadressen 0x43C38, 0x4BFF2, 0x4ED24 u. a.) nicht einzeln im Disassembly
nachvollzogen; belegt nur über das Pixelergebnis. Mehrsaisonprobe entfällt (nur Darstellung), im PR begründet.
