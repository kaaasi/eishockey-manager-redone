# Abweichungen vom Original (vor v1.0)

## Bedienung/Pixel

| Funktion bzw. Bildschirm | Abweichung | Klasse | ID |
|---|---|---|---|
| Aufstellung: Taste C im Spiel | Die Remake-Taste C gibt es im Spiel nicht (sie würde die Regeln „im Spiel“ umgehen); das Original kennt keine Taste „A“. | E | A955 |
| Bestenliste: Escape | Escape führt als Komfort des Remakes zurück (Tasten schließen nicht). | E | A1005 |
| Fairplay: Escape schließt | Escape schließt als Komfort des Remakes (Tasten schließen nicht). | E | A1004 |
| Finanzen gehaltener Knopf | Die Wartezeiten des gehaltenen Knopfs sind von BIOS-Takten in 60-Hz-Bilder umgerechnet. | E | A773 |
| Fragefenster DEB-Pokal-Auslosung: Tasten | Enter wirkt wie „Aber klar“, Escape und rechte Maustaste wie „Kein Gedanke“. | E | A273 |
| Geräteeinstellungen | Die Geräteeinstellungen (Lautstärke, Vollbild, automatisch speichern) sind eine Remake-Erweiterung mit neuem Layout. | E | A802 |
| Hauptmenü: Escape wählt ab | Escape wählt als Komfort des Remakes ab. | E | A1002 |
| Kleiner Knopf | Der schmale Knopf für Remake-Erweiterungen ist aus dem Knopf kb\\2 zusammengesetzt. | E | A481 |
| Lautstärkeregler | Das Remake hat Lautstärkeregler 0–10, die die Amplitude linear skalieren; das Original kennt keine Regler. | E | A001 |
| Meldungsfenster mit mehr als vier Zeilen | Meldungen mit mehr als vier Zeilen gibt es nur im Remake; sie erscheinen seitenweise. | E | A810 |
| Musik nur im Titelbildschirm | Musik läuft nur im Titelbildschirm; ob das Original sie an weiteren Stellen spielt, ist nicht geprüft. | E | A267 |
| Nationalaufstellung: Tasten A und C | Wie beim Verein gibt es die Remake-Tasten A und C im Spiel nicht. | E | A953 |
| OPL2-Hüllkurve | Der Anstieg der Hüllkurve ist exponentiell mit genäherter Schrittweite statt chipgenau berechnet. | E | A261 |
| OPL2-Klangerzeugung | Die Musik wird mit einer nicht bitgenauen OPL2-Emulation erzeugt (Attack genähert, Timer/CSM fehlen). | E | A260 |
| Optionen: RAM-Zeile, Speicherprüfung, Hintergrund/Scrolling | RAM-Zeile und Speicherprüfung entfallen, Hintergrund/Scrolling sind fest an. | E | A295 |
| Optionen: Zusatzknopf „Gerät“ | Der Knopf zu den Geräteeinstellungen ist eine Remake-Erweiterung an frei gewählter Stelle. | E | A469 |
| Optionen: Zusatzschalter „Ganzer Tag“ | Der Zusatzschalter ist eine Remake-Erweiterung, seine Lage ist frei gewählt. | E | A763 |
| Penalty-Bildschirm: Escape | Escape führt als Komfort des Remakes zurück (das Original wartet auf einen Mausklick, 38h:118h, 0x0B908). | E | A1032 |
| Pfeilknöpfe (Halten ≠ 0) | Der Pfeilknopf blockiert beim Halten nicht wie die Warteschleife des Originals, sondern liefert ±1 im Bild, das das Loslassen sieht. | E | A743 |
| Pfeilknöpfe (Loslassen zwischen zwei Bildern) | Ein neuer Klick während gehaltener Richtung wird als Loslassen und neues Drücken gewertet. | E | A744 |
| Pokal-Paarungen: Rechtsklick und Esc | Rechtsklick und Esc kehren ins Menü zurück; gedrückte Pfeile werden nicht gezeigt. | E | A997 |
| Posteingang | Der Posteingang ist ein Fenster des Remakes ohne Vorbild, sein Aussehen ist angelehnt. | E | A318 |
| Posteingang | Ein eigenes Posteingangsfenster hat das Original nicht, die Texte gehören zur Nachrichtenleiste. | E | A777 |
| Spielerstatistik: rechte Maustaste | Die rechte Maustaste schließt als Komfort des Remakes. | E | A1008 |
| Spielplanfenster: Esc schließt | Esc schließt wie der Rechtsklick (Komfort des Remakes). | E | A995 |
| Vereinsstatistik: Klick schließt, Escape | Das Original kehrt nach dem Zeichnen ins Menü zurück; im Remake schließt ein Klick, Tasten nicht, Escape als Komfort. | E | A1003 |
| WM-Bildschirm: Escape | Escape führt als Komfort des Remakes zurück. | E | A1001 |
| Werbung Blättern bei gehaltener Taste | Das Remake bremst das Blättern bei gehaltener Taste, das Original blättert so schnell, wie der Rechner läuft. | E | A768 |
| Werbung Blättern bei gehaltener Taste | Wie A768: Bremse bei gehaltener Taste statt ungebremstem Blättern. | E | A769 |
| 0x0AF8D Bildstreifen kopieren/einrollen | Das zeilenweise Einrollen von Bildstreifen ist nicht als eigene Funktion nachgebaut; die Bildschirme zeichnen selbst. | K | F019 |
| 0x0BE71 Zeichen auf darstellbar prüfen (Ersatzliste) | Nicht darstellbare Zeichen werden im Remake ausgelassen statt über die Ersatzliste ersetzt. | K | F033 |
| 0x5E8B0 Text auf Höchstbreite kürzen (Speichern/Laden) | Das Original kürzt den Text hinten bis zur Höchstbreite, das Remake kürzt den Ordnerpfad vorn. | K | F166 |
| Angebotsfenster: Lage | Die Lage des Angebotsfensters stammt nur aus dem Code, ohne Videobeleg. | K | A377 |
| Angebotsfenster: Rahmen | Für das Angebotsfenster gibt es kein DOSBox-Bild; Lage aus dem Code 0x490DE. | K | A812 |
| Anzeigeziffern Stil 0 | Die Ziffer Stil 0 kopiert den Hintergrund aus dem Zielbild statt aus dem Hintergrundpuffer DGROUP 0xC12B; sichtbar gleich. | K | A447 |
| Aufstiegsrunde im Spiel: Knöpfe „Liga“ | Die Knöpfe „Liga“ öffnen die Ligapaarungen ohne Minute; das Original ruft Seite 7 mit der Minute. | K | A1021 |
| Bestenliste am Spielende: Zeilenfarbe | Der Eintrag der Sitzung steht am Spielende im Original in Farbe 10 (130, 211, 227), im Remake bis #882 in Farbe 7; im Menü behält das Remake Farbe 7, weil die Herkunft der Sitzungskennung DGROUP 0x2C4 nicht geprüft ist. | K | A870 |
| Bestenliste: Sitzungskennung | Statt DGROUP 0x2C4 dient die Startzeit der Sitzung als Kennung für die weiße Hervorhebung. | K | A353 |
| Bestenliste: Titelzentrierung | Die rechte Grenze der Titelzentrierung ist 321 statt 320, um das Video zu treffen. | K | A355 |
| Bilanzzeichen der Vereine: Ableitung aus den Ligaergebnissen | Das Remake führt die Zeichen nicht als Teamsatz, sondern leitet sie aus den Ligaergebnissen der Saison ab (dieselbe Menge wie Code 7); der Zeitpunkt des Leerens ist nicht nachgebildet. | K | A975 |
| Bildschirm Stärken: Managervereine | Die Stärken der Managervereine kommen aus der aktuellen Aufstellung statt dem Stand des letzten Tageslaufs. | K | A699 |
| Bildwechsel: Anzeigedauer | Die Anzeigedauer des Zwischenbilds ist fest 150 ms. | K | A750 |
| Bildwechsel: Dauer des Zwischenbilds | Das Zwischenbild beim Bildschirmwechsel steht eine feste Zeit statt so lange wie der Aufbau im Original. | K | A748 |
| Bildwechsel: Palette des Zwischenbilds | Das Zwischenbild nutzt die Palette von kb\\22 bzw. kb\\21 statt der des zuletzt geladenen Bilds. | K | A749 |
| Bildwechsel: Seitenwechsel nach Laden | Als „nach dem Laden“ gilt im Remake nur ein Spiel aus dem Bildschirm Laden/Sichern, jeder andere Spielwechsel als Spielstart. | K | A751 |
| DEB-Pokal-Auslosung live: Tempo | Das Aufdecken läuft mit festem Tempo (etwa ein Platz je Sekunde) und ohne die rollende Kugel des Originals. | K | A272 |
| DEB-Pokalspiele: Seite 2 statt Seite 0/1 | Das Fenster zeigt Seite 2 (Gesamt) statt Seite 0/1 wie die Play-off-Spiele; eine Taste führt als Komfort zurück. | K | A998 |
| Ewige Tabelle: Bildlauf | Der Bildlauf geht je Klick eine Zeile, die Schrittweite des Originals ist nicht gelesen. | K | A350 |
| Finanzen Betragsbalken | Die Balkenlänge wird für die Zeichnung auf 0–154 begrenzt. | K | A772 |
| Finanzen Klick auf den Balken | Ein Klick in die andere Hälfte zeichnet keinen Balken. | K | A774 |
| Finanzen Kontostand | Der Kontostand steht zentriert wie im Video, das Original füllt die Zahl auf Breite 9 auf. | K | A477 |
| Finanzen Kursgrafik Ausschnitt | Ohne sichtbaren Punkt beginnt der Ausschnitt bei 0, im Original mit einem zufälligen Stapelwert. | K | A314 |
| Finanzen Kurslinie | Die Pixelschritte der Kurslinie folgen Bresenham, die Linienroutine des Originals ist nicht geprüft. | K | A317 |
| Finanzen Regler Streifen und Marke | Streifen und Marke bleiben bis zum Verlassen stehen; ob das Original sie beim Neuzeichnen entfernt, ist nicht geprüft. | K | A313 |
| Frage Sponsorzuschuss: Fenster | Fensteraufbau und Titel der Frage nach dem Sponsorzuschuss sind ohne Videobeleg. | K | A813 |
| Frage an den Verkäufer: Fenster | Das Fragefenster an den verkaufenden Manager ist ohne Videobeleg. | K | A814 |
| Frage „Spiel beenden“ | Escape und rechte Maustaste wirken als Komfort wie „Kein Gedanke“, das Original wertet nur die linke Taste aus. | K | A783 |
| Fragefenster DEB-Pokal-Auslosung | Lage des Fensters und der „?“-Felder am Video vermessen, die „?“-Grafik ist gezeichnet. | K | A270 |
| Freundschaftsspiele: Meldung „nicht genug Geld“ | Die Meldung bleibt ein Meldungsfenster statt einer Kurzmeldung. | K | A756 |
| Historie: DEB-Pokal „nicht im Wettbewerb“ | Kein Balken; das Original füllte 90 Pixel über die Achse hinaus (Nachbildung y1 = −14); im Spiel nicht beobachtet. | K | A1007 |
| Historie: Europacup-Stufen | Stufe Gruppe 1, Endrunde 2 sind aus dem Code erschlossen. | K | A1006 |
| Infodatei-Anzeige | Textschatten schwarz 1 Pixel rechts unten statt Schatten 0, Dateigrößeprüfung entfällt. | K | A764 |
| Jugend Fahnen | Die Hintergrundfarbe 4 der Fahnen ist nach dem Video durchsichtig, der Blit-Parameter 0xC0 ist nicht entschlüsselt. | K | A329 |
| Jugend Platz-/Ligabeschriftung | Der Abstand zwischen „n.Platz“ und „m.Liga“ ist gemessen statt über die Feldbreite 2 gesetzt. | K | A330 |
| Jugend Rückkehr | Ein Klick außerhalb der Förderzeilen kehrt zurück; die Abbruchbedingung des Originals ist nicht gelesen. | K | A782 |
| Kaderliste nach Rolle | Die Sortierung nach Rolle und Nr. gilt im Remake nur für Listen der Oberfläche. | K | A685 |
| Kauf/Leihe: Eingabe des Angebots | Das Remake schreibt den Vorgabebetrag vor die Eingabemarke, das Original zeigt nur die Marke. | K | A815 |
| Kurzmeldung: Anzeigedauer | Die Dauer der Kurzmeldung rechnet mit 18,2 Hz BIOS-Takt; ob das Original den Zähler beschleunigt, ist offen. | K | A746 |
| Kurzmeldung: Aufbau | Die Kurzmeldung wird wie ein Meldungsfenster ohne Zeilen 3–5 mit dem Managernamen als Überschrift gezeichnet. | K | A747 |
| Ligapaarungen: Mindestbreite der Zahlen | Für die erste Seite gilt Breite 1; die Tabellen vor den Seiten der Minute 60 (0x50B45, 0x51049, 0x052CF) sind nicht bis in alle Unteraufrufe verfolgt. | K | A1020 |
| Ligapaarungen: Vereinsfenster | Weitere Argumente des Vereinsfensters (Lage y &gt; 140, Wert 1) wertet das Remake nicht aus. | K | A433 |
| Ligapaarungen: gemerkte Seite | Nach dem Laden beginnt die Seite mit dem Startwert statt mit dem zuletzt gezeigten Wert. | K | A432 |
| Länder: Bilanzzeichen | Die Bilanzzeichen der Länder speichert das Remake in eigener Kodierung (1/2/3). | K | A017 |
| Meldungs-/Fragefenster: Knopflage | Die Knöpfe werden 1 Pixel weiter links gezeichnet als im Code des Originals (nach Videobild 3:46). | K | A745 |
| Nationalaufstellung: Reihenwerte für das Land des Bundestrainers | Die Reihenwerte der Anzeige rechnet das Remake für das Land des Bundestrainers über +0x15 wie das Spiel; den Spielerweg 0x98F8 hat die Anzeige nicht eigens nachgebildet. | K | A974 |
| Optionen Hintergrundgrafik und Scrolling | Die Optionen Hintergrundgrafik und Scrolling führt das Remake nicht. | K | A051 |
| Posteingang: Sortierung | Den Vorrang im Sortierschlüssel setzt das Remake auf 0, die Aufrufer im Original sind nicht ausgewertet. | K | A504 |
| Posteingang: beendete Angebote | Das Remake entfernt Meldungen zu beendeten Angeboten erst im nächsten Tagesabschluss statt sofort. | K | A503 |
| Saisonende: Breite der Platzzahl | Die Mindestbreite 5 der Platzzahl ist an DOSBox-Bildern abgeglichen, nicht im Code gesetzt gefunden. | K | A437 |
| Spiele laufen: Tempo | Das Remake zeigt je Spielminute fest 1/3 s statt der Rechenzeit des Originals. | K | A478 |
| Spielerhinweis: Sperre ohne Strafbank | Außerhalb der Strafbank zeigt das Remake die verbleibenden Spiele aus SuspendedGames (im Original kommt Status 1 ohne Strafbank nicht vor). | K | A958 |
| Spieltag: Banner bei Länder-Freundschaftsspiel | Länder-Freundschaftsspiele zeigen kein Banner. | K | A458 |
| Spielvorbereitung (Hinzufügen): Escape | Escape kehrt im Hinzufügen-Modus ohne Änderung ins Hauptmenü zurück. | K | A479 |
| Spielvorbereitung: Start nur Weltkugel | Ein Restfall (zweiter, unbenannter Manager vor dem Abschalten der Fahne) wird ohne Meldung abgefangen. | K | A803 |
| Spielvorbereitung: „Los jetzt!“ | Das Remake verweigert den Start in einem im Original nicht erreichbaren Zustand. | K | A517 |
| Stadion Klickflächen Anzeigetafel/Sitzkomfort | Die Klickflächen für Anzeigetafel und Sitzkomfort sind an den Tribünen angenommen und werden nach den Teilen geprüft. | K | A781 |
| Tabellenkurve: Platzzahl | Lage der Platzzahl und Verschiebung bei nahen Kurven am Bild vermessen. | K | A784 |
| Tabellenkurve: Verschiebung der Gegnerzahl | Die Platzzahl des Gegners rückt auf 7 Pixel Abstand, nicht pixelgenau belegt. | K | A785 |
| Taktik im Spiel: Satz schreiben | Im Spiel führt das Remake Einsatz und Angriff in LiveTeam, das Spielende schreibt 0x26 neu; das Original schreibt denselben Satz beim Verlassen. | K | A1009 |
| Taktik: Pfeilrichtung bei den Modi | Welche Pfeilrichtung bei den Modi vor- bzw. zurückschaltet, ist nicht belegt. | K | A373 |
| Talentsuche läuft schon | kein Unterschied im Spiel: Meldung nur für einen Weg, den das Original nicht anbietet (Knopf ausgeblendet). | K | A724 |
| Transferdialog: Eingabezeile | Die Lage der Eingabezeile unter „Ihr Angebot:“ ist aus dem Bild geschätzt. | K | A811 |
| Transferdialoge: Lage und Aufbau | Lage und Aufbau der Kauf-, Leih-, Verkaufs- und Gebotsdialoge sind nur für die Talentsuche im Video belegt. | K | A376 |
| Transfermarkt: Art der Meldungen | Die übrigen Transfermeldungen erscheinen als Fenster mit Klick statt als Kurzmeldung; für sie ist die Art im Original nicht gelesen. | K | A816 |
| Transfermarkt: Dialoge | Kauf-, Verkaufs- und Gebotsdialoge sind im Video nicht zu sehen und folgen der Vertragsverhandlung. | K | A379 |
| Transfermarkt: Kontoleiste Beträge | Die Beträge der Kontoleiste rücken fest ein statt nach der Zahlformatierung des Originals. | K | A819 |
| Transfermarkt: Meldung nach Kauf | Das Remake zeigt nach Kauf/Leihe zusätzlich „Ihr Angebot wurde angenommen !“. | K | A818 |
| Transfermarkt: Schattenecken der Kontoleiste | An drei Schattenecken bleibt der Hintergrund stehen statt der wechselnden Farben im Bild. | K | A820 |
| Transfermarkt: Trennlinien | Das Remake vergisst überzeichnete Trennlinien, sobald sich die Liste ändert, statt die Liste neu aufzubauen. | K | A821 |
| Transfermarkt: eigener Marktplatz | Die Klickfläche des eigenen Marktplatzes ist wie Kauf/Leihe der fremden Plätze angenommen. | K | A817 |
| Vereinsfenster: Leeren des Teamsatzes | Wann das Original den Teamsatz leert, ist nicht nachgebildet; das Remake nimmt die Ergebnisse der laufenden Saison. | K | A994 |
| Vereinsfenster: Text „keine Informationen“ | Das erste Zeichen der dritten Zeile (Byte 0xE4) wird als „Ä“ gezeigt, die Glyphe ist nicht geprüft. | K | A754 |
| WM-Paarungen: gemerkte Seite | Nach dem Laden beginnt die Seite mit dem Startwert statt mit dem zuletzt gezeigten Wert. | K | A760 |
| Werbung Absage-Meldung | Die vier Texte der Absage-Meldung stehen je in einer Zeile, die Zeilenaufteilung ist nicht belegt. | K | A307 |
| Werbung Blättern aus dem Vertragsmodus | Aus dem Vertragsmodus beginnt das Blättern am jeweiligen Ende der Liste; ob das Original so startet, ist nicht belegt. | K | A770 |
| Werbung Verlängerungsfrage | Zeilenaufteilung und Knopftexte der Verlängerungsfrage sind aus den Texten zusammengesetzt, nicht aus dem Video. | K | A771 |
| Werbung Verlängerungsfrage Knöpfe | Die Knopftexte „Ja“/„Nein“ der Verlängerungsfrage sind angenommen. | K | A767 |

