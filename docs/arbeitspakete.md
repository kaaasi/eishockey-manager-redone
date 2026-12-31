# Arbeitspakete

Die Portierung ist in Pakete aufgeteilt, die parallel in eigenen Chats bearbeitet werden können.
Jedes Paket hat einen Branch `paket/<name>`, eigene Dateien und klare Abnahmekriterien.
Regeln und Einrichtung: [AGENTS.md](../AGENTS.md). Den Status pflegt jedes Paket nur in seinem eigenen Abschnitt.
Abgeschlossene Runden stehen in [archiv/](archiv/) und müssen beim Einstieg nicht gelesen werden.

**Koordination:** Die Leitstelle verteilt Pakete, prüft und mergt Pull Requests und pflegt Fahrplan und Doku
(Rollen: [prozess/zusammenarbeit.md](prozess/zusammenarbeit.md)).

## Aktuelle Runde: Runde 36 – gezielte Fehlersuche und Testversion 0.92 (noch zu planen)

Runde 35 abgeschlossen am 31.12.2026: [archiv/runde-35.md](archiv/runde-35.md), Testversion 0.91 veröffentlicht. Auftrag und Wege für
Runde 36 stehen unten unter „Vormerkungen“; der Plan mit Spuren, Entscheidungen und Go entsteht in einem neuen Chat der Leitstelle.

