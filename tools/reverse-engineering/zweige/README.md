# Zweigabdeckung von em.exe

`zweige.py` zählt alle bedingten Sprünge und Sprungtabellen des Spielcodes und führt die Zuordnung zum Remake in
`docs/analyse/zweigabdeckung.csv`. Ergebnis und Funde: [docs/analyse/zweigabdeckung.md](../../../docs/analyse/zweigabdeckung.md).
Braucht Python 3 und `ndisasm`; baut auf `../funktionskarte.py` auf und schreibt dort nichts.

```bash
Z="python3 tools/reverse-engineering/zweige/zweige.py gamedata/em.exe"
$Z zaehlen                  # Zweige je Bereich
$Z pruefen                  # Soll und Ist je Thema; Rückgabe 1 bei fehlender Stelle, fehlendem Grund, veralteter CSV
$Z liste --write            # erzeugte Spalten der CSV erneuern, Zuordnungen bleiben (Schlüssel: Adresse)
$Z zuordnen <datei.tsv>     # Adresse, Zuordnung, Stelle, Grund (Tab-getrennt) in die CSV übernehmen; ändert nur diese Zeilen
$Z lesen 0xA484             # verkürztes Listing einer Funktion; nur für den Bildschirm, nie einchecken
```

| Spalte der CSV | Inhalt |
|---|---|
| `adresse`, `funktion`, `bereich`, `thema`, `art` | erzeugt; Themen in `themen.tsv`, `art` = Bedingung, Schleife, Tabellengrenze, Tabelle |
| `fundstelle`, `abstand` | erzeugt; Datei in `src/` mit der nächsten genannten Adresse derselben Funktion und Abstand in Byte |
| `zuordnung` | `umgesetzt`, `ohne Wirkung`, `bewusst anders`, `fehlt`, leer = offen |
| `stelle` | `Datei.cs:Member`, mehrere mit `;`; `pruefen` meldet Namen, die es nicht mehr gibt |
| `grund` | Pflicht außer bei `umgesetzt` |

Gezählt wird nur Code, der ab einem Funktionsanfang erreichbar ist; Sprungtabellen und Füllbytes, die eine lineare Disassemblierung als
Befehle liest, fallen heraus. Jeder Zweig `fehlt` muss mit seiner Adresse im Bericht
`zweigabdeckung.md` oder in einem Bericht `zweigabdeckung-36-*.md` stehen, sonst scheitert `pruefen`. `zuordnen` ändert nur `zuordnung`, `stelle` und
`grund` der genannten Zeilen und prüft nur diese; die erzeugten Spalten erneuert allein `liste --write`.