## Finanzen

| Funktion bzw. Bildschirm | Abweichung | Klasse | ID |
|---|---|---|---|
| Ablöse am Saisonende | Die Ablöse wird als Transfereinnahme gebucht, das Original schreibt sie ohne Buchung aufs Konto. | E | A716 |
| Börse ohne Spielstart | Ohne den Schritt beim Spielstart (Import eines Originalspielstands, von Hand gebaute Spielstände) entsteht die Börse beim ersten Zugriff aus dem Strom. | E | A831 |
| Börse: Höchstwert „kaufen“ bei Kurs 0 | Bei Kurs 0 liefert das Remake 0 statt wie das Original mit „Divide error“ abzustürzen. | E | A417 |
| Börsengebühr | Das Remake rechnet die Gebühr in ganzen DM und verwirft den Drittel-DM-Rest, das Original zieht ihn mit ab. | E | A501 |
| Finanzbuch | Das Finanzbuch ist eine Erweiterung des Remakes ohne Vorbild im Original. | E | A311 |
| Finanzen Aktienkauf bei Kurs 0 | Bei Kurs 0 liefert das Remake Höchstbetrag 0, das Original würde durch null teilen. | E | A776 |
| Finanzen Buchung nach Verlassen des Streifens | Das Remake löscht den Betrag beim Verlassen des Streifens, im Original bleibt er stehen und ein späterer Klick in die Buchungszeile bucht ihn erneut mit der dann gültigen Auswahl. | E | A775 |
| Finanzen Knopf „Buch“ | Der Knopf „Buch“ zum Finanzbuch ist eine Remake-Erweiterung. | E | A476 |
| Gehalt bei Verhandlung am Saisonende | Gehälter werden in ganzen DM statt Drittel-DM geführt. | E | A227 |
| Gehaltsforderung in der Verhandlung | Das Remake speichert Gehälter in ganzen DM und rundet die Forderung ab, das Original rechnet in Drittel-DM. | E | A124 |
| Leihanfrage an Mitmanager | Die Leihanfrage per Nachricht gibt es im Original nicht. | E | A502 |
| Sponsorzuschuss gutschreiben | Der Zuschuss wird als Transfereinnahme gebucht, das Original schreibt ihn ohne Buchung aufs Konto. | E | A703 |
| Stadionausbau: Buchung | Das Remake bucht den Baupreis im Finanzbuch „Bau“, das Original zieht ihn ohne Kategorie ab; Kontostand gleich. | E | A511 |
| Strafe entlassener Manager | Entlassene Manager zahlen keine Strafe für zu wenige Spieler. | E | A193 |
| Strafe „weniger als neun Spieler“ | Die Meldung kommt in den Posteingang statt als Fenster, der Abzug steht im Finanzbuch unter „Strafen“. | E | A192 |
| Talentsuche: Platzwurf ohne freien Platz | Ohne freien Platz zieht das Remake nicht (das Original hinge). | E | A890 |
| Talentsuche: Preis | Das Remake bucht den Preis der Talentsuche als Ausgabe, das Original zieht ihn direkt vom Konto ab; Kontostand gleich. | E | A513 |
| Talentsuche: kein freier Pool-Platz | Hat der Pool keinen freien Platz (Original: Endlosschleife) oder keinen Pool (Stände vor Schema 22), erzeugt das Remake einen neuen Spieler. | E | A889 |
| Versicherungsangebot | Das Remake rechnet die angebotene Prämie in ganzen DM (abgerundet) statt in Drittel-DM wie das Original. | E | A122 |
| Versicherungsleistung | Die Leistung wird als Einnahme der Kategorie Versicherung gebucht, das Original schreibt sie ohne Buchung aufs Konto. | E | A207 |
| Werbeeinnahmen am Monatsletzten | Das Remake summiert die Werbeeinnahmen in ganzen DM, das Original in Drittel-DM (Rundung bis 1 DM je Vertrag). | E | A040 |
| Anzeige „Benötigter Schnitt“ | Ausgaben und Einnahmen gehen in DM statt in Drittel-DM in die Rechnung ein, der angezeigte Schnitt kann um wenige Zuschauer abweichen. | K | A195 |
| Export Bankseite als Summe | Satz 4 +0x18F schreibt die Summe der Bankeinträge der Manager; belegt ist nur je ein Manager mit Bankeintrag. | K | A965 |
| Export Vertragsnummern Werbung | Nummern 1 … n in der Folge der Verträge, 0x17C = n + 1; die tatsächliche Reihenfolge des Originals ist nicht belegt. | K | A966 |
| Finanzübersicht: Σ Darlehen und Monatszins | Das Remake führt Sparbuch und Kredit getrennt; als Saldo gilt Sparbuch − Kredit. | K | A886 |
| Monatliche Grundeinnahme: Sturm-Teamwert | Für den Sturm gilt wie im Lader die Vereinsstärke (Datenbankbyte 0); ohne Teamwerte (nur Spielstände vor Schema 12) zählen die Abweichungen 0. | K | A826 |
| Platzfelder der Liga speichern | Das Remake schreibt die Platzfelder erst im nächsten Tagesabschluss; gelesen werden sie in der laufenden Saison ohnehin aus der Tabelle. | K | A508 |
| Stadionschäden: Plätze unter 100 | Das Original zieht im 16-Bit-Wort ab und läuft unter 100 Plätzen über; das Remake hält bei 0. | K | A1012 |
| Stadionschäden: Zahlenausgabe | Die Mindestbreite DGROUP 0x374 der Zahlenausgabe (fehlende Stellen als „%“) hängt im Original vom zuletzt gezeichneten Bildschirm ab; das Remake druckt die Zahl ohne Auffüllen. | K | A1011 |
| Werbebewertung ohne Liga | Ohne Liga zählt das Remake einen Spieltag (Ø-Platz 6), das Original die Liga des Managers. | K | A507 |
| Werbebewertung: Aufstiegsgruppe | Für die Aufstiegsgruppe zählt das Remake bis zum Saisonwechsel (Wertebereich von DGROUP 0x7B0 nach der letzten Runde nicht gelesen). | K | A887 |
| Werbebewertung: Platzfelder ab 46 | Platzfelder ab 46 gibt es im Remake nicht; sie werden nie gelesen, weil eine Liga höchstens 44 Spieltage hat. | K | A506 |

