# Gesamtreview Runde 35 – Testversion 0.91

Codex (unabhängige Sitzung) · Base `e1f1cfc59c291c2fa0f35134d4badd1d43b2540f` ·
Head `174591a1b2c54dbac02d0fdf34f9463503412930` (GitHub-`main`, sauberer separater Worktree) · Referenz `91e9139d`.

## 1. Merge-Empfehlung

**Nein** für diesen Head. Ein bestätigter Löschvorgang kann auf einem Dateisystem mit Groß-/Kleinschreibung den anderen
Spielstand löschen. Der Dialog muss die Auswahl bis zur Bestätigung an den genauen Dateinamen binden.

## 2. Befunde

**P2-1 – „Löschen“ kann nach dem Verschwinden der Auswahl den falschen Spielstand entfernen.** Für einen ausgewählten Eintrag
ruft `AskDelete` erneut `FindFile` auf. Fehlt die exakte Datei inzwischen, fällt die Suche auf einen anders geschriebenen Namen
zurück. Die Rückfrage zeigt beide Namen als denselben Großbuchstabentext. [SaveLoadScreen.cs](https://github.com/kaaasi/eishockey-manager-redone/blob/174591a1b2c54dbac02d0fdf34f9463503412930/src/EishockeyManager.UI/Screens/SaveLoad/SaveLoadScreen.cs#L743) · [SaveFiles.cs](https://github.com/kaaasi/eishockey-manager-redone/blob/174591a1b2c54dbac02d0fdf34f9463503412930/src/EishockeyManager.UI/Screens/SaveLoad/SaveFiles.cs#L201)

- Die Probe mit `ScreenDriver` auf Linux verwendet zwei verschiedene Dateien `DUP.HOK` und `dup.hok` im Testordner.
  „Sichern“ öffnen, `DUP.HOK` anklicken, die ausgewählte Datei extern aus dem Ordner entfernen. „Löschen“ anklicken und die
  Rückfrage zu `DUP.HOK` mit Enter bestätigen. Die andere Datei sollte bestehen bleiben. In der ausgeführten Probe ergab `File.Exists("dup.hok") == false`.
  Dieselbe Probe mit `DUP.ems` und `dup.ems` ergab denselben Datenverlust.
- Der Namensrückfall bestand bei EMS bereits in der Base (Codelesen). Das Löschen von HOK kommt in dieser Runde
  dazu. Betroffen sind Verzeichnisse, in denen beide Schreibweisen gleichzeitig existieren können.
  [Base, SaveLoadScreen.cs](https://github.com/kaaasi/eishockey-manager-redone/blob/e1f1cfc59c291c2fa0f35134d4badd1d43b2540f/src/EishockeyManager.UI/Screens/SaveLoad/SaveLoadScreen.cs#L391)
- Im vorhandenen Test `Delete_NamesDifferingOnlyInCase_RemovesTheClickedFile` direkt nach dem Zurückwechseln
  nach „spiel“ `File.Delete(Path.Combine(Game, clicked))` ergänzen. Anschließend den Test mit
  `dotnet test tests/EishockeyManager.UI.Tests --filter FullyQualifiedName~Delete_NamesDifferingOnlyInCase_RemovesTheClickedFile`
  ausführen. Die bestehende Schlussassertion verlangt den Erhalt der anderen Datei.
  [SaveLoadDirectoryTests.cs](https://github.com/kaaasi/eishockey-manager-redone/blob/174591a1b2c54dbac02d0fdf34f9463503412930/tests/EishockeyManager.UI.Tests/SaveLoadDirectoryTests.cs#L870)

**P3-2 (Testbefund) – Absturzbericht-Test unter paralleler Last rot.** `EinTeilScheitert_UebrigeEntstehen(bild.png)` erwartete
im Schnelllauf keine Ausweichempfehlung auf `tagesanfang.ems`, erhielt sie aber trotz vorhandener `spielstand.ems`.
Beim erneuten Lauf nur dieses Falls fehlte `spielstand.ems` bei der Prüfung der Dateiliste (Zeile 736).
Die Diagnose mit derselben Testmethode meldete `bild.png: Zeit abgelaufen` und `spielstand.ems: Zeit abgelaufen`.
Der Test setzt für den simulierten Bild-Timeout eine Teilfrist von 3 s, die hier auch die Spielstandprobe traf. Der
Produktstandard liegt bei 10 s. Reproduktion über
`dotnet test tests/EishockeyManager.UI.Tests -c Release --no-build --filter 'FullyQualifiedName~EinTeilScheitert_UebrigeEntstehen&DisplayName~bild.png'`.
[AbsturzberichtTests.cs](https://github.com/kaaasi/eishockey-manager-redone/blob/174591a1b2c54dbac02d0fdf34f9463503412930/tests/EishockeyManager.UI.Tests/AbsturzberichtTests.cs#L718)

**Testlücke – Voller Datenträger im Speicherdialog.** Die vorhandene automatische Probe ersetzt den Schreibvorgang.
Der Ende-zu-Ende-Fall mit vollem Dateisystem und anschließendem erneutem Sichern wurde in diesem Review separat ausgeführt.
[SaveLoadScreenTests.cs](https://github.com/kaaasi/eishockey-manager-redone/blob/174591a1b2c54dbac02d0fdf34f9463503412930/tests/EishockeyManager.UI.Tests/SaveLoadScreenTests.cs#L95)

## 3. Ausgeführte Prüfungen

`tools/pruefen.sh --schnell` mit Originaldaten, .NET SDK 10.0.402, `NuGetAudit=false`, `UseSharedCompilation=false`.

| Lauf | bestanden | fehlgeschlagen | übersprungen |
|---|---:|---:|---:|
| Mit Originaldaten (`EM_REQUIRE_GAMEDATA=1`) | 6211 | 1 | 0 |

Der Release-Build und die Kommentarprüfung waren grün. Ergebnis des Schnelllaufs war „nicht bestanden“ (P3-2).

Gegenbeispiele mit `dotnet test tests/EishockeyManager.Core.Tests -c Release --no-build --filter <Filter>` erneut
ausgeführt, **125 bestanden**. Filter umfassten `StufenTests`, `KuenstlicheStufenTests`, `DressedAfterInjuryTests` und `VerlaufFile73Tests`.
Die Enum-Mutation lief mit einer separat gebauten Basics-DLL über `dotnet vstest … /TestCaseFilter:FullyQualifiedName~Feldliste_JederStufe_IstDieEingefrorene`.

| Gegenbeispiel | Beobachtung auf dem Head |
|---|---|
| spielstand-stufen P2-1 | Feldliste erkennt Pflichtverweis und Klasse ↔ Struktur. In einer Wegwerfkopie `Eintritt` und `Sponsoren` vertauscht. Schema blieb 81, die berechnete `FinanceCategory`-Zeile weicht von der eingefrorenen ab. `Feldliste_JederStufe_IstDieEingefrorene` rot mit „Stufe 81, ohne passenden Schritt“. |
| spielstand-stufen P2-2 | Sechs ungültige `dims`-Varianten, einschließlich 65.536 × 65.536, lieferten „Feldgröße passt nicht“ vor der Allokation. |
| spielstand-stufen P3-1 | Doppelte, vertauschte und fehlende Referenzen in Manager-/Vereinslisten wurden abgewiesen. |
| spielstand-stufen P3-2 | Beim Umrechnen von `Sponsoring.Contracts` ursprüngliche Knoten laden bytegleich, geklonte Knoten werden wegen doppelter Objektnummer abgewiesen. |
| verlauf-reste N-P2-1 | Nach Ersatz und Heilung blieben in Verein und Nationalteam je 22 im Live-Kader eingesetzt. Acht 250-Tage-Proben blieben bei höchstens 22. |
| verlauf-file73 P2-1 | An den Tagen 1, 3, 7 und 9 je ein Eingriff ohne Änderung. Alle Spielerreihen und der Einsatzstatus blieben gleich. `rand` und `lrandom` entsprachen dem Mitschnitt. Der reguläre Verlauf wurde zusätzlich an allen 15 Tagen geprüft. |

- Über `ScreenDriver` führte G: auf ein eigenes Linux-tmpfs. Dort wurden 3.523.447 Byte bytegleich gesichert,
  Datei abgeschnitten und im Dialog abgewiesen (laufender Spielstand unverändert). Gültige Datei geladen, weitergespielt
  (Tag 3 → 7), erneut serialisiert und geladen. Ordner mit Modus 0500 ergab die Dateizugriffsmeldung, ohne neuen Dateieintrag.
- Das private tmpfs mit 8 MiB enthielt einen alten Stand mit 3.523.447 Byte und einen Füller von 2 MiB. Beim Überschreiben
  passte die neue Datei mit 3.529.148 Byte nicht mehr. Der Dialog meldete „Fehler beim Dateizugriff !“, alter und laufender
  Stand blieben bytegleich, keine Zwischendatei blieb. Nach Entfernung des Füllers war die neue Sicherung vollständig und ladbar.
- Die Strafbank war an FILE52 Tag 5 nach dem Tag für den Managerverein leer. Die FILE84-Proben trafen das
  Originalfeld am 30. Platz nach TAG02 → TAG03 und TAG03 → TAG04. Die Freigabe eines Spielers ohne Strafbankeintrag
  ergab nach erneutem Laden denselben Einsatzstatus wie im nahtlosen Spiel.
- Die Verletzungshalte liefen in vier Varianten über je vier Saisonwechsel, mit und ohne eigene Reihe
  sowie mit und ohne aktiven Ersatz. Die Proben zum Abbruch in der unterbrochenen Minute waren grün.
- Die Schema-81-Stände „saisonmitte“ und „weltkugel“ laden, sichern bytegleich und laufen
  je vier Wechsel weiter. Bei vier Wechseln mit zwei Managern hielten Markt und Sommerpause, aktiv und passiv.
  „Nur Fahne“, „nur Weltkugel“ und der kombinierte Modus hielten die Teamwertgrenzen. Vier Wechsel mit DEB-Pokal
  prüften Kennzeichen und Laden. Der Speicher-/Ladezwilling blieb über vier
  Wechsel bytegleich. Das Oberliga-Konto in „nur Weltkugel“ wurde viermal auf 400.000 DM gesetzt. Die Pokalprämie
  stand vor der Schuldenprüfung auf dem Konto und wurde genau einmal gebucht.
- Für #1550 und #1556 wurden mit `tools/umbau-nachweis/nachweis.py` die jeweiligen PR-Bases und -Heads gebaut.
  Je Umbau waren Schema und alle 28 Verlaufspaare bei `tag.ems`, Zufallszügen, HOK-Export und Hauptmenübild bytegleich.
  Je 57 Bildschirmfotos aus 15 Abläufen zu Aufstellung, Live-Eingriff, Kader, Finanzen, Nationalteam und Saison waren
  bytegleich. Die zusätzlichen vollständigen Bildserien wurden nach dieser Stichprobe beendet (Skriptstatus 2).
  [#1550](https://github.com/kaaasi/eishockey-manager-redone/pull/1550) · [#1556](https://github.com/kaaasi/eishockey-manager-redone/pull/1556)
- `python3 tools/reverse-engineering/abweichungen/r35_verletzung.py gamedata/em.exe` ergab 22 → 21 → 20
  Eingesetzte bei Verletzung und Strafe. `r35_dritter_verteidiger.py gamedata/em.exe` bestätigte +0x15 = 3 nach Rechtsklick
  im Spiel. `r35_ablauf.py gamedata/em.exe` stützte die Stichproben zur Reihenfolge und zum Startplatz.
- Die Bildstichprobe mit `emtool screens gamedata <ziel> speichern` verglich A: bis G: in Laden und Sichern mit
  `pixel_laden.png` und `pixel_sichern.png`. Alle 14 Knopfausschnitte lagen am selben Ort und wichen je RGB-Kanal um höchstens 1 ab.
- Der Release-Workflow für 0.91 baut ausschließlich win-x64. Der Artefaktlauf `release=keins` war erfolgreich und lieferte
  genau das Paket `EishockeyManager-0.91-win-x64`. [GitHub Actions](https://github.com/kaaasi/eishockey-manager-redone/actions/runs/52704669457)

Erwartungsgemäß sind #1276, #1361 und #1414 offen. Die Funde für Runde 36 stehen in #1511 und unter „Vormerkungen“.
[#1276](https://github.com/kaaasi/eishockey-manager-redone/issues/1276) · [#1361](https://github.com/kaaasi/eishockey-manager-redone/issues/1361) · [#1414](https://github.com/kaaasi/eishockey-manager-redone/issues/1414) · [#1511](https://github.com/kaaasi/eishockey-manager-redone/issues/1511) · [Vormerkungen](https://github.com/kaaasi/eishockey-manager-redone/blob/174591a1b2c54dbac02d0fdf34f9463503412930/docs/arbeitspakete.md#L438)

Zu den bestätigten `[APPROX]` gehören die Zwinkerzüge nach dem Verletzungshalt, das Vorspulen mit Enter/Escape und die
Strafbankleerung am Paarungsende. Die bekannten Abweichungen des FILE73-Vergleichs, darunter die überschriebene Oberliga-Paarung,
bleiben dem Vergleichsschalter zugeordnet.

Die Probe unter Windows mit dem Release-Entwurf und einem physischen Wechsellaufwerk steht beim Nutzer aus.
