# Erstreview PR #1483 – Spur `werbung-rest`: Trefferflächen, zweite Eistafel, Verfall der Optionen, „automatisch aufstellen“ im Spiel

Claude Code (Opus 5.6), frische Sitzung ohne Implementierungskontext, geplanter Lauf 27.12.2026.

- Base `9dafb114d355512e6f4c58595cfe9d0692e46438` (= `main`), Head `e7e895b714219f19b94cb0f32c8ab2d678de3f02` (= Head des PR und der Übergabe;
  Checkout: `git rev-parse HEAD` = Head, `git status --porcelain` leer).
- Referenz-Repo erreichbar (`git ls-remote … HEAD` = `4ffe890`). Mutationen und Proben nur in getrennten Arbeitskopien.

## 1. Merge-Empfehlung

**Ja** für Head `e7e895b`. Alle vier Teile folgen dem em.exe bzw. den Entscheidungen J1 = A, J2 = B, J3 = B, J4 = A. Der Verfall ist unabhängig nachgerechnet, kein Vertrag
zahlt doppelt oder nach dem Verfall, Hinweis und Rücksprung lassen den Spielstand bytegleich, und die Einstellung „automatisch aufstellen“ übersteht Eingriff, Abbruch und Laden.
Kein P0 bis P2, ein P3 (Testlücke).

## 2. Befunde

### WR-01 (P3) – Kein Test hält fest, dass im Zug des Bundestrainers im Modus „beide Wettbewerbe“ nichts verfällt