## Kader/Transfer

| Funktion bzw. Bildschirm | Abweichung | Klasse | ID |
|---|---|---|---|
| Alter der Talente der Computervereine | Talente, mit denen das Remake Computervereine auffüllt, sind 17–19 Jahre alt; ein Gegenstück im Original ist nicht belegt. | E | A630 |
| Aufstellung: Tasten A und C | Das Remake bietet in der Aufstellung die Tasten A (automatisch aufstellen) und C (leeren), die das Original nicht hat. | E | A365 |
| Basis der Computervereine | Die Basis der Spielerwerte der Computervereine kommt aus BaseValue. | E | A173 |
| Belastung: Platzhalter 150 | Platzhalter 150 (frühere Energie 0) für Spieler ohne Kaderplatz, den keine Regel liest. | E | A943 |
| Bieter für unaufgeforderte Angebote | Das Original misst die Stärke eines fremden Pooleintrags (Kaderplatznummer statt Poolnummer), das Remake die Stärke des Spielers selbst. | E | A247 |
| Computerkader im Tageslauf: eigene Zufallsquelle | Die Kader der Computervereine haben im Original kein Gegenstück (dort gibt es nur Teamwerte und den Spielerpool); ihre Würfe zum Saisonwechsel (Laufbahnende, Verlängern, Auffüllen, Vertragslose) bleiben außerhalb des gemeinsamen Stroms (ComputerSquadRandom). | E | A862 |
| Computerkader: eigene Zufallsquelle | Eigene Zufallsquelle der Computerkader (aus der Saat abgeleitet): Im Original hat ein Computerverein keine Spieler, ihre Werte haben kein Gegenstück im gemeinsamen Strom. | E | A853 |
| Computervereine: Aufstellung nach Spielwert | Das Original führt für Computervereine keine Kaderplätze; das Remake ergänzt die Aufstellung nach Spielwert. | E | A991 |
| Ersatzname POOLSPIELER n | Ohne freien Datenbanknamen heißt ein Platz „POOLSPIELER n“. | E | A215 |
| Freundschaftsspiele: Energie 70 | Die Energie der Kaderspieler wird erst beim ersten Freundschaftsspiel statt schon beim Öffnen des Bildschirms auf 70 gesetzt. | E | A279 |
| Gebot: Wurf beim Aufrufer | Aufrufer ohne Anklicken (Tests, Werkzeuge): Der Wurf des Gebots fällt erst hier. | E | A952 |
| Gehalt der Computervereine | Nur Spieler der Computervereine tragen Demand; Computervereine haben im Original keine Kaderplätze und damit kein Gehalt, ihr Gehalt bucht nichts. | E | A919 |
| Gehalt der Computervereine: Rechnung | Ohne Gegenstück im Original (A120): Das Remake braucht einen Wert für den Vertrag (Anzeige, Leihvertrag des Stammvereins); Geld bewegt er nicht. | E | A920 |
| Heilung außerhalb der Managerkader | Spieler von Computervereinen und Vertragslose behalten Verletzungen und heilen am Heiltag. | E | A523 |
| Heilung außerhalb der Managerkader | Spieler ohne Kaderplatz eines Managers heilen weiter am Heiltag. | E | A529 |
| Kader beim Import: eigene Zufallsquelle | Werte und Markt kommen beim Import und in Aufbauten ohne NewGame.Create aus einer eigenen Quelle aus der Saat; ergänzte Plätze ziehen beim Import keine Spieler aus Computervereinen (Platzhalter). | E | A852 |
| Kader der Computervereine | Computervereine haben im Remake Datenbankspieler und Ergänzungen „SPIELER n“. | E | A684 |
| Kader-KI der Computervereine | Verlängerung, Laufzeiten und Nachbesetzung der Computerkader sind eine Remake-Ergänzung. | E | A430 |
| Kader-KI: Altersgrenze Neuzugänge | Vertragslose kommen nur bis 32 Jahre bei Computervereinen unter (Remake-Ergänzung). | E | A235 |
| Kader-KI: Anteil Neuzugänge | 60 % der Neuzugänge kommen aus dem Pool, sonst Talente (Remake-Ergänzung). | E | A236 |
| Kader-KI: Höchstgröße | Computerkader haben höchstens 25 Spieler (Remake-Ergänzung). | E | A237 |
| Kader-KI: Verlängerungschance | Computervereine verlängern mit 75 % Chance (Remake-Ergänzung). | E | A233 |
| Kader-KI: Vertragslaufzeit | Verträge der Computervereine laufen 1–3 Jahre (Remake-Ergänzung). | E | A234 |
| Kauf ohne Oberfläche | Ohne Oberfläche antwortet eine Simulation statt des verkaufenden Managers. | E | A727 |
| Kauf ohne Oberfläche | Ohne Oberfläche ersetzt eine simulierte Antwort die Frage an den verkaufenden Manager. | E | A732 |
| Mindestbestand beim Verkauf | Ein Mindestbestand je Art gilt nur für Computervereine (Remake-Ergänzung). | E | A431 |
| Mittel der vier Teamwerte als eine Zahl | Das Mittel der vier Felder als eine Zahl gibt es im Original nicht; das Remake braucht sie für Spiele gegen Nationalteams ohne Spielvorbereitung 0x8365. | E | A941 |
| Name der Computervereins-Talente | Der Name eines Talents wird aus Vor- und Nachnamen zweier zufälliger Spieler zusammengesetzt; im Original behält ein Pooleintrag seinen Namen. | E | A132 |
| Neuer Manager: Teamwerte des Vereins (Altstände) | Ohne Teamwerte (nur Spielstände vor Schema 12) schreibt der Aufruf nichts, um den Zug der Teamwerte nicht vorzuziehen; neue Spiele wie im Original. | E | A828 |
| Platzhalter „SPIELER n“ für ergänzte Kaderplätze | Im Original haben Computervereine keine Spieler; die Namen leerer Datenbankplätze der Managerkader zieht der Poolaufbau (Datei 0x5AAA0). | E | A855 |
| Pool der Vertragslosen | Der Pool der Vertragslosen ist auf 60 begrenzt (Remake-Ergänzung). | E | A252 |
| Pool: Datenbankspieler verlässt den Computerkader | Der gezogene Datenbankspieler verlässt den Kader seines Computervereins (im Original hat der keine Spieler; jeder Name nur einmal im Spiel); ohne freien Namen heißt der Platz „SPIELER n“. | E | A861 |
| Poolplatz nach Verkauf an Computerverein | Der Poolplatz wird erst beim Saisonwechsel statt sofort frei. | E | A414 |
| Poolverteilung: Grenze der Züge | Ohne passenden Verein (synthetische Datenbank) bleibt der Verein; nach 100.000 verworfenen Zügen endet die Schleife (im Original ohne Grenze). | E | A947 |
| Spieler eines Computervereins trägt Poolwerte | Computervereine haben keine Kaderplätze; ihr Spieler trägt die Poolwerte. | E | A923 |
| Spieler verlässt den Managerkader | Der Kaderplatz entfällt, es bleiben die Poolwerte; Computervereine haben keine Kaderplätze. | E | A940 |
| Spielerdatenfenster: Preis | Die Zufallszahl im angezeigten Preis eines Spielers mit Angebot kommt aus festem Startwert statt aus dem Zufall des Spiels. | E | A366 |
| Spielerinfo: Tendenzbalken ohne Wert | Ohne gespeicherten Tendenzwert zeigt der Balken eine von drei Stufen statt der Formel des Originals. | E | A809 |
| Spielerwerte der Computervereine | Spieler der Computervereine bekommen im Remake Grundwerte 20 + Stärke/2. | E | A171 |
| Spielvorbereitung (Hinzufügen): neue Manager | Das Remake verlangt für eine Zeile mit Namen Kopf und Verein; das Original nimmt einen Namen ohne beides an und schreibt dann außerhalb der Vereinstabelle (Fehler des Originals). | E | A480 |
| Spielwert eines Spielers (Auffüllen freier Plätze) | Nur Reihenfolge beim Auffüllen freier Plätze (Lineup.FillGaps); in keinen Teamwert geht der Spielwert ein. | E | A856 |
| Sponsorzuschuss beim Kauf | Vertragslose Spieler lösen den Zuschuss wie Marktspieler aus; Vertragslose auf der Liste gibt es nur in Remake-Altständen. | E | A702 |
| Start-Liga und Start-Stärke | Das Remake führt Start-Liga und Start-Stärke je Manager und lässt fest gewählte Vereine in ihrer Liga. | E | A172 |
| Startkader der Computervereine | Die Werte der Computerkader kommen aus ComputerSquadSource (ohne Gegenstück im Original); Stärke und Liga gelten nach dem Platztausch; der Aufbau verbraucht den gemeinsamen Strom nicht. | E | A854 |
| Startkader der Manager im Pool | Namen, Werte und Alter der Startkader kommen aus dem Kaderaufbau des Remakes; der Alterswurf random(19, 31) des Pools wird nicht verbraucht. | E | A415 |
| Startkader des neuen Managers | Nach 1000 Fehlversuchen nimmt das Remake den ersten freien Poolplatz, der Computerkader verlässt das Spiel und der Zufall kommt aus eigener Quelle. | E | A465 |
| Startkader: Spieler ohne gemerkten Platz | Spieler ohne gemerkten Platz (Aufbauten ohne NewGame.Create, Import) zählen wie bisher ab Anfang der Art. | E | A938 |
| Talentwerte der Computervereine | Talente der Computervereine bekommen Werte 2–8 unter dem Vereinsbasiswert, Form 45–60 und steigende Tendenz – ohne belegtes Gegenstück. | E | A131 |
| Tausch Pool/Kader | Der in den Computerkader getauschte Spieler bekommt die Energie eines Talents. | E | A711 |
| Teamwerte des Käufers nach Verkauf an Computerverein | Das Original rechnet das Mittel mit einem zufälligen Vereinsteil (Register si = Mauszeile des Transferbildschirms), das Remake mit dem Mittel aus Abwehr und Sturm. | E | A701 |
| Tendenz im Tageslauf: Plätze ohne Steuerbyte | Plätze ohne bekannten Wert oder ohne Steuerbyte (0: ältere Spielstände) behalten ihre Stufe und ziehen nicht; im Original hat jeder Kaderplatz beide Werte (0x4907A). | E | A830 |
| Tendenz: Platzhalter 7 | Platzhalter 7 für Spieler ohne Kaderplatz (Computervereine, freie Poolplätze) und Stände vor Teil 7; kein Leser. | E | A944 |
| Umbenennen der Poolplätze | Pool und Computerkader tauschen Spieler, damit jeder Name nur einmal im Spiel steht. | E | A216 |
| Umbenennen der Poolplätze | Ein Spieler mit Laufbahn wird beim Umbenennen nicht verworfen. | E | A217 |
| Umbenennen der Poolplätze | Statt den Namen zu überschreiben, bekommt der Platz einen neuen Spieler mit den alten Werten. | E | A219 |
| Verkauf an Computerverein: Teamwerte (Altstände) | Ohne Teamwerte (nur Spielstände vor Schema 12) entfällt die Wirkung des Verkaufs auf die Teamwerte des Käufers. | E | A860 |
| Verkauf nach unaufgefordertem Angebot | Ein voller Computerkader oder ein Europapokal-Gegner gibt den Spieler zu den Vertragslosen statt in einen freien Poolplatz. | E | A249 |
| Verkaufter Spieler: Poolplatz bis zum Saisonwechsel | Ein an einen Computerverein verkaufter Spieler hält im Remake seinen Poolplatz bis zum Saisonwechsel (PoolOwner.Taken), hat aber keinen Kaderplatz mehr. | E | A948 |
| Verlängerung eines Ruheständlers: neuer Spieler | Das Remake legt einen neuen Spieler an (neue ID), damit der Ruheständler mit seiner Laufbahn erhalten bleibt; Energie und Tendenz steigend sind ergänzt. | E | A922 |
| Versicherung ohne bekannte Prämie | Wird „versichert“ ohne Betrag gesetzt, nimmt das Remake 10 % des Gehalts als Prämie; das Original kennt nur den Betrag. | E | A114 |
| Verstecktes Talent der Computervereins-Talente | Talente der Computervereine bekommen im Remake ein Talent 6–9, im Original ist kein solcher Zugang belegt. | E | A128 |
| WM-Kaderplatz: Name, Alter, Talent, Rolle, versteckte Werte | Name, Alter, Talent, Rolle und versteckte Werte führt das Remake am Platz mit; im Original stehen sie im Pool (+0x19 = 0x77). | E | A877 |
| Übrige Managerplätze im Pool | Bei kleinerem Kader werden übrige Platzhalter freie „POOLSPIELER n“. | E | A709 |
| Aufstellungsgitter: siebter Feldspieler | Zeigt das Gitter den sechsten in einer Sturmzelle, öffnet das Original den Platz erneut und stellt einen siebten Feldspieler ein; das Remake meldet „Kein Platz mehr !“. | K | A989 |
| Energie (Belastung) | Die Energie 0–100 ist nur eine Umrechnung der originalen Belastung für Anzeigen und ältere Aufrufer und wird nicht gespeichert. | K | A627 |
| Energie neuer Talente | Neue Talente der Computervereine starten im Remake mit Energie 80. | K | A129 |
| Ersatz-Aufstellung Nationalteam | Das Remake wendet die Ersatz-Automatik beim Lesen an, ohne die Aufstellung zu speichern; die Regel selbst ist gleich. | K | A420 |
| Ersatzverein beim Listenwechsel | kein Unterschied im echten Spiel: Absicherung, wenn alle Vereine einer Liga Manager haben. | K | A211 |
| Export Besitzer bei Leihe von Computerverein | Besitzer = Entleiher statt Verleiher (nicht aufgenommen); wirkt nur in der Datei für das Original, Leihende bleibt D. | K | A967 |
| Gitter: Torzelle zeigt Verteidiger der Reihe 1 | Steht der Verteidiger im Remake auf einem Abwehrplatz der Reihe 1, zeigt das Gitter diese Zelle leer, sie bleibt aber belegt (im Original ist sie frei). | K | A1040 |
| Heilung verletzter Spieler | Das Remake heilt alle Spieler, das Original nur Kader- und Marktplätze der Manager; da sich nur Managerspieler verletzen, ohne Wirkung. | K | A538 |
| Import Nationalaufstellung: dritter Abwehrplatz in Reihe 2–3 | Das Remake hat dort keinen dritten Abwehrplatz; das Original führt ihn unsichtbar in Zelle 5 (nicht beobachtet). | K | A968 |
| Import Vereinsaufstellung: dritter Abwehrplatz in Reihe 2–3 | Das Remake hat dort keinen dritten Abwehrplatz; das Original führt ihn unsichtbar in Zelle 5 (nicht beobachtet). | K | A970 |
| Jugendteams: Zähler über 44 | Zähler über 44 gibt es im Remake nicht; das Original läse dann weitere Stapelbytes. | K | A515 |
| Kaderfolge der Computervereine | Neuzugänge der Computervereine hängt das Remake hinten an; die Folge wirkt nur auf die Anzeige der Nr. und die eigene Aufstellung des Computervereins. | K | A633 |
| Kaufdialog | Der Kaufzustand lebt nur im Dialog und wird nicht gespeichert. | K | A224 |
| Leihgehalt: ganze DM | Ganze DM (Drittel abgerundet, mindestens MinSalary). | K | A921 |
| Leihrückkehr bei vollem Kader | Hat der Stammverein keine freie Nummer mehr, wird der Spieler vertragslos statt zu verschwinden. | K | A116 |
| Liste hinter den Verhandlungen am Saisonende | Nach dem Laden mitten in den Verhandlungen zeigt die Liste das jetzige Gehalt. | K | A717 |
| Meldung „nicht erlaubt (unfair)“ | Gehalt 0 DM → „nicht interessiert“ und Sperre, 60.000 DM angenommen – wie im Remake; das Remake rechnet intern mit 1 DM, zeigt aber „0 DM“. | K | A117 |
| Nationalaufstellung automatisch: Reihenfolge im Block | Innerhalb eines Blocks sortiert das Remake die Spieler nach Rückennummer wie beim Verein; für das Nationalteam ist das nicht belegt. | K | A491 |
| Nationalaufstellung: Ableitung statt Gitter | Die Nationalaufstellung (außerhalb der Dateigrenze von `aufstellung`) nutzt weiter die Ableitung; verschieden nur, wenn in Reihe 1 nach dem Öffnen ein Stürmer herausgenommen wird. | K | A990 |
| Nationalaufstellung: Klick auf verletzten und gesperrten Spieler | Bei einem zugleich verletzten und gesperrten Spieler meldet das Remake „verletzt“, das Original lässt den Klick durch; der Fall tritt im Remake nicht auf. | K | A489 |
| Nicht mehr ausführbares Gebot | Das Remake verwirft ein Gebot, das in seinem Modell nicht mehr ausführbar ist (Bieterkader 99, Bieter inzwischen Managerverein, Verkäufer nicht mehr beim Verein); das Original prüft beim Annehmen nur Besitz (Pool +0x1A = Manager) und Gebotsbit und verkauft immer. | K | A259 |
| Platztausch beim Hinzufügen: alle Sätze ausgeschlossen | Das Original zöge endlos; das Remake gibt null zurück. Mit 12 Sätzen je Liga und höchstens vier Managern nicht erreichbar. | K | A976 |
| Poolgruppen 0–2 nach Liga | Gruppe 0–2 = Vereine mit dieser Liga statt Satzpositionen; das Remake ordnet die Sätze nicht um (A715). | K | A1041 |
| Rechtsklick im Spiel: Verteidiger ins Tor bei belegtem sechstem Platz | Sind Abwehrplätze der Reihe 1 und der sechste Platz belegt, hat das Remake keinen vierten Platz mit +0x15 = 1 und meldet „Kein / Platz mehr !“; im Original zählt die Neuzählung dann vier Verteidiger (Datei 0x9B42). | K | A1038 |
| Rechtsklick im Spiel: Verteidiger ins Tor, Abwehrplätze und sechster Platz belegt | wie A1038 (Verweis an der Stelle des Ablaufs) | K | A1039 |
| Rollenwert: Mitte der Spanne | Torhüter 0, Verteidiger 33, Stürmer 83 für Spieler ohne Poolplatz. | K | A982 |
| Rollenwert: Spieler ohne Poolplatz | Spieler ohne Poolplatz (Computerkader, Talente) und Stände vor Schema 65 haben keinen gewürfelten Rollenwert; es gilt die Mitte der Spanne ohne Zufall (ein Wurf verschöbe den gemeinsamen Strom). | K | A981 |
| Rückfrage an den verkaufenden Manager | kein Unterschied im Spiel: das Remake prüft Eintrag, Kader und Geld erneut, obwohl sich dazwischen nichts ändert. | K | A719 |
| Startwerte der Computervereinsspieler | Kondition/Technik ±2 um den Teamwert, Form 40–60 und Energie 50–80 der Computervereinsspieler sind Remake-Werte ohne Spielwirkung; das Original führt dort nur Pooleinträge (Startwerte 0x5AFB2–0x5B0B1). | K | A427 |
| Unaufgeforderte Angebote: „Offene Meldung“ | „Offene Meldung“ = noch nicht angeklicktes Angebot; Rücktritt = Ankündigung ContractNotice.Retiring. | K | A866 |
| Verletzung außerhalb des Spiels: Text der Art | Der Text der Art in Zeile 2 ist der Name der Art (Ausgabe von 0x05B1A in [bp−0xDA] nicht gelesen); im Modus „nur Weltkugel“ läuft der Tageslauf nicht. | K | A950 |
| Vertragsdialog: Gehalt 0 | Der Kern wertet Gehalt 0 als „nicht eingegeben“; der Dialog gibt deshalb 1 DM an den Kern weiter | K | A973 |
| Vertragsende ankündigen: „Offene Meldung“ | „Offene Meldung“ (Pool +0x1E) = schon gemeldet (Player.Notice ≠ None); die Würfe folgen der Reihenfolge von 0x07169 aus dem gemeinsamen Strom. | K | A863 |
| Von Hand eingesetzter Spieler mit alter Reihe | Setzt man einen Spieler mit +0x15 von Hand ein, zählt ihn das Original in seiner alten Reihe mit (Datei 0x54918); im Remake bleibt er Ersatz. | K | A992 |
| WM-Kaderplatz: Gehalt | Das Gehalt des Satzes-5-Platzes (0x49D36) führt das Remake nicht; der Wurf random(90, 115) wird gezogen und verworfen. | K | A878 |
| WM-Schleife: Heilung | Spieler ohne Kaderplatz eines Managers heilen im Remake ebenfalls; im Original gibt es für sie keine Verletzungen. | K | A496 |

