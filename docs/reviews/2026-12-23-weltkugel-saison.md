# Erstreview PR #1427 – Spur `weltkugel-saison`: Saisonwechsel im Modus „nur Weltkugel“ (#1426)

Claude Code (Opus 5.6), frische Sitzung ohne Implementierungskontext, geplanter Lauf 23.12.2026.

- Base `83812e09c76443a8df11243a537b7b2eaad59c5b`, Head `808661d64714183bcb9a4f564a67f1529ba6d90c` (= Head des PR und der Übergabe;
  Checkout: `git rev-parse HEAD` = Head, `git status --porcelain` leer).
- Referenz-Repo erreichbar (`git ls-remote … HEAD` = `9e2df6d`). Mutationen und Proben nur in getrennten Arbeitskopien.

## 1. Merge-Empfehlung

**Nein** für Head `808661d`, allein wegen WKS-01 (P2): Die neuen Namen kommen immer aus dem Kader Deutschlands. Im Original gilt das erst,
nachdem der Stand einmal gesichert (oder geladen) wurde. Im nie gesicherten Spiel rechnet `main` richtig und der Head falsch. Es genügt eine
Bedingung oder eine Entscheidung des Nutzers.

Alles andere trägt: TAG06 → TAG07 stimmt in allen 8.284 rand- und 9.698 lrandom-Zügen mit dem Mitschnitt überein, 5 statt 773 Felder,
jeder Rest hat ein Issue oder eine Entscheidung. Andere Modi sind unverändert.

## 2. Befunde

### WKS-01 (P2) – Namen aus dem Kader Deutschlands auch im nie gesicherten Spiel

