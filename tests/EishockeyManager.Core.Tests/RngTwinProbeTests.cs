using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using EishockeyManager.Core;
using EishockeyManager.Formats;
using EishockeyManager.Tests.Support;

namespace EishockeyManager.Core.Tests;

/// <summary>
/// Spur „speichern“, Teil „rng“ – Mehrsaisonprobe: Die Umstellung der Zufallsquellen auf <see cref="GameRandom"/>
/// darf keinen Spielverlauf verändern. Die Abdrücke wurden auf <c>main</c> <c>5f8e02a</c> (noch mit
/// <see cref="System.Random"/>) ermittelt und müssen nach der Umstellung unverändert sein.
/// Spur finanzen-2 (#67) ändert die Spielregeln (Monatsabschluss, Zuschauer, Werbung, Startkonto) und damit den
/// Verlauf; die Abdrücke sind dort mit dem unveränderten Generator neu ermittelt. Sie bleiben Referenz dafür, dass
/// spätere Generator- oder Formatänderungen den Verlauf nicht verschieben.
/// Spur bundestrainer-modus4 (#123) ändert die Spielregeln im Modus 4: Der Verein des Probe-Managers steht unter den
/// ersten fünf der 1. Liga, er wird am 13. April Bundestrainer; WM-Ergebnisse und Pokal-Zufallsquelle verschieben sich.
/// Die synthetischen Abdrücke sind dort neu ermittelt (Gegenprobe ohne Ernennung: alte Werte unverändert).
/// Spur finanzen-nachpruefung (Runde 5) ändert Zuschauerformel (em.exe 0x3F63C) und Saisonprämien (0x55CD3, 0x2723C);
/// die Abdrücke sind mit dem unveränderten Generator neu ermittelt. Ursache je Fall (FN-01, #139, Tabelle in
/// docs/finanzen-rekonstruktion.md): synthetisch alle vier Europapokalsieg 1993 ohne Prämie (−100.000 DM); Originaldaten
/// aktiv ein Zug weniger aus FinanceRandom bei der Zuschauerteilung.
/// Spur finanzen-werbung (Runde 6, #132–#134) ändert Werbebewertung, Werbeangebote und den Tag des Monatsabschlusses;
/// alle sechs Abdrücke sind mit unverändertem Generator neu ermittelt. In allen sechs Fällen bleiben Haupt-, Pokal- und
/// Vertragszufallsquelle in jedem Schritt gleich (keine Spielergebnisse, Auslosungen oder Vertragsentscheidungen
/// verschoben); es ändern sich nur FinanceRandom (ab Tag 1: Bewertung nach jedem Tagesabschluss, 0x5569F) und daraus das
/// Konto (Tabelle in docs/finanzen-rekonstruktion.md).
/// Spur heimspiel-statistik (#136, „Weniger als neun Spieler“, em.exe 0x54420) ändert die drei passiven Abdrücke; die
/// aktiven verlängern Verträge und bleiben gleich. Ursache je Fall (Vergleichslauf mit Zustand und allen vier
/// Zufallsquellen nach jedem Schritt, Tabelle in docs/finanzen-rekonstruktion.md): Die Startverträge des passiven Managers
/// sind nach 1994 ausgelaufen, sein Verein hat 1995 keinen Spieler. Ab dem ersten Spiel 1995 zahlt er je Spiel
/// 200.000 DM (Strafen) statt Eintritt zu bekommen; die Zuschauerberechnung und damit ihr Zug aus FinanceRandom entfällt.
/// Haupt-, Pokal- und Vertragsquelle, Titel und Kader bleiben in jedem Schritt gleich; die Kontountergrenze der Probe
/// (10 Mio. DM) verhindert die Entlassung.
/// Mit der Spielwertung (#165, em.exe 0x36DC5) werden die Spiele dieses Vereins ab 1995 ohne Berechnung 0:2 bzw. 2:0
/// gewertet (Vergleich gegen 7833e2d): erste Differenz 1995, Tag 3 – das Ergebnis des ersten Spiels und der Stand der
/// Hauptquelle (Torzüge entfallen); danach Pokalquelle (Tag 14 bzw. 17, anderer Pokalverlauf), FinanceRandom und
/// Vertragsquelle (Saisonwechsel). Titel ab 1995 andere. Die drei aktiven Abdrücke bleiben gleich (ihr Kader bleibt
/// spielfähig, in keinem Schritt eine Differenz).
/// Spur kader-start (#168, em.exe 0x29DA4): Die Kaderspieler der Manager-Vereine bekommen Kondition/Technik aus der
/// Tabelle DGROUP 0x4B42 (Liga, Start-Stärke) statt aus der Vereinsstärke; alle sechs Abdrücke neu ermittelt. Ursache je
/// Fall (Vergleichslauf gegen 15d0733 mit Zustand und allen vier Zufallsquellen nach jedem Schritt, Tabelle in
/// docs/reverse-engineering.md, Abschnitt „Startwerte der Kaderspieler“): Nach dem Spielstart unterscheiden sich nur die
/// Spieler des Manager-Vereins (Werte, Gehalt); Computervereine, Pool und alle vier Zufallsquellen sind gleich. Erste
/// Folge ist in allen Fällen das Konto am Monatsende (Tag 21: Gehälter und Grundeinnahmen aus den Teamwerten);
/// danach weicht die Spielstärke um einen Punkt ab (Energie wirkt auf größere Spielerwerte) – synthetisch (Verein 2,
/// Basis 81 statt 65) Pokalquelle ab Tag 45 bzw. 56, Hauptquelle ab Tag 153 bzw. 163 der ersten Saison; Originaldaten
/// (Verein 42, Basis 31 wie bisher im Mittel) FinanceRandom 1994 Tag 28, Kader und Pool ab dem Saisonwechsel 1995.
/// Spur boerse-start (#169) rechnet die Kurse nach em.exe (0x5784A, 90 Börsentage vor Spielbeginn) und zieht dafür anders
/// aus FinanceRandom. Alle sechs Abdrücke neu; Vergleichslauf gegen 15d0733 mit Zustand und allen vier Zufallsquellen
/// nach jedem Schritt: Haupt-, Pokal- und Vertragsquelle, Ergebnisse und Kader in jedem Schritt gleich. Es ändern sich
/// FinanceRandom ab dem ersten Schritt (1993, Tag 3) und daraus die Kontostände (Zuschauer, Werbung): synthetisch Seed 3
/// ab 1994 Tag 12, Seed 11 ab 1994 Tag 7 (vorher verdeckt die Kontountergrenze der Probe die Differenz), Originaldaten ab
/// 1993 Tag 3. Titel unverändert.
/// Danach (Entscheidung Nutzer, #188) rechnet die Börse erst nach dem Tagesabschluss aller Manager: Vergleich gegen
/// 801c732 wie oben – wieder nur FinanceRandom (ab 1993 Tag 3) und Konten (synthetisch ab 1994 Tag 12 bzw. 7,
/// Originaldaten ab 1993 Tag 10) verschoben.
/// Spur spielberechnung (Teil 1, #186): alle sechs Abdrücke neu, weil der Abdruck alle einfachen Eigenschaften enthält
/// und <c>Player.GoalsAgainst</c>/<c>GoalieMinutes</c> neu sind (noch nicht gezählt, immer 0). Gegenprobe: mit beiden
/// Feldern in <c>Excluded</c> stimmen alle sechs alten Abdrücke unverändert; kein Spielverlauf ändert sich.
/// Spur spielberechnung (Teil 3, #186): alle sechs Abdrücke neu. Liga, Play-offs, Aufstiegsrunde, DEB-Pokal, Europapokal
/// und WM rechnen mit der Berechnung des Originals (<c>MatchEngine.PlayWithEvents</c>) statt mit dem Poisson-Modell: andere
/// Ergebnisse ab dem ersten Spieltag, anderer Verbrauch der Haupt- und Pokalquelle (Minutenzüge, Spielerzähler), damit
/// auch Tabellen, Titel, Finanzen, Transfers und Verträge; dazu die Spielerzähler im Abdruck (je Saison, nach dem Wechsel
/// 0). Keine Gegenprobe möglich, die den alten Verlauf erhält – die Spielberechnung ist der Zweck der Spur. Ermittelt auf
/// dem Stand des Branches (Basis <c>15d0733</c>); die Leitstelle zieht die Werte in der Integration nach.
/// Integration Runde 7: Sollwerte auf dem integrierten Stand neu ermittelt (kader-start, boerse-start, weltkugel-dosbox,
/// spielberechnung, Freundschaftsspiele über die neue Spielberechnung). Die Änderungen der einzelnen Spuren sind oben
/// begründet; der Integrationswert ist ihr Zusammenwirken (siehe docs/arbeitspakete.md, „Integration Runde 7“).
/// Review-Befunde R7-02 (#200, Angriffszuschlag lrandom(Angriff, 7)) und R7-03 (#201, Zähler des Nationalteams): neu
/// ermittelt; R7-02 ändert das Torbudget jedes Spiels und damit alle Ergebnisse und die Hauptquelle.
/// Spur spielerwert (Runde 8): Die Werbebewertung rechnet mit dem Spielerwert nach 0x49D36 statt „Kaufpreis · 3“; das ändert
/// die Bewertung und damit Werbeeinnahmen und Kontostände – drei synthetische Abdrücke neu (passiv Seed 3 und beide
/// Originaldaten-Abdrücke unverändert). Gegenprobe: mit „Kaufpreis · 3“ nur in der Werbebewertung stimmen alle alten Abdrücke.
/// Spur statistiken (Runde 8, #135): fünf Abdrücke neu, weil die Einzelprämien (bester Torhüter, Topscorer, Fair-Play je
/// 100.000 DM, em.exe 0x27184) die Kontostände ändern; der aktive Lauf mit Originaldaten bekommt keine und bleibt gleich.
/// Gegenprobe auf dem Branch: mit abgeschalteten Einzelprämien (und <c>LeaguePenaltyMinutes</c> in <c>Excluded</c>) alle
/// sechs alten Abdrücke unverändert – kein Spielverlauf und kein Zufallsverbrauch ändert sich. Basis <c>10eb6c5</c>.
/// Spur spielstaerke-manager (#204): alle sechs Abdrücke neu. Beim ersten Spiel zieht der Lader der Teamwerte (em.exe
/// 0x2EF1B) für alle 150 Vereine 11 Zahlen aus der Hauptquelle, die Computervereine spielen mit gestreuten Teamwerten,
/// eigener Form und Tagesform (0x4F527 nach jedem Ligaspiel, weitere Züge): andere Ergebnisse ab dem ersten Spieltag,
/// damit Tabellen, Titel, Finanzen und alle Zufallsquellen; dazu das neue Feld <c>Club.TeamValues</c> im Abdruck. Keine
/// Gegenprobe, die den alten Verlauf erhält (die Streuung ist der Zweck). Ermittelt auf dem Branch (Basis <c>10eb6c5</c>).
/// Integration Runde 8 (Leitstelle): alle sechs neu ermittelt auf dem Stand mit spielerwert, befunde-p3, tabellen-original,
/// nationalteam, statistiken und spielstaerke-manager. Die Spielverläufe folgen dem Lader (spielstaerke-manager); hinzu
/// kommen Werbebewertung, Einzelprämien und neue Felder (<c>LeaguePenaltyMinutes</c>, Taktik des Nationalteams) im Abdruck.
/// Spur spielstaerke-manager-2 (Basis <c>99fa995</c>): alle sechs Abdrücke neu. In Managerpaarungen rechnet der Managerverein
/// mit den Werten seiner Spieler (0x98F8 statt Teamwert aus der Datenbankstärke), beide Vereine verbrauchen je Minute
/// Energie (0x87F7), wechseln Reihen (0x8EF2/0x80CB), tauschen die Seiten (random(0, 1)) und folgen der Taktik in geraden
/// Minuten (0x939A, für beide Vereine); Strafen ziehen den Spieler 0x378C5 und zählen den Einsatz mit dem Managerwert
/// 0x974B. Andere Ergebnisse und Zufallszüge ab dem ersten Spiel des Managers, damit Tabellen, Titel, Finanzen und alle
/// Quellen. Paarungen ohne Manager sind unverändert (Gegenprobe: <c>SpielstaerkeManagerTests</c> und
/// <c>SpielberechnungMinutenTests</c> unverändert grün). Keine Gegenprobe, die den alten Verlauf erhält.
/// Integration Runde 8, Welle 3 (Leitstelle, R8W3I-01 #269): alle sechs neu – 0x80CB/0x939A lesen den Spielstand vor den
/// Toren der Minute; das ändert Ergebnisse jeder Managerpaarung und damit alle Verläufe.
/// Spur transfer-vertraege-komplett (Teil 1): die drei aktiven Abdrücke neu – Spieler, deren Vertrag am Saisonende ohne
/// Verhandlung endet, bringen die Ablöse Wert(Preis) / 2 (0x27DF3) aufs Konto; Gegenprobe ohne Ablöse: alte Werte, passive
/// Abdrücke unverändert.
/// Spur transfer-vertraege-komplett (Rest von Teil 2): die drei aktiven Abdrücke neu – Startgehalt der Managerkader und
/// Gehalt beim Kauf = Wert(Gehalt) (0x29EE4, 0x42F11), zieht keinen Zufall; die Verlängerungen (Forderung mindestens bisheriges
/// Gehalt) und die Konten ändern sich; vertragslose Spieler (<c>SignFreeAgents</c>) kommen mit 1 Jahr statt 2 (0x42CB1, +0x0B = 1).
/// Gegenprobe mit altem Startgehalt und alter Laufzeit: alte Werte, passive Abdrücke unverändert.
/// Spur transfer-vertraege-komplett (Teil 5): alle sechs Abdrücke neu – der Markt kommt aus dem Spielerpool (Listenwechsel
/// 0x494EF mit random(0, Managerzahl + 2) je Ligaspieltag statt 30 %/50 % aus Computerkadern; Pool beim Spielstart und
/// Saisonwechsel), damit anderer Verbrauch der Hauptquelle und andere Ergebnisse; Markt-Angebote schreiben Angebot − Angebot / 7
/// · Restlaufzeit gut (0x49332); auf der Liste stehen nur noch Vertragslose aus Managervereinen (<c>SignFreeAgents</c> holt
/// also nur eigene zurück). Die Datenbankspieler des Pools fehlen den Computerkadern; beim Saisonwechsel tauschen Pool und
/// Computerkader (jeder Name nur einmal, Entscheidung Nutzer 01.11.2026).
/// Spur spielberechnung-komplett, Teil 1 (#204): alle sechs neu – Wanderung der Teamwerte 0x9D1B beim ersten Spiel
/// (Spielstart, großer Schritt), zweimal je Woche (kleiner Schritt) und nach jedem Saisonwechsel (großer Schritt); andere
/// Teamwerte der Computervereine, damit andere Ergebnisse ab dem ersten Spieltag und mehr Züge aus der Hauptquelle. Keine
/// Gegenprobe, die den alten Verlauf erhält (die Wanderung ist der Zweck).
/// Spur spielberechnung-komplett, Teil 2 (R8W3I-03 bis -06): drei Abdrücke neu. Passiv Seed 3: das Nationalteam des
/// Bundestrainers zieht den Strafspieler 0x378C5 (Gegenprobe ohne diesen Zug: alter Abdruck). Aktiv Seed 3 und 11:
/// 0x378C5 zieht höchstens 150-mal, Strafen ohne Spieler erzeugen kein Ereignis, Managerwert 100 unter neun Spielern.
/// Spur spielberechnung-komplett, Teil 3 (0x38B8F, 0x386D1): alle sechs neu – je Minute der Managerpaarung ein Verletzungszug, je Abschluss die Schützenwahl
/// statt der Torverteilung 0x5028 nach dem Spiel für Managervereine. Keine Gegenprobe (geänderter Zufallsverbrauch ist der Zweck).
/// Spur spielberechnung-komplett, Teil 5 (0x3901B): alle sechs neu – K.-o.-Spiele des Minutenwegs, die nach der Verlängerung unentschieden
/// sind, entscheidet das Penaltyschießen des Originals (random(0, 1), dann random(2, 5) je Seite bis ungleich) statt eines
/// NextDouble-Zugs in KnockoutMatch.Play; danach andere Zufallsfolge. Teil 4 (Zähler) zieht keinen Zufall.
/// Integration Runde 9 (Leitstelle): Werte auf dem integrierten Stand aller fünf Spuren neu ermittelt; die Ursachen oben
/// wirken zusammen, dazu der Minutenweg der Pokalspiele ohne Manager bei eingeschaltetem Anzeigeschalter (DEB-Pokal an,
/// 0x3702E).
/// Fix #351 (Leitstelle): neu – Play-offs und Aufstiegsrunde ohne Manager über den schnellen Weg 0x3731F (Meldungsmatrix voreingestellt aus, 0x37058), anderer Zufallsverbrauch und andere Meister.
/// Spur geld, Teil 2 (Runde 11): neu – Werbebewertung mit dem Ø-Platz der letzten Spieltage (0x3F915), Angebote auch bei
/// laufendem Vertrag (0x3FB47, mehr Züge aus FinanceRandom) und Monatseinnahme aus den Vereinsfeldern (0x3E657); jede der
/// drei Regeln allein ändert schon einen Teil der Abdrücke (Gegenprobe je Regel im PR).
/// Spur geld, Teil 3 (Runde 11): neu – Jugendteams je Ligaspieltag nach 0x39DEC (Züge aus FinanceRandom an jedem Ligaspieltag
/// statt monatlich je Team ein NextDouble; Stärke, Startliga aus der Spielvorbereitung #327, Saisonwechsel 0x3A13B ohne Zufall).
/// Spur geld, Teil 6 (Runde 11): neu – Preis der Talentsuche an Monatsmitte und Monatsletztem (0x3EEAB: random(0, 1), bei ≠ 0
/// random(0, 10) aus FinanceRandom). Gegenprobe ohne diesen Zug: alle Abdrücke wie vorher; die Talentsuche selbst läuft in
/// den Proben nicht.
/// Spur saisonwechsel, Teil 1 (S-K1/S-K2, Datei 0x56238–0x5636D): alle neu – Oberliga-Nachrücker per random(36, 41) über die Plätze
/// ohne Liga (Wiederholung bei gleichem Zug) statt Zug aus allen Vereinen ohne Liga, anderer Zufallsverbrauch und andere Nachrücker;
/// ein Managerverein unter den letzten zwei bleibt in der Oberliga (Konto 400.000 DM) statt des nächstschlechteren Vereins.
/// Integration Runde 11 (geld + saisonwechsel): Abdrücke auf dem integrierten Stand neu ermittelt (beide Spuren ändern den
/// Zufallsverbrauch; kein weiterer Unterschied).
/// Spur kader-transfer, Teil 1 (A170, 0x29A3F): neu – der Managerverein in der Bundesliga hat 25 statt 20 Spieler (Kader nach Start-Liga), andere Kadererzeugung, Gehälter und Spielstärke. Keine Gegenprobe (geänderte Kadergröße ist der Zweck).
/// Spur kader-transfer, Teil 3 (0x058DC, 0x063BE): neu nur die aktiven Fälle – Verkäufe stärken den Käufer, Käufe vom Computermarkt würfeln den Sponsorzuschuss (anderer Zufallsverbrauch); die passiven Fälle bleiben.
/// Spur kader-transfer, Teil 4 (0x54E71, 0x072DD, 0x059B8): alle neu – der Markt würfelt Listenwechsel und Angebote täglich statt je Ligaspieltag, Bieter nach 0x059B8 (anderer Verbrauch der Hauptquelle ab dem ersten Tag).
/// Spur kader-transfer, Teil 4, Rest (0x4907A, 0x4981E, F113/A209): alle neu – neue Kaderplatz-Felder Tendenzwert und Steuerbyte
/// (<c>TrendScore</c>, <c>TrendControl</c>) stehen im Abdruck; die Tendenz der Markt-Plätze geht in Spielerwert und Preise ein,
/// Nationalspieler auf dem Markt bekommen Grundstärken aus der Ländertabelle. Die Hauptquelle zieht nicht mehr als vorher (Tendenz
/// aus <c>TrendRandom</c>). Gegenprobe mit beiden Feldern ausgenommen: die vier synthetischen Abdrücke unverändert, die zwei
/// mit Originaldatenbank auch ohne den Zweig A209 neu (Wirkung der Tendenz über den Spielerwert).
/// Spur kader-transfer, Teil 5 (A226, Datei 0x27A0C–0x27AA8): alle neu – neues Feld <c>ClubGamesCarry</c> im Abdruck; die Spiele
/// beim jetzigen Verein (+0x1C) laufen über den Saisonwechsel weiter und gehen ab der zweiten Saison in Spielerwert, Gehälter und
/// Preise ein. Die Hauptquelle zieht nicht mehr als vorher (Modus-4-Probe: Titel und Zufallsstände gleich, nur Konten neu).
/// Spur kader-transfer, Teil 5 (M-K7/M-K8, 0x057E3, 0x07C7E, 0x05521): alle neu – die Poolspieler gehen beim Spielstart (Zufall des
/// Kaderaufbaus) und beim Saisonwechsel (Hauptquelle: Drift 0x054D9, Auslandsrückholung 0x059B8, Zuteilung) in die Ligen der Manager;
/// andere Vereine der Markt-Plätze, andere Grundstärken und Preise ab der ersten Liste. Neue Felder <c>_poolTurn…</c> im Abdruck.
/// Spur kader-transfer, Teil 7 (0x07169, Datei 0x0754D/0x076FA): alle neu – Ruhestand und Verlängerungsangebote der Managerkader nach
/// dem Original (anderer Verbrauch der Vertragsquelle <c>ContractRandom</c>, weniger Angebote ohne Frist, Ruhestand über den Saisonwechsel).
/// Integration Runde 11 (geld + saisonwechsel + kader-transfer): Abdrücke auf dem integrierten Stand neu ermittelt (alle drei Spuren
/// ändern den Zufallsverbrauch; kein weiterer Unterschied).
/// Spur wettbewerbe-spiel, Teil 3 (A011 ff.): neu – Nationalteams spielen mit ihren eigenen Teamwerten (Kondition/Technik je Teil aus DGROUP 0x4C4E − 2, Form und Tagesform des Vereinsplatzes, Lader 0x2F0CC), das Land des Bundestrainers mit seinem Kader (0x98F8 mit Manager 5); andere WM-Ergebnisse und anderer Zufallsverbrauch nach der ersten WM.
/// Spur wettbewerbe-spiel, Teil 7 (A185, A186): neu – Kaderplatz +0x19 der Managerkader beim Spielstart, der Talente und der Marktplätze gewürfelt (random(3, 12) je Halbbyte, Datei 0x299F4/0x06F23/0x49803; eigene Quelle, Hauptquelle unverbraucht) statt 7/7; Über- und Unterzahl der Managerpaarungen rechnen damit, andere Ergebnisse und anderer Zufallsverbrauch ab dem ersten Managerspiel. Gegenprobe: ohne Würfe (alle 7/7) alte Werte.
/// Spur wettbewerbe-spiel, Teil 8 (A068, A089/A070): neu – Managervereine stellen mit der Einstellung „automatisch aufstellen“ (Startwert 1) beim Spielstart und täglich nach 0x426BC/0x42838 neu auf (statt Lücken stehen zu lassen bzw. nach Spielwert zu füllen), und die Feldspieler der Managerpaarung zählt je Minute 0x38A36 aus der Aufstellung; andere Aufstellungen und Ergebnisse ab dem ersten Managerspiel.
/// Integration Runde 11 (+ wettbewerbe-spiel): Abdrücke auf dem integrierten Stand neu ermittelt (alle vier Spuren ändern
/// Spielverlauf bzw. Zufallsverbrauch; dazu die Anschlüsse der Integration: Verletzungsart +0x17, Neuaufstellung je Managerzug, Bezugsbewertung nach der Startaufstellung).
/// Runde 12, Spur wettbewerbe-spiel Teil 2 (A184): neu – Belastung (Kaderplatz +0x13) als eigenes Feld; in Managerpaarungen
/// Belastung + 1 bei lrandom(0, 4 + (Kondition &gt; Technik)) = 0 (Datei 0x8C82; der Zug selbst bestand schon), nach dem Spiel
/// 50 … 150 (Datei 0x549A2). Die Spielvorbereitung (101 − Belastung/8, 0x84D7) gibt damit andere Kaderenergien; andere
/// Ergebnisse und anderer Zufallsverbrauch ab dem ersten Managerspiel. Zufallszüge unverändert (kein neuer Zug).
/// Runde 12, Spur wettbewerbe-spiel Teil 3 (A174): neu – Computervereine spielen mit der Datenbankstärke ohne Bezug zur Remake-Aufstellung ([ORIGINAL] 0x977F liest nur die Vereinsfelder); Verletzungen, Verkäufe und Aufstellungslücken eines Computervereins ändern seine Stärke nicht mehr. Andere Ergebnisse, sobald ein Computerverein mit veränderter Aufstellung spielt; keine neuen Zufallszüge.
/// Runde 13, Spur saison Teil 3 (S-K6-a/c, docs/archiv/analyse/re-runde-13.md): Seed 3 (beide) und Originaldatenbank (beide) neu – die
/// Satzfolge der nächsten Saison entsteht am 29. April (Startwert aus dem Zufallszustand dieses Tages, ohne Zug) und die
/// Fair-Play-Prämie rechnet über die Liga der nächsten Saison in dieser Folge; andere Prämien, Konten und danach Kauf- und
/// Vertragsentscheidungen. Gegenprobe: ohne Bildung am 29. April und mit der alten Prämienregel alle Abdrücke unverändert.
/// Ursächlich ist S-K6-c (Prämienregel): S-K6-a allein ändert keinen der acht Abdrücke, weil der Startwert der Satzfolge
/// derselbe bleibt (Gegenprobe Review #616, R13GN-04, #621).
/// Runde 13, kader-start Teil 2 (U15-a, L13): synthetische Abdrücke (Seed 3/11) neu – der feste Verein tauscht beim Spielstart in
/// die Start-Liga (Datei 0x29CF2, bei Bundesliga immer, Teamwerte bleiben am Platz); ein Zufallszug mehr beim Spielstart.
/// Die frühere Angabe „Originaldatenbank-Abdrücke (Verein 42, Start-Liga Oberliga) unverändert“ hielt die Gegenprobe des
/// Reviews #616 nicht (R13GN-04, #621); die Ursache der Änderung ist nicht einzeln belegt.
/// Runde 13, kader-start Teil 3 (R-K5, L13): alle Abdrücke neu – die Satzfolge entsteht vor der Spielvorbereitung aus dem
/// Spielstart-Seed (Datei 0x43A17, `NewGame.StartOrder`), der Zufallsplatz des Starttauschs ist ein Satzplatz dieser Folge.
/// Runde 13, kader-start Teil 4 (A091/A166): alle Abdrücke neu – Nr. = Kaderplatz + 1 (Kauf hinten an, Verkauf rückt auf),
/// Spiel und Auto-Aufstellung in Kaderplatzfolge statt Rolle/Nummer; andere Gleichstände und Spielverläufe.
/// Fix R13GN-01 (#622): aktive Abdrücke neu – der aktive Manager verpflichtet nach jedem Saisonwechsel Vertragslose aller Arten
/// (<c>SignFreeAgents</c>); Torhüter und Verteidiger stehen jetzt hinter dem letzten Spieler ihrer Art (Datei 0x42D55) statt hinten:
/// andere Nr., Kaderplatz 3 (Gehaltsforderung 0x4A93F) und Gleichstände der Auto-Aufstellung. Passive Abdrücke unverändert.
/// Gegenprobe: Kauf über die Transferliste wieder hinten an (<c>managerSquad: false</c> in <c>TransferMarket.Complete</c>) → alle alten Werte.
/// Runde 14, nationalteam Teil 4 (#664): neu ab dem 14. April der ersten Saison – ohne Bundestrainer läuft die WM in der WM-Schleife des Originals (Datei 0x55570–0x55740): keine Wanderung, kein Training, kein Markt außer nach den WM-Spielen bestimmter Tage (dort 224/228, falsch, siehe unten). Gegenprobe: Schleife nur mit Bundestrainer (alter Stand) → alter Wert. Gilt für alle sechs Abdrücke.
/// Review #674 (R14NT4-01/-05, #675): neu – (c) der WM-Schleife nach den WM-Spielen der Tage 216, 220 und 230 (Zähler 0x3B7 = Tag + 1) samt Markt-Verfall 0x071BB und ohne Listenwechsel, Takttage (Wanderung, Talentsuche) und Heilung des Hauptwegs mit dem Zähler (Tage 3, 6, 10, 13 … statt 0, 4, 7, 11 …). Gegenprobe: nur der Hauptweg zurück auf den Remake-Tag → weder alter noch neuer Wert, beide Teile wirken. Gilt für alle sechs Abdrücke.
/// </summary>
public class RngTwinProbeTests
{
    private const int SeasonChanges = 4;