## Laden/Speichern

| Funktion bzw. Bildschirm | Abweichung | Klasse | ID |
|---|---|---|---|
| HOK-Import Sperren | Sperren von Spielern werden beim Import auf 0 gesetzt, weil das Feld im HOK nicht gefunden ist. | D | A625 |
| 0x25B4A Fehlerhalt mit ERROR.HOK | Im Fehlerfall sichert das Remake keinen ERROR.HOK, sondern arbeitet mit Ausnahmen und Autospeichern. | E | F056 |
| Absage „Refused“ bei Verlängerung | Die Remake-Absage „Refused“ gilt wie eine Verhandlungssperre bis zum Saisonwechsel; sie entsteht nur noch in älteren Spielständen. | E | A123 |
| Angezeigter Einsatz AUTOM. alter Stände | Spielstände vor Runde 14 zeigen beim Verein den Einsatz der Automatik für ein ausgeglichenes Spiel. | E | A689 |
| Anzeige AUTOM. alter Stände | Spielstände vor Runde 14 zeigen unter „AUTOM.“ die ausgeglichene Zeile. | E | A688 |
| Automatisches Speichern | Das Remake sichert jeden 10. neuen Zug des ersten nicht entlassenen Managers als AUTOSAVE.ems und nicht am Saison-/Spielende, das Original zählt Hauptmenü-Aufrufe von Manager 0 und schreibt autosave.hok. | E | A335 |
| Bestenliste: Speicherort | Die Bestenliste liegt im Benutzerprofil statt im Ordner high\\ des Spiels. | E | A352 |
| Bildschirm „Der kleine Mogelguru“: Rückkehr | Das Original hängt danach endlos ohne Eingabe (A599); das Remake kehrt mit Klick oder Taste zum Laden-Dialog zurück und behält den Stand. | E | A1043 |
| Datenbankplätze alter Spielstände | Bei alten Spielständen werden Datenbankplätze aus den Kadern rekonstruiert. | E | A213 |
| Dialog Laden/Speichern | Ordner statt Laufwerken (Knöpfe ohne Wirkung), Klick wählt und Enter führt aus, Überschreiben erst nach Rückfrage. | E | A788 |
| Dialog Speichern Original-Spielstände | Beim Sichern sind *.HOK grau, das Remake schreibt im Dialog kein HOK. | E | A792 |
| Eingesetzte in alten Spielständen | Für Stände ohne gespeicherte Eingesetzte gilt im Remake ein Rückfall aus Aufstellung und Ersatzrunde. | E | A680 |
| Export *.HOK: ID, Füllbyte, Schlüssel | Spielstand-ID, Füllbyte und Startschlüssel werden aus dem Inhalt abgeleitet statt gewürfelt. | E | A405 |
| Fehlermeldung Laden Umbruch | Lange Fehlertexte des Remakes werden auf 158 Pixel umbrochen; das Original hat nur feste Zeilen. | E | A795 |
| Gehaltsfaktor alter Spielstände | Ältere Spielstände ohne gezogenen Gehaltsfaktor nutzen einen aus Saison und Tag abgeleiteten Wert. | E | A705 |
| HOK-Export Automatik Bundestrainer | Ohne Bundestrainer wird der aktuelle Automatik-Schalter von Satz 5 fest auf 1 gesetzt. | E | A566 |
| HOK-Export Automatik nur Weltkugel | Im Modus „nur Weltkugel“ wird der Automatik-Schalter der Manager fest auf 1 gesetzt. | E | A403 |
| HOK-Export DEB-Pokal | Eine fertige Pokalrunde vor der nächsten Auslosung wird wie nach dem Endspiel geschrieben (Zähler 2, Siege 0). | E | A569 |
| HOK-Export Europapokal-Füllpaare | Füllpaare (Sätze 61/63) und Platzliste 4/5 hinter den Europapokal-Teilnehmern sind nur von Ständen abgeschrieben. | E | A563 |
| HOK-Export Europapokal-Gruppen | Das dritte Paar je Termin (Füllpaar) wird als 0 geschrieben. | E | A571 |
| HOK-Export Gegentore Torhüter | Gegentore werden ohne Aufteilung nach Wettbewerb komplett der Liga zugeschrieben. | E | A587 |
| HOK-Export Gegner eines Rekords | Gegner eines Rekords ohne Wert wird mit dem Satz des Vereins mit Datenbankindex 0 gefüllt. | E | A584 |
| HOK-Export Grundwert Automatik | Der Grundwert der Automatik +0x2D wird gleich dem Einsatz +0x26 geschrieben. | E | A446 |
| HOK-Export Grundwert Automatik | Das Remake führt den Grundwert 0x2D nicht; beim Gegner einer Managerpaarung weicht der geschriebene Wert vom Original ab. | E | A578 |
| HOK-Export Gruppentabellen | Punkte und Tore werden je Teilnehmer statt je Tabellenplatz geschrieben; welche Zuordnung das Original nutzt, ist offen. | E | A575 |
| HOK-Export Level/Stärke | Das Remake führt Level und Startstärke je Manager, der Export schreibt nur die von Manager 0. | E | A593 |
| HOK-Export Ligafolge | Bei synthetischen Ständen ohne passende Folge gilt die gespeicherte Platzfolge. | E | A591 |
| HOK-Export Managersatz | Die DEB-Pokalrunde im Managersatz +0xE6 ist nur nach Ständen gedeutet, nicht aus em.exe belegt. | E | A400 |
| HOK-Export Monatsbyte 0xA8A0 | DGROUP 0xA8A0 wird als Monat geschrieben, an einem Stand (Ende Januar 8) weicht das Original ab. | E | A595 |
| HOK-Export Nachrichten | Erledigte Nachrichten und Kreditwünsche werden nicht exportiert, nur offene. | E | A568 |
| HOK-Export Nationalkader | Nominierte Spieler von Computervereinen fehlen im exportierten Nationalkader, weil das Format sie nicht einzeln führt. | E | A565 |
| HOK-Export Paarungen Spieltag | Nach dem letzten Spieltag bleiben die Paarungen des letzten Spieltags im Export stehen. | E | A581 |
| HOK-Export Play-off-Ergebnis | Ein Remake-Spiel mit Gleichstand und Penaltysieger bekommt im Export dessen Treffer dazu. | E | A574 |
| HOK-Export Pokalrunde 0x7AD | Ab der zweiten Saison wird die Pokalrunde bis zum ersten Pokaltermin als 0 geschrieben, nur nach Ständen. | E | A570 |
| HOK-Export Pool | Ein Kaderspieler ohne freien Poolplatz entfällt im Export. | E | A585 |
| HOK-Export Pool Altstände | Ein Kaderspieler ohne Poolplatz aus einem alten Remake-Stand entfällt im Export. | E | A586 |
| HOK-Export Pool Nominierte | Beim Nominierten trägt Pool +0x1D das Land statt des Vereins, nur von einem Stand übernommen. | E | A567 |
| HOK-Export Rekordblock | Der übrige Teil des Rekordblocks 0xAB7B (vermutlich Ewige Tabelle) wird als 0 geschrieben. | E | A583 |
| HOK-Export Rundenzähler Wettbewerb 3 | DGROUP 0x5CF6 wird fest auf 3 gesetzt statt aus dem Spielverlauf. | E | A564 |
| HOK-Export Satzfolge | Deutsche Vereine ohne Liga stehen in den Sätzen 36–47 nach Index, nur am Startstand belegt. | E | A590 |
| HOK-Export Schalter 0x22A | Schalter DGROUP 0x22A wird fest auf 1 gesetzt, Bedeutung offen. | E | A596 |
| HOK-Export Spielerfelder +0x1A/+0x1B | Spielerfelder +0x1A/+0x1B sind ungedeutet und werden mit Standwerten vorbelegt. | E | A588 |
| HOK-Export Vereinsfeld +0x1E | Vereinsfeld +0x1E ist ungedeutet und wird fest auf 50 gesetzt. | E | A579 |
| HOK-Export Vereinsfelder +0x1E–0x25 | Vereinsfelder +0x1E bis +0x25 sind ungedeutet und werden mit Standwerten vorbelegt. | E | A577 |
| HOK-Export Vereinsfelder +0x1F–0x25 | Vereinsfelder +0x1F–0x25 sind ungedeutet und werden ab dem ersten Tag auf 90 gesetzt. | E | A580 |
| HOK-Export Vereinssätze AUTOM. | Die Zuschläge +0x27–0x2B/+0x35–0x3A der übrigen Vereine werden als 0 geschrieben, weil das Original sie vor jedem Spiel neu rechnet. | E | A576 |
| HOK-Export WM K.-o.-Runde | Tore der K.-o.-Spiele gehen beim Export verloren, weil das HOK sie nicht führt. | E | A572 |
| HOK-Export allgemein | Ungedeutete Felder schreibt der Export als Vorgabe des Spielstarts oder 0. | E | A399 |
| HOK-Export ohne Vereinsdatenbank | Ohne Vereinsdatenbank werden Farbe und Logo als 0 geschrieben. | E | A589 |
| HOK-Export ungedeutete Blöcke | Ungedeutete Blöcke werden mit den Werten des Spielstarts gefüllt. | E | A597 |
| HOK-Export: Siegbyte 0x14 des fünften Termins | Das Siegbyte 0x14 des fünften Termins schreibt der Export nicht. | E | A915 |
| HOK-Import Automatik Bundestrainer | Der Zug des Bundestrainers gilt nach dem Laden als nicht offen; es zählt der gesicherte Schalter. | E | A611 |
| HOK-Import Automatik aufstellen | Nach dem Laden an einem Tag ohne Ereignis gilt im Remake sofort der gesicherte Automatik-Schalter, im Original bis zum nächsten Ereignistag noch der aktuelle. | E | A397 |
| HOK-Import DEB-Pokal | Frühere Pokalrunden kommen aus dem Nachspielen des Remakes, weil das HOK nur die laufende führt. | E | A600 |
| HOK-Import DEB-Pokal Auslosung | Die Ziehungsfolge vor dem Heimrechttausch 0x347EF fehlt im HOK und wird angenommen. | E | A601 |
| HOK-Import DEB-Pokal-Schalter | Der Remake-Schalter für den DEB-Pokal wird beim Import eingeschaltet, weil das Original keinen hat. | E | A618 |
| HOK-Import Europapokal | Die deutschen Teilnehmer werden aus der Auslosungsfolge 0xA776 abgeleitet, weil die Zahl 0xA775 fehlt. | E | A602 |
| HOK-Import Formtendenz | Tendenzwert 0 lässt die Stufe aus dem Nachspielen stehen. | E | A623 |
| HOK-Import Freundschaftsspiele | Der Wertebonus eines Freundschaftsspiels fehlt im HOK und wird 0. | E | A609 |
| HOK-Import Leihspieler | Der Stammvertrag eines Leihspielers wird aus dem Leih-Kaderplatz übernommen, weil das HOK ihn nicht zeigt. | E | A626 |
| HOK-Import Ligaergebnisse | Ein Spieltag mit 18 Spielen 0:0 gilt als nicht eingetragen. | E | A621 |
| HOK-Import Manager am Zug | Ist der Bundestrainer am Zug, beginnt das Remake nach dem Laden mit Manager 0. | E | A622 |
| HOK-Import Nachrichten | Tag und Saison einer Nachricht werden aus dem Schlüssel abgeleitet, der Vorrang ist ungedeutet. | E | A608 |
| HOK-Import Nachspielen | Pokale, Markt, Training und Finanzen laufen beim Nachspielen nach Remake-Regeln, belegte Felder werden überschrieben. | E | A620 |
| HOK-Import Nationalkader Verein | Pool +0x1D eines Nominierten gilt als Land, der Verein wird anderweitig bestimmt. | E | A610 |
| HOK-Import Pool Besitzer | Im Modus „nur Weltkugel“ wird ein Poolspieler mit Besitzer dem gleichnamigen Spieler des Managervereins zugeordnet. | E | A604 |
| HOK-Import Rekorde | Rekordsätze von Vereinen ohne Remake-Index unter 64 entfallen. | E | A616 |
| HOK-Import Spielernamen | Gleichnamige Spieler behalten Objekt und ID; doppelte Namen bei Computervereinen werden ersetzt. | E | A606 |
| HOK-Import Trainingspreise | Die Preisstufe des Trainings bleibt aus dem Nachspielen (Liga beim Spielstart). | E | A615 |
| HOK-Import Transfermarkt | Marktplatz mit Poolindex 0 gilt als leer, Vertragslose werden wie Poolangebote behandelt. | E | A605 |
| HOK-Import Vereinsstärke | Nach einem Platztausch beim Spielstart übernimmt das Remake die Stärke des Tauschpartners, das HOK zeigt den Tausch nicht. | E | A619 |
| HOK-Import WM K.-o.-Runde | Tore der K.-o.-Spiele fehlen im HOK; der Import setzt Sieger 1:0. | E | A603 |
| HOK-Import allgemein | Was das HOK nicht führt, kommt aus dem Nachspielen des Remakes und gleicht nicht dem Original. | E | A617 |
| HOK-Import: Verein +0x1D außerhalb der 150 Sätze | Verein +0x1D außerhalb der 150 Sätze wird zu Verein 0 (an keinem Stand beobachtet). | E | A849 |
| Import Original-Spielstand Zufall | Nach dem Import startet der Zufall mit neuer Saat. | E | A794 |
| Kaufpreis | Nur Managerspieler tragen einen Kaufpreis, ältere Spielstände kennen ihn nicht (0). | E | A634 |
| Laden KAPUTT.HOK | Anzeige wie Original (pixelgleich zu kaputt_1/kaputt_2, blinkender Rahmen 0x12 ↔ 0 alle 6 BIOS-Takte). Das Original hängt danach in einer Endlosschleife ohne Eingabe (Neustart nötig); das Remake lädt nichts, behält den Stand und kehrt zum Laden-Dialog zurück. | E | A599 |
| Ladeversatz ab dem dritten Laden | Ab dem dritten Laden (Stand nach zweimaligem Laden, z. B. Export eines importierten FILE84) folgt der Versatz derselben Regel wie beim zweiten, ohne eigenen Originalstand; begrenzt auf Zähler &lt; 233. | E | A1047 |
| Listenpreis eigener Spieler | Ohne Kaufpreis (Altstände) wird der Preis aus dem Spielerwert genommen. | E | A733 |
| Patcher: Eintrittspreis | Der Spielstand-Patcher erlaubt Eintrittspreise 1–99 DM, das Spiel selbst nur 10–30 DM. | E | A264 |
| Patcher: Stadionstufen | Der Spielstand-Patcher erlaubt je Stadionstufe 0–9, ohne dass die Obergrenze des Originals belegt ist. | E | A265 |
| Pauschalprämie Versicherung | Ohne bekannten Betrag setzt das Remake die Versicherungsprämie auf 10 % des Gehalts. | E | A119 |
| Saisonende-Jugend alter Stände | Ein Stand vor Schema 50 vom Bildschirm „Saisonende“ holt Jugendwechsel und Jugend beim Saisonwechsel ohne Ereignissymbol nach. | E | A429 |
| Saisonrekord im Spielstand | Ältere Spielstände (Schema ≤ 17) führen Auf- und Absteiger in Gruppenreihenfolge. | E | A656 |
| Spieler-ID | Das Remake vergibt dauerhafte Spieler-IDs, die das Original nicht kennt. | E | A133 |
| Spielstand-ID beim Export | Das Remake erzeugt die Spielstand-ID im Bereich 0x8000–0xFFFF aus dem Inhalt statt mit der (ungeklärten) Würfelformel des Originals. | E | A263 |
| Spielstand-Info Pfad | Statt des DOS-Pfads steht der (vorn gekürzte) Spielstandordner. | E | A791 |
| Spielstand-Info Remake-Stände | Die Info zu Remake-Spielständen kommt aus dem geladenen Stand statt aus einem Dateikopf. | E | A787 |
| Spielstand-Info per Rechtsklick | Die Info gibt es für Remake- und Original-Spielstände in beiden Modi, bei anderen Dateien bricht der Rechtsklick ab. | E | A790 |
| Spielstand: Managerbyte 0x9744 älterer Stände | Ältere Spielstände kennen das Kennzeichen nicht: false. | E | A895 |
| Spielstanddateien | Spielstände liegen als *.ems in einem Ordner statt *.HOK mit Laufwerk und Verzeichnis. | E | A336 |
| Start-Liga eines Managers | Ohne Eintrag in der Spielvorbereitung (Tests, alte Spielstände) gilt die Liga des Vereins bzw. die Oberliga. | E | A534 |
| Taktik in alten Spielständen | Spielstände vor Runde 14 behalten Startwert und Anzeige der ausgeglichenen Zeile. | E | A686 |
| Tendenzwert ohne gespeicherten Wert | Fehlt der Tendenzwert (alte Spielstände), nimmt das Remake die Mitte der Stufe. | E | A636 |
| Verletzungsart unbekannt | Das Remake kennt eine Verletzungsart „unbekannt“ (−1) für ältere Spielstände und nie verletzte Spieler. | E | A635 |
| Vertragslose auf der Liste | Die Kennung „vertragslos“ eines Listeneintrags gibt es nur noch für Altstände. | E | A250 |
| Zweiter Tageswechsel nach dem Laden: Rücksetzungen | Die Rücksetzungen (Datei 0x550A0–0x55202) des zweiten Tageswechsels nach dem Laden werden nicht wiederholt, weil sie im HOK schon enthalten sind. | E | A1044 |
| Bestenliste im Weltmodus | Ohne Liga (Weltmodus) bleibt der Platzierungsterm 0; die Punkte betreffen nur die Bestenliste. | K | A963 |
| Dialog Marker unter der Maus | Abschrägung und Farbindizes des Markers sind am Bild gemessen, nicht im Code gelesen. | K | A789 |
| Europapokal-Seiten: Stand nach dem Laden | Nach dem Laden beginnt die Seite mit dem Startwert; das Original behält das globale Byte. | K | A999 |
| Export *.HOK: Kopf hinter der Managerzahl | Im exportierten Kopf stehen hinter den Managern Nullbytes statt zufälligem Speicherinhalt wie im Original. | K | A735 |
| Export *.HOK: kleine Umlaute | Kleine Umlaute werden wie im Remake-Text als { \| } geschrieben, ohne dass das Original dies belegt. | K | A736 |
| Export: Pool-Tore und -Spiele von Managerspielern | Im Managerkader bleiben Pool +0x1B/+0x1C beim Export 0; das Original kopiert dort erst in 0x25E30 die Ligatore (Datei 0x25E6E), der Import liest sie aus dem Kaderplatz. | K | A1046 |
| HOK-Export Bank und Managerdarlehen | Export Bankseite Satz 4 +0x18F = Summe der Bankeinträge der Manager (umgesetzt); die Summenregel ist an FILE08 und FILE76 belegt, mit mehreren Darlehen nur gerechnet. | K | A402 |
| HOK-Import: Felder nach Neuaufstellung | Der Import schreibt die Vereinsfelder 0x18–0x1D nur für den Manager am Zug mit 0x375 ≠ 0x376 neu (dessen Neuaufstellung läuft beim Zugbeginn); die Neuaufstellung der übrigen Sätze bildet er nicht nach, und die Wanderung 0x9D1B seit dem letzten Ereignistag bleibt unberücksichtigt. | K | A917 |
| Spielstand-Info Schatten | Der Versatz des Textschattens ist am Bild gemessen. | K | A796 |
| Torhüter-Kennung im Original-Spielstand | Ob ein Kaderspieler Torhüter ist, liest das Remake aus dem Rollenwert statt über die Originalfunktion 0x18:0x0; in allen Ständen gleich. | K | A262 |
| Wettbewerbscode nach dem Laden | Nach dem Laden gilt Code 0; das Original behält das globale Byte. | K | A996 |