[`Transfer.PoolNames.cs:94–101`](https://github.com/kaaasi/eishockey-manager-redone/blob/808661d64714183bcb9a4f564a67f1529ba6d90c/src/EishockeyManager.Core/Transfer.PoolNames.cs#L94-L101)
(`NameSource`) liefert im Modus „nur Weltkugel“ für den Managerverein immer Deutschland. Der Kommentar behauptet das als `[ORIGINAL]`.

**Im Original** heißt der Satz des Managervereins bis zum ersten Sichern wie der Verein. Erst die Sicherung schreibt „DEUTSCHLAND“ darüber:
0x5B4CB baut den Kopf und kopiert bei DGROUP 0xD0B9 = 1 den Namen des Satzes 0x6AC über den Satz des Managervereins (Datei 0x5B54F–0x5B57F), ohne ihn
zurückzuschreiben (steht schon in `docs/formate/spielstand-original.md`, Abschnitt zum Kopf). Jeder HOK trägt deshalb „DEUTSCHLAND“ (alle 28 Stände des
Modus geprüft); der Verlauf TAG06 → TAG07 kann den anderen Fall nicht zeigen. Das automatische Sichern hilft dort nicht: Sein Zähler 0x5148 steigt nur bei
0xA70E = 0 (Datei 0x44E61–0x44E69), das Hauptmenü dieses Modus läuft mit 0xA70E = 5 (Datei 0x55584, 0x555A3; Lesart).

**Beleg 1, Nachbildung des Kopfs** (`emu16.py`, Datei 0x5B51C–0x5B587, Satz 7 = „EV LANDSHUT“): Modus 1 → „DEUTSCHLAND“, Modus 4 → „EV LANDSHUT“.

**Beleg 2, Nachbildung von 0x5ACA0** (Art 0, dann Art 1) mit echter Namenssuche 0x5AA34, echtem Vergleich 0x038DB, echtem Generator 0x0C037/0x024DF und
`kb\23`; Attrappe ist nur das Laden der Datenbank 0x5AC03. Eichung am Mitschnitt `tag07` (Zustand `0xEB427DAD` vor Zug Nr 11689):

| Name des Satzes 11 | Züge (Mitschnitt 727) | erste Abweichung | rand danach (Mitschnitt `0x660A2864`) | Poolnamen anders als TAG07 |
|---|---:|---:|---|---:|
| DEUTSCHLAND | 727 | keine | `0x660A2864` | 0 von 199 |
| EV LANDSHUT | 745 | Zug 136 | `0xE27B7D6A` | 145 |

**Beleg 3, neues Spiel im Remake, nie gesichert** (`NewGame.Create` mit Originaldatenbank, Modus 1, bis zum ersten Saisonwechsel; Zustand unmittelbar
vor `RenameFreeSlots` als HOK ausgeleitet und mit derselben Nachbildung gerechnet, Länder in der Satzfolge der neuen Saison):

| Verein, Saat | rand danach, Original (Satz trägt den Vereinsnamen) | `main` | Head | freie Plätze mit anderem Namen oder Satz, `main` / Head |
|---|---|---|---|---:|
| Düsseldorfer EG, 1 | `0xD49B334D` | `0xD49B334D` | `0x4FAAD4BC` | 0 / 116 |
| Kölner EC, 2 | `0x84C8E341` | `0x84C8E341` | `0x8EE25B86` | 0 / 144 |
| SB Rosenheim, 3 | `0xC5E22D5F` | `0xC5E22D5F` | `0x032D6ED6` | 0 / 130 |

Mit „DEUTSCHLAND“ im Satz (gesichertes Spiel) ist es umgekehrt: Der Head stimmt in allen drei Fällen (0 Plätze), `main` nicht. Der PR berichtigt also
den gesicherten Fall und verschlechtert den nie gesicherten.

**Wirkung:** andere Namen und Vereine im Pool und ab dem ersten Saisonwechsel eine andere Zugfolge, nur in diesem Modus. Kein Test deckt den Fall ab:
`FourSeasonChanges_WorldOnly` (neues Spiel) bleibt grün, wenn `NameSource` den Vereinskader liefert.

**Vorschlag:** Kennzeichen „Satz trägt den Namen des Landes“ (nach Import gesetzt, im neuen Spiel erst mit dem Sichern) samt Test an einem neuen Spiel. Dass
Sichern den weiteren Verlauf ändert, ist ein Zweifelsfall nach `AGENTS.md` 2.9 und gehört dem Nutzer vorgelegt. Will er eine feste Regel, genügt sie
mit `[ABWEICHUNG]` statt `[ORIGINAL]` und Eintrag im PR; der Code bliebe dann wie er ist.

### Erwartet offen, bestätigt (kein neuer Befund)

TAG06 → TAG07, genau 5 Felder: A88D +0x0 (#1428), Satz 0 +0x18–0x1A (#1429), Satz 0 Platz 16 und 17 +0x15 (#1430, zwei Felder), Konto von Satz 5
(kein Etat beim Laden, Nutzer 22.12.2026). Die drei Zweifelsfälle des PR sind sachlich richtig beschrieben und rechnen wie im Original.

## 3. Ausgeführte Prüfungen

**`tools/pruefen.sh`, alle drei Läufe** (Head `808661d`, SDK 10.0.402); CI `build` auf dem Head grün:

| Lauf | bestanden | fehlgeschlagen | übersprungen |
|---|---:|---:|---:|
| Mit Originaldaten (`EM_REQUIRE_GAMEDATA=1`) | 5193 | 0 | 0 |
| Ohne Originaldaten (`EM_SKIP_GAMEDATA=1`) | 3197 | 0 | 930 |
| Pflichtlauf ohne Daten (scheitert wie gewollt) | 3198 | 1995 | 0 |

**Punkt 1, Umverteilung 0x07C7E.** Zugprotokoll `verlauf-tag` ab TAG06 (Uhr 08:00:10, srand + 2 s) gegen `mitschnitt/tag07`, ohne den eigenen Strom
„Computerkader“:

| Stand | rand gleich | davon 0x054F2 (398) | davon 0x07DFE (78) | lrandom gleich | rand am Ende (Original `0x2907C4EC`) |
|---|---:|---:|---:|---:|---|
| Base | 1.492 von 8.284 | 0 | 0 | 9.698 | – |
| Head | 8.284 von 8.284 | 398 | 78 | 9.698 | `0x2907C4EC` |

Zähler 0x48FB: Startwert in em.exe 0, in keinem Block des Spielstands, nur 0x07EF1 liest und schreibt ihn. Rückgabe der Vereine 0x557B0–0x557E3 und
0x3CA90–0x3CAAA gelesen: Kaderplatz +0x0C & 0x7F → Pool +0x1D, ohne Prüfung des Modus. Beides passt zum Code.

**Punkt 2, Namen.** Siehe WKS-01.

**Punkt 3, andere Modi; Punkt 5, Felder** (`verlauf-tag`, `hok export`, `hok diff`, beide Stände selbst gerechnet):

| Schritte | Base | Head |
|---|---|---|
| TAG06 → TAG07 | 773 | **5** (Grenze 186) |
| TAG00 → … → TAG06, je Tag | je 1 | je 1 |
| TAG07 → AUTO08; TAG07 → 08 → 09 → 10 | je 1 | je 1 |
| FILE52 Tag 1–8 | je 0 | je 0 |
| FILE84 Tag 1–6 | 212, 30, 23, 1, 1, 1 | 206, 30, 23, 1, 1, 1 |
| FILE84 Tag 1, `EM_VERLAUF_MEISTERREST=1` | 62, rand `0x0311BF45` | 56, rand `0x0311BF45` |

An FILE84 Tag 1 entfallen genau sechs Zeilen (AB7B +0x1094–0x10B3, #1409), keine kommt dazu; rand danach weiter `0x239DD0BD`. Der einzige geänderte
Abdruck ist `FourSeasonChanges_WorldOnly` (Modus 1); rot ohne Umverteilung, die Begründung im PR trifft zu.

**Ewige Tabelle 0x5667A** (Datei 0x566E4–0x56759 gelesen): keine Prüfung des Modus; Platzfeld 0x8288 in allen 28 Ständen des Modus überall 0.

**Punkt 4, Mehrsaisonprobe Modus 1.** Eigene Probe über sechs Saisonwechsel, passiv und mit allen Freundschaftsspielen, ab zwei neuen Spielen und
FILE11, FILE21, FILE54, FILE81, FILE92, FILE93: 8 von 8 grün. Je Wechsel 199 verschiedene Poolspieler, kein Ligaplatz auf Deutschland, Tore im Byte-Bereich,
Stand nach Sichern und Laden bytegleich mit dem Lauf ohne Laden, Export ohne Rückwirkung.

**Rückmutationen** (`WeltkugelSaisonwechselTests` und `FourSeasonChanges_WorldOnly`, 17 Tests, ohne Mutation grün): 17 von 17 rot.

| Zurückgenommen | rot |
|---|---:|
| Umverteilung / `NameSource` / Rückgabe am Saisonende | 5 / 5 / 5 |
| Rückgabe beim Herausnehmen / vor „auto“ / im Angebot | je 1 |
| Zähler / Platzfeld / Titelträger (ewige Tabelle) / Titelbytes / Platzliste / WM-Plätze / Rekordzeilen | je 1 |
| Poolzähler (Löschen / Umbenennen) | je 1 |
| Auslosung Europapokal / DEB-Pokal | 3 / 1 |

**Akzeptierte `[APPROX]`:** keine neuen. **Dateigrenzen:** `GameState.Integration.cs` minimal, die übrigen Dateien mit Ursache im PR begründet.
**Annahmen, nur gelesen:** Auslosungen ohne geführten Pokal in Modi außer 1 nach einem Import (`KeepUnplayedDraw`, wirkt nur im Export).
**Nicht geprüft:** Pixelvergleich (keine Bildschirmdatei geändert).