    // kader-start Runde 14 Teil 2b (Herkunft berichtigt, Review R14KS-04): neu durch die neuen Spielerfelder im Abdruck (Zähler und
    // Überträge je Wettbewerb, StoredTableRank), den Spielerwert je Wettbewerb (A135) und das Tabellenfeld der Zuschauerformel
    // (A046, aktive Läufe). Taktik 375h ändert keinen Abdruck (Rückmutation im Review).
    // Fixlauf #676: neu durch die Play-off-Paarung nach Tabelle DGROUP 0x144 (Halbfinale 1–8 gegen 3–6, Heimrecht beim kleineren Platz; Serien in Platzfolge des Originals, auch die Spielreihenfolge im Viertelfinale) – andere Play-off-Spiele, danach anderer Zufallsverbrauch. Gegenprobe: alter Playoffs.cs → alle alten Werte.
    // Runde 21, Spur start-lader (A106/A108, R21-D2 = A): neu – Lader 0x2EF1B beim Spielstart als erste Züge der Hauptquelle
    // (Datei 0x439BB vor der Spielvorbereitung 0x43A61), Teamwerte der Managervereine aus der Aufstellung (Datei 0x2A073) und
    // Wanderung des Spielstarts (Datei 0x43A73) in NewGame.Create statt beim ersten Spiel; anderer Zufallsverlauf ab dem
    // Spielstart. Rückschaltprobe: src/ von 40f67fc (ohne start-lader) + dieser Test → rot (alte Werte).
    // Runde 22, Spur kaderplatz-werte Teil 1 (A674, A545, A714; R21-D2 = A): neu – Kauf und Leihe legen einen neuen Kaderplatz an
    // (Datei 0x477E7 → 0x42CB1: Belastung, Tendenz, bei der Leihe Leihgehalt random(90, 115) aus dem gemeinsamen Strom; +0x19 = 0,
    // Zähler aus dem Pool), die Drift 0x054D9 trifft auch die Poolwerte der Kaderspieler, ein Verkauf an einen Computerverein
    // lässt die Poolwerte gelten (0x46F3C–0x46FCF). Anderer Zufallsverlauf ab dem ersten Kauf bzw. Saisonwechsel.
    // Rückschaltprobe: src/ von 191f3ee + dieser Test → rot (alte Werte).
    // Runde 22, Spur kaderplatz-werte Teil 1 (A674, A545, A714; R21-D2 = A): neu – Kauf und Leihe legen einen neuen Kaderplatz an
    // (Datei 0x477E7 → 0x42CB1: Belastung, Tendenz, bei der Leihe Leihgehalt random(90, 115) aus dem gemeinsamen Strom; +0x19 = 0,
    // Zähler aus dem Pool), die Drift 0x054D9 trifft auch die Poolwerte der Kaderspieler, ein Verkauf an einen Computerverein
    // lässt die Poolwerte gelten (0x46F3C–0x46FCF). Anderer Zufallsverlauf ab dem ersten Kauf bzw. Saisonwechsel.
    // Rückschaltprobe: src/ von 191f3ee + dieser Test → rot (alte Werte).
    [Theory]
    // Nachprüfung #681 (R14NT4N-01): neu – der Tageslauf von Tag 216 (Wechsel nach den Spielen des 13. April, Zähler 217) rechnet wie im Original den Takt des Hauptwegs (Datei 0x55204–0x552D3: Wanderung, Talentsuche, Training/Markt/Verträge nach den Remake-Regeln des Hauptwegs, Heilung, Aufstellungsautomatik), erst danach die Schleife; anderer Zufallsverbrauch ab dem 14. April jeder Saison. Gegenprobe: nur Core-Änderung zurück (Testdateien neu) → alter Wert.
    // Merge #669 (kader-start) in #672: neu ermittelt, beide Änderungen wirken (jeweils allein → deren Wert).
    // Merge main (#672) in #683: neu ermittelt, beide Ursachen wirken – #672 (Tageszähler 0x3B7, WM-Schleife ohne Bundestrainer) und
    // #676 (Halbfinale nach 0x144). Gegenproben: alte Paarung (Playoffs.cs von e5fe46f) → Wert von main; alter Tagesablauf
    // (src-Änderungen von #672 zurück) → Wert von #683 am Head 84fe66c.
    // #678/#679 (Tagestakt Hauptweg): neu – 0x07169 (Training, Markt-Verfall, Gebote, Angebote, Verträge) nur an den Takttagen je Manager, Listenwechsel nur in den Managerzügen der Tage mit Ereignis, Training Mi/Sa statt Mi/So; anderer Spielverlauf und Zufallsverbrauch ab der ersten Woche. Stadionbau am Zähler ≡ 0 allein ändert keinen Abdruck (Gegenprobe: Montag zurück → gleicher Wert; alles zurück → alter Wert).
    // Merge main (#683) in #688: neu ermittelt, beide Ursachen wirken – #683 (Halbfinale nach 0x144) und #688 (Tagestakt Hauptweg).
    // Gegenproben: #683 zurück (Playoffs.cs, OriginalImport*.cs, SaveGame.cs von ca47ff0) → Wert von #688 am Head ca47ff0;
    // alter Takt (GameState.Integration.cs, CupsNational.WorldCupLoop.cs, GameState.Manager.cs von 4e72f01, Training Mi/So) → Wert von main.
    // Review #688 (R688-03/-04/-05, Fixlauf Leitstelle Runde 14): neu. Gegenprobe gesamt: alter TransferMarket.StartSeason und Tageswechsel
    // nach dem Halt (SeasonFlow.RunDays ohne OpenDay) → Wert des Merge-Stands 5245767. Passiv: Ursache allein R688-05 (Saisonwechsel behält die Markt-Plätze, kein Listenwechsel 0x494EF; Gegenprobe nur alter
    // StartSeason → Wert 5245767). Tendenz je Takt (A134), Aufstellung am Takt und an Tagen mit Ereignis, Heilung je Manager,
    // Sommerpause und entlassene Manager einzeln zurück → gleicher Wert. Aktiv: Ursachen R688-05 (Liste über den Saisonwechsel)
    // und R688-04 (Takt des Halttags vor den Eingriffen des aktiven Managers); jede einzeln zurück → anderer Wert. Tendenz,
    // Aufstellung, Heilung, Sommerpause, entlassene Manager einzeln zurück → gleicher Wert.
    // Nutzer 09.11.2026 („Sommerpause wie im Original“): neu – Tagesabschluss 0x3ED01 je Tag der Sommerpause (Datei 0x56512: fünf
    // Monatsabschlüsse, Zinsen, Werbung, Börse) und Sommerpause nach dem Kaderwechsel (Datei 0x5645D vor 0x564D2), Werbeangebote des
    // Saisonbeginns danach (0x56650). Gegenprobe: ohne Tagesabschluss der Sommerpause → Wert von f98f22f.
    // Nachprüfung #691 (R688S-01/-03, Leitstelle Runde 14): neu – (1) R688S-01: Die Sommerpause beginnt mit Zähler 234 = 1. Mai (Datei
    // 0x26F55 setzt 233, 0x564BC zählt weiter); der Tagesabschluss des 30. April (Werbeangebote am Monatsletzten 0x3EE6B, April-Abschluss
    // 0x3F02C, Börse) entfällt, ein Sommer-Monatsabschluss weniger und anderer Zufallsverbrauch ab dem 1. Mai jeder Saison.
    // (2) R688S-03: Der Abdruck enthält Manager.DebtDays nicht mehr (Feld entfernt, Schema 46); die Regel selbst wirkt hier nicht
    // (Konto gehalten). Gegenprobe: Start 233 und Feld DebtDays zurück → alle sechs alten Werte; nur Start 233 → andere Werte (Feld).
    // Runde 15, Spur tagesablauf (#699 Punkt 2, Entscheidung Nutzer R15-E1 = A): neu – Tag 0 jeder Saison wird vor dem ersten Menü
    // geöffnet (Datei 0x565A7/0x43A93 → 0x54D5C → 0x55073 → 0x55204): Tagesabschluss 0x3ED01/0x3F833 je Manager auch für den
    // 10. September (Zinskonto, Werbeangebote, Bewertung, Börse), Listenwechsel-Wurf von Manager 0 vor dessen Menü; Jugend von Tag 0
    // weiter nach dem Menü. Anderer Zufallsverbrauch ab dem ersten Tag. Rückschaltprobe: Teil-1-Quellen von 4194e9d → alle alten Werte.
    // Runde 15, Spur kader (#698, A134, R204, R15-E3 = C; Fixlauf nach Rebase auf tagesablauf #725): neu – Jugend am Saisonende
    // (0x26F20, Datei 0x2728C–0x27320: zwei Zufallszahlen je Manager und Saison, ab 1995 Junioren), Tendenz/Steuerbyte der
    // Startkader (0x4907A aus 0x42CB1), Vertragslose aus Managervereinen weder auf der Liste noch vertragslos, sondern ganz verloren
    // (Datei 0x27DE3–0x27E9D, 0x425B6; FILE44 → FILE46 KJELLBERG). Rückschaltprobe: Quellen (src/) von main 2f9cc99 → Wert von main.
    // Runde 15, Spur abgleich-fix (#730, R15-E2 = C): neu – das Training begrenzt die Belastung vorzeichenbehaftet (Datei 0x4BD56,
    // cbw): ab 128 → 50 statt bis 150; andere Belastung, Spielenergie und Ergebnisse ab dem ersten Training. Rückschaltprobe:
    // Squad.Training.cs von 18972c0 → alte Werte.
    // Runde 15, Spur abgleich-fix (#736, R15-E2 = C): neu – Managerkader nach Datenbankplätzen (Datei 0x5B0CC–0x5B2BE: Platz läuft
    // über die Arten weiter), ergänzte Plätze mit Datenbanknamen anderer Vereine statt „SPIELER n“ (0x5AAA0), die dem
    // Computerverein fehlen; andere Kader ab Spielbeginn. Rückschaltprobe: Squad.Setup.cs von bd4206b → Werte davor.
    // Runde 15, Spur abgleich-fix (#748, R15-E2 = C): neu – 0x952C schreibt die Felder 0x18–0x1D der Managervereine an Tagen mit
    // Ereignis aus der Aufstellung (Datei 0x54DAA/0x54FBF): andere Zuschauer, Konten und Zufallsverlauf. Rückschaltprobe:
    // GameState.DailyRun.cs und CupsNational.AutoLineup.cs von 8711348 → alte Werte.
    // Runde 16, Spur abgleich-rest (#772, R15-E2 = C): neu – Spielvorbereitung 0x8365 wie im Original (Einsatz = Grundwert
    // 60/40 über die Stärke 0x368B1, Angriffsbits aus dem letzten Spiel). Rückschaltprobe: ohne PrepareMatch → alte Werte.
    // Danach Spur pool (#743, Fixlauf auf main 846e515, R15-E2 = C): neu – Startkader im Spielerpool (Datei 0x5B0BB–0x5B2BE),
    // 25 Plätze weniger für Benennen, Umverteilung und Listenwechsel. Rückschaltprobe: Transfer.Pool.cs/Transfer.cs von 846e515
    // → Wert nach #772.
    // Runde 17, Spur pruefung-karte (#784, R15-E2 = C): neu – 0x8365 je Paarung zuerst für den Heimverein, dann für den Gast
    // gegen den schon geschriebenen Grundwert des Heimvereins (Datei 0x36D12/0x36D49); andere Gast-Einsätze, Ergebnisse und
    // Zufallsverbrauch. Rückschaltprobe: MatchEngine.Preparation.cs von e1476e6 → alte Werte.
    // Runde 17, Spur wettbewerbe-rest Teil 3 (A113/A142, R15-E2 = C): neu – Liga-Spielplan über die Satzfolge (Datei 0x4E7C7:
    // Buchstabe = Satzplatz, nicht Rang des Vereinsindex) und Aufstiegsrunde nach Tabelle DGROUP 0x324 an den Play-Off-
    // Terminen 0, 2, 5, 7, 10, 12 (Datei 0x31A2C); andere Paarungen ab dem ersten Spieltag. Rückschaltprobe: src/ von 8e49168
    // → Wert von Teil 2.
    // Fixlauf nach Rebase auf main 3cd9169 (#784 und wettbewerbe-rest zusammen, R15-E2 = C): auf dem gemeinsamen Stand neu
    // gezogen. Rückschaltprobe: src/ von 3cd9169 (ohne wettbewerbe-rest) + dieser Test → rot.
    // Runde 17, Spur kader-rest (A130, A066, R15-E2 = C): neu – Startbelastung der Managerkader random(80, 120) wie jeder neue
    // Kaderplatz (Datei 0x42E4C–0x42E5E) statt Energie 50–80, und die Verletzung senkt die Poolform statt der Form des Kaderplatzes
    // (Datei 0x05B34); andere Spielstärke, Ergebnisse und Zufallsverlauf ab dem ersten Spiel bzw. der ersten Verletzung.
    // Rückschaltprobe: Player.Factory.cs/Squad.Setup.cs/MatchEngine.Injuries.cs von e1476e6 → Werte davor.
    // Merge main → paket/kader-rest (12.11.2026): beide Änderungen zusammen, Werte neu ermittelt (jede allein → Wert von main bzw. des Branches).
    // Spur kader-rest Teil 3 (Ereignissymbol 9, R15-E2 = C): neu nur aktiv Saat 3 – die Jugend am Saisonende rückt am 29. April vor der
    // Rückkehr der eigenen Markt-Plätze in den Kader (Datei 0x2728C vor 0x27547 in 0x26F20; vorher nach ReturnListedPlayers), andere
    // Kaderfolge. Rückschaltprobe: Quellen von Teil 3b (git diff 1b63121 759b124 -- src) zurück → D064B357E8496E7E.
    // Fixlauf kader-rest nach Rebase auf main 1d83cc0 (#790 wettbewerbe-rest, #793 re-livespiel-2 und kader-rest zusammen, R15-E2 = C):
    // auf dem gemeinsamen Stand neu gezogen. Rückschaltprobe: src/ von 1d83cc0 (ohne kader-rest) + dieser Test → rot.
    // Runde 18, Spur abgleich-dosbox Teil 2 (#773, R15-E2 = C): neu – 5-Minuten-Strafe mit der Häufigkeit des lrandom-Zyklus
    // (LRandomCycle; Datei 0xBFD5, Züge 0x358B7–0x3592D unmittelbar hintereinander: 12,55 % statt 1/16 bei Einsatz 40); andere
    // Strafen, Ergebnisse und Zufallsverlauf ab dem ersten Spiel. Rückschaltprobe: MatchEngine.Original.cs von 5367ba8 → alte Werte.
    // Runde 20, Spur pruefung-karte Teil 2 (#872, R15-E2 = C): neu – die Reihen auf dem Eis bleiben aus dem Vorspiel stehen
    // (Vereinsfelder 0x2E/0x30, Spielvorbereitung 0x84D7 setzt sie nicht zurück, Datei 0x84EB–0x857D); andere Reihenstärken,
    // Ergebnisse und Zufallsverlauf ab dem zweiten Managerspiel. Rückschaltprobe: MatchEngine.Live.cs ohne die Zuweisung
    // DefenseLine/AttackLine → alte Werte.
    // Runde 21, Spur teamwert-aufstellung (A080, R21-D2 = A): neu – die Spielvorbereitung 0x8365 vergleicht beim Managerverein die
    // Stärke aus den Vereinsfeldern 0x18–0x1D (0x977F ohne Eintrag in DGROUP 0x233, Datei 0x097F3–0x0984F) statt aus den Spielern
    // auf dem Eis; anderer Einsatz und Angriff der Automatik beider Vereine, andere Ergebnisse und Zufallsverlauf ab dem ersten
    // Managerspiel. Rückschaltprobe: MatchEngine.Live.cs von f3490bd + dieser Test → rot (alte Werte).
    // Runde 21, Spur zusehen Teil 2 (A541, R21-D2 = A, Rebase auf teamwert-aufstellung): neu nur Saat 3 (Bundestrainer) – die
    // Ernennung schaltet „WM-Spiele“ ein (Datei 0x5545F, DGROUP 0x229 = 1 bis 0x5575A); die WM-Gruppenspiele anderer Länder laufen
    // dann durch die Minutenschleife (Datei 0x3702E) statt den schnellen Weg; andere WM-Ergebnisse und Zufallsverlauf ab dem ersten
    // WM-Tag. Rückschaltprobe: GameState.ShowWorldCupForNationalCoach ohne „Options.ShowWorldCup = true“ → 084B6E6CE8B76C22 /
    // E5239927CC142252.
    // Runde 21, Spur zufallsstrom Teil 1 (R21-D2 = A): neu – Verträge und Angebote des Tageslaufs 0x07169 (Datei 0x07402–0x07AEF), Pool (Datei 0x29896), Kaderplatzfelder des Markts und Starttendenz (Datei 0x42E6B), Laufbahnende freier Poolplätze (Datei 0x27897) ziehen aus dem gemeinsamen Strom.
    // Runde 21, Spur zufallsstrom Teile 2 und 3 (R21-D2 = A): neu – Talent (Datei 0x06D7F), +0x19 des Spielstarts (Datei 0x299BF), Wanderung in Satzfolge (Datei 0x9D1B), Lösen der Sperre (Datei 0x071EC), Tendenz im Tageslauf (Datei 0x07B77) und Faktor je Managerzug (Datei 0x44E3F) im gemeinsamen Strom.
    // Runde 21, Spur zufallsstrom Teil 3 Spielstart (R21-D2 = A, nach Rebase auf zusehen): neu – der Spielstart zieht in der Reihenfolge des Originals aus dem gemeinsamen Strom (Kaderplätze der Manager im Poolaufbau Datei 0x5B0BB–0x5B2BE, Platzwahl Datei 0x29C91 nach dem Pool, Startwerte Datei 0x29DA4, Markt Datei 0x43A83/0x43A9F nach der Wanderung, keine Mischung vor dem Spielplan); anderer Zufallsverlauf ab dem Spielstart.
    // Runde 21, Spur zufallsstrom Teil 4 (R21-D2 = A): neu – die eigenen Quellen CupRandom und FinanceRandom entfallen; Auslosungen (Europapokal Datei 0x298B1/0x565FF, DEB-Pokal Datei 0x43A8C/0x56609), Pokalspiele, Werbeangebote (Spielstart Datei 0x2A03B–0x2A061), Börse (Spielstart Datei 0x43AD5), Zuschauer, Talentsuche, Jugend und Baufirmen ziehen aus dem gemeinsamen Strom. Rückschaltprobe: src/ von 637d0bc → alte Werte.
    // Runde 22, Spur kaderplatz-werte Teil 2 (A093; R21-D2 = A, R15-E2 = C): neu – die Spielabrechnung 0x544C0 würfelt vor jedem
    // Spiel eines Managervereins je Kaderplatz random(0, 4) (Datei 0x548A8–0x548E7, eingespielte Reihe +0x02) aus dem gemeinsamen
    // Strom, bei Level 4/5 kostet Spielen außerhalb der eingespielten Reihe 10 Technik (Datei 0x09A65); anderer Zufallsverlauf ab dem
    // ersten Managerspiel. Rückschaltprobe: src/ von faa64d2 + dieser Test → rot (alte Werte).
    // Runde 22, Spur kaderplatz-werte Fixlauf (Review #927 R923-01; R21-D2 = A, R15-E2 = C): neu (nur aktiv) – das Training schreibt
    // nur den Kaderplatz, der Poolwert (+0x15/+0x16) folgt ihm nicht mehr (Player.SetSlotStrengths); Drift am Saisonwechsel und
    // Abgabe an Computervereine (Join → AdoptPoolValues) starten von anderen Werten. Rückschaltprobe: src/ von c3ea6c2 → alte Werte.
    // Spur national Rebase auf Schema 57 (Runde 22, R21-D2 = A, R15-E2 = C): Länderspiele mit Spielvorbereitung 0x8365, Satz 5 als eigene
    // Kaderplätze (A412) und WM-Tagesform ändern den Zufallsverbrauch ab der ersten WM zusätzlich zu kaderplatz-werte; neu gegen c58e738e.
    // Rückschaltprobe: src/ von c58e738e + dieser Test → rot (alte Werte).
    // Spur transfer-pool Fixlauf Rebase auf main 4a3a724 (Runde 22, R21-D2 = A, R15-E2 = C): Verletzung außerhalb des Spiels je Kaderplatz
    // im Tageslauf (A864, Datei 0x07462–0x07548), Alterung verlorener Pool-Spieler (A391, Datei 0x274A7) und Gruppe 3 der Poolverteilung
    // (A713, Datei 0x07C7E) ändern den Zufallsverlauf; neu gegen 4a3a724. Rückschaltprobe: src/ von 4a3a724 + dieser Test → rot.
    // Spur einzelpunkte Fixlauf Rebase auf main 21f341a (Runde 22, R21-D2 = A, R15-E2 = C): neu – A672 (Feldspieler im Tor, Datei 0x42718–0x42777),
    // A665 (Platztausch bei Zwangsabstieg), A582 (Kündbar der Werbeverträge) und A104 ändern Spielrechnung bzw. Zufallsverbrauch; kein Originalsollwert,
    // nur interner Abdruck. Rückschaltprobe: src/ von 21f341a + dieser Test → rot (alte Werte).
    // Spur wettbewerbe-regeln Fixlauf Rebase auf main f7f0410 (Runde 22, R21-D2 = A, R15-E2 = C): neu – die Regeln der Spur (Teil 1
    // #925/A873, A838, A105/A836, A071; Teil 2 Jugend nach den Menüs A384/A670, Ligamischung aus dem Strom #897; Teil 3 A101, A677,
    // A553) zusammen mit kader-regeln, transfer-pool und einzelpunkte ändern Spielrechnung und Zufallsverlauf; kein Originalsollwert,
    // nur interner Abdruck. Rückschaltprobe: src/ von f7f0410 + dieser Test → rot (alte Werte), src/ von 3ca753a + dieser Test → rot.
    // Runde 23, Spur feldspieler-sechs Teil 1 (#939, R21-D2 = A, R15-E2 = C): neu nur Saat 11 – der Feldspieler im Tor (A672) steht jetzt
    // auf dem sechsten Feldspielerplatz (Gitter Datei 0x40478–0x404D7: dritter Spieler der Abwehrhälfte in Reihe 1) und zählt damit wie
    // jeder Aufgestellte (Lineup.Players/Contains); +0x15 bleibt 1. Kein Originalsollwert, nur interner Abdruck. Rückschaltprobe:
    // PlaceGoalieStandIn wie vorher außerhalb der Plätze (nur +0x15 = 1) + dieser Test → alte Werte 6AEE65C74DC93257 / EEC117151416D579.
    // Spur aufstellung (Runde 25, K07/S07, R21-D2 = A, R15-E2 = C): neu – Manager.AutoLineupEnabled (A936) und Player.LastLine (A939) stehen
    // im Abdruck; ein Verletzter spielt seine alte Reihe ein (+0x02 aus +0x15, Datei 0x548A8–0x548E7), das ändert bei Level 4/5 die Technik
    // im Spiel (Datei 0x09A65–0x09A8A) und damit den Verlauf. Kein Originalsollwert, nur interner Abdruck. Rückschaltprobe: src/ von
    // 4433148 + dieser Test → rot (alte Werte).
    // Spur saison-geld Teil 1 (Runde 25, T03, R21-D2 = A, R15-E2 = C): neu – Markt-Takt random(0, 3) je Markt-Platz (A829, Datei
    // 0x07215), Oberliga-Zug am 29. April (A661, Datei 0x56275), große Wanderung vor der Mischung (A843/A935, Datei 0x56448); anderer
    // Zufallsverlauf ab dem ersten Takttag. Kein Originalsollwert, nur interner Abdruck. Rückschaltprobe: src/ von 0c1811f → alte Werte.
    // Spur saison-geld Teil 2 (Runde 25, F06/F08, R21-D2 = A, R15-E2 = C): neu – Baufirmen 11 Würfe je Manager und Tag (A512, Datei
    // 0x3ED19–0x3ED48), Sommerpause je Manager verschränkt (A526, Datei 0x564D2–0x56593), Banden je Feld (A888, 0x3E657); anderer
    // Zufallsverlauf ab dem ersten Tagesabschluss. Kein Originalsollwert, nur interner Abdruck. Rückschaltprobe: src/ von eaf8621 → alte Werte.
    // Spur saison-geld Teil 3 (Runde 25, K11, R21-D2 = A, R15-E2 = C): neu – Rollenwert Pool +0x18 als Feld (Player.RoleValue, Datei
    // 0x5B3BB–0x5B49D), Torwürfe der Poolspieler mit dem gewürfelten Wert (Datei 0x5077–0x52CB); zugleich Rebase auf main 90d8394
    // (aufstellung). Kein Originalsollwert, nur interner Abdruck. Rückschaltprobe: src/ von 395a8f8 (Teil 2 auf main) → andere Werte.
    // Spur tagesabschluss Teil 2 (Runde 26, R26-E1 = B, R21-D2 = A, R15-E2 = C): neu – die wöchentlichen Stadionschäden 0x3CFA0
    // (Datei 0x3D330) würfeln je Manager und Bautag random(0, 2·d + 8) (Datei 0x3CFC5) und bei 0 je Projekt weiter; anderer
    // Zufallsverlauf ab dem ersten Bautag, Stufen und Plätze können sinken. Kein Originalsollwert, nur interner Abdruck.
    // Rückschaltprobe: src/ von 36323e2 → alte Werte.
    // Spur live-verschraenkt Teil 2 (Runde 26, S01, R21-D2 = A, R15-E2 = C): neu – der Ligaspieltag rechnet je Minute alle
    // Paarungen aus dem gemeinsamen Zufall (0x37A62, Datei 0x37DB7–0x380CD; docs/analyse/live-spieltag.md) statt Paarung für
    // Paarung; anderer Zufallsverlauf ab dem ersten Ligaspieltag. Kein Originalsollwert, nur interner Abdruck.
    // Rückschaltprobe: src/ von b322f69 + dieser Test → rot (alte Werte).
    // Spur live-verschraenkt Teil 2b (Runde 26, S01, R21-D2 = A, R15-E2 = C): neu – Pokal-, Play-off-, Aufstiegsrunden-, Europapokal-
    // und WM-Termine rechnen je Minute alle Paarungen des Termins mit Minutenweg (0x37A62 Datei 0x380D0–0x3853E,
    // MatchEngine.PlayDate); anderer Zufallsverlauf ab dem ersten Pokaltermin. Kein Originalsollwert, nur interner Abdruck.
    // Rückschaltprobe: src/ von f8bb0ad + dieser Test → rot (alte Werte).
    // Fixlauf live-verschraenkt, Rebase auf main 9d9ae39 (Runde 26, R21-D2 = A, R15-E2 = C): neu – verschränkte Liga- und
    // Pokaltermine (0x37A62, #1032) und Stadionschäden je Manager (0x3CFA0, Datei 0x3D330, #1034) zusammen ergeben einen anderen
    // Zufallsverlauf als jede Änderung allein. Kein Originalsollwert, nur interner Abdruck. Rückschaltprobe: src/ von 9d9ae39
    // (main) bzw. 5d491e5 (alter Head) → deren Werte, hier rot.
    // Aufräumen #936 (Konzept K3/K17, R15-E2 = C): nur der Abdruck – die berechneten Eigenschaften Club.MatchStrength und
    // Player.RoleName (toter Ergebnisweg bzw. ohne Verweis) sind entfallen und stehen nicht mehr im Abdruck. Spielverlauf gleich:
    // main f9c4846 mit beiden Namen in Excluded liefert genau diese Werte.
    // Spur re-d-reste Fortsetzung 1 (Runde 28, A945/#1102, R28-E2 = A, R15-E2 = C): neu – die Neuanlage bei Alter > random(37, 42)
    // würfelt im Zug jedes Managers (Datei 0x2769E–0x279EA in der Managerschleife 0x279ED–0x279FA) und auch für die Plätze nach
    // Vertragsende verlorener Spieler (kein Kaderplatz, Datei 0x2770C–0x27717); anderer Zufallsverlauf ab dem ersten Saisonwechsel.
    // Kein Originalsollwert, nur interner Abdruck. Rückschaltprobe: src/ von 73facb0 (main) + dieser Test → rot (alte Werte).
    // Spur saisonende Teil 2 (Runde 29, #1134, R21-D2 = A, R15-E2 = C): neu – ohne Oberfläche fällt „Abbruch“ beim Vertragsablauf erst
    // nach der Poolschleife (0x26F20: Poolplätze Datei 0x2769E–0x279EA vor den Verhandlungen ab Datei 0x27B64), Leave würfelt
    // später; anderer Zufallsverlauf ab dem ersten Saisonwechsel mit ablaufendem Vertrag. Kein Originalsollwert, nur interner
    // Abdruck. Rückschaltprobe: src/ von 59a454c + dieser Test → rot (alte Werte); #1146 (Angebot mit Betrag 0) ändert sie nicht.
    // Spur saisonende Teil 3 (Runde 29, #1100 E1 = C, R21-D2 = A, R15-E2 = C): neu – die Poolspieler der Computervereine bekommen nach
    // dem Spieltag ihre Werte (0x5028/0x4DB6: Gegentore, Spiele, Tore, Vorlagen; zusätzliche Würfe aus dem gemeinsamen Strom vor dem
    // Kader des Remakes); anderer Zufallsverlauf ab dem ersten Spieltag. Kein Originalsollwert, nur interner Abdruck.
    // Rückschaltprobe: src/ von 44d83de + dieser Test → rot (alte Werte).
    // Spur abgleich-dosbox-22c Teil 2 (Runde 29, N1, R29-E3 = C, R15-E2 = C): neu – 0x5ACA0 setzt beim Umbenennen das Talent des
    // Poolplatzes auf 0 (Datei 0x5AED6–0x5AEFC); die umbenannten Spieler entwickeln sich anders ab dem ersten Saisonwechsel. Kein
    // Originalsollwert, nur interner Abdruck. Rückschaltprobe: src/ von d55158c + dieser Test → rot (alte Werte).
    // Spur a1050-kaderlauf (Runde 29, R29-E4 = B, R21-D2 = A, R15-E2 = C): neu – die Poolschleife des Saisonendes würfelt
    // random(37, 42) auch für jeden Kaderplatz des Managers am Zug (Datei 0x27897), Laufbahnende bei Vertragsende und Sportinvalide
    // gehen dort mit Neuanlage des Platzes (Datei 0x278AB–0x279D6); anderer Zufallsverlauf ab dem ersten Saisonwechsel. Kein
    // Originalsollwert, nur interner Abdruck. Rückschaltprobe: src/ von 1cba2f7 + dieser Test → rot (alte Werte).
    [InlineData(false, 3, "DB2456B1E79B3EB3")]
    [InlineData(true, 3, "F00F4A22237A02B0")]
    [InlineData(false, 11, "F80D924EB0E4A1CE")]
    [InlineData(true, 11, "FD787A66B47DE87F")]
    public void FourSeasonChanges_FingerprintUnchangedBySerializableGenerator(bool active, int seed, string expected)
    {
        var game = TestGames.Create(seed);
        Assert.Equal(expected, Run(game, active));
    }