## Live-Spiel

| Funktion bzw. Bildschirm | Abweichung | Klasse | ID |
|---|---|---|---|
| Bundestrainer: eingespielte Reihe (+0x02) | Der Satz 5 hat ein eigenes +0x02, das das Remake nicht führt: kein Abzug und kein Wurf für den Bundestrainer (Manager 5 in 0x544C0). | E | A900 |
| Darstellung 2: Rückfall bei zu wenig Speicher | Das Original fällt bei zu wenig Speicher (Abspieler Modus 1 gibt 0 zurück) auf den Live-Bildschirm zurück; das Remake baut Darstellung 2 immer auf. | E | A1013 |
| Live-Spiel Enter/Escape | Enter oder Escape rechnen die restlichen Minuten ohne Anzeige (R26-D2 = A, Nutzerentscheidung); die Leertaste öffnet die Spielmodus-Optionen wie im Original (S05, umgesetzt). | E | A449 |
| Minutenweg je Tag oder je Paarung | Das Original entscheidet den Weg je Tag (Merker 0x36FEA), das Remake je Paarung. | E | A1015 |
| Minutenzähler: außerhalb des Spielstands | Der Zähler (DGROUP 0x4926–0x4955) gehört im Original nicht zum Spielstand; das Remake hält ihn ebenfalls außerhalb, nach dem Laden 0 (das Original behielte beim Laden im laufenden Programm den alten Wert). | E | A901 |
| Penaltyschießen: Torschütze 0x541D9 | Der Torschütze 0x541D9 zieht im Original nach dem Penaltyschuss weiter; das Remake zieht dort nichts. | E | A1018 |
| Reporter Strahlrücklauf | Ein Strahlrücklauf (70 Hz) zählt als ein Bild bei 60 Bildern je Sekunde. | E | A453 |
| Teamwerte ohne Datenbankbytes | Ohne Datenbankbytes (Rückfall EnsureTeamValues, Aufbauten ohne NewGame.Create) gilt Byte 0 auch für den Sturm. | E | A911 |
| Torszene Bildtakt und Ton | Die 18,2 Bilder je Sekunde werden auf 60 Hz verteilt und „Ton an“ wirkt als Stummschaltung. | E | A474 |
| Torszene Speichermangel | Die Abschaltung der Torszenen bei zu wenig freiem Speicher (mit Meldung) fehlt. | E | A473 |
| Torszene Wiederholung | Die Wiederholung einer Torszene zieht im Remake nicht neu, und die Rückkehr der Szene bei zu wenigen fitten Spielern fehlt. | E | A439 |
| Torszene Wiederholung „r“/„w“ | Die Wiederholung zeigt dieselbe Szene noch einmal, während das Original sie neu auswürfelt. | E | A470 |
| Abrechnung anderer Länderspiele im Liga-Feld | Freundschaftsspiele (Code 0xD) rechnet das Remake am Spielende im Liga-Feld ab (CreditLineup). | K | A979 |
| Bundestrainer: Managerwert im Spiel | Der gespeicherte Wert DGROUP 0x974B (nur von 0x952C geschrieben) wird im Spiel aus dem Stand gerechnet; zwischen Tageslauf und Spiel ändert sich die Aufstellung nicht. | K | A903 |
| Bundestrainer: SEMI/MANUELL beim Stand 0:0 | Wie bei den Vereinen behält der Bundestrainer mit SEMI/MANUELL die eigenen Werte beim Stand 0:0. | K | A904 |
| Darstellung 2 ohne Szenen-Dateien: Anzeige | Ohne Szenen-Dateien (tore\\) zeigt das Remake den Live-Bildschirm wie bei Darstellung 1; das Original kennt nur den Rückfall bei zu wenig Speicher. | K | A1025 |
| Darstellung 2 ohne Szenen-Dateien: Kern | Der Spielkern prüft nur die Option: ohne tore\\ zieht er trotz Reporter und Eingriffsmenü keinen Strafgrund und setzt „Manager am Zug“ wie ohne Live-Anzeige; das Original setzt beim gescheiterten Aufbau 0x5A56 = 1. | K | A1026 |
| Darstellung 2: fehlende Szenen-Dateien | Der Spielkern prüft nicht, ob die Szenen-Dateien (tore\\) vorhanden sind; ohne sie läuft er wie mit Dauer-Eisfeld. | K | A1014 |
| Eingriffsmenü: Mausabfrage je Bild | Das Remake fragt die Maus je Bild zwischen zwei Minuten ab, das Original je Managerpaarung unmittelbar vor deren Rechnung; die Wirkung ist gleich (0x38D96 zieht keinen Zufall), nur die schon sichtbaren Meldungen der Minute unterscheiden sich. | K | A1028 |
| Freundschaftsspiel des Bundestrainers: Zählfeld | Freundschaftsspiele des Bundestrainers zählen im Remake die Spiele in der Liga, im Original in Feld 2 (+0x08/+0x20) wie die WM; die Tore zählen beide in der Liga. Ohne Wirkung: angezeigt wird nur die Summe, der Export schreibt in Satz 5 keine Zähler. | K | A918 |
| Gegentore: Torhüter ohne Poolplatz | Torhüter ohne Poolplatz (Datenbankspieler eines Computervereins) folgen in Kaderreihenfolge. | K | A897 |
| Höchstzahl Anzeigereihen | Das Remake begrenzt die Anzeige auf vier Reihen, im Original verhindert die Grenze in 0xAE2B mehr Markierungen. | K | A554 |
| K.-o.-Seite der WM: Taste zurück | Eine Taste führt als Komfort des Remakes zurück (Original: Rechtsklick); die Anzeige im Spielablauf („60.Minute“) ist umgesetzt (S04/S05). | K | A1000 |
| Liste der Anzeigereihen | Das Remake beginnt eine neue Reihenliste bei Wechsel von Saison, Tag oder Wettbewerb statt mit einem gemeinsamen Spieltagsablauf. | K | A555 |
| Live-Bildschirm: Tafel nach Neuaufbau | Die Tafel zeigt in Minute n den Stand von n − 1 weiter; das Original zeichnet nach dem Neuaufbau 0x5353C bis zum Ende von Minute n + 1 keine Tafel. | K | A1024 |
| Merker 0x36FEA je Spielstand, Tag und Wettbewerb | Das Remake hält den Merker des Tageslaufs je Spielstand, Tag und Wettbewerb; DGROUP 0x1DB (zweite Bedingung der Live-Anzeige) ist stets 0 – mit 0x1DB = 0 gleich dem Original. | K | A1036 |
| Minutenzähler: Bundestrainer | Der Bundestrainer (Satz 5) beginnt jedes Spiel weiter bei 0. | K | A902 |
| Penalty-Bildschirm: Darstellung 1/2 | Der Penalty-Bildschirm mit Darstellung 1/2 (eigenes Eis, T7) ist im Live-Bildschirm-Aufbau 0x5353C (Grafiklader 0xC17D setzt 0x374 = 1, Datei 0x0C1A1) nicht verfolgt. | K | A1030 |
| Penaltyschießen Darstellung 1/2 ohne tore\\: Aufbau | Ohne tore\\ nimmt das Remake bei Darstellung 1/2 den Weg von Darstellung 0 (nur Pause 80 je Schuss); das Original baut 0x5353C(1, 0) und spielt je Schuss Pause 30, Abspieler 0x567C8 Modus 0, Pause 20. | K | A1033 |
| Penaltyschießen Darstellung 1/2 ohne tore\\: Pausen | wie A1033 (Kommentar an der Stelle des Ablaufs) | K | A1034 |
| Penaltyschießen: getrennte Penaltytore | Das Remake führt die Penaltytore getrennt (ShootoutGoals), der Spielstand bleibt der Gleichstand. | K | A1017 |
| Pokaltermine: Meldung ohne Reihe | An Pokalterminen rechnet das Remake die Paarungen nacheinander und legt die Meldung markierter Paarungen ohne Reihe vorsorglich in der Reihenliste ab; angezeigt wird sie nur mit Reihe. | K | A1016 |
| Reihen auf dem Eis der Länder | Die Reihen 0x2E/0x30 der Länder führt das Remake nicht (Einsatz und Angriff stehen im Satz des Landes). | K | A908 |
| Reporter Zwinkern | Der Zufall für das Zwinkern des Reporters gilt je Spielstand statt für das ganze Programm. | K | A452 |
| Schneller Pokalweg: Tormeldung | Paarungen des schnellen Pokalwegs rechnet das Remake nach der Minutenschleife; ihre Tore meldet der Live-Bildschirm nicht. | K | A1023 |
| Seiten im Spiel: Merker 0x5A55 | DGROUP 0x5A55 = 1 nur mit Anzeige und Darstellung 2 (Datei 0x37112, 0x37227); ob die Torszene 0x567C8 dabei abbricht (Datei 0x37168), bleibt unberücksichtigt. | K | A1029 |
| Spielwertung: Strafenzähler nach dem Spiel | Verweis auf das [APPROX] in MatchEngine.PenaltyBoxQuery.cs: nach einem Spiel sitzt niemand auf der Strafbank, daher kein Zustand im Remake; kein eigener Befund. | K | A964 |
| Strafbank: Zustand nach Spielende | Was nach dem Spiel mit +0x0D/Bit 0 eines bei Spielende noch Bestraften geschieht (Abzug 0x5490C, Löschen 0x551D4–0x551E0), bildet das Remake nicht ab; nach dem Spiel ist niemand auf der Strafbank. | K | A980 |
| Strafliste der Anzeigereihe | Eine Strafe ohne wählbaren Spieler zählt im Remake nur in den Strafminuten der Anzeige, nicht in der Strafliste. | K | A444 |
| Torhüter draußen am Spielende: Zeitpunkt der Reihe | Das Remake setzt die Reihe beim nächsten Spiel des Vereins (das Original an jedem Spieltag bis dahin, gleichwertig für das Spiel); HOK-Import und -Export führen das Bit nicht. | K | A942 |
| Torszene Taste zur Wiederholung | Das Remake wertet nur eine während Szene oder Pause getippte Taste aus, das Original liest den Tastaturpuffer (auch früher getippte Tasten). | K | A471 |
| Torszene: mehr als vier zugesehene Paarungen | Das Remake nimmt die letzte Paarung mit Anzeigereihe (höchstens vier); mehr zugesehene Paarungen verhindert im Original die Grenze in 0xAE2B. | K | A1022 |
| WM-Spiel: Tore +0x1B und Gegentore | Das Spielerfeld Tore +0x1B führt das Remake nicht getrennt; Gegentore stehen am Spieler (Poolfeld +0x1B des Torhüters nicht gelesen). | K | A906 |
| WM-Tag: Strafe ohne Spieler | Bleibt eine Strafe ohne Spieler aus 0x378C5 (kein Ereignis), schreibt das Original 0xA70E trotzdem; das Remake sieht nur eingetragene Strafen. Die Paarungsfolge des Termins ist die des Remakes. | K | A880 |
| Zusehen: Vereinsfeld 0x16 und Länder | Vereinsfeld 0x16 (Manager + 1) ist im Remake IsManaged; bei Ländern schreibt das Original das Feld auch in der WM-Schleife (Strafen), das bleibt unberücksichtigt; Vereinssätze über die Vereinsliste hinaus (Europapokal-Gegner) zählen nicht. | K | A833 |
| Zwinkern in der Live-Anzeige | Das Zwinkern zieht aus einem eigenen Zufallszustand statt aus dem mit der Spielrechnung geteilten. | K | A438 |

