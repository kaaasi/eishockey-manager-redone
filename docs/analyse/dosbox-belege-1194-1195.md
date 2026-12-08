# Belege im Original für #1194 und #1195 (Runde 30, Spur `dosbox-belege`)

Stand 08.12.2026, lokale Claude-Code-Session (Opus 5.5) auf JK-NUC6CAY, Windows 11 Pro, DOSBox Staging 0.83.1. Werkzeug:
[tools/dosbox/ablauf.ps1](../../tools/dosbox/README.md) mit den Abläufen unter `tools/dosbox/ablaeufe/`. Bilder nur im
Referenz-Repo (`original/spielstaende/bilder/file85_skript_*`, kaaasi/eishockey-manager-referenz#51, Abschnitt „Runde 30,
Spur dosbox-belege“ in `original/spielstaende/README.md`), keine im Code-Repo (Regel 2.1).

## Ergebnis

- **#1194 bestätigt:** Im Original öffnet „Totale“ die Serien/Einnahmen/Zuschauer, „Früher“ die Ewige Tabelle und „Verein“
  den Verlauf – wie Handbuch S. 32–33 und der Sprung em.exe 0x457E1 (Index 0–2 → 0x2D5AE, 0x2E356, 0x2C1EE). Das Remake hat
  jede Kachel um eine verschoben (Issue). Umsetzung: Spur `statistik-tabelle`, Teil 1.
- **#1195 bestätigt und Seitenfolge belegt:** Mit „Tabelle“ an zeigt das Original nach dem Spieltag die Ligatabelle. Reihenfolge
  nach den Managerspielen: **erst alle Ergebnisseiten** (sofern „Ergebnisse“ an) in der Ligafolge 1. Liga → 2. Liga →
  Oberliga, **dann alle Tabellenseiten** in derselben Ligafolge, dann das Hauptmenü. Der Schalter wirkt je Liga und unabhängig
  davon, ob in der Liga ein Manager spielt (die Oberliga-Tabelle kam ohne Manager in der Oberliga). Umsetzung: Spur
  `statistik-tabelle`, Teil 2.

## Ausgangsstand

`FILE85.HOK` aus `original/spielstaende/` (Referenz-Repo `main` `94afaa57`), **unverändert, kein `emtool hok patch`**: Er hat
schon Manager in zwei Ligen. Dump (`emtool hok dump`): 10.09.1994, Byte 0x7A9 = 1 (vor dem 1. Spieltag), 2 Manager, Manager am
Zug 1; Manager 0 „Joerg“ KÖLNER EC Liga 1 (2. Liga) Platz 2, Manager 1 „NeuerSpieler“ ES WEIßWASSER Liga 0 (Bundesliga)
Platz 12. Im Hauptmenü von Manager 1 genügt ein Klick aufs Vereinslogo, dann läuft der Tag (Manager 0 hatte schon abgegeben).
Gespeicherte Einstellungen: Meldungsmatrix ganz aus, DEB-Pokal/Europapokal/WM-Spiele aus, Torszenen aus
(`file85_skript_einstellungen_vorher`).

Alle Läufe mit fester DOS-Uhr `09/10/1993 08:00:10` (Standard von `ablauf.ps1`); keine Handbuchfrage.

## Teil 1: Statistik-Kacheln (#1194)

Ablauf `statistik-kacheln`: große Kachel „Statistiken“ (Platz 2), dann nacheinander die kleinen Kacheln 1–3, je Bildschirmfoto,
Rechtsklick zurück ins Hauptmenü (die Kachel „Statistiken“ bleibt gewählt).

| Kleine Kachel (Aufschrift im Bild) | Bildschirm im Original | Bild | Remake heute |
|---|---|---|---|
| 1 „Totale“ | Serien G/H/A, Überzahl/Unterzahl, Einnahmen/Ausgaben je Monat, Zuschauer, Finanzen (0x2D5AE) | `file85_skript_kachel1` | Ewige Tabelle |
| 2 „Früher“ | „Ewige Tabelle“ mit Bilanz des eigenen Vereins (0x2E356) | `file85_skript_kachel2` | Verlauf |
| 3 „Verein“ | Verlauf Europacup / DEB-Pokal / Liga, Zeile „1993 1. Platz der Zweite Liga“ (0x2C1EE) | `file85_skript_kachel3` | Serien |