    // Integration Runde 12 (+ kader-transfer): Abdrücke auf dem integrierten Stand neu – U4 Angebotsverfall, U5 Laufbahnende, U9 fester Spielplan und U15 Europapokal-Filter ändern Spielverlauf und Zufallsverbrauch; synthetische und Originaldatenbank-Abdrücke betroffen.
    // R12I-01 (Integration Runde 12): Belastung neuer Kaderplätze random(80, 120) – beide Abdrücke neu (Begründung bei
    // SpielberechnungAnschlussTests.FourSeasonChanges_OriginalDatabase_CountersPerSeason).
    // Fixlauf #676: neu durch die Play-off-Paarung nach Tabelle DGROUP 0x144 (Halbfinale 1–8 gegen 3–6, Heimrecht beim kleineren Platz; Serien in Platzfolge des Originals, auch die Spielreihenfolge im Viertelfinale) – andere Play-off-Spiele, danach anderer Zufallsverbrauch. Gegenprobe: alter Playoffs.cs → alle alten Werte.
    [GameDataTheory]
    // Merge #669 (kader-start) in #672: neu ermittelt, beide Änderungen wirken (jeweils allein → deren Wert).
    // Merge main (#672) in #683: neu ermittelt, beide Ursachen wirken – #672 (Tageszähler 0x3B7, WM-Schleife ohne Bundestrainer) und
    // #676 (Halbfinale nach 0x144). Gegenproben: alte Paarung (Playoffs.cs von e5fe46f) → Wert von main; alter Tagesablauf
    // (src-Änderungen von #672 zurück) → Wert von #683 am Head 84fe66c.
    // #678/#679 (Tagestakt Hauptweg): neu – 0x07169 (Training, Markt-Verfall, Gebote, Angebote, Verträge) nur an den Takttagen je Manager, Listenwechsel nur in den Managerzügen der Tage mit Ereignis, Training Mi/Sa statt Mi/So; anderer Spielverlauf und Zufallsverbrauch ab der ersten Woche. Stadionbau am Zähler ≡ 0 allein ändert keinen Abdruck (Gegenprobe: Montag zurück → gleicher Wert; alles zurück → alter Wert).
    // Merge main (#683) in #688: neu ermittelt, beide Ursachen wirken – #683 (Halbfinale nach 0x144) und #688 (Tagestakt Hauptweg).
    // Gegenproben: #683 zurück (Playoffs.cs, OriginalImport*.cs, SaveGame.cs von ca47ff0) → Wert von #688 am Head ca47ff0;
    // alter Takt (GameState.Integration.cs, CupsNational.WorldCupLoop.cs, GameState.Manager.cs von 4e72f01, Training Mi/So) → Wert von main.
    // Review #688 (R688-03/-04/-05, Fixlauf Leitstelle Runde 14): neu. Gegenprobe gesamt: alter TransferMarket.StartSeason und Tageswechsel
    // nach dem Halt (SeasonFlow.RunDays ohne OpenDay) → Wert des Merge-Stands 5245767. Passiv: Ursache allein R688-05 (Saisonwechsel behält die Markt-Plätze, kein Listenwechsel 0x494EF; Gegenprobe nur alter
    // StartSeason → Wert 5245767). Tendenz je Takt (A134), Aufstellung am Takt und an Tagen mit Ereignis, Heilung je Manager,
    // Sommerpause und entlassene Manager einzeln zurück → gleicher Wert. Aktiv: Ursachen R688-05 (Liste über den
    // Saisonwechsel), R688-04 (Takt vor dem Halt) und R688-03 (Sommerpause: Stadionbau, Heilung); jede einzeln zurück → anderer
    // Wert. Tendenz, Aufstellung, Heilung je Manager, entlassene Manager einzeln zurück → gleicher Wert.
    // Nutzer 09.11.2026 („Sommerpause wie im Original“): neu – Tagesabschluss 0x3ED01 je Tag der Sommerpause (Datei 0x56512: fünf
    // Monatsabschlüsse, Zinsen, Werbung, Börse) und Sommerpause nach dem Kaderwechsel (Datei 0x5645D vor 0x564D2), Werbeangebote des
    // Saisonbeginns danach (0x56650). Gegenprobe: ohne Tagesabschluss der Sommerpause → Wert von f98f22f; Originaldatenbank aktiv zusätzlich durch die Lage der Sommerpause
    // nach dem Kaderwechsel (Gegenprobe ohne Tagesabschluss und mit Werbeangeboten vorher → weiter anders).
    // Nachprüfung #691 (R688S-01/-03, Leitstelle Runde 14): neu – (1) R688S-01: Die Sommerpause beginnt mit Zähler 234 = 1. Mai (Datei
    // 0x26F55 setzt 233, 0x564BC zählt weiter); der Tagesabschluss des 30. April (Werbeangebote am Monatsletzten 0x3EE6B, April-Abschluss
    // 0x3F02C, Börse) entfällt, ein Sommer-Monatsabschluss weniger und anderer Zufallsverbrauch ab dem 1. Mai jeder Saison.
    // (2) R688S-03: Der Abdruck enthält Manager.DebtDays nicht mehr (Feld entfernt, Schema 46); die Regel selbst wirkt hier nicht
    // (Konto gehalten). Gegenprobe: Start 233 und Feld DebtDays zurück → beide alten Werte; nur Start 233 → andere Werte (Feld).
    // Runde 15, Spur tagesablauf (#699 Punkt 2, Entscheidung Nutzer R15-E1 = A): neu – Tag 0 jeder Saison wird vor dem ersten Menü
    // geöffnet (Datei 0x565A7/0x43A93 → 0x54D5C → 0x55073 → 0x55204): Tagesabschluss 0x3ED01/0x3F833 je Manager auch für den
    // 10. September (Zinskonto, Werbeangebote, Bewertung, Börse), Listenwechsel-Wurf von Manager 0 vor dessen Menü; Jugend von Tag 0
    // weiter nach dem Menü. Anderer Zufallsverbrauch ab dem ersten Tag. Rückschaltprobe: Teil-1-Quellen von 4194e9d → alle alten Werte.
    // Runde 15, Spur kader (#698, A134, R204, R15-E3 = C; Fixlauf nach Rebase auf tagesablauf #725): neu – Jugend am Saisonende
    // (0x26F20, Datei 0x2728C–0x27320: zwei Zufallszahlen je Manager und Saison, ab 1995 Junioren), Tendenz/Steuerbyte der
    // Startkader (0x4907A aus 0x42CB1), Vertragslose aus Managervereinen weder auf der Liste noch vertragslos, sondern ganz verloren
    // (Datei 0x27DE3–0x27E9D, 0x425B6; FILE44 → FILE46 KJELLBERG). Rückschaltprobe: Quellen (src/) von main 2f9cc99 → Wert von main.
    // Runde 15, Spur abgleich-fix (#731, R15-E2 = C): neu – beim Tausch Pool ↔ Computerkader (Umbenennen am Saisonwechsel) bleiben
    // die Werte am Poolplatz (Original: nur der Name wechselt, FILE44 → FILE46); der Kaderspieler bekommt die des bisherigen
    // Poolspielers. Andere Kaderwerte ab dem ersten Saisonwechsel. Rückschaltprobe: Transfer.Pool.cs von 85302f5 → alte Werte
    // (tools/pruefen.sh --schnell auf 85302f5 grün).
    // Runde 15, Spur abgleich-fix (#730, R15-E2 = C): neu – das Training begrenzt die Belastung vorzeichenbehaftet (Datei 0x4BD56,
    // cbw): ab 128 → 50 statt bis 150; andere Belastung, Spielenergie und Ergebnisse ab dem ersten Training. Rückschaltprobe:
    // Squad.Training.cs von 18972c0 → alte Werte.
    // Runde 15, Spur abgleich-fix (#736, R15-E2 = C): neu – Managerkader nach Datenbankplätzen (Datei 0x5B0CC–0x5B2BE: Platz läuft
    // über die Arten weiter), ergänzte Plätze mit Datenbanknamen anderer Vereine statt „SPIELER n“ (0x5AAA0), die dem
    // Computerverein fehlen; andere Kader ab Spielbeginn. Rückschaltprobe: Squad.Setup.cs von bd4206b → Werte davor.
    // Runde 15, Spur abgleich-fix (#748, R15-E2 = C): neu – 0x952C schreibt die Felder 0x18–0x1D der Managervereine an Tagen mit
    // Ereignis aus der Aufstellung (Datei 0x54DAA/0x54FBF): andere Zuschauer, Konten und Zufallsverlauf. Rückschaltprobe:
    // GameState.DailyRun.cs und CupsNational.AutoLineup.cs von 8711348 → alte Werte.
    // Runde 16, Spur abgleich-rest (#772, R15-E2 = C): neu – Spielvorbereitung 0x8365 wie im Original (Einsatz = Grundwert
    // 60/40 über die Stärke 0x368B1, Angriffsbits aus dem letzten Spiel). Rückschaltprobe: ohne PrepareMatch → alte Werte.
    // Danach Spur pool (#743, Fixlauf auf main 846e515, R15-E2 = C): neu – Startkader im Spielerpool (Datei 0x5B0BB–0x5B2BE),
    // 25 Plätze weniger für Benennen, Umverteilung und Listenwechsel. Rückschaltprobe: Transfer.Pool.cs/Transfer.cs von 846e515
    // → Wert nach #772.
    // Runde 17, Spur pruefung-karte (#784, R15-E2 = C): neu – 0x8365 je Paarung zuerst für den Heimverein, dann für den Gast
    // gegen den schon geschriebenen Grundwert des Heimvereins (Datei 0x36D12/0x36D49); andere Gast-Einsätze, Ergebnisse und
    // Zufallsverbrauch. Rückschaltprobe: MatchEngine.Preparation.cs von e1476e6 → alte Werte.
    // Runde 17, Spur wettbewerbe-rest Teil 2 (A004, R15-E2 = C): neu – Auslosung Europapokal vergleicht 0x4D316 (Mittel der
    // sechs Vereinsfelder, Datei 0x34401–0x3440A) statt der Datenbankstärke; andere Gegner und anderer Verbrauch von CupRandom
    // ab der ersten Auslosung. Rückschaltprobe: CupsEurope.cs mit Club.Strength → Wert nach #743.
    // Runde 17, Spur wettbewerbe-rest Teil 3 (A113/A142, R15-E2 = C): neu – Liga-Spielplan über die Satzfolge (Datei 0x4E7C7:
    // Buchstabe = Satzplatz, nicht Rang des Vereinsindex) und Aufstiegsrunde nach Tabelle DGROUP 0x324 an den Play-Off-
    // Terminen 0, 2, 5, 7, 10, 12 (Datei 0x31A2C); andere Paarungen ab dem ersten Spieltag. Rückschaltprobe: src/ von 8e49168
    // → Wert von Teil 2.
    // Fixlauf nach Rebase auf main 3cd9169 (#784 und wettbewerbe-rest zusammen, R15-E2 = C): auf dem gemeinsamen Stand neu
    // gezogen. Rückschaltprobe: src/ von 3cd9169 (ohne wettbewerbe-rest) + dieser Test → rot.
    // Runde 17, Spur kader-rest (A130, A066, R15-E2 = C): neu – Startbelastung der Managerkader random(80, 120) wie jeder neue
    // Kaderplatz (Datei 0x42E4C–0x42E5E) statt Energie 50–80, und die Verletzung senkt die Poolform statt der Form des Kaderplatzes
    // (Datei 0x05B34); andere Spielstärke, Ergebnisse und Zufallsverlauf ab dem ersten Spiel bzw. der ersten Verletzung.
    // Rückschaltprobe: Player.Factory.cs/Squad.Setup.cs/MatchEngine.Injuries.cs von e1476e6 → Werte davor.
    // Fixlauf kader-rest nach Rebase auf main 1d83cc0 (#790 wettbewerbe-rest, #793 re-livespiel-2 und kader-rest zusammen, R15-E2 = C):
    // auf dem gemeinsamen Stand neu gezogen. Rückschaltprobe: src/ von 1d83cc0 (ohne kader-rest) + dieser Test → rot.
    // Runde 18, Spur abgleich-dosbox Teil 2 (#773, R15-E2 = C): neu – 5-Minuten-Strafe mit der Häufigkeit des lrandom-Zyklus
    // (LRandomCycle; Datei 0xBFD5, Züge 0x358B7–0x3592D unmittelbar hintereinander: 12,55 % statt 1/16 bei Einsatz 40); andere
    // Strafen, Ergebnisse und Zufallsverlauf ab dem ersten Spiel. Rückschaltprobe: MatchEngine.Original.cs von 5367ba8 → alte Werte.
    // Runde 20, Spur pruefung-karte Teil 2 (#872, R15-E2 = C): neu – die Reihen auf dem Eis bleiben aus dem Vorspiel stehen
    // (Vereinsfelder 0x2E/0x30, Spielvorbereitung 0x84D7 setzt sie nicht zurück, Datei 0x84EB–0x857D); andere Reihenstärken,
    // Ergebnisse und Zufallsverlauf ab dem zweiten Managerspiel. Rückschaltprobe: MatchEngine.Live.cs ohne die Zuweisung
    // DefenseLine/AttackLine → alte Werte.
    // Runde 21, Spur teamwert-aufstellung (A080, R21-D2 = A): neu – die Spielvorbereitung 0x8365 vergleicht beim Managerverein die
    // Stärke aus den Vereinsfeldern 0x18–0x1D (0x977F ohne Eintrag in DGROUP 0x233, Datei 0x097F3–0x0984F) statt aus den Spielern
    // auf dem Eis; anderer Einsatz und Angriff der Automatik beider Vereine, andere Ergebnisse und Zufallsverlauf ab dem ersten
    // Managerspiel. Rückschaltprobe: MatchEngine.Live.cs von f3490bd + dieser Test → rot (alte Werte).
    // Runde 21, Spur zufallsstrom Teil 1 (R21-D2 = A): neu – Verträge und Angebote des Tageslaufs 0x07169 (Datei 0x07402–0x07AEF), Pool (Datei 0x29896), Kaderplatzfelder des Markts und Starttendenz (Datei 0x42E6B), Laufbahnende freier Poolplätze (Datei 0x27897) ziehen aus dem gemeinsamen Strom.
    // Runde 21, Spur zufallsstrom Teile 2 und 3 (R21-D2 = A): neu – Talent (Datei 0x06D7F), +0x19 des Spielstarts (Datei 0x299BF), Wanderung in Satzfolge (Datei 0x9D1B), Lösen der Sperre (Datei 0x071EC), Tendenz im Tageslauf (Datei 0x07B77) und Faktor je Managerzug (Datei 0x44E3F) im gemeinsamen Strom.
    // Runde 21, Spur zufallsstrom Teil 3 Spielstart (R21-D2 = A, nach Rebase auf zusehen): neu – Spielstart in der Reihenfolge des Originals aus dem gemeinsamen Strom (siehe oben).
    // Runde 21, Spur zufallsstrom Teil 4 (R21-D2 = A): neu – die eigenen Quellen CupRandom und FinanceRandom entfallen; Auslosungen (Europapokal Datei 0x298B1/0x565FF, DEB-Pokal Datei 0x43A8C/0x56609), Pokalspiele, Werbeangebote (Spielstart Datei 0x2A03B–0x2A061), Börse (Spielstart Datei 0x43AD5), Zuschauer, Talentsuche, Jugend und Baufirmen ziehen aus dem gemeinsamen Strom. Rückschaltprobe: src/ von 637d0bc → alte Werte.
    // Runde 22, Spur kaderplatz-werte Teil 2 (A093; R21-D2 = A, R15-E2 = C): neu – die Spielabrechnung 0x544C0 würfelt vor jedem
    // Spiel eines Managervereins je Kaderplatz random(0, 4) (Datei 0x548A8–0x548E7, eingespielte Reihe +0x02) aus dem gemeinsamen
    // Strom, bei Level 4/5 kostet Spielen außerhalb der eingespielten Reihe 10 Technik (Datei 0x09A65); anderer Zufallsverlauf ab dem
    // ersten Managerspiel. Rückschaltprobe: src/ von faa64d2 + dieser Test → rot (alte Werte).
    // Spur national Rebase auf Schema 57 (Runde 22, R21-D2 = A, R15-E2 = C): Länderspiele mit Spielvorbereitung 0x8365, Satz 5 als eigene
    // Kaderplätze (A412) und WM-Tagesform ändern den Zufallsverbrauch ab der ersten WM zusätzlich zu kaderplatz-werte; neu gegen c58e738e.
    // Rückschaltprobe: src/ von c58e738e + dieser Test → rot (alte Werte).
    // Spur transfer-pool Fixlauf Rebase auf main 4a3a724 (Runde 22, R21-D2 = A, R15-E2 = C): Verletzung außerhalb des Spiels je Kaderplatz
    // im Tageslauf (A864, Datei 0x07462–0x07548), Alterung verlorener Pool-Spieler (A391, Datei 0x274A7) und Gruppe 3 der Poolverteilung
    // (A713, Datei 0x07C7E) ändern den Zufallsverlauf; neu gegen 4a3a724. Rückschaltprobe: src/ von 4a3a724 + dieser Test → rot.
    // Spur wettbewerbe-regeln Fixlauf Rebase auf main f7f0410 (Runde 22, R21-D2 = A, R15-E2 = C): neu – die Regeln der Spur (Teil 1
    // #925/A873, A838, A105/A836, A071; Teil 2 Jugend nach den Menüs A384/A670, Ligamischung aus dem Strom #897; Teil 3 A101, A677,
    // A553) zusammen mit kader-regeln, transfer-pool und einzelpunkte ändern Spielrechnung und Zufallsverlauf; kein Originalsollwert,
    // nur interner Abdruck. Rückschaltprobe: src/ von f7f0410 + dieser Test → rot (alte Werte), src/ von 3ca753a + dieser Test → rot.
    // Spur aufstellung (Runde 25, K07/S07, R21-D2 = A, R15-E2 = C): neu – Manager.AutoLineupEnabled (A936) und Player.LastLine (A939) stehen
    // im Abdruck; ein Verletzter spielt seine alte Reihe ein (+0x02 aus +0x15, Datei 0x548A8–0x548E7), das ändert bei Level 4/5 die Technik
    // im Spiel (Datei 0x09A65–0x09A8A) und damit den Verlauf. Kein Originalsollwert, nur interner Abdruck. Rückschaltprobe: src/ von
    // 4433148 + dieser Test → rot (alte Werte).
    // Spur saison-geld Teil 1 (Runde 25, T03, R21-D2 = A, R15-E2 = C): neu – Markt-Takt random(0, 3) je Markt-Platz (A829, Datei
    // 0x07215), Oberliga-Zug am 29. April (A661, Datei 0x56275), große Wanderung vor der Mischung (A843/A935, Datei 0x56448); anderer
    // Zufallsverlauf ab dem ersten Takttag. Kein Originalsollwert, nur interner Abdruck. Rückschaltprobe: src/ von 0c1811f → alte Werte.
    // Spur saison-geld Teil 2 (Runde 25, F06/F08, R21-D2 = A, R15-E2 = C): neu – Baufirmen 11 Würfe je Manager und Tag (A512, Datei
    // 0x3ED19–0x3ED48), Sommerpause je Manager verschränkt (A526, Datei 0x564D2–0x56593), Banden je Feld (A888, 0x3E657); anderer
    // Zufallsverlauf ab dem ersten Tagesabschluss. Kein Originalsollwert, nur interner Abdruck. Rückschaltprobe: src/ von eaf8621 → alte Werte.
    // Spur saison-geld Teil 3 (Runde 25, K11, R21-D2 = A, R15-E2 = C): neu – Rollenwert Pool +0x18 als Feld (Player.RoleValue, Datei
    // 0x5B3BB–0x5B49D), Torwürfe der Poolspieler mit dem gewürfelten Wert (Datei 0x5077–0x52CB); zugleich Rebase auf main 90d8394
    // (aufstellung). Kein Originalsollwert, nur interner Abdruck. Rückschaltprobe: src/ von 395a8f8 (Teil 2 auf main) → andere Werte.
    // Spur tagesabschluss Teil 2 (Runde 26, R26-E1 = B, R21-D2 = A, R15-E2 = C): neu – die wöchentlichen Stadionschäden 0x3CFA0
    // (Datei 0x3D330) würfeln je Manager und Bautag random(0, 2·d + 8) (Datei 0x3CFC5) und bei 0 je Projekt weiter; anderer
    // Zufallsverlauf ab dem ersten Bautag, Stufen und Plätze können sinken. Kein Originalsollwert, nur interner Abdruck.
    // Rückschaltprobe: src/ von 36323e2 → alte Werte.
    // Spur live-verschraenkt Teil 2 (Runde 26, S01, R21-D2 = A, R15-E2 = C): neu – der Ligaspieltag rechnet je Minute alle
    // Paarungen aus dem gemeinsamen Zufall (0x37A62, Datei 0x37DB7–0x380CD; docs/analyse/live-spieltag.md) statt Paarung für
    // Paarung; anderer Zufallsverlauf ab dem ersten Ligaspieltag. Kein Originalsollwert, nur interner Abdruck.
    // Rückschaltprobe: src/ von b322f69 + dieser Test → rot (alte Werte).
    // Spur live-verschraenkt Teil 2b (Runde 26, S01, R21-D2 = A, R15-E2 = C): neu – Pokal-, Play-off-, Aufstiegsrunden-, Europapokal-
    // und WM-Termine rechnen je Minute alle Paarungen des Termins mit Minutenweg (0x37A62 Datei 0x380D0–0x3853E,
    // MatchEngine.PlayDate); anderer Zufallsverlauf ab dem ersten Pokaltermin. Kein Originalsollwert, nur interner Abdruck.
    // Rückschaltprobe: src/ von f8bb0ad + dieser Test → rot (alte Werte).
    // Fixlauf live-verschraenkt, Rebase auf main 9d9ae39 (Runde 26, R21-D2 = A, R15-E2 = C): neu – verschränkte Liga- und
    // Pokaltermine (0x37A62, #1032) und Stadionschäden je Manager (0x3CFA0, Datei 0x3D330, #1034) zusammen ergeben einen anderen
    // Zufallsverlauf als jede Änderung allein. Kein Originalsollwert, nur interner Abdruck. Rückschaltprobe: src/ von 9d9ae39
    // (main) bzw. 5d491e5 (alter Head) → deren Werte, hier rot.
    // Aufräumen #936 (Konzept K3/K17, R15-E2 = C): nur der Abdruck – die berechneten Eigenschaften Club.MatchStrength und
    // Player.RoleName (toter Ergebnisweg bzw. ohne Verweis) sind entfallen und stehen nicht mehr im Abdruck. Spielverlauf gleich:
    // main f9c4846 mit beiden Namen in Excluded liefert genau diese Werte.
    // Spur re-d-reste Fortsetzung 1 (Runde 28, A945/#1102, R28-E2 = A, R15-E2 = C): neu – die Neuanlage bei Alter > random(37, 42)
    // würfelt im Zug jedes Managers (Datei 0x2769E–0x279EA in der Managerschleife 0x279ED–0x279FA) und auch für die Plätze nach
    // Vertragsende verlorener Spieler (kein Kaderplatz, Datei 0x2770C–0x27717); anderer Zufallsverlauf ab dem ersten Saisonwechsel.
    // Kein Originalsollwert, nur interner Abdruck. Rückschaltprobe: src/ von 73facb0 (main) + dieser Test → rot (alte Werte).
    // Spur saisonende Teil 2 (Runde 29, #1134, R21-D2 = A, R15-E2 = C): neu – ohne Oberfläche fällt „Abbruch“ beim Vertragsablauf erst
    // nach der Poolschleife (0x26F20: Poolplätze Datei 0x2769E–0x279EA vor den Verhandlungen ab Datei 0x27B64), Leave würfelt
    // später; anderer Zufallsverlauf ab dem ersten Saisonwechsel mit ablaufendem Vertrag. Kein Originalsollwert, nur interner
    // Abdruck. Rückschaltprobe: src/ von 59a454c + dieser Test → rot (alte Werte); #1146 (Angebot mit Betrag 0) ändert sie nicht.
    // Spur saisonende Teil 3 (Runde 29, #1100 E1 = C, R21-D2 = A, R15-E2 = C): neu – die Poolspieler der Computervereine bekommen nach
    // dem Spieltag ihre Werte (0x5028/0x4DB6: Gegentore, Spiele, Tore, Vorlagen; zusätzliche Würfe aus dem gemeinsamen Strom vor dem
    // Kader des Remakes); anderer Zufallsverlauf ab dem ersten Spieltag. Kein Originalsollwert, nur interner Abdruck.
    // Rückschaltprobe: src/ von 44d83de + dieser Test → rot (alte Werte).
    // Spur a1050-kaderlauf (Runde 29, R29-E4 = B, R21-D2 = A, R15-E2 = C): neu – die Poolschleife des Saisonendes würfelt
    // random(37, 42) auch für jeden Kaderplatz des Managers am Zug (Datei 0x27897), Laufbahnende bei Vertragsende und Sportinvalide
    // gehen dort mit Neuanlage des Platzes (Datei 0x278AB–0x279D6); anderer Zufallsverlauf ab dem ersten Saisonwechsel. Kein
    // Originalsollwert, nur interner Abdruck. Rückschaltprobe: src/ von 1cba2f7 + dieser Test → rot (alte Werte).
    [InlineData(false, "02ADFDA4BE36F0CA")]
    [InlineData(true, "945F9F50EECC5A61")]
    public void FourSeasonChanges_OriginalDatabase_FingerprintUnchanged(bool active, string expected)
    {
        var setup = new GameSetup();
        setup.Managers.Add(new ManagerSetup { Name = "Probe", ClubIndex = 42, StartLeague = League.Oberliga });
        var game = NewGame.Create(ClubDatabase.Load(TestGameData.Load()), setup, seed: 3);
        Assert.Equal(expected, Run(game, active));
    }