## Tages-/Saisonwechsel

| Funktion bzw. Bildschirm | Abweichung | Klasse | ID |
|---|---|---|---|
| Kaderlauf vor der Poolschleife (ohne Oberfläche) | Was das Remake im Kaderlauf zwischen Vertragsablauf und Poolschleife rechnet (Computerkader auffüllen, Vertragslose begrenzen, Aufstellungen, Liste), ist nicht gegen die Lage im Original geordnet. | D | A1050 |
| Rückkehr gelisteter Spieler am Saisonwechsel | Hat der Kader schon 29 Spieler, wird ein von der Liste zurückkehrender Spieler im Remake vertragslos; was das Original tut, ist offen. | D | A706 |
| 0x4CD46 Kopierschutz Passwortabfrage | Die Handbuchfrage entfällt im Remake. | E | F129 |
| Börse einmal je Tag nach dem letzten Manager | Die Börse rechnet im Hauptweg einmal je Tag nach dem letzten Manager. | E | A978 |
| Fair-Play-Folge ohne Satzfolge | Fehlt die gespeicherte Satzfolge, entscheidet bei gleichen Strafminuten die Indexfolge. | E | A657 |
| Ligamischung am 29. April: lrandom nicht nachgebaut | Die Folge von lrandom ist nicht genau nachgebaut (N3 = B). | E | A986 |
| Listenwechsel entlassener Manager | Entlassene Manager würfeln den Listenwechsel mit dem nächsten aktiven Zug. | E | A385 |
| Oberliga-Tausch mit entlassenen Managern | Entlassene Manager zählen beim Oberliga-Tausch weiter mit; Entlassene gibt es nur noch in älteren Spielständen. | E | A660 |
| Plätze außerhalb der Ligen | Bei mehreren Managern mit Vereinen ohne Liga leitet das Remake die Paare gewählter/verdrängter Verein ab, statt sie zu speichern. | E | A659 |
| Pool der Vertragslosen am Saisonwechsel | Überzählige Vertragslose (die ältesten, dann die schwächsten) beenden die Laufbahn (Remake-Ergänzung). | E | A240 |
| Saisonabschluss ohne aktive Manager | Sind alle Manager ausgeschieden (nur ältere Spielstände), schließt die Saison noch ab und zeigt das Spielende. | E | A669 |
| Saisonende: Seiten entlassener Manager | Entlassene Manager bekommen am Saisonende keine Seite, das Remake beginnt beim ersten nicht entlassenen. | E | A536 |
| Soll-Spielerzahl je Liga | Bei größeren Kadern wird der Rest R nicht negativ, im Original würde das Byte überlaufen. | E | A712 |
| Spiele beim jetzigen Verein | Der Übertrag der Spiele gilt auch für Computervereine und geliehene Spieler. | E | A718 |
| Spielende: Entlassung | Wortlaut und Gestaltung der Entlassung sind nicht belegt; das Spiel entlässt nicht mehr, nur ältere Spielstände. | E | A798 |
| Spielende: Rückkehr zum Titel | Das Remake kehrt nach dem Spielende zum Titel zurück statt das Programm zu beenden und nutzt die Standardpalette. | E | A799 |
| Spielende: Rückkehr zum Titel | Das Remake zeigt nach dem Spielende den Titel statt das Programm zu beenden. | E | A800 |
| Tageslauf entlassener Manager | Ein entlassener Manager hat im Remake keine Kaderplätze und kein Training mehr. | E | A520 |
| Tausch Pool/Kader am Saisonwechsel | Beim Tausch werden auch die Werte getauscht, damit die Stärke des Computerkaders bleibt. | E | A393 |
| Top-5-Bit bei Gleichstand | Das Remake nimmt für das Top-5-Bit immer die Abschlusstabelle „Gesamt“; im Original kann die Reihenfolge völlig gleichstehender Vereine vom Wechseln der Tabellenansicht abhängen. | E | A164 |
| Vergebene Poolplätze am Saisonwechsel | Vergebene Plätze, deren Spieler nicht mehr bei einem Manager ist, werden erst am Saisonwechsel neu besetzt. | E | A220 |
| Zielverein eines Poolspielers | Das Remake wählt den Verein nach Rang im Vereinsindex statt nach der umsortierten Tabelle und ersetzt Verein 150 durch 149. | E | A715 |
| Zwangsabstieg nur aktiver Manager | Ausgeschiedene Manager (nur aus älteren Spielständen) lösen keinen Zwangsabstieg aus. | E | A666 |
| Datumstext am Saisonende | Die Wochentagskorrektur hängt am übergebenen Tag statt am Zähler. | K | A1048 |
| Markt am Saisonwechsel | Listeneinträge werden neu angelegt, der Eintragstag wird 0. | K | A729 |
| Nur-eine-Saison: Platztausch | Der Platztausch greift im Remake nur, wenn der Verein in der Bundesliga steht. | K | A914 |
| Oberliga-Zug in alten Ständen | Spielstände aus der Zeit zwischen 13. und 29. April vor Runde 25 haben schon gezogen; dann nicht erneut. | K | A988 |
| Spielstand vom Bildschirm „Saisonende“ vor Runde 25 | Ein vor Runde 25 gesicherter Stand vom Bildschirm „Saisonende“ verliert für diesen einen Saisonwechsel die Wanderung. | K | A987 |
| WM-Schalter: Sicherung 0x22C | Das Remake sichert erst bei der Ernennung zum Bundestrainer; ohne Ernennung gibt es in der Schleife kein Menü, in dem der Schalter sich ändern könnte – Sicherung und Rückstellung sind dann wirkungslos. | K | A835 |
| WM-Schleife: Heilung von Spielern ohne Kaderplatz | Spieler ohne Kaderplatz eines Managers heilt das Remake wie die mit Kaderplatz (HealUnmanaged). | K | A879 |
| Zugfolge bei entlassenem ersten Manager | Beleg nur für zwei Manager ohne Entlassung (FILE76, drei Spieltage Spieler1 → Spieler2); mit entlassenem ersten Manager beginnt das Remake beim ersten aktiven. | K | A962 |

