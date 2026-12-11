# Verlaufsvergleich Original/Remake mit fester DOS-Uhr (Runde 31, Spur `dosbox-verlauf`, P9-Ausbau)

Stand 11.12.2026, lokale Claude-Code-Session auf JK-NUC6CAY (Windows 11 Pro, DOSBox Staging 0.83.1). **Teil 1** (Welle 1): Verlauf
im Original per Skript sichern und Wiederholbarkeit belegen. Teil 2 (Remake gegen Original, Welle 4 nach `zufall-regeln`) folgt.
Skripte und Anleitung: [tools/dosbox/README.md](../../tools/dosbox/README.md).

## Ergebnis Teil 1

**Abnahme erfüllt:** `FILE52.HOK` über **8 Tage** aus zwei vollständigen Läufen (A, B) mit DOS-Uhr `09/10/1993 08:00:10` – alle
acht Stände bytegleich (`tage-sichern.ps1 … -Vergleich verlauf-a` → „alle 9 Stände bytegleich“, Rückgabe 0; 9 = Ausgangsstand +
8 Tage). Zwei abgebrochene Vorläufe derselben Sitzung (Gründe unten) lieferten für die Tage 1–4 bzw. 1–6 dieselben SHA-256.

Ablage: Referenz-Repo `original/spielstaende/verlauf/file52/` (`TAG01.HOK` … `TAG08.HOK`, `verlauf.txt`), Beschreibung mit
SHA-256 in `original/spielstaende/README.md` (kaaasi/eishockey-manager-referenz#54, gemergt).

| Tag | Stand | Datum (`hok dump`) | Konto Manager 0 | Seiten nach dem Tag |
|---:|---|---|---:|---|
| 1 | `TAG01.HOK` | 13.09.1993 | 500.000 DM | Hauptmenü |
| 2 | `TAG02.HOK` | 17.09.1993 | 597.500 DM | Hauptmenü |
| 3 | `TAG03.HOK` | 20.09.1993 | 597.500 DM | Hauptmenü |
| 4 | `TAG04.HOK` | 22.09.1993 | 695.000 DM | Hauptmenü |
| 5 | `TAG05.HOK` | 24.09.1993 | 695.000 DM | DEB-Pokal 1. Runde („60. Minute“, Verlängerung „65. Minute“), dann Hauptmenü |
| 6 | `TAG06.HOK` | 27.09.1993 | 792.500 DM | drei Seiten, Hauptmenü |
| 7 | `TAG07.HOK` | 01.10.1993 | 320.908 DM | Frage „DEB-Pokal-Auslosung live verfolgen?“ → „Kein Gedanke“, Hauptmenü |
| 8 | `TAG08.HOK` | 04.10.1993 | 320.908 DM | Hauptmenü |

Alle Stände 47.949 Byte, beide Prüfsummen gültig, Manager am Zug 0. Ein Tag dauert 88–110 s (Laden ~26 s, Tagesablauf ~20 s,
Sichern ~30 s), 8 Tage 12,6 min.

## Ablauf `tage-sichern`

Das Original lässt nach dem Sichern nicht weiterspielen („Keinen heutigen Spielstand laden !“, `docs/vorlagen/dosbox-aufnahme.md`).
Deshalb ist jeder Tag ein eigener DOSBox-Start: Stand von gestern mit **derselben** DOS-Uhr laden, „Tag weiter“ (Vereinslogo),
Tagesablauf ohne Eingabe, Seiten per Rechtsklick bis zum Hauptmenü, in Platz D sichern (`ablauf.ps1 -Ablauf tag-sichern`). Ein Tag
hängt also nur von (Stand des Vortags, Startuhr) ab: Für Teil 2 heißt das, das Remake startet je Tag den Zufall aus derselben Uhr
(R31-D2 = A) und vergleicht einen Tag, nicht eine fortlaufende Folge – Abweichungen pflanzen sich nicht über den Zufall fort.

Beobachtung: Die Wiederholbarkeit hielt trotz unterschiedlicher Wanduhr-Laufzeiten der Schritte (Tag 2: 89,8 s in Lauf A, 88,6 s
und 91,3 s in den Vorläufen). [APPROX] Schluss aus dem Verhalten: Die gesicherten Werte hängen nicht davon ab, wie viel emulierte Zeit zwischen
den Eingaben vergeht (kein zeitabhängiger Zufallszug zwischen Laden und Sichern, soweit in 8 Tagen berührt); belegen muss das
die Zugkarte (`re-zufall`). Die Spielstand-ID ändert sich bei jedem Sichern (−22259 → −25525 → …), in beiden Läufen gleich.

## Unterwegs gefunden und behoben

- **Pokalseite mit Verlängerung (Tag 5):** Nach dem Rechtsklick auf „DEB-Pokalspiele … 60. Minute“ folgt dieselbe Seite mit
  „65. Minute“; sie unterscheidet sich nur in Minute und Ergebnissen (weniger als 200 Pixel). Die Seitenfolge wartete auf eine
  „deutliche“ Änderung (Schwelle 200 wegen des Zeigers) und brach nach 120 s ab. Jetzt: Zeiger nach dem Klick in die Ecke, Schwelle
  20 Pixel.
- **Frage „DEB-Pokal-Auslosung live verfolgen?“ (Tag 7):** wartet auf einen Knopf. Neuer Bildschirm `Frage` (zwei
  Fragezeichen-Felder, orange Kante); die Seitenfolge klickt den rechten Knopf, die Verneinung. Gegenprobe an 528 Rohbildern des
  Referenz-Repos: die Signatur trifft nur solche Fragen (Pokal-Auslosung zweimal, „und tschüß…“ zweimal – rechts „Kein Gedanke“ –,
  Leihangebot – rechts „Nein!“).

## #1198 (Review dosbox-probe)

- **B1 Fokus:** `Invoke-EmClick` und `Send-EmKey` prüfen vor jeder Eingabe, dass das DOSBox-Fenster des Starts vorn ist
  (`Assert-EmFocus`, Fenster aus `Start-EmGame`); sonst Abbruch „Fokus verloren“. Mausbewegungen ohne Klick bleiben ungeprüft
  (wirken außerhalb von DOSBox nicht).
- **B2 Eingaben:** `Assert-EmStartValues` prüft `-DosDate` (genau `MM/TT/JJJJ`, gültiges Datum), `-DosTime` (genau `hh:mm:ss`,
  gültige Uhrzeit) und die Pfade für die Autoexec (keine Anführungszeichen, keine Zeilenumbrüche) – in `Start-EmGame` und vorab in
  allen drei Skripten. Gegenprobe: `13/10/1993`, `8:00`, `25:00:00`, Datum mit Zeilenumbruch und Pfad mit `"` werden abgelehnt.
- **B4 Datum nach dem Laden:** EXPORT44 (`hok dump` 15.04.1994, Hauptmenü 16.04.) ist ein im Menü des Markierungstags gesicherter
  Stand: Der Lader zählt dort einen Tag weiter (Datei 0x54D41 → Tageswechsel 0x55204, Markierung 255 am Tagesindex DGROUP 0xA969;
  im Remake `Core/GameState.LoadQuirk.cs`). Normale Stände zeigen das Datum des Spielstands – im Verlauf FILE52 zeigt das Hauptmenü
  nach jedem Tag das Datum, das `hok dump` für den danach gesicherten Stand liest (z. B. Tag 1: „Mittwoch, 13. Sept. 1993“ /
  13.09.1993). README: Pflichtproben mit Markierungstag-Ständen erwarten `hok dump` + 1 Tag.

## Handbuchfrage und Startuhr

- Feste Uhr ist jetzt auch in `pflichtprobe.ps1` Standard (`09/10/1993 08:00:10`, wie `ablauf.ps1`); `-DosDate '' -DosTime ''`
  nimmt die Uhr des Rechners.
- Bei einer Handbuchfrage nehmen beide Skripte die DOS-Uhr 10 s später (`Get-EmNextDosTime`; bisher nur `ablauf.ps1`, die
  Pflichtprobe startete mit derselben Uhr neu und bekam dieselbe Frage). Die Uhr des gelungenen Starts steht im Protokoll
  (`Startuhr: …`) und in `startuhr.txt`, im Verlauf je Tag in `verlauf.txt`. Mit 08:00:10 kam in allen 29 DOSBox-Starts dieser
  Sitzung keine Frage.

## Hinweise für Teil 2

- Hot-Seat-Stände brauchen einen eigenen Tagesablauf (je weiterem Manager `klick 294 53`, `warte Hauptmenue`), `-Ablauf`.
- Vertragsverhandlungen, Saisonwechsel und andere Fenster mit Eingabe bedient `tag-sichern` nicht; der Verlauf FILE52 bleibt im
  September/Oktober 1993. Für längere Verläufe zuerst prüfen, welche Fragen kommen (Seitenfotos je Tag in `tagNN\`).
- Vergleich je Tag: Remake lädt `TAG(k−1)` mit Startuhr 09/10/1993 08:00:10, spielt einen Tag, exportiert, `emtool hok diff` gegen
  `TAGk`.

## Laufbedingungen

DOSBox Staging 0.83.1, 3000 Zyklen/ms, Fenster 4:3 Standardgröße, Windows PowerShell 5.1; Originaldaten
`eishockey-manager-referenz` `original/gamedata`, `FILE52.HOK` (SHA-256 `899bf758…2aa6`); `emtool hok dump` mit .NET SDK 10.0.405.
Bilder und Stände nur lokal bzw. im Referenz-Repo (Regel 2.1).
