# Abschlussprüfung vor v1.0, Teil 1 von 7 · Laden/Speichern und HOK

## 1. Merge-Empfehlung

**Nein für `7677ccf6d38efc1a2ecbeca942c7f356db0ec592`** (Base `b2705c5`). Zwei der vier angeforderten HOK-Rundreisen enden mit einem unladbaren Export. Außerdem kann der Sicherndialog beim ersten Schreiben in einen geschützten Ordner das laufende Spiel abbrechen. Die nativen Schema-65-Rundreisen aller vier Stände sind bytegleich.

## 2. Befunde

**P2-1 · Der Export von FILE44 und FILE84A gelingt, sein Reimport scheitert.** Nach dem ersten Import gilt der zweite Tageswechsel. Der Schreiber übernimmt den erhöhten Zähler 218 und zieht für den Tagesindex den gespeicherten Versatz ab. Der Leser erkennt 217/218 erneut als Markierungstag und weist dieses Datum ab. Die Quell-HOK und die erzeugte EMS bleiben nutzbar. Für FILE44 ist die Grenze seit Runde 22 dokumentiert. [Schreiber, Z. 266](https://github.com/kaaasi/eishockey-manager-redone/blob/7677ccf/src/EishockeyManager.Core/OriginalExport.cs#L266) · [Leser, Z. 101](https://github.com/kaaasi/eishockey-manager-redone/blob/7677ccf/src/EishockeyManager.Core/OriginalImport.cs#L101) · [Früherer Nachweis](../archiv/reviews/runde-22/2026-11-17-hok-play-off-marken.md)

Probe aus dem gebauten Repo mit den Referenzständen in `$EM_SAVEGAMES` und verlinktem `gamedata/`:

```bash
o=$(mktemp -d)
hok() { dotnet src/EishockeyManager.Tools/bin/Release/net10.0/emtool.dll hok "$@" --gamedata gamedata --seed 1993; }
for f in FILE44 FILE84A FILE18 FILE92; do
  hok import "$EM_SAVEGAMES/$f.HOK" "$o/$f.ems" &&
  hok export "$o/$f.ems" "$o/$f-out.HOK" &&
  hok import "$o/$f-out.HOK" "$o/$f-neu.ems"
  echo "$f Rückgabecode $?"
done
```

Jeder Export meldet 47.949 Byte und gültige Prüfsummen. Der letzte Schritt liefert für FILE44 und FILE84A jeweils Exit 1 mit „Tagesindex 217 (DGROUP 0xA969) vor Zähler 218 außerhalb des 13. April.“ FILE18 und FILE92 liefern Exit 0. **Testlücke:** Der Bytevergleich liest die Exportstruktur, prüft die Prüfsumme und kehrt für FILE44 vor dem Feldvergleich zurück. FILE84A fehlt in seiner Fallliste. Für die Abnahme zählt hier, ob der Spielkern den exportierten Zustand samt Datum und Konto wieder laden kann. [Rundreisetest, Z. 198](https://github.com/kaaasi/eishockey-manager-redone/blob/7677ccf/tests/EishockeyManager.Core.Tests/OriginalExportRoundTripTests.cs#L198) · [Prüfung, Z. 287](https://github.com/kaaasi/eishockey-manager-redone/blob/7677ccf/tests/EishockeyManager.Core.Tests/OriginalExportRoundTripTests.cs#L287)

**P2-2 · Fehlendes Schreibrecht beim Anlegen des Spielstandordners beendet den Sicherndialog mit einer unbehandelten Ausnahme.** Das betrifft beispielsweise den ersten Speicherversuch in einem schreibgeschützten Profil. `Directory.CreateDirectory` liegt vor dem Block, der Zugriffsfehler in `IOException` übersetzt. Die Ausnahme verlässt den UI-Updateaufruf. Der Nutzer bekommt keine Fehlermeldung im Spiel und kann den laufenden Stand über den Dialog nicht mehr sichern. [SaveFiles.cs, Z. 171](https://github.com/kaaasi/eishockey-manager-redone/blob/7677ccf/src/EishockeyManager.UI/Screens/SaveLoad/SaveFiles.cs#L171) · [SaveLoadScreen.cs, Z. 509](https://github.com/kaaasi/eishockey-manager-redone/blob/7677ccf/src/EishockeyManager.UI/Screens/SaveLoad/SaveLoadScreen.cs#L509)

Probe aus dem Repo mit .NET 10 als normaler Linux-Benutzer:

```bash
p=$(mktemp -d)
mkdir "$p/profil"
chmod 500 "$p/profil"
dotnet new console -o "$p/probe" --no-restore
dotnet add "$p/probe/probe.csproj" reference src/EishockeyManager.UI/EishockeyManager.UI.csproj
cat > "$p/probe/Program.cs" <<'CS'
using EishockeyManager.Formats;
using EishockeyManager.UI;
using EishockeyManager.UI.Screens.SaveLoad;
using EishockeyManager.UI.Testing;
var d = ScreenDriver.Create(GameData.Locate("gamedata"));
d.StartNewGame();
SaveContext.For(d.Host).Directory = args[0];
d.OpenTile("Sichern");
d.Type("PROBE");
d.Press(Key.Enter);
Console.WriteLine(d.MessageOpen);
CS
dotnet run -c Release --project "$p/probe" -- "$p/profil/Spielstaende"
```

Ergebnis beim Druck auf Enter: `UnauthorizedAccessException` aus `SaveFiles.WriteAtomic`, Z. 171, über `SaveLoadScreen.Save`, Z. 507. Erwartet ist das vorhandene Meldungsfenster „Fehler beim Dateizugriff !“ mit weiter bedienbarem Spiel. Die Gegenprobe mit beschreibbarem Elternordner erzeugte PROBE.ems.

## 3. Ausgeführte Prüfungen

Eigener, sauberer Checkout (`git rev-parse HEAD`, `git status --porcelain`), SDK `10.0.402`. Originaldaten und Spielstände aus Referenz-Commit `7a9dfd37`, `sha256sum -c --quiet SHA256SUMS` im Ordner `original/` erfolgreich.

| Original | Datum und Konto nach Erstimport | Schema 65, Laden → erneut speichern | HOK-Export → Reimport |
|---|---|---|---|
| FILE18 | 14.04.1994 · 500.000 DM | bytegleich | Datum und Konto erhalten |
| FILE44 | 15.04.1994 · 18.027.183 DM | bytegleich | P2-1 |
| FILE84A | 15.04.1994 · −1.000.000 DM | bytegleich | P2-1 |
| FILE92 | 14.04.1994 · 500.000 DM | bytegleich | Datum und Konto erhalten |

- **Schema 65:** Für jede erzeugte EMS die Datei eingelesen und `bytes.SequenceEqual(SaveGame.Save(SaveGame.Load(bytes).Game!))` geprüft. Alle vier Vergleiche ergaben `true`.
- **Nur Weltkugel, A411/A671:** Entschlüsselte Original- und Exportblöcke mit `hokraw.Hok` verglichen. Alle 30 Poolverweise in Satz 0 stimmen je Stand überein, davon 25 belegt bei FILE18 und 20 bei FILE92, jeweils Besitzer 0. Die vier Teamwerte bleiben 82/81/81/80 bzw. 28/28/28/28. `python3 -I tools/reverse-engineering/abgleich/a671_konto.py "$EM_SAVEGAMES/FILE92.HOK" "$EM_SAVEGAMES/FILE93.HOK" gamedata/em.exe` ergibt für das Original 119.200 DM nach vier Monatsabschlüssen, ohne Kontosetzung 219.200 DM. Der bestandene Remake-Test für die Saaten 1, 2, 3 und 77 erlaubt wegen der Teamwertentwicklung ±5.616 DM. [Kontoprobe](https://github.com/kaaasi/eishockey-manager-redone/blob/7677ccf/tests/EishockeyManager.Core.Tests/Season/WeltkugelSatz0KontoTests.cs#L33)
- **Historische Sicher-/Ladesperre:** Im selben `ScreenDriver` nach „Sichern“ einen Spieltag gespielt (Tag 0 → 3), dann dieselbe FILE18 zweimal über „Laden“ geöffnet. Beide Ladevorgänge erreichten das Hauptmenü mit einer neuen Spielinstanz. [Nutzerentscheidung](../formate/spielstand-original.md#sperren-beim-sichern-und-laden-original--im-remake-nicht-übernommen)
- **KAPUTT.HOK:** CLI-Import meldet „Der kleine Mogelguru“, Exit 3, Zieldatei fehlt. Der Dialogtest vergleicht den laufenden Stand vor dem Laden, im Fehlerbild und nach Rückkehr per Klick. Beide Rahmenphasen mit `emtool screens gamedata <ziel> mogelguru` gerendert. Der RGB-Vergleich gegen `kaputt_1/2` ergibt je 57 abweichende Pixel, alle im Mauszeiger bei x=181–191, y=197–207.

`tools/pruefen.sh --schnell` am geprüften Head, Release-Build mit Warnungen als Fehler:

| Lauf | bestanden | fehlgeschlagen | übersprungen |
|---|---:|---:|---:|
| Mit Originaldaten (`EM_REQUIRE_GAMEDATA=1`) | 4212 | 0 | 0 |

**Akzeptierte Abweichungen:** Es gilt der [Stand R28](../analyse/abweichungen-v1-stand-r28.md). Hier berührt sind u. a. A405 (abgeleitete HOK-ID), A403 (Weltkugel-Automatik), A532 (zweiter Tageswechsel), A585/A586 (fehlender Poolplatz, einschließlich älterer Schema-65-Stände), A1037 (gepatchte Platzliste) sowie A599/A1043 (Rückkehr vom Mogelguru). D bleibt gemäß R28-D3 = B für A095, A128, A131, A132, A625, A629, A630 und A706 „offen nach v1.0“. [#1100](https://github.com/kaaasi/eishockey-manager-redone/issues/1100), [#1120](https://github.com/kaaasi/eishockey-manager-redone/issues/1120) und [#1121](https://github.com/kaaasi/eishockey-manager-redone/issues/1121) waren bei der Abfrage offen.

**Prüfgrenze:** HOK-Reimporte liefen im Remake. Ein Start der erzeugten HOK-Dateien in DOSBox und eine vollständige Gleichheit aller HOK-Felder sind ungeprüft.