## Werkzeuge

| Funktion bzw. Bildschirm | Abweichung | Klasse | ID |
|---|---|---|---|
| Abgleich HOK „ohne Eingriff“ | Das Abgleichwerkzeug legt fest, was „ohne Eingriff spielen“ im Remake heißt (je Halt OnMainMenu, Tag weiter, Fragen unbeantwortet). | E | A406 |
| Abgleich: Toleranz Kontostand | Das Abgleichwerkzeug lässt beim Kontostand 50.000 DM bzw. 10 % der Veränderung Abstand zum Original zu. | E | A738 |
| Abgleich: Toleranz Poolmittel | Das Abgleichwerkzeug lässt beim Mittelwert des Spielerpools ±8 Punkte Abstand zum Original zu. | E | A407 |
| Abgleich: Toleranz Teamwerte | Das Abgleichwerkzeug lässt bei Kondition/Technik der Teams ±15 (über einen Saisonwechsel ±35) Abstand zu. | E | A739 |
| Bildschirmfoto-Ablauf Bundestrainer Modus 4 | Der Ablauf ernennt den Manager notfalls ausdrücklich zum Bundestrainer, und zwar nach dem Auswürfeln der Länderwerte. | E | A741 |
| Bildschirmfoto-Ablauf Verein und Bundestrainer | Der Ablauf ernennt den Manager am ersten WM-Tag zum Bundestrainer, weil sonst kein Zug des Bundestrainers anläuft. | E | A1035 |
| HOK-Patcher: Regeln 3 und 4 | Der Patcher weist Stände nach dem 44. Spieltag vor Auslosung bzw. Setzung ab, auch wenn das Original neu auslosen würde (Vorsicht, Werkzeug). | E | A1042 |
| emtool hok import: Zufallssaat | Der Import nutzt ohne --seed die feste Saat 1993 statt einer neuen Saat. | E | A740 |
| emtool export-sound: Effektnamen | Die Dateinamen der exportierten Soundeffekte sind nach Gehör vergeben. | K | A266 |

## Wettbewerbe

