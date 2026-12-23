# Nachprüfung PR #1427 – Spur `weltkugel-saison`: Fixlauf WKS-01 (W4) und W1 bis W3

Claude Code (Opus 5.6), frische Sitzung ohne Implementierungskontext, geplanter Lauf 23.12.2026.

- Base `73c5d14a1692cdc0ea5b0a2cc591d03cdb7398fa`, Head `05f667c665107d8f4a279d4b2634bace06852023` (= Head des PR und der Übergabe; Checkout:
  `git rev-parse HEAD` = Head, `git status --porcelain` leer).
- Bisher geprüft: `808661d64714183bcb9a4f564a67f1529ba6d90c` ([Erstreview](2026-12-23-weltkugel-saison.md)). `git range-diff`: die fünf alten Commits
  unverändert, dazu fünf neue; nur diese sind geprüft. Referenz-Repo erreichbar (`9e2df6d`). Proben und Mutationen in getrennten Arbeitskopien.

## 1. Merge-Empfehlung

**Nein** für Head `05f667c`, allein wegen WKS-02 (P2): Ein Spieler, der aus einem Computerkader in den Pool zurückkehrt, verliert seine
Länderspiele. Der Auftrag dieser Nachprüfung verlangt, dass getauschte und zurückkehrende Spieler ihre Zahlen behalten. Der Wortlaut von W3 („neuer
Spieler (neuer Name)“ am Platz → 0) deckt dagegen auch die Lesart des Codes. **Bestätigt der Nutzer diese Lesart, ist der Head ohne Änderung
mergefähig**; sonst genügt eine Zeile samt Test.

W1, W2, W4 (WKS-01) und die Vergleichsschalter sind ohne Befund.

## 2. Befunde

### WKS-02 (P2) – Rückkehrer aus einem Computerkader verliert seine Länderspiele