    /// <summary>Spielt <see cref="SeasonChanges"/> Saisonwechsel über <see cref="GameState.Continue"/> und bildet den Abdruck.</summary>
    internal static string Run(GameState game, bool active, Action<GameState>? afterStep = null, int changes = SeasonChanges,
        Action<GameState>? beforeChange = null)
    {
        for (var change = 0; change < changes; change++)
        {
            for (var guard = 0; game.Phase is SeasonPhase.Running or SeasonPhase.ClubSeasonOver; guard++)
            {
                Assert.True(guard < 1000, "Saisonende nicht erreicht");
                foreach (var manager in game.Managers)
                    manager.Money = Math.Max(manager.Money, 10_000_000); // keine Entlassung
                if (active)
                    ExtendOffers(game);
                game.Continue();
                afterStep?.Invoke(game);
            }
            Assert.Equal(SeasonPhase.SeasonOver, game.Phase);
            beforeChange?.Invoke(game);
            game.StartNextSeason();
            if (active)
                SignFreeAgents(game);
            afterStep?.Invoke(game);
        }
        return Fingerprint(game);
    }

    private static Club OwnClub(GameState game) => game.Clubs[game.Managers[0].ClubIndex];

    private static void ExtendOffers(GameState game)
    {
        foreach (var p in OwnClub(game).Players.Where(p => p.Notice == ContractNotice.Offered && p.ContractYears == 1).ToArray())
            Contracts.Negotiate(game, game.Managers[0], p, p.NoticeYears, Contracts.Demand(p) + 100, false, demandFilled: true);
    }