[`FinanceModule.OptionsLapsingThisTurn`](https://github.com/kaaasi/eishockey-manager-redone/blob/e7e895b714219f19b94cb0f32c8ab2d678de3f02/src/EishockeyManager.Core/Finanzen/FinanceSponsors.cs#L537) prüft `NationalCoachMenu` (nur Weltkugel **oder** Zug des
Bundestrainers im Modus 4). [`ZugDesBundestrainers_LaesstVertraegeStehen`](https://github.com/kaaasi/eishockey-manager-redone/blob/e7e895b714219f19b94cb0f32c8ab2d678de3f02/tests/EishockeyManager.Core.Tests/Finance/OptionsverfallTests.cs#L119)
deckt nur „nur Weltkugel“ ab.

- **Beleg:** Mutation `NationalCoachMenu` → `WorldOnly`, dann `dotnet test` für `Core.Tests` und `UI.Tests` mit Originaldaten: kein Test rot.
- **Der Code ist richtig:** Probe im Modus 4 (zwei Manager, Saat 1): Im Zug des Bundestrainers (Tag 216) bleibt ein abgelaufener Optionsvertrag des ernannten Managers stehen, wie bei
  0x459A5 (Zug 5 ≥ Zahl der Manager).
- **Wirkung heute: keine.** Ein Vertrag, der am 1. April abläuft, verfällt spätestens am 13. April (Tag 216); der nächste Ablauf ist der 1. Mai in der Sommerpause.
- **Vorschlag:** den Test bei Gelegenheit um den Modus 4 ergänzen. Kein eigener Lauf.

### Gegenbeispiele – alle behoben

| Fall | Ergebnis |
|---|---|
| #1482 (79 \| 161), (4 \| 162) | Trikot bzw. Fernseher; alle 76.800 Bildpunkte gleich der Regel aus 0x2B39C–0x2B3C1 |
| #1481 Tafel 2 | zeigt, nimmt und leert nur Reihe 4; Reihe 3 bleibt, beide Reihenfolgen geprüft |
| #1480 zwei Manager | jeder bekommt nur seine Verträge genannt; „Zurück“ (Knopf, Escape, Rechtsklick) lässt `SaveGame.Save` bytegleich |
| #1477 Platz leeren im Live-Spiel | keine Meldung, Einstellung bleibt, nach dem Spieltag neu aufgestellt; ohne die Einstellung bleibt die Lücke |

### Erwartet offen – bestätigt

- **Frage 1 (Nutzer), Hinweis bei jedem Klick:** wie beschrieben. Nach „Zurück“ und Verhandlung eines von zwei Verträgen nennt die nächste Frage nur noch den anderen.
- **Frage 2 (Nutzer), Menüs nach dem 13. April:** ohne Wirkung auf im Spiel ablaufende Verträge. In zwei Saisons mit sechs Laufzeiten und zwei Managern fiel kein Verfall auf einen Tag nach dem
  13. April (Grund unter WR-01).
- **Neuaufstellung 0x07C07 im Tageslauf:** Probe mit ausgelassener Neuaufstellung nach dem Spiel und im Tageslauf (wie im Original erst am nächsten Tag mit Ereignis), ein Eingriff je
  Managerspiel, bis Tag 200, Saaten 3, 4 und 11: 389 ausgelassene Aufrufe, der Spielstand ist in allen 197 Menüs bytegleich. Kein Befund.

## 3. Ausgeführte Prüfungen

`tools/pruefen.sh` (alle drei Läufe, SDK 10.0.402), Ergebnis: bestanden. CI `build` auf dem Head grün.

| Lauf | bestanden | fehlgeschlagen | übersprungen |
|---|---:|---:|---:|
| Mit Originaldaten (`EM_REQUIRE_GAMEDATA=1`) | 5644 | 0 | 0 |
| Ohne Originaldaten (`EM_SKIP_GAMEDATA=1`) | 3446 | 0 | 1021 |
| Pflichtlauf ohne Daten (scheitert wie gewollt) | 3447 | 2197 | 0 |

**em.exe, eigene Nachbildung** (Unicorn über die Bytes, nicht das Skript der Spur): 0x3EF52–0x3F02C und 0x459A2–0x45A4F im Wechsel für zwei Manager, elf Flächen, Option auch 0x80/0x8C,
200 × 6 Monate: gleich dem Modell. Kein Vertrag mit Restlaufzeit 0 behält nach dem Zugende einen Betrag, kein Aufruf dabei. Dazu gelesen: 0x4596A (Rücksprung
ohne Verfall), 0x54EB2 (Menü je Manager), 0x55204–0x552D3 (Tagesabschluss davor), 0x54F9C–0x55001, 0x54D8C, 0x552F9, 0x40ACF, 0x40DD5, 0x2B3FD, 0x2BA49, 0x2B711.

**Geld:** Zwillingslauf über zwei Saisonwechsel, jeder Vertrag mit eigenem Stellenwert, sodass die Summe der Sponsorenbuchungen die Zahl seiner Zahlungen nennt; Zufallsstand beider Läufe nach jedem Zug gleich.

| Laufzeit (Monate), Option 12 | 1 | 3 | 7 | 8 | 9 | 12 |
|---|---:|---:|---:|---:|---:|---:|
| nie verhandelt: Zahlungen | 1 | 3 | 7 | 11 | 11 | 11 |
| verhandelt: Zahlungen | 12 | 14 | 18 | 22 | 22 | 22 |

Das passt zum Original: April ohne Monatsabschluss, Ablauf ab 1. Mai zahlt bis zum ersten Menü der neuen Saison weiter. Die Mehrsaisonproben der Spur (je vier Saisonwechsel, passiv und
aktiv) sind in `tools/pruefen.sh` grün.

**Hinweis:** alle Tasten außer Escape, Texteingaben und Klicks im 9er-Raster neben den Knöpfen ohne Wirkung; F12 über der Frage öffnet und schließt den Bericht, die Frage bleibt, der Stand ist
bytegleich. Bilder mit einem, drei und elf Verträgen angesehen: alles im Fenster.

**Abbruch und alte Stände:**
- Ausnahme mitten im Spieltag nach Eingriffen bei beiden Managern: Stand bytegleich zu vorher, Vertrag und Einstellung wieder da; der zweite Versuch endet bytegleich mit einem Lauf ohne Abbruch.
- Stände aus Schema 76 (`922c220^`) und 77 (`9dafb11`) mit seit Monaten abgelaufenen Optionsverträgen beider Manager, Tag 101: laden, jeder verfällt am Ende seines Zugs, laufende
  Verträge und die Einstellung je Manager bleiben, 40 weitere Züge laufen.
- Import und Export FILE05, FILE18, FILE76: Angebotsblock `C313` je Manager bytegleich, Reihe 4 mit den Beträgen des Originals. Abgelaufene Optionsverträge (auch „Kündbar“) überstehen die Rundreise;
  bei FILE05 und FILE76 sind nach dem Verfall Betrag, Laufzeit und Option aller elf Flächen 0, bei FILE18 (Zug des Bundestrainers) bleiben die Verträge stehen.
- Sechs Eingriffe an aufeinanderfolgenden Spieltagen, Manager A mit und B ohne Automatik, vor jedem Zug gesichert und geladen: beide Einstellungen unverändert. Der Code des Nationalteams ist nicht
  geändert, seine Tests sind grün.

**Umbau-Nachweis** (`nachweis.py origin/main HEAD`, selbst ausgeführt): Schema 77 gleich; Verlauf FILE52 und FILE84 28 von 28 bytegleich, also Zahl und Folge der Zufallszüge unverändert; Bilder 468 gleich.
Unterschiede: neuer Ablauf `werbung-verfall` (3 Bilder) und `live-eingriff/02_taktik_im_spiel.png`, 73 Pixel in (76|49)–(107|53), „MANUELL“ statt „AUTOM.“. Beides ist gewollt.

**Mutationen:** 16 von 17 rot, die grüne ist WR-01. Rot wurden: Verfall entfernt, nach der Zugweitergabe, auch bei „nur Weltkugel“, bei allen Managern; Tafel 2 liest bzw. leert Reihe 3; Platz leeren,
Spielerklick und Klick auf einen Gesperrten im Spiel schalten ab; Taktik zeigt im Spiel die Einstellung; keine Frage; Escape = „Weiter“; Trikot kürzer bzw. ab x 3, Fernseher ab y 163.
- **Sollabdruck in `LiveSessionUmbauTests`:** Mit dem alten Abschalten im Eingriff kommt genau der alte Wert `D5F5C9B6C3D3C14C` heraus; das ist die einzige Ursache.
- **`ModulzugriffeTests`:** je ein neuer Aufruf (`Continue` → `LapseOptions`, `OptionsLapsingThisTurn` → `NationalCoachMenu`), beide nötig, kein neuer Schreibzugriff.

**Dateigrenzen und Regeln:** Außerhalb der Liste liegen `MatchEngine.Injuries.cs` (nur Kommentar), `OriginalDialog.cs` und `ScreenDriver.cs`; im PR begründet, Bilder unverändert. Sperre aus #1451:
`LapseOptions` ist `internal`, die Oberfläche liest nur `OptionsLapsingThisTurn` (neue Liste je Aufruf). `[ABWEICHUNG]` steht an der Angebotsreihe (`Sponsoring.OfferFrom`), am Hinweis
(`OptionLapseQuestion`) und an seinem Aufruf in `MainMenuScreen`.

**Akzeptierte `[APPROX]`:** keine neuen; das bisherige in `TacticsScreen` (Einstellung beim Verein im Spiel) entfällt zu Recht.

**Annahmen:** Live-Freundschaftsspiele des Bundestrainers gibt es im Remake weiter nicht (TL-01, #1476), deshalb gilt „im Spiel MANUELL“ ohne Ausnahme.