[`Transfer.PoolNames.cs:214–217`](https://github.com/kaaasi/eishockey-manager-redone/blob/05f667c665107d8f4a279d4b2634bace06852023/src/EishockeyManager.Core/Transfer.PoolNames.cs#L214-L217)
(`Exchange`): Zieht der Saisonwechsel den Namen eines Kaderspielers, tauschen Pool und Kader. Wer in den Kader geht, behält seine Länderspiele. Wer
in den Pool kommt, ist derselbe `Player`, bekommt aber `player.Caps = 0`. Wer also in einem Jahr mit 8 Länderspielen in einen Kader geht und
später zurückkommt, steht wieder bei 0.

**Beleg** (Probe über je 12 Saisonwechsel im Modus „nur Weltkugel“, WM-Kader mit „auto“, Länderspiele nur aus dem Spiel selbst; vor jedem
`StartNextSeason` alle Kaderspieler außerhalb des Pools mit `Caps > 0` gemerkt, danach dieselben Objekte im Pool gesucht):

| Stand | Rückkehrer mit Länderspielen | davon danach 0 | Beispiel |
|---|---:|---:|---|
| TAG06 | 13 | 13 | Wechsel 4: LEE, Platz 149, 8 → 0 |
| FILE11 | 13 | 13 | Wechsel 5: B.CRAWFORD, Platz 159, 7 → 0 |
| neues Spiel, Verein 3, Saat 49 | 16 | 16 | Wechsel 3: ALTMANN, Platz 34, 8 → 0 |
| neues Spiel, Verein 6, Saat 50 | 13 | 13 | Wechsel 2: KLEINDIENST, Platz 34, 8 → 0 |

In den anderen Modi greift derselbe Code: Mit gesetzten Länderspielen (5 je Poolspieler vor dem ersten Wechsel) kamen dort je Wechsel 0 bis 10 solche
Spieler zurück, alle mit 0.

**Tests:** `SaisonwechselNeueSpielerTests.CheckCounters` verlangt für jeden anderen Namen am Platz 0 und schreibt das Verhalten damit fest.

**Vorschlag:** Zeile 217 streichen, der Rückkehrer behält seinen Wert. In derselben Probe danach 47 Rückkehrer, alle mit unverändertem Wert. Rot werden dann nur
drei Fälle von `CheckCounters` (`NeuerSpieler…`, `NamenAusComputerkadern…`), die den Rückkehrer ausnehmen müssten. Mit dem Schalter
`OriginalSlotCounters` ändert sich nichts.

**Zur selben Frage (kein eigener Befund):** Je Wechsel wird auch der Name von 1 bis 8 freien Poolspielern mit Länderspielen an einem **anderen** Poolplatz
neu gezogen (TAG06, Wechsel 1: RYAN, Platz 64 mit 8 → Platz 56 mit 0). Dort legt der Code einen neuen `Player` an, mit Alter und Stärke des neuen
Platzes. Das folgt dem Wortlaut von W3. Soll der Name die Länderspiele mitnehmen, gehört das in dieselbe Entscheidung.

### Erledigt und bestätigt offen

- **WKS-01 erledigt** (W4 = A): `NameSource` trägt `[ABWEICHUNG]` mit 0x5B54F–0x5B57F. Nie gesichertes Spiel (drei Vereine): Namen aus dem Kader
  Deutschlands, keiner aus dem Vereinskader; mit und ohne Sichern samt HOK-Ausleitung gleiche Namen und gleicher Zufallszustand.
- **Weiter offen wie erwartet:** #1428, #1429, #1430 (zwei Felder), Konto von Satz 5; genau diese 5 Felder an TAG06 → TAG07.

## 3. Ausgeführte Prüfungen

**`tools/pruefen.sh --schnell`** (Head, SDK 10.0.402, Ergebnis: bestanden); CI `build` auf dem Head grün:

| Lauf | bestanden | fehlgeschlagen | übersprungen |
|---|---:|---:|---:|
| Mit Originaldaten (`EM_REQUIRE_GAMEDATA=1`) | 5219 | 0 | 0 |

**Verlauf mit Schaltern** (`verlauf-tag`, `hok export`, `hok diff`; Uhr 08:00:10, srand + 2 s), beide Heads selbst gerechnet: `tag.hok`, Feldliste und
`zuege.txt` aller Schritte bytegleich mit `808661d`.

| Schritte | Felder (beide Heads) |
|---|---|
| FILE52 Tag 1–8 | je 0 |
| FILE84 Tag 1–6 | 206, 30, 23, 1, 1, 1 |
| FILE80 → TAG00; TAG00 → … → TAG06 | 26; je 1 |
| TAG06 → TAG07 | 5 |
| TAG07 → AUTO08; TAG07 → 08 → 09 → 10 (`EM_VERLAUF_OHNE_AUTO=1`) | je 1 |

**TAG06 → TAG07 wie im Spiel:** nur W1 43, nur W2 5, nur W3 46, alle drei 84 Felder, wie im PR.

**Eigene Mehrsaisonprobe**, je sechs Wechsel mit Originaldatenbank: sechs neue Spiele (alle drei Modi, je zwei) sowie FILE11, TAG06, FILE46 und
FILE84. FILE54 und FILE93 ließen sich mit der Probe nicht starten (Stand schon am Saisonende, `Continue()` wirft); sie zählen nicht.

| Punkt | Ergebnis (60 Wechsel) |
|---|---|
| W1: Ewige Tabelle | „nur Weltkugel“ unverändert (4 Spiele), sonst fortgeschrieben (6 Spiele) |
| W2: doppelte Namen im Pool | 0; 187 bis 256 Versuche je Wechsel |
| W3: neuer Spieler am Platz | immer 0 Länderspiele |
| W3: gebliebene Spieler, in Kader getauschte Spieler | alle Zahlen erhalten |
| W3: Rückkehrer | **alle auf 0** (WKS-02) |
| HOK-Export → Import: Name, Länderspiele, im Modus 1 auch Tore je Platz | 0 Abweichungen |

**Knapper Namensvorrat:** Datenbank auf jeden 3., 6. und 40. Namen gekürzt (441, 221, 34 Namen), drei Modi, je fünf Wechsel: 0 doppelte Namen, höchstens
4.148 Versuche je Wechsel, kein Hänger; 1 bis 13 Plätze heißen „POOLSPIELER n“.

**Schalter:** Aufrufe von `OriginalEternalTable`, `OriginalPoolNames`, `OriginalSlotCounters` außerhalb der Tests nur in `Scenarios/Verlauf.cs` (Suche über
`src/`). Der Bereich stellt den vorigen Wert wieder her; kein Feld im Spielstand, keine Einstellung.

**Gelesen:** Der gemeinsame Teil von `RecordSeasonStatistics` ist nur in `AddEternalSeason` verschoben, die Bedingung greift nur bei `WorldOnly`. Platz 179:
In der zweiten Runde wird er wieder als offen geführt und zuletzt benannt.

**Rückmutationen** (`SaisonwechselNeueSpielerTests`, `SaisonwechselEwigeTabelleTests`, `WeltkugelSaisonwechselTests`, `WmPoolfelderTests`, 58 Fälle, ohne
Mutation grün): 12 von 12 rot.

| Zurückgenommen | rot |
|---|---:|
| W1: Tabelle fortschreiben / Schalter wirkungslos / stehender Meister im Managerverlauf | 2 / 3 / 2 |
| W2: wie im Original / nur eigene Art / ohne Prüfung auf freie Namen / Schalter wirkungslos | 7 / 2 / 1 / 3 |
| W3: Neuanlage / Tausch wie im Original / WM-Tore / Schalter im Tausch wirkungslos | 4 / 4 / 2 / 6 |
| W4: Namen aus dem Vereinskader | 9 |

**Akzeptierte `[APPROX]`:** keine neuen. **Annahme:** „zurückkehrende Spieler“ im Auftrag meint Rückkehrer aus Computerkadern; W3 selbst nennt sie nicht.