| Funktion bzw. Bildschirm | Abweichung | Klasse | ID |
|---|---|---|---|
| Reihenzahl beim Reihenwechsel | Mit vierter Reihe und Modus ≠ 1 ist der Reihenzähler im Original nicht gesetzt; das Remake nimmt 4 bzw. 3. | D | A095 |
| 0x25AF9 Zufallsfolge random(100,300)-mal vorspulen | Das Vorspulen des Zufallsgenerators entfällt, weil das Remake eigene .NET-Zufallsquellen nutzt. | E | F054 |
| Aufstiegsrunde: Paarungen | Das Remake zieht weiter den Zufallszug des früheren Kreisverfahrens, obwohl das Original hier nicht würfelt. | E | A637 |
| Highscore: Kennzahlen Play-off und Europapokal | Das Original schreibt die Europapokal-Kennzahl nie (Fehler des Originals); das Remake schreibt 9, 10 bzw. 0x8D. | E | A059 |
| Highscore: Saisonzahl | Die Saisonzahl ist die Länge des Verlaufs dieses Managers statt des globalen Saisonzählers. | E | A064 |
| Highscore: Spielerwerte und Bewertung | Bewertung und Spielerwerte rechnen mit festen Zufallsströmen, damit das Öffnen der Bestenliste nichts verändert. | E | A061 |
| Lage im lrandom-Zyklus | Die Lage im Zufallszyklus beim ersten Zug gilt im Remake als gleichverteilt. | E | A540 |
| Länderspiele: Teamwerte (Altstände) | Nur in Spielständen ohne Teamwerte (vor Schema 12) zieht der Aufruf sie vorher; neue Spiele haben sie ab dem Spielstart wie im Original. | E | A824 |
| Minutenweg je Paarung | Das Remake wählt den Minutenweg je Paarung statt je Spieltag. | E | A541 |
| Neuer Manager ohne Vereinswahl: kein Tausch | Ein zufällig zugeteilter Verein tauscht nicht in die Start-Liga (wie beim Spielstart); die Zufallszuteilung ist eine Erweiterung des Remakes. | E | A977 |
| Platzliste der Folgesaison | Das Remake setzt die Platzliste aus der Abschlusstabelle zusammen statt eine eigene Liste zu führen. | E | A161 |
| Satzfolge beim Programmstart | Die Ligamischung wird aus dem Spielstart-Seed abgeleitet statt aus dem gemeinsamen Zufall nach srand(time). | E | A560 |
| Schalter DEB-Pokal | Der Schalter zum Abschalten des DEB-Pokals existiert im Original nicht und dient nur Tests. | E | A055 |
| Spielerstatistik ohne Pool | Ohne Pool (Stände vor Spur transfer-vertraege-komplett Teil 5, synthetische Spiele) werden alle Spieler der Kader in Vereins- und Kaderreihenfolge gewertet; mit Pool wie 0x25E30. | E | A1049 |
| Spielplan beim Saisonwechsel | Das Remake zieht weiter Zufallszahlen für eine bedeutungslose Mischung, obwohl das Original hier nicht würfelt. | E | A422 |
| Spielstart: Computerkader und Ligamischung außerhalb des Stroms | Ohne Gegenstück im Original und deshalb außerhalb des Stroms: die Kader der Computervereine (eigene Quelle aus der Saat) und die Ligamischung vor der Spielvorbereitung (aus der Saat abgeleitet, weil die Vereinsauswahl sie vor dem Spielstart zeigt); die Zufallswahl eines Vereins zieht vor dem Pool aus dem Strom. | E | A846 |
| Strafzug im lrandom-Zyklus | Die Lage im Zufallszyklus beim Strafzug gilt als gleichverteilt. | E | A552 |
| Tabellensortierung | Eine angesehene Heim- oder Auswärtstabelle ändert die Ausgangsreihenfolge des nächsten Sortierens nicht. | E | A159 |
| Teamwerte: Rückfall für Altstände | Rückfall für Spielstände ohne Teamwerte (vor Schema 12) und Aufbauten ohne NewGame.Create: zieht die Teamwerte, falls ein Verein noch keine hat, und wendet die Wanderung des Spielstarts an. | E | A844 |
| Teamwerte: Spielstände vor Schema 12 | Ältere Spielstände ohne Teamwerte und Aufbauten ohne NewGame.Create ziehen sie weiterhin beim ersten Bedarf (EnsureTeamValues). | E | A841 |
| Torschützen der Computervereine | Die Spielerreihenfolge kommt aus dem Remake-Kader statt dem Spielerpool, Tore ohne Grenze 255. | E | A103 |
| Ungeseedeter Zufall | Ein ungeseedeter Zufall nimmt einen zufälligen Seed statt des .NET-Standardalgorithmus. | E | A143 |
| WM Vorbereitung: Belastung 70 | Die Belastung der Kaderspieler wird erst beim ersten Freundschaftsspiel statt schon beim Öffnen des Bildschirms auf 70 gesetzt. | E | A488 |
| WM Vorbereitung: Energie 70 vor dem ersten Spiel | Die Energie wird erst beim ersten Freundschaftsspiel statt beim Öffnen des Bildschirms gesetzt. | E | A883 |
| WM-Endrunde im Managertag-Modus | Dass die WM-Endrunde im Managertag-Modus die Minutenschleife erreicht, ist nur aus dem Aufrufmuster geschlossen. | E | A542 |
| WM-Kader: Grundstärken eines Kandidaten | Kondition und Technik führt das Remake nur einmal je Spieler (Kaderplatz = Pool), die Form des Pools eigens (PoolForm). | E | A872 |
| WM-Kader: Kandidatenliste ohne Pool | Ohne Pool (Altstände, Proben) bietet das Remake alle deutschen Spieler nach Kondition + Technik + Form an; mit Pool wie das Original nach Poolplatz. | E | A871 |
| WM: Länderreihenfolge beim Spielstart | Das Original mischt die Länder beim Spielstart in 0x35EDD vor der Spielvorbereitung; das Remake leitet diese eine Mischung aus dem Zustand des Stroms ab, ohne ihn weiterzuschalten. | E | A822 |
| WM: Mischung bei Ständen ohne gespeicherte Reihenfolge | Fehlt die Mischung (Stand vor Schema 55 oder Import nach dem 29. April), mischt das Remake beim Saisonwechsel wie bisher. | E | A884 |
| Wanderung des Spielstarts (Rückfall) | Die Wanderung des Spielstarts (0x43A73, Modus 10) läuft für Altstände erst beim ersten Bedarf. | E | A845 |
| Zufallsfolge der Spielrechnung | Das Remake zieht aus .NET-Random statt aus der lrandom-Folge; nur der 5-Minuten-Zug bildet den Zyklus statistisch nach. | E | A441 |
| Zufallsfunktionen | Das Remake zieht beide Zufallsfunktionen aus einem .NET-Random; Reihenfolge und Grenzen sind original, die Zahlenfolge nicht. | E | A100 |
| Zufallswahl des Vereins | Die Zufallswahl eines Vereins nach Start-Stärke gibt es nur im Remake. | E | A557 |
| Zusatzeinstellung „Ganzer Tag“ | Die Zusatzeinstellung „Ganzer Tag“ ist kein Schalter des Originals; ihr WM-Teil ist nur aus dem Aufrufmuster geschlossen. | E | A516 |
| Aufstiegsrunde: zwei Gruppen eines Termins | Das Remake rechnet die Aufstiegsrunde getrennt von den Play-off-Paarungen des Termins, das Original in einer Schleife (Maske 0xC). | K | A1019 |
| Bundestrainer: Zähler Über-/Unterzahl über den Saisonwechsel | Ein neues Amt beginnt im Remake mit leeren Zählern; im Original überleben die Zähler des Satzes 5 Ernennung und Saisonwechsel. | K | A876 |
| DEB-Pokal-Auslosung live: Aufdeckreihenfolge | Die Aufdeckreihenfolge kommt aus einer eigenen Quelle statt aus dem gemeinsamen Zufallsgenerator, daher verbraucht das Zuschauen keine Zufallszahlen. | K | A271 |
| DEB-Pokal-Auslosung live: Mischung | Die Mischung des Aufdeckens hängt nur von Runde und Ziehung ab und greift nicht in den Pokal-Zufall ein. | K | A274 |
| Datenbankkader der Computervereine zählen Statistik mit | Die Datenbankkader des Remakes zählen nach den Poolspielern zusätzlich Spiele, Tore und Vorlagen (Kader- und Spieleranzeigen des Remakes); Ranglisten und Einzelprämien lesen nur den Pool wie im Original. | K | A1045 |
| Europapokal: zwei Gruppen eines Termins | Das Remake ruft die Gruppen eines Termins je Gruppe auf, das Original rechnet sie in einer Schleife. | K | A1010 |
| Gegentorschnitt ohne Minuten | Ohne Minuten setzt das Remake den Gegentorschnitt auf 0. | K | A199 |
| Highscore: Gesamtpunkte | Die Gesamtpunkte werden auf 1 … 32767 begrenzt statt als 16-Bit-Wert überzulaufen. | K | A063 |
| Kreisverfahren als Rückfall | Für Ligen mit ungleich 12 Vereinen nutzt das Remake ein eigenes Kreisverfahren. | K | A561 |
| Länderwerte bei leerem WM-Kader | Mit leerem WM-Kader behält Deutschland im Remake seine alten Werte statt 0; im Spiel mit Oberfläche verhindert die Warnung vor dem Weiterschalten diesen Fall wie im Original. | K | A484 |
| Länderwerte im Modus „nur Weltkugel“ | Das Remake rechnet die Werte Deutschlands an jedem Tag statt nur nach dem Menü an WM-Tagen; gelesen werden sie nur an WM-Tagen, wo beide gleich rechnen. | K | A483 |
| Modus „nur Weltkugel“: Länderwerte | Das Remake rechnet Schritt (a) der WM-Schleife auch an Tagen vor dem ersten WM-Tag, an denen das Original keinen Tageslauf hat. | K | A528 |
| Neuzählung Stürmer unter 0 | Fällt die Stürmerzahl rechnerisch unter 0, hält das Remake sie bei 0, das Original rechnet mit einem Byte. | K | A550 |
| Penaltyschießen Plätze ohne Spiel | Plätze mit Ergebnisbyte über 0x63 (Paarung ohne Spiel) führt das Remake nicht, weil es keine solchen Paarungen hat. | K | A423 |
| Platztausch: Zeile der Taktik-Automatik | Die zuletzt angezeigte Zeile der Taktik-Automatik wandert beim Platztausch mit, im Original bleibt sie am Platz. | K | A461 |
| Play-off-Marken: eine Marke des schnellen Wegs | Die eine Marke des schnellen Wegs (Zusatzwurf der ersten offenen Paarung) bildet das Remake nicht nach. | K | A983 |
| Spielplan des Vereins: „gespielt“ | Gespielt heißt im Remake: Ergebnis des Spieltags vorhanden; das Original vergleicht den Spieltag mit DGROUP 0x7A9 + Liga + b (b = 1 nur aus den Paarungen Seite 2 und der Tabelle, Datei 0x4F0C9–0x4F0DB, 0x5018C); alle Aufrufer des Remakes übergeben b = 0. | K | A868 |
| Startordnung erste Saison: Paare des Spielstarts | Paare (gewählter Verein, Verdrängter) werden aus der Ligazugehörigkeit abgeleitet; ein Tausch innerhalb der Liga (Start-Liga Bundesliga) und gepatchte Platzlisten importierter Stände bleiben unsichtbar. Wirkt in den Modi 0, 2 und 3 nur bei vollem Gleichstand; im Modus 1 (ohne Ligaspiele) immer: entscheidet die Oberliga-Prüfung und damit das Konto von Satz 0 (A671), abgeleitete und gepatchte Liste tauschen nur Platz 11 und 12 (FILE92). | K | A1037 |
| Startwert Feldspielerzahl | Die Feldspielerzahl je Teil beginnt im Remake bei 2 und 3 statt beim Stand der letzten Neuzählung. | K | A548 |
| Teamwerte: Speicherung als Abweichung | Kondition und Technik werden als Abweichung vom Datenbankwert gespeichert, die Liga-Grenzen gelten für Datenbankwert + Abweichung; Nationalteams spielen als RatedNation mit eigenen Werten, ihre Form wird nur gezogen und gesetzt. | K | A842 |
| Torzähler Spielerfeld 0x1B | Das Remake führt das Pool-Torfeld (nur Liga) und dessen Grenze 255 nicht getrennt von den Toren je Wettbewerb. | K | A545 |
| Vereinsfenster: Ligazeile bei Vereinen ohne Liga | Für Vereine ohne Liga zeigt das Remake wie das Original „Oberliga“, der Platz (immer 1.) ist nicht belegt. | K | A755 |
| Vorlagenwahl Torschütze | Das Remake bricht die Vorlagensuche nach 1000 Zügen ab, das Original würde endlos weitersuchen. | K | A069 |

Nicht aufgeführt: 39 Funktionen ohne Marker mit Grund „nicht nötig“ (keine Spielwirkung).