    private static void SignFreeAgents(GameState game)
    {
        var manager = game.Managers[0];
        while (OwnClub(game).Players.Count < 20
               && game.TransferMarket.Listings.FirstOrDefault(l => l.IsFreeAgent) is { } listing)
        {
            if (game.TransferMarket.Buy(game, manager, listing, 0, loan: false) != TransferResult.Accepted)
                break;
        }
    }

    /// <summary>
    /// Abdruck über Manager, Vereine, Kader, Pool, Laufbahnende und den Stand aller vier Zufallsquellen
    /// (je ein weiterer Wert, danach ist der Spielstand verbraucht).
    /// </summary>
    internal static string Fingerprint(GameState game)
    {
        var sb = Dump(game);
        sb.Append(game.Random.Next()).Append('|')
          .Append(game.ComputerSquadRandom.Next());
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(sb.ToString())))[..16];
    }

    /// <summary>Abdruck ohne Zufallsverbrauch (Spur „speichern“, Teil „format“): Zustand plus Zufallsabbild.</summary>
    internal static (string State, RngSnapshot Random) Snapshot(GameState game) =>
        (Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(Dump(game).ToString())))[..16], game.CaptureRng());

    private static StringBuilder Dump(GameState game)
    {
        var sb = new StringBuilder();
        sb.Append(game.Season).Append('|').Append(game.Phase).Append('|').Append(game.CurrentDay).Append('\n');
        foreach (var manager in game.Managers)
            Dump(sb, manager);
        foreach (var club in game.Clubs)
        {
            Dump(sb, club);
            foreach (var p in club.Players)
                Dump(sb, p);
        }
        sb.Append("pool\n");
        foreach (var p in game.TransferMarket.FreeAgents)
            Dump(sb, p);
        sb.Append("retired\n");
        foreach (var p in game.RetiredPlayers)
            Dump(sb, p);
        return sb;
    }

    /// <summary>
    /// Nicht im Abdruck: <c>Player.Id</c> (Teil „ids“) gehört nur zum Spielstandformat und verändert den Spielverlauf
    /// nicht; so bleiben die auf <c>5f8e02a</c> ermittelten Abdrücke vergleichbar. Ebenso <c>Club.DressedCount</c>
    /// (Spur taktik-verein): abgeleitete Anzeige „Eingesetzt: n“, wirkt nicht auf den Spielverlauf – mit dieser Ausnahme
    /// stimmen alle sechs Abdrücke unverändert. Ebenso <c>Club.LeaguePenaltyMinutes</c> (Spur statistiken): Zähler für die
    /// Fair-Play-Prämie) steht im Kontostand. Ebenso <c>Player.InsurancePremium</c> und <c>Player.InsuranceLocked</c> (Spur
    /// transfer-vertraege-komplett, Teil 2): „versichert“ steht weiter als <c>Insured</c> im Abdruck, die Prämie wirkt über den
    /// Kontostand. Ebenso <c>Player.PurchasePrice</c>, <c>Player.InjuryKind</c> und <c>Player.InjuryName</c> (Spur kader-transfer,
    /// Teil 2): reine Anzeigefelder des Spielerdaten-Fensters und der Hinweiszeile, ohne Wirkung auf den Spielverlauf – mit
    /// dieser Ausnahme stimmen alle Abdrücke unverändert. Ebenso <c>Manager.HasNewMessage</c> (Spur ui-meldungen, Teil 4): Kennzeichen
    /// der Nachrichtenleiste im Hauptmenü, ohne Wirkung auf den Spielverlauf – mit dieser Ausnahme stimmen alle Abdrücke unverändert
    /// (auch der Gehaltsfaktor je Managerzug verschiebt sie nicht).
    /// </summary>
    // Spur zusehen (Runde 21): Club.WatchMode/WatchedLive (Markierung zum Zusehen, neu im Zustand) stehen nicht im Abdruck, damit
    // die Abdrücke vergleichbar bleiben; die Spielwirkung (Reihen der Live-Anzeige) prüft ZusehenWatchTests.
    // Runde 22, Spur einzelpunkte: Manager.OneSeasonFlag (A847, Managerbyte 0x9744, nur Bestenliste) steht nicht im Abdruck.
    private static readonly HashSet<string> Excluded =
        ["Id", "DressedCount", "LeaguePenaltyMinutes", "InsurancePremium", "InsuranceLocked", "PurchasePrice", "InjuryKind",
         "InjuryName", "HasNewMessage", "WatchMode", "WatchedLive", "OneSeasonFlag"];

    /// <summary>
    /// Umbenannte Felder stehen unter ihrem alten Namen im Abdruck, damit die Abdrücke vergleichbar bleiben:
    /// <c>Player.NegotiationLock</c> (Spur transfer-original-vertrag, Sperre in Tagen) ersetzt <c>RejectedOfferDay</c>
    /// (Spieltag der letzten Ablehnung, sonst leer); 0 erscheint wie früher <c>null</c> als leerer Wert.
    /// </summary>
    private static readonly Dictionary<string, (string Name, Func<object?, object?> Value)> Renamed = new()
    {
        ["NegotiationLock"] = ("RejectedOfferDay", v => v is 0 ? null : v),
    };

    private static void Dump(StringBuilder sb, object value)
    {
        foreach (var property in value.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance)
                     .Where(p => p.GetIndexParameters().Length == 0 && IsSimple(p.PropertyType) && !Excluded.Contains(p.Name))
                     .OrderBy(p => Renamed.TryGetValue(p.Name, out var r) ? r.Name : p.Name, StringComparer.Ordinal))
        {
            var (name, map) = Renamed.TryGetValue(property.Name, out var renamed) ? renamed : (property.Name, v => v);
            sb.Append(name).Append('=').Append(map(property.GetValue(value))).Append(';');
        }
        sb.Append('\n');
    }

    private static bool IsSimple(Type type)
    {
        type = Nullable.GetUnderlyingType(type) ?? type;
        return type.IsPrimitive || type.IsEnum || type == typeof(string) || type == typeof(decimal);
    }
}
