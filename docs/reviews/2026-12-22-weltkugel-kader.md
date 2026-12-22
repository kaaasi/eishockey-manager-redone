# Review PR #1389 – `weltkugel-kader` (Runde 33, Modus 1 ab der zweiten Saison)

Erstreview, Claude Code (Opus 5.6), frische Sitzung ohne Implementierungskontext, geplanter Lauf 22.12.2026.
Base `2304815d5710e020ddcc1a5aa9f8fba278f33205` (= aktueller `main`), Head `c2141b2e64feed370ea370d66e4aac343a683c76`
(Checkout: `git rev-parse HEAD` = Head, `git status --porcelain` leer). Referenz-Repo erreichbar (`git ls-remote … HEAD` = `85f0356`).
Mutationen und Proben nur in getrennten Arbeitskopien (`git worktree`).

## 1. Merge-Empfehlung

**Ja** für Head `c2141b2`. Kein P0–P2. Der Etat wird auf allen geprüften Ladewegen genau einmal je Ernennung gebucht, ausstehende
Buchungen gehen nicht verloren, die Abweisung greift in der Session genau an der Grenze 9/10. „auto“ rechnet mit den Poolwerten wie
em.exe. Der eine Befund (P3) bestand schon auf der Base und wird durch den PR nicht verschlechtert.

## 2. Befunde