**Liste für Runde 36** (aus #1511, Stand 31.12.2026; Punkte „gelesen“ zuerst am em.exe bestätigen):

- **Befund des Nutzers aus 0.91:** F11 lässt Windows manchmal auf 1024 × 768 (#1565, Behebung in Runde 36 entschieden).
- **Aufstellung und Verletzung:** die vier Punkte „Funde aus dem Fixlauf von `verlauf-reste`“ unter „Vormerkungen“; 0x952C zählt die Feldspieler +0x32 auch außerhalb
  des Spiels neu (0x9567 → 0x38A36), das Remake nur im Spiel, sichtbar nur im Export; nimmt man einen der beiden gezeichneten Verteidiger der Reihe 3
  heraus, rückt der dritte im Original in die freie Zelle (0x40478–0x404D7), im Remake nicht (gelesen).
- **Statistik und Wettbewerbe:** Kommt ein Torhüter am Spieltag auf den Markt, fehlen seine Gegentore (`ScorersMultiSeasonTests`, Saat 8 und 10, Ursache
  vermutet); Play-off mit Penaltyschießen: `KnockoutMatch.FromReport` speichert den Gleichstand, das Original den Endstand mit Zusatztor
  (0x39770–0x397B3, gelesen); Aufstiegsseite, Knopf „Liga“ ohne Minute (`live-spieltag.md` §11 (2), Stand nicht geprüft).
- **Spielstart:** Ohne Bundestrainer zieht 0x5ACA0 Deutschland neu, `NameNationalSlots` nicht (A1189, A1218; `docs/transfer.md` Z. 240 spricht dagegen); bei „nur Weltkugel“
  leert ein Rechtsklick auf den Kopf in einer tieferen Zeile die unsichtbare Zeile 1 (0x28ACF).
- **Bedienung:** Laden/Sichern behält nach „Der kleine Mogelguru“ die Position der Markierung, auch wenn sich der Ordner geändert hat (gelesen); sehr kurze
  Klicks und Tastendrücke gehen teils verloren (Windows-Probe); Ordnerdialog beim ersten Start links oben statt über dem Spiel; F12 ohne Strg+V, „Absenden“
  trotz nur lokaler Ablage.
- **Doku im Code:** veraltete Kommentare in `Highscore.cs` (A1123), `OriginalExport.Squads.cs` (A1134), `TransferScreen.cs` zu 0x46DEF (A1357/A816).
- **Sammlungen:** #1414 und #1361 auf Erledigtes prüfen.
- **Lokale DOSBox-Sessions:** künftig auf dem Optiplex statt auf dem NUC, wenn das Zeit spart (Nutzer 29.12.2026); vor der ersten Session Halte je Sekunde
  auf beiden Rechnern messen (NUC: rund 30; Verdacht: feste Wartezeit im Debugger). Bei Erfolg `docs/vorlagen/spur-start.md` nachziehen.
- **Offen beim Nutzer (0.91 unter Windows):** Sichern auf vollen USB-Stick (etwa ab 07.01.2027), Ton mit F8 hörbar aus/an, rechte Maustaste.

### Zurückgestellt (Entscheidung Nutzer bzw. fehlende Grundlage)

- R8-A01 (Spielstände aus Spurbranches laden nicht): Spurbranches sind keine Ausgabestände.

### Vormerkungen

- **DOSBox-Aufnahme `runde-22`:** erledigt bzw. ersetzt durch die lokalen DOSBox-Sessions der Runde 30 (A625, A706 belegt;
  A095 im Original nicht herstellbar, bleibt D).
- **Vor v1.0 (R20-D3-Zusatz):** Abweichungsliste vorgelegt und entschieden (24.11.2026, Runde 24).
- **Letzter Schritt vor v1.0 (Nutzer 17.11.2026, #936):** Aufräumen (Runde 27), Abschlussprüfung (Runde 28) und deren Fixes
  (Runde 29) erledigt; Testversion 0.9 veröffentlicht. Nach R30-D5 = A: Testversion 0.91 in Runde 35, Testversion 0.92 in Runde 36, v1.0 danach.
- **Runde 36 – gezielte Fehlersuche und Testversion 0.92 (Nutzer 29.12.2026):** Die Runde dient nur der Suche nach Unterschieden zum Original und ihrer Behebung; Ergebnis ist die Testversion 0.92. Befunde des Nutzers aus 0.91 (`nutzer-befund`) legt
  der Rundenplan zur Entscheidung vor. Dazu kommen die Funde aus Runde 35 (Liste oben unter „Aktuelle Runde“). Vorgemerkte Wege: (1) **Zweigabdeckung schließen:** die 2.557 noch nicht zugeordneten Zweige von em.exe (165 Funktionen, vor allem Bildschirme, `docs/analyse/zweigabdeckung.md`). (2) **Duell im Emulator:** em.exe Tag für Tag aus
  einem HOK-Stand mit festem Zufall gegen das Remake laufen lassen und jede Abweichung melden. Zuerst ein Machbarkeitsversuch, denn `emu16.py` führt bisher nur einzelne Funktionen aus; Ausbau erst nach Entscheidung. (3) Nur bei Bedarf: zweite, blinde Zuordnung (Stichprobe von 40: ein
  übersehener Unterschied) und gezielte DOSBox-Aufnahmen. Vorschlag für das Ende der Suche: alle Zweige zugeordnet, und das Duell läuft über eine im Plan festgelegte Zahl von Tagen ohne unerklärte Abweichung. Formatänderungen brauchen ab 0.91 einen Umstellungsschritt (P7).
- **Regel für Funde (Nutzer 29.12.2026, R35-E18):** Was Spuren der Runde 35 neu finden, wird in der Übergabe gemeldet und erst in Runde 36 behoben, ausgenommen Befunde eines Reviews am eigenen PR.
- **Für Runde 36, Funde aus dem Fixlauf von `verlauf-reste` (#1535)** (bisher nur gelesen, je Teil zuerst am em.exe bestätigen): 1. Ändert der Spieler im Halt eines Vereins ohne Reihe die Taktik, gelten Einsatz und Angriff sofort (0x26/0x2C, 0x48E62). 2. Nach einem Eingriff per Klick auf Kopf oder Logo die Vereinsfelder 0x18–0x1D neu berechnen (0x952C bei jedem Verlassen der Aufstellung, Datei 0x41513–0x4151A; N-P3-1 der Nachprüfung). 3. Ein ersetzter Verletzter im Nationalteam behält seine alte Reihe (+0x15), auch im Export. 4. „VERL.“ in Farbe 0x10 (0x422E3). Abnahme: je Teil Test rot → grün; Halt ohne Änderung weiter bytegleich; Felder der Strafbank-Vergleiche und FILE84 Tag 1 nicht schlechter.
- **Testlücke Gesamtreview #848:** Speichern/Laden mitten in einer angehaltenen Live-Paarung (über die Oberfläche nicht
  erreichbar; prüfen, sobald ein Speicherweg im Live-Spiel dazukommt).
- **Nach v1.0 (Nutzer 02.12.2026):** Unabhängigkeit von den Originaldateien (#1169: Import beim ersten Start, dann eigene
  Ersatzdaten), Bugfixes der Community-Version V1.50 übernehmen und Extras untersuchen (#1170), Android-Version (#1171, nach #1169),
  Tooltips für Einstellungen (#1148), Native AOT zuletzt erneut diskutieren (#1172).
- **Nach v1.0:** Einstellungen aus R15-E3, Sprachen und
  Währungen (N1 = B, `anforderungen/zusatzfunktionen.md` A 2).

## Paket `hok-format` – Original-Spielstände `*.HOK`

Branch: `paket/hok-format` · Status: Analyse gemergt (#176, Review #178): Verschlüsselung, Prüfsummen, Kopf und Blockfolge
belegt, `emtool hok dump`, Doku `docs/formate/spielstand-original.md` (offene Liste dort). Entscheidung Nutzer:
Sicher-/Ladesperre des Originals nicht übernehmen. Weiter in Runde 7 mit `hok-patch` (Spielstände fürs Original);
Import/Export ins Remake danach.

- Nachtrag (#197, Branch `paket/hok-format-2`): Kaderplätze, Spielerpool, Training und Taktik an FILE05 belegt;
  Kaderausgabe in `emtool hok dump`. Spielstände FILE01–05 und `KAPUTT.HOK` im Referenz-Repo `original/spielstaende/`.

## Paket `wettbewerbe` – Paarungen, Stärken, Statistiken, Pokale

Branch: `paket/wettbewerbe` · Status: PR 1–7 gemergt (Runde 3); Restarbeiten in Runde 4 gemergt; PR 8 in Runde 5 gemergt (`paarungen-liga`, #128). Regeln und Belege: [wettbewerbe.md](wettbewerbe.md)

| PR | Inhalt | Stand |
|---|---|---|
| 1 | DEB-Pokal: Auslosung, Heimrecht, „best of three“, Abrechnung, Bildschirm „DEB-Pokal Auslosung“ | gemergt (Runde 3, #54) |
| 2 | Europapokal (Gruppe + Endrunde), Bildschirm Gruppen/Endrunde | gemergt (Runde 3, #54) |
| 3 | WM (2 Gruppen + K.-o.), Bildschirm Gruppe/Tabelle WM | gemergt (Runde 3, #54) |
| 4 | Stärken (Ligen, Länderteams) | gemergt (Runde 3, #54) |
| 5 | Statistiken: Ewige Tabelle (Totale), Früher | gemergt (Runde 3, #54) |
| 6 | Bundestrainer: WM-Kader, „WM Vorbereitung“ (Freundschaftsspiele), Etat; WM: Werte Deutschlands neu ausgewürfelt, Länder 20-mal getauscht | gemergt (Runde 3, #54) |
| 7 | Spielmodus „nur Weltkugel“: Spielvorbereitung, Vereinssaison überspringen, Menü des Bundestrainers | gemergt (#87 über #89) |
| 8 | Paarungen Liga | gemergt (Runde 5, #128); Pixelvergleich Runde 6 (`pixel-wettbewerbe`) |
| – | Statistiken Spieler, Verein, Fairplay, WM-Statistik | Runde 8 (`statistiken`, `nationalteam`) |

- Paarungen (Liga, Playoffs, DEB-Pokal, Europapokal, WM), Freundschaftsspiele.
- Stärken (Ligen, Länderteams: Gesamt/Abwehr/Sturm, Smileys), Statistiken (Totale, Früher, Verein, Spieler, Fairplay, WM).
- DEB-Pokal (32 Teams), Europapokal (Gruppe + Endrunde), WM (2 Gruppen + K.-o.).
- Eigene Dateien: `Core/Cups*.cs`, `Core/Statistics*.cs`, `UI/Screens/Competitions/*`, `UI/Screens/Statistics/*`.

## Paket `speichern` – Laden und Sichern

Branch: `paket/speichern` · Status: Format, Dialog und automatisches Speichern gemergt (Runde 3, [archiv/runde-3.md](archiv/runde-3.md)); #80 in Runde 4 behoben (#105)

- Eigenes Spielstandformat, Laden/Sichern-Dialog wie im Original (Dateiliste, Verzeichnis, Dateiname).
- Optional: Import von Original-Spielständen `*.HOK` (Verschlüsselung in `dateiformate.md`) und Export per Vorlage (`hok-format`) – wartet auf Original-Spielstände des Nutzers.

## Später (nach v0.5)

- `livespiel` – Anzeigetafel, Reporter, Torszenen auf den Ereignissen aus `spielberechnung` (optional abschaltbar, letzter Schritt vor v1.0)
- Zusatzfunktionen nach `docs/anforderungen/zusatzfunktionen.md`
