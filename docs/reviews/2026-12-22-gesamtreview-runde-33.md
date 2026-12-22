# Gesamtreview Runde 33 · 22.12.2026

Unabhängige Sitzung · Base `1cfecf627fe09cd93c1d251913c5940c6bca5b17` · Head `586eb5186be77bbf83e4195f1fb63bd3faaaad53` (`main`).
Geprüft im sauberen Checkout, Git-Tree `9050eadf5e9a1de7633cae85777fe9d2cb511660`, SDK 10.0.402. Originaldaten und Spielstände
aus `kaaasi/eishockey-manager-referenz` @ `85f03567784f622e46dd3e0d9f0665107892b766`. Umfang nach R33-D5 = B.

## 1. Merge-Empfehlung

**Ja** für den angegebenen Head. Die Gegenbeispiele und die Entscheidungen der Runde halten in den geprüften Abläufen.
Zwei Fehlerpfade betreffen eigens ausgelöste Ausnahmen und den Zustand des weiterverwendeten Hosts. Im regulären Spielablauf
wurde dafür kein Auslöser gefunden. **P0–P2: keine.**

## 2. Befunde

- **P3-1 – Zeichenfehler am Live-Halt lässt den Tageswechsel offen.**
  [`ScreenHost.Draw` (Screen.cs:160)](https://github.com/kaaasi/eishockey-manager-redone/blob/586eb5186be77bbf83e4195f1fb63bd3faaaad53/src/EishockeyManager.UI/Screen.cs#L160)
  Beleg `dotnet run --project /workspace/r33-proben/Session` mit Originaldaten und `ScreenDriver` (Standardstart 1993):
  Neues Spiel, `NextDay()`, bis zu 300 Frames bis
  `LiveMatchScreen`, dann `Host.Show` mit einem `Screen`, dessen `Draw(Surface, GameView)` eine `InvalidOperationException` wirft.
  Nach `try { Host.Draw(Surface); } catch (InvalidOperationException) { }` bleiben `InTransaction=true`, `run.Day != null`,
  `Rollbacks=0` und der EMS-Stand unterscheidet sich vom Stand vor dem Tag. Nach `run.Abort()` sind die Bytes gleich und
  `InTransaction=false`. Betrifft Zeichenfehler am Halt. Ein regulärer Auslöser im Desktop wurde nicht nachgewiesen.
- **P3-2 – Offener Transferdialog hält nach dem Rücksprung das alte Spielerobjekt.**
  [`TransferScreen.Confirm` (TransferScreen.cs:269)](https://github.com/kaaasi/eishockey-manager-redone/blob/586eb5186be77bbf83e4195f1fb63bd3faaaad53/src/EishockeyManager.UI/Screens/Team/TransferScreen.cs#L269)
  Beleg `dotnet run --project /workspace/r33-proben/Transfer` mit `ScreenDriver` (Standardstart 1993): Transfer öffnen und
  einen Stürmer ohne Leihvertrag, Angebot oder angekündigtes Karriereende anklicken. Einmal direkt bestätigen, einmal zwischen Öffnen und Bestätigen `session.Do(_ => throw new InvalidOperationException())`
  ausführen und die Ausnahme im Aufrufer fangen. Der EMS-Stand ist nach dem Rücksprung bytegleich, der Bildschirm bleibt derselbe,
  das Spielerobjekt ist ersetzt. Enter führt im Vergleichslauf zum Marktangebot, nach dem Rücksprung zu keinem Angebot. `Offer`
  weist das alte Objekt ab. Nach Neuöffnen der Transferansicht lässt sich derselbe Spieler wieder anbieten. Reguläres
  Laden und Import zeigen ein neues Hauptmenü. Die Probe betrifft das Weiterarbeiten im
  bestehenden Bildschirm nach abgefangener Ausnahme. Die Konsolenproben referenzieren den Release-Build des Heads.
- **Testlücke zu P3-1 und P3-2.** `HostAbbruchTests` wirft in `Update`. `TransferAktionenSessionTests` prüft die Transaktion beim
  Bestätigen am unveränderten Objekt. Fehler beim Zeichnen und Bestätigen nach einem Objektwechsel sind durch diese Fälle ungetestet.

## 3. Ausgeführte Prüfungen

**Schnelllauf** `NuGetAudit=false UseSharedCompilation=false tools/pruefen.sh --schnell` mit lokalem NuGet-Cache.
Der Release-Build lief mit Warnungen als Fehler. `EM_SAVEGAMES` zeigte auf `original/spielstaende`.

| Lauf | bestanden | fehlgeschlagen | übersprungen |
|---|---:|---:|---:|
| Mit Originaldaten (`EM_REQUIRE_GAMEDATA=1`) | 5082 | 0 | 0 |

**Gegenbeispiele.** Die Filter unten wurden mit `EM_REQUIRE_GAMEDATA=1 dotnet test tests/EishockeyManager.<Projekt>.Tests -c Release --no-build --filter 'FullyQualifiedName~<Klasse>'`
ausgeführt, kombinierte Filter mit `|`. Je 51 Tests in den gezielten Core- und UI-Läufen bestanden.

- **(a)** `SessionRueckfallTests` und `HostAbbruchTests`. In Minute 20 (synthetisch) bzw. 30 (Originaldaten, zwei Manager)
  sowie bei einer fehlerhaften Eingabe am Live-Halt ist der zurückgesetzte EMS-Stand bytegleich. Die Core-Probe spielt nach
  dem Rücksprung wie der Zwilling ohne Abbruch weiter. `LiveTransaktionTests` prüft zusätzlich Live-Eingriffe und den Fehler im Spielkern.
- **(b)** `WeltkugelZweiteSaisonTests` und `WorldOnlyRepeatedLoadTests`. HOK mehrfach importiert und EMS dreimal über den
  Dialog gesichert und geladen. Nationalkonto bleibt gleich. Bei `TAG07.HOK` bleiben der 14.04.1995 und 5.900.000 DM erhalten.
  Im abgewiesenen Tageslauf zieht das Remake weder rand noch lrandom. Das Originalbild `auto/hauptmenue_nach_auto.png` zeigt
  nach dem Laden desselben Ausgangsstands am 14.04.1995 6.400.000 DM. `objdump -D -b binary -m i8086` bestätigt in `em.exe`
  den Kadervergleich bei 0x454D6 und die additive Buchung bei 0x554A6. Die Kadergrenze 9/10 und vier Saisonwechsel mit „auto“ sind getestet.
- **(c/d)** Linux-Nachrechnung von `tools/dosbox/verlauf-remake.ps1 -Modus einzeln`. Ausgangs- und Tages-SHA aus `verlauf.txt`
  geprüft. Je Tag Vortags-HOK über `emtool screens gamedata <ziel> verlauf-tag` laden (`EM_VERLAUF_HOK`,
  `EM_VERLAUF_UHR=1993-09-10T08:00:10`, `EM_VERLAUF_SRAND=2`), spielen, `hok export` und `hok diff` gegen TAGnn.
  Rundreise zusätzlich mit `EM_VERLAUF_OHNE_TAG=1`. Zählung ohne Feldtoleranzen, wie in der Verlaufsdoku.

| Verlauf | Abweichende Felder je Tag | Rundreise je Ausgangsstand |
|---|---|---|
| FILE52 1–8 | 0 / 0 / 0 / 0 / 0 / 0 / 0 / 0 | 0 / 0 / 0 / 0 / 0 / 0 / 0 / 0 |
| FILE84 1–6, Börsentag je Manager | 1.015 / 30 / 23 / 2 / 60 / 318 | 105 / 0 / 0 / 0 / 0 / 0 |

**Saison, Finanzen und Laden.**
- FILE84 mit Schalter: Ladezustände beider Ströme stimmen an allen sechs Tagen. Tag 1 hat rand bis einschließlich Originalzug Nr. 5965
  und alle 2.425 lrandom-Züge gleich. Nr. 5966 weicht in der Saisonschleife ab (#1379). An Tag 2 sind alle 3.377 rand- und
  27.914 lrandom-Züge gleich (Strom, Grenzen als Paar, Ergebnis). Tag 3–5 haben dieselben Endzustände wie das Original.
  Einzeldifferenzen an Tag 2–4 entsprechen der Doku (Werbung, Nachrichtenreste, #1380); Tag 5/6 bleiben #1381/#1382.
- R33-E2 = B bestätigt. Aufruf des Börsentags bei Datei 0x3ED4A und Mitschnitt FILE84 Tag 2 gegengeprüft.
  Der Vergleichsbereich wirkt auf Import und Live-Tag im Tool. Der Spielaufruf öffnet keinen Vergleichsbereich.
  Mit `EM_VERLAUF_BOERSE_SPIEL=1` beginnt der Unterschied zu Tag 2 bei rand Nr. 2460 (239 statt 30 Felder), wie im gezielten
  `BoersentagJeManagerTests`-Lauf. Ein Manager liefert mit und ohne Bereich denselben EMS-Stand.
- R33-E4 = B bestätigt. Nach dem Saisonwechsel entfernt der Spielkern die alten Play-offs aus der Werbewertung.
  Tag 3 weicht bei der Bewertung und bei 22 Angeboten ab. In der beendeten Aufstiegsrunde fällt der Meisterterm bereits vor
  dem Saisonwechsel weg (Original-Mitschnitt FILE84 Tag 1, Wurf Nr. 4169). Das Regelwerk benutzt Wettbewerb und Termin,
  Börsentag und Marktgebot lesen Manager- bzw. Platzfolge. Keine Bindung an die Identität von FILE84 im geprüften Code.
- Ladezüge: FILE80, FILE81 und zwei WM-Verlaufsstände ziehen den Menüfaktor ohne Deutschland-Würfe. FILE84 zieht nach den
  Managermenüs vor den WM-Spielen sechs Deutschland-Würfe (Original Nr. 751–756), am 29. April keine Wiederholung.
  Varianten mit Ernennung im Modus 4 und normales Laden mit Verein sind über `DeutschlandWuerfeSaisonwechselTests`,
  `LadenDeutschlandWuerfeTests` und `WeltkugelZweiteSaisonTests` geprüft. Separat lief `FILE10.HOK` (Modus 2, ein Manager) durch Laden, Spieltag und Export:
  rand nach dem Laden `0xB7F391E9`, Export Modus 2 am 13.09.1993, Vereinskonto 500.000 DM.
- Saisonstichproben `GameState.ImportOriginal` → `Continue()` bis `SeasonOver` → `StartNextSeasonWithRenewals()` bei FILE22,
  FILE84A (je ein Manager) und FILE84B (zwei), jeweils Saat `0x6C4C` und `0x6C4F`. Alle sechs erreichen den 10.09.1994.
  Bei fehlendem Trainer je zwei Konditionswürfe (Grenzen 84–94) am WM-Eintritt und saatspezifische Länderwerte, kein späteres Neuwürfeln.
  FILE84A ist ein aus FILE44 abgeleiteter Vergleichsstand. FILE22 liefert dazu einen unabhängigen Originalstand.
- Session-Aufrufer stichprobenartig verfolgt: Finanzen, Team, Wettbewerbsabfragen, Live-Aufstellung/Taktik, Speichern und Import.
  Erfolg behält den Objektgraphen. Rücksprung und Laden wechseln ihn. Die Lesesicht folgt der Session. Die UI-Proben decken
  den normalen Rückweg aus dem Live-Eingriff und das Ersetzen im Ladedialog ab. `AdvertisingAttendanceSeasonsTests` bestätigt
  Werbewertung und Speicherung über zwei Saisons in Modus 4. Die Fehlerpfade stehen in Abschnitt 2.

**Akzeptiert.** #1350, #1361, #1379–#1382, #1390–#1392 und #1394 sind auf GitHub offen. R33-E5 = D bleibt bei P5/Runde 34
(Sperre der mutierenden Methoden und `IReadOnlyList`). Bestätigte `[APPROX]` in den Stichproben sind u. a. Wertung des
WM-Zusatzwurfs, Markt-Platz 0 und Gehalt des Nationalkaderplatzes. Kein Etat beim Laden ist die gewollte Abweichung vom Original.

**Grenzen.** Archivierte DOSBox-Läufe wiederverwendet. Keine neue DOSBox-Aufnahme, keine Vollprüfung aller Pixel,
Save-Schemata oder Zufallssaaten. Die Saisonstichproben des Remakes außerhalb FILE84 ersetzen keinen neuen Originalmitschnitt.