Die Aufschriften der Kacheln stehen im selben Lauf auf `file85_skript_statistiken` (Totale, Früher, Verein, Spieler, Fairplay,
WM). Die Zuordnung Bildschirm ↔ Adresse folgt den Inhalten in `docs/reverse-engineering.md` („Statistiken“).

Laufbeleg (Wanduhr 81 s, Rückgabe 0; Schrittzeilen gekürzt):

```
> powershell -NoProfile -ExecutionPolicy Bypass -File tools\dosbox\ablauf.ps1 -Ablauf statistik-kacheln `
    -SaveGame C:\Github-Repos\eishockey-manager-referenz\original\spielstaende\FILE85.HOK -OutDir …\belege-statistik-kacheln
   0,8 s  Lauf 1: DOSBox starten
  25,7 s  Lauf 1: Hauptmenü
  34,5 s  Bildschirmfoto: …\statistiken.png
  41,2 s  Seite 1: kachel1_01.png
  47,8 s  Seite 2: kachel1_02.png (Hauptmenue)
  57,2 s  Seite 1: kachel2_01.png
  63,6 s  Seite 2: kachel2_02.png (Hauptmenue)
  71,9 s  Seite 1: kachel3_01.png
  78,5 s  Seite 2: kachel3_02.png (Hauptmenue)
  78,5 s  Fertig in 78,5 s
```

Ein früherer Lauf derselben Sitzung (gleiche Klicks, andere Ablaufdatei) ergab bytegleiche Kachelbilder (SHA-256 im
Referenz-README).

## Teil 2: Seitenfolge nach dem Spieltag (#1195)

Abläufe `spieltag-*`: Kachel „Gemischtes“ → „Einstellungen“, Felder der Meldungsmatrix setzen, Rechtsklick zurück, Klick aufs
Vereinslogo („Tag weiter“), Zwischenbildschirme aufzeichnen (`film`), dann jede Seite fotografieren und per Rechtsklick weiter,
bis das Hauptmenü erscheint.

| Lauf (Ablauf) | Schalter an | Seiten nach den Managerspielen | Bilder |
|---|---|---|---|
| `spieltag-ergebnisse-tabelle` | Ergebnisse und Tabelle, alle Ligen | Ergebnisse Bundesliga → Ergebnisse Zweite Liga → Ergebnisse Oberliga → Tabelle 1. Liga → Tabelle 2. Liga → Tabelle Oberliga → Hauptmenü | `file85_skript_et_1…7` |
| `spieltag-tabelle` (zweimal) | Tabelle, alle Ligen | Tabelle 1. Liga → Tabelle 2. Liga → Tabelle Oberliga → Hauptmenü | bytegleich `et_4…7` |
| `spieltag-tabelle-2liga` | Tabelle, nur 2. Liga | Tabelle 2. Liga → Hauptmenü | bytegleich `et_5`, `et_7` |

Einzelheiten aus den Bildern:

- **Vor den Seiten** laufen die beiden Managerspiele (ES WEIßWASSER – EC RATINGEN, KÖLNER EC – EV FÜSSEN) auf einem Bildschirm
  ohne Eingabe, rund 23 s (`file85_skript_managerspiele`, Fensterbild). Danach kommen die Seiten nur noch auf Mausklick.
- **Ergebnisseite:** Kopf „Bundesliga 1.Spieltag 60.MINUTE“ (bzw. „Zweite Liga“, „Oberliga“), sechs Paarungen mit Platz und
  Stärke, Managervereine gelb.
- **Tabellenseite:** Kopf „TABELLE Gesamt 1.Spieltag“, zwölf Vereine mit Bilanz, S-U-N, Punkte, Tore, Tordifferenz,
  Knöpfe „Heim“, „Gesamt“, „Auswärts“; Managerverein gelb. Titelzahl = gerade gespielter Spieltag (1).
- **Weiter:** Rechtsklick in die Bildmitte. Ein Linksklick an (294 | 53) auf der Tabelle der 1. Liga ließ die Seite stehen
  (Erkundungslauf; nur diese Stelle geprüft).
- **Danach:** Hauptmenü Mittwoch 13.09.1994, Manager 0 „Joerg“ am Zug, Meldung „Der DEB hat die Sicherheit Ihres Stadions
  gerügt!“ (in allen Läufen gleich).
- Die Ergebnisse waren in allen Läufen gleich (gleiche DOS-Uhr); auch „Ergebnisse“ an/aus änderte sie nicht.

Laufbeleg Ergebnisse und Tabelle (Rückgabe 0; Schrittzeilen gekürzt):

```
> powershell -NoProfile -ExecutionPolicy Bypass -File tools\dosbox\ablauf.ps1 -Ablauf spieltag-ergebnisse-tabelle `
    -SaveGame C:\Github-Repos\eishockey-manager-referenz\original\spielstaende\FILE85.HOK -OutDir …\belege-spieltag-ergebnisse-tabelle
  26,6 s  Lauf 1: Hauptmenü
  38,0 s  Bildschirmfoto: …\einstellungen_vorher.png
  55,5 s  Bildschirmfoto: …\einstellungen_nachher.png
  61,7 s  Bild tagesablauf_01
  62,4 s  Bild tagesablauf_02
  85,5 s  Bild tagesablauf_03
  86,2 s  Bild tagesablauf_04
  93,9 s  Seite 1: tag_01.png
 100,3 s  Seite 2: tag_02.png
 106,7 s  Seite 3: tag_03.png
 113,1 s  Seite 4: tag_04.png
 119,5 s  Seite 5: tag_05.png
 126,0 s  Seite 6: tag_06.png
 131,6 s  Seite 7: tag_07.png (Hauptmenue)
 131,6 s  Fertig in 131,6 s
```