**P3-1 (Bestand, nicht aus diesem PR) – „auto“ und die Kandidatenliste bieten Poolplätze 180–199 an, das Original nicht.**
[`CupsNational.GameState.cs:207`](https://github.com/kaaasi/eishockey-manager-redone/blob/c2141b2e64feed370ea370d66e4aac343a683c76/src/EishockeyManager.Core/CupsNational.GameState.cs#L207)
(`PoolNationalCandidates`): Die zweite Schleife hängt alle deutschen Spieler der Managerkader an, die nicht schon in den Plätzen
1 … 0xB3 standen. Gedacht ist sie für Spieler **ohne** Poolplatz; sie nimmt aber auch Spieler **mit** Poolplatz 180–199 auf. Das Original
durchsucht nur 1 … 0xB3 (Datei 0x3CCDB `cmp byte [bp-1],0xB4`, Liste Datei 0x3C5C9 `cmp word [bp-6],0xB3`).

- **Nachbildung aus den Bytes von em.exe** (Unicorn, 16 Bit): Auswahl 0x3CC01–0x3CCEA samt Art 0x4180 und Kopie 0x42EB9–0x42F09, je Stand
  3 + 10 + 16 Aufrufe, vorher Pool +0x1D der alten Kaderplätze zurückgesetzt wie 0x3CA71. Gegenprobe der Nachbildung: Aus dem Stand AUTO08
  entsteht genau dessen gesicherter Satz 5. Verglichen mit `AutoNominate()` nach dem Import an 114 Ständen (Ausländer wie im Remake,
  damit #1390 nicht hineinspielt):

  | Stand des Codes | gleich (Platz, Kondition, Technik, Form) | nur Poolplatz ≥ 180 falsch | sonst falsch |
  |---|---:|---:|---:|
  | Base | 18 | 30 | 66 |
  | Head | 84 | 30 | 0 |
  | Head, Spieler mit Poolplatz > 179 in der zweiten Schleife ausgelassen (Probe) | 114 | 0 | 0 |

- **Roter Test** (auf Base und Head gleich): FILE44 und FILE77 rot, FILE52 grün, mit der Probe alle grün. Import mit
  `resumeTurn: false`, ohne Bundestrainer `AppointNationalCoach(Managers[0])`, `AutoNominate()`, dann:

  ```csharp
  var index = game.TransferMarket.Pool.ToDictionary(s => s.Player, s => s.Index, ReferenceEqualityComparer.Instance);
  Assert.DoesNotContain(game.NationalCoach!.Squad, m => index.TryGetValue(m.Source, out var i) && i > 0xB3);
  ```

  Beispiel FILE77: Das Remake nominiert ZALAPSKI (Poolplatz 189, Pool +0x13 = 0). Kein geprüfter Originalstand hat in Satz 5 einen
  Poolplatz ≥ 180.
- **Wirkung:** nur wenn ein Manager einen solchen Spieler im Kader hat, vor allem in den Modi mit Verein. Vorschlag: eigenes Issue,
  zusammen mit #1390 beheben; dort ändert sich dieselbe Kandidatenliste.

**Erwartet offen (bestätigt):**
- #1390: Mit der Ausländereigenschaft aus Pool +0x13 statt aus dem Remake stimmen in derselben Nachbildung nur 7 statt 84 Stände. Der
  Befund betrifft also fast jeden importierten Stand.
- #1391: `NationalSquadScreen.cs:112–114` zeigt `p.Condition`/`p.Technique`/`p.Form` (Kaderplatz), das Original liest Pool +0x15–0x17
  (Datei 0x3C6DC, 0x3C71F, 0x3C762; aus dem Code gelesen). Betroffen ist auch die **Form**, die das Issue nicht nennt.
- #1392: TAG07 → AUTO08 450 Felder, davon eines das Konto. TAG00 → TAG06 278/274/264/274/144/134 Felder, auf der Base gleich viele.

**Besonders geprüft, ohne Befund:**
- *Ladewege:* `SaveGame.Load` wird in der UI nur im Dialog „Laden“ (dazu `SaveInfo`, nur Anzeige) und im Rückfallpunkt der Session
  gerufen, der HOK-Import nur im Dialog. AUTOSAVE hat keinen eigenen Ladeweg. Eine Buchung `Budget` gibt es nur in `AppointNationalCoach`,
  und die kehrt bei bestehendem Amt vorher zurück. Zusätzliche Proben siehe Teil 3.
- *Rückfallpunkt:* `GameSession.Restore` ruft die erneute Ernennung nicht auf; die Schaltersicherung bleibt also, wie sie war (richtig, da
  kein Laden des Spielers).
- *Abweisung:* Die übrigen Aufrufer von `Continue` (`SetupScreen.cs:299`, `SeasonEndSummaryScreen.cs:157`) laufen vor der Ernennung und
  können nicht abgewiesen werden. Hot-Seat: Vereinsmanager werden vor dem Zug des Bundestrainers nicht aufgehalten.
- *em.exe:* 0x454C2–0x454F2 (`cmp al,0xA`, `jnc`), 0x54CEE–0x54D38, 0x553FF–0x554CC (Schalter, Markierung, Etat) und 0x43B09 selbst
  disassembliert; Kommentare und Code stimmen damit überein.
- *Kommentarbeleg R.SCHNEIDER:* AUTO08 Platz 21, Poolsumme 225, Kaderplatz in TAG07 218 (aus den Bytes).

## 3. Ausgeführte Prüfungen

`tools/pruefen.sh` (alle drei Läufe, Head `c2141b2`, SDK 10.0.402, Ergebnis: bestanden):

| Lauf | bestanden | fehlgeschlagen | übersprungen |
|---|---:|---:|---:|
| Mit Originaldaten (`EM_REQUIRE_GAMEDATA=1`) | 5082 | 0 | 0 |
| Ohne Originaldaten (`EM_SKIP_GAMEDATA=1`) | 3157 | 0 | 892 |
| Pflichtlauf ohne Daten (scheitert wie gewollt) | 3158 | 1924 | 0 |

Mutationen (`EM_REQUIRE_GAMEDATA=1 dotnet test tests/<Projekt> -c Release --filter …`; ohne Mutation grün):

| Mutation | Ergebnis |
|---|---|
| Etat in `ReappointNationalCoachAfterLoad` wieder gebucht | rot: 12 von 22 in `WeltkugelZweiteSaisonTests`, dazu `SaveAndLoadThroughDialog_ThreeTimes…` und beide Dialogtests |
| `NationalCoach = null` am Saisonwechsel entfernt | rot: `Saisonwechsel_LeertDenWmKader…`, `VierSaisonwechsel_MitAuto` (2) |
| `RequestDay` nimmt immer an | rot: 7 (Grenze 10, TAG07–TAG09, Saisonwechsel, vier Saisonwechsel) |
| `MinSquad` 9 bzw. 11 | je rot: `Abweisung_Grenze10_DanachLaeuftDerTag` |
| Summe bzw. neuer Platz aus dem Kaderplatz statt aus dem Pool | je rot: `Auto_KaderWieImOriginal` |
| keine Ernennung am geladenen Markierungstag | rot: `Markierungstag_VorDerErnennungGesichert…` |
| Dialog „Laden“ ohne erneute Ernennung | rot: beide Dialogtests |
| nur die Prüfung in `StartLive` entfernt | grün, ohne Folge für den Spielstand: `ContinueLive` weist denselben Tag noch ab |
| P3-1 alt: öffentliches Feld in `GameState`; neuer `required`-Setter; `FastCupCalls` öffentlich | je rot: `SperreTests` |
| P3-2 alt: `private GameActions? _held` in `TrainingScreen` | rot: `KeinFeldMitAktionenOderSession` |

Eigene Proben (alle grün, außer P3-1): AUTOSAVE im Modus 1 dreimal über den Dialog geladen (Konto und Buchungen gleich); Modus 1 vor der
Ernennung zweimal als HOK gesichert und geladen, danach genau ein Etat; Abbruch mitten in der Ernennung (Rücksprung, danach ein Etat);
Laden mitten in der WM (weiterer Verlauf, Zufallszustand und Konto wie ohne Laden); Modus 4 mit zwei Managern, Grenze 9/10 über die Session
(Abweisung lässt den gesicherten Stand bytegleich, kein Live-Lauf bleibt stehen); Klick aufs Logo mit TAG07 (Kurzmeldung, Stand bytegleich).

Angepasste fremde Tests:
- *Neu gesät:* beide je mit Saat 1–8 auf Base und Head. `NationalClick_Line1FullWithoutGoalie…`: Base rot bei 4, 5, Head rot bei 2, 4, 5,
  immer an der letzten Zeile (Folge eines vollen Kaders). `SeasonEndEvents_NationalCoach…`: Base rot bei 1, 3, 7, Head rot bei 1, 2, 3, 7, auf
  dem Head immer an „Probe ohne Prämie prüft nichts“. Die neuen Saaten 1 und 4 sind auch auf der Base grün; es wurde kein Fehler verdeckt.
- *Dialogtests:* Die Base-Fassung ist auf dem Head rot und wird grün, sobald nur die neue Sicherung 0x5541F entfällt. Die Anpassung ist
  also allein dadurch nötig.

Verlauf (`verlauf-tag`, `hok export`, `hok diff`; Uhr 08:00:10, srand + 2 s, jeder Tag einzeln):
- FILE52 Tag 1–8: je 0 Felder.
- TAG07 → TAG08 → TAG09 → TAG10 (`EM_VERLAUF_OHNE_AUTO=1`): je genau 1 Feld, Konto Satz 5, 1.500.000 Drittel-DM unter dem Original.

Bildvergleich Base/Head (14 Abläufe um Bundestrainer, WM und Laden, 64 Bilder): 54 gleich, 8 weichen nur in der Zeile ab y = 188 ab
(Uhrzeit), 2 (`nationalteam-2`) im WM-Kader nach „auto“ (gewollte Folge der Poolwerte). CI `build` auf dem Head grün.

Akzeptierte `[APPROX]`: keine neue. Akzeptierte `[ABWEICHUNG]`: kein Etat beim Laden (Nutzer 22.12.2026, #1360/#1389). Annahme: In der
zweiten Saison ist die Kurzmeldung im Original nicht beobachtet, nur aus dem Code abgeleitet; der PR vermerkt das so.
