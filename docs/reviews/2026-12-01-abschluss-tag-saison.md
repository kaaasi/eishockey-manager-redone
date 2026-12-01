## 1. Merge-Empfehlung

**Nein für Tages- und Saisonwechsel auf `7677ccf6d38efc1a2ecbeca942c7f356db0ec592`.** Nach dem doppelten Zwangsabstieg stimmen die Ligen und das Fenster „Saisonende“. Beim ersten Blick auf die Zweitligatabelle der neuen Saison steht EC Bad Nauheim jedoch auf Platz 12. FILE85 und die Originalaufnahme zeigen den Verein auf Platz 1.

## 2. Befunde

**P2-1 · Falsche Startordnung der Zweiten Liga nach FILE84.** In FILE84 belegt Weißwasser Platz 1 vor Kassel. Nach den beiden Aufstiegsrunden stehen Bad Nauheim und Köln auf den entsprechenden Sätzen. In `SuccessorOrder` übernimmt die Schleife über `InnerMoves` für Weißwassers Platz den Zwischenstand nach der ersten Gruppe (Kassel). Kassel spielt nach dem zweiten Tausch in der Oberliga und fällt beim Filtern heraus. Bad Nauheim wird als fehlendes Mitglied hinten angehängt. Damit rücken die übrigen elf Zweitligisten um einen Platz auf. Die Abweichung tritt bereits bei identischer Abschlusstabelle der Vorsaison auf. [Season.cs, Zeile 329](https://github.com/kaaasi/eishockey-manager-redone/blob/7677ccf6d38efc1a2ecbeca942c7f356db0ec592/src/EishockeyManager.Core/Season.cs#L329)

**Ausführbarer Beleg.** Im Repo-Wurzelverzeichnis mit verknüpftem `gamedata/` und `EM_SAVEGAMES` auf dem Verzeichnis der Originalstände ausführen. Die Probe übernimmt Import, Tageslauf und Saisonwechsel aus dem A667-Skript. Sie liest die ursprüngliche Platzliste direkt aus FILE85. Das Bild `file85_17.png` bestätigt die Reihenfolge am ersten Spieltag.

```sh
python3 -I - <<'PY'
import os, sys
from pathlib import Path
sys.path.insert(0, "tools/reverse-engineering/abgleich")
import a667_saisonwechsel as a
saves = Path(os.environ["EM_SAVEGAMES"]).resolve()
s85 = a.hokread.Save(saves / "FILE85.HOK")
soll = [a.names(s85)[i] for i in s85.block("5CCB")[12:24]]
a.HARNESS += """
var order = LeagueTable.Compute(g, League.ZweiteLiga, TableView.Gesamt, 0);
Console.WriteLine("EVENTS|ORDER|" + string.Join(";", order.Select(x => N(x.Club.Index))));
"""
ist = a.remake(saves / "FILE84.HOK")["EVENTS"][-1][1].split(";")
print("Bad Nauheim, Soll/Ist:", soll.index("EC BAD NAUHEIM")+1, ist.index("EC BAD NAUHEIM")+1)
assert ist == soll
PY
```

Ergebnis auf dem geprüften Head: `Bad Nauheim, Soll/Ist: 1 12`, anschließend `AssertionError`. **Testlücke:** Der vorhandene A667-Abgleich sortiert die Vereinsnamen für den Vergleich der Ligamitglieder. Ein Fehler ausschließlich in der Tabellenreihenfolge lässt seinen Exitcode grün.

## 3. Ausgeführte Prüfungen und akzeptierte Abweichungen

Unabhängiger Checkout, vor der Prüfung `git status --porcelain` leer, `git rev-parse HEAD` wie oben. Delta ab `b2705c5`, SDK 10.0.402. Originaldaten und Referenzbilder aus `kaaasi/eishockey-manager-referenz` auf `7a9dfd37`. Die festen Kriterien der Abschluss-Checkliste wurden übernommen.

| Lauf | bestanden | fehlgeschlagen | übersprungen |
|---|---:|---:|---:|
| `tools/pruefen.sh --schnell` mit Originaldaten | 4212 | 0 | 0 |

- **Vier Saisonwechsel.** `dotnet test tests/EishockeyManager.Core.Tests -c Release --filter 'FullyQualifiedName~MultiSeason_|FullyQualifiedName~FourSeasons_|FullyQualifiedName~FourChanges|FullyQualifiedName~TwentySeasonChanges'` ergab 187 grüne Fälle. Zusätzlich die folgenden gezielten Prüfungen mit `EM_REQUIRE_GAMEDATA=1` (25/25):
  ```sh
  dotnet test tests/EishockeyManager.Core.Tests -c Release --no-build --filter 'FullyQualifiedName~StartOrdnungErsteSaisonTests|FullyQualifiedName~WeltkugelSatz0KontoTests|FullyQualifiedName~WeltkugelSatz0TageslaufTests|FullyQualifiedName~SaisonendeDoppelterPlatzOriginalTests|FullyQualifiedName~WorldOnly_OneWorldCup|FullyQualifiedName~MultiSeason_FourChanges_StartOrderAndGroupGoals'
  ```
  Im Vereinsmodus mit beiden Knöpfen prüft `MultiSeason_FourChanges_StartOrderAndGroupGoals` bei jedem Wechsel die Starttabellen. In „nur Weltkugel“ bleibt der Managerverein in `WorldOnly_OberligaStartAtBottom_FourSeasonChanges_AccountSetEachYear` viermal in der Oberliga und erhält jeweils 400.000 DM. Beide Läufe je mit aktivem und passivem Manager. Zusätzlich vier neue Spiele mit der Original-Vereinsdatenbank (`ClubDatabase.Load`, Saat 3, Verein 1, Startliga Oberliga). Im Vereinsmodus diente `RngTwinProbeTests.Run` als Fahrer, im Weltkugelmodus spielte der aktive Manager Freundschaftsspiele. Alle vier Kombinationen erreichten von 1993 aus die Saison 1997 mit je vier Rückblicken.
- **Modusangabe im Auftrag.** Der Wert 0 ist in der Spielvorbereitung dieses Heads nicht startbar. Fahne und Weltkugel ergeben 4, nur Weltkugel ergibt 1. Fünf Modusprüfungen grün, darunter `Mode_NoButton_CannotStart` und `Mode_Defaults_BothButtons_Mode4`. In den 83 Referenzständen `FILE*.HOK` kommt das Modusbyte 4 (64-mal), 1 (15-mal) oder 2 (viermal) vor. Der erzwungene Wert 0 wurde nur in der A408-Byteprobe geprüft. [Modusabbildung](https://github.com/kaaasi/eishockey-manager-redone/blob/7677ccf6d38efc1a2ecbeca942c7f356db0ec592/src/EishockeyManager.Core/CupsNationalMode.cs#L24)
- **Zwangsabstieg und Saisonende (A667, #1099).** `python3 -I tools/reverse-engineering/abgleich/a667_saisonwechsel.py --spielstaende "$EM_SAVEGAMES" --exe gamedata/em.exe --gamedata "$PWD/gamedata"` ergab Exit 0. Beide HOK-Prüfsummen gültig, beide Statusbytes 0x04, Halt Tag 231 (29. April), danach `StartNextSeason()`. In den beiden oberen Ligen stimmen jeweils alle zwölf Vereine mit FILE85 überein, in der Oberliga die zehn feststehenden. Sichtabgleich der ausgegebenen Fensterzeilen mit `file85_01.png`: Bundesliga zweimal Weißwasser grün, Zweite Liga Köln und Bad Nauheim rot sowie Bad Nauheim und Füssen grün, Oberliga Kassel und Memmingen rot. Die zwei grünen Oberliga-Neulinge werden ausgelost.
- **Startordnung (#1108, #1118).** Vier Saaten bestätigen den Platz des verdrängten Vereins beim Start in der Oberliga. FILE92A stimmt in allen drei Ligen mit der HOK-Platzliste überein. Nach Import von FILE93 (zweite Saison ohne Rückblick) steht der Managerverein weiter auf einem der beiden abstiegsrelevanten Oberligaplätze. Der synthetische Fall prüft zusätzlich die ganze Liste vor und nach dem Wechsel der Saisonnummer.
- **WM-Schleife (A408).** `python3 -I tools/reverse-engineering/abgleich/a408_tageslauf_modus1.py "$EM_SAVEGAMES/FILE19.HOK" gamedata/em.exe` ergab 683 externe Aufrufe in identischer Reihenfolge in Modus 1 und erzwungenem Modus 0, darunter je 25 Aufrufe von Heilung und Training. FILE18 → FILE48 bestätigt im Remake die Belastung aller Kaderplätze von Satz 0 und das unveränderte Konto. FILE19 → FILE20 bestätigt dieselben betroffenen Plätze und die Änderungsrichtung. Zufallsabhängige Einzelwerte und ein pixelgenaues Neurendern des Saisonendefensters waren außerhalb dieser Probe.
- **Akzeptierte [APPROX].** Laut R28-Liste bleiben insbesondere die aus der Ligazugehörigkeit abgeleiteten Startpaare und gepatchten Platzlisten (A1037, K) sowie die Ableitung der Folgetabelle aus der Abschlusstabelle (A161, E) bestehen. P2-1 betrifft die Zuordnung der Tauschpartner bei bekannter Ausgangsreihenfolge. [Abweichungen zum Stand R28](../analyse/abweichungen-v1-stand-r28.md)
- **Erwartet offen.** GitHub bestätigt #1100 (Torhüterprämie Weißwasser), #1120 (X-Marker einschließlich A667) und #1121 (Funktionskarte/Klassenliste) als offen. Für die acht D-Einträge gilt weiterhin „offen nach v1.0“ gemäß R28-D3 = B.