Laufbelege der übrigen Läufe (gleicher Aufruf mit anderem `-Ablauf`): `spieltag-tabelle` 104,5 s, Seiten 1–4, Seite 4
Hauptmenü; `spieltag-tabelle-2liga` 86,7 s, Seiten 1–2, Seite 2 Hauptmenü. SHA-256 der Seiten im Referenz-README; gleiche
Werte über alle Läufe.

## Folgerungen für die Spur `statistik-tabelle`

- #1194: Anmeldung Totale → Serien (`ClubStatisticsScreen`), Früher → Ewige Tabelle (`EternalTableScreen`), Verein → Verlauf
  (`HistoryScreen`), Beleg `file85_skript_kachel1…3`.
- #1195: Nach dem Spieltag (nach den Ergebnisseiten aller Ligen) je Liga 0, 1, 2 mit gesetztem Schalter `ReportKind.Table` eine
  Tabellenseite „TABELLE Gesamt <n>.Spieltag“, weiter per Klick; Ligen ohne Manager eingeschlossen. Beleg `file85_skript_et_*`.

## Nicht geprüft (Restlücken)

- Spieltage, an denen eine Liga nicht spielt oder Pokal/Europapokal/WM läuft; Play-offs und Aufstiegsrunde.
- „Drittelpause“ und Torszenen (blieben aus).
- Stände mit nur einem Manager oder mit einem Manager in der Oberliga; die Ligafolge spricht dafür, dass die Managerliga keine
  Rolle spielt ([APPROX] Schluss aus der Oberliga-Seite ohne Manager).
- Welche Taste außer Rechtsklick in die Bildmitte eine Seite weiterschaltet.

## Laufbedingungen

DOSBox Staging 0.83.1, Fenster 4:3 Standardgröße, 3000 Zyklen/ms, Windows PowerShell 5.1; Spielordner
`original/gamedata` (Referenz-Repo `main` `94afaa57`), Spielstand `original/spielstaende/FILE85.HOK`.
