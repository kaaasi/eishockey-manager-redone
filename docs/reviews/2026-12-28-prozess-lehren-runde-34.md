# Review PR #1488 – Prozess: Lehren aus Runde 34

Reviewer: Claude Sonnet 5.6 (frische Sitzung) · Base `26d5174670a48fb5875c9cded2002e7ce2d4300b` · Head `b294e18f20179c21895c744b97297ba2c7afa9f3` · nur Codelesen (reine Doku).

## 1. Merge-Empfehlung: **nein**

Alle acht Regeln stehen im Diff, keine toten Verweise. Vier P2: Die neue Kette widerspricht bestehenden Regeln, und zwei Regeln erreichen ihren Adressaten nicht.

## 2. Befunde

**P2-1 – P3 und Fixlauf nach „Ja“ widersprechen sich.** [anhang.md:131](https://github.com/kaaasi/eishockey-manager-redone/blob/b294e18f20179c21895c744b97297ba2c7afa9f3/docs/prozess/anhang.md#L131): Der Fixlauf „behebt auch P3 eines Ja“. [zusammenarbeit.md:75](https://github.com/kaaasi/eishockey-manager-redone/blob/b294e18f20179c21895c744b97297ba2c7afa9f3/docs/prozess/zusammenarbeit.md#L75): „P3 bekommt keinen eigenen Lauf“; nur ein ohnehin laufender Fixlauf „darf“ P3 mitnehmen. Folge: eigener Lauf nur für P3, neuer Head nach `review-ja`. Zudem darf die Leitstelle laut anhang F „Geprüftes mergen“, während der Fixlauf noch am PR arbeitet. Vorschlag: §5 Punkt 5 um die Ausnahme „Abwesenheit“ ergänzen (oder den Satz streichen) und festlegen, ob der Merge auf den Fixlauf wartet.

**P2-2 – Zwei Warteregeln.** [anhang.md:128-129](https://github.com/kaaasi/eishockey-manager-redone/blob/b294e18f20179c21895c744b97297ba2c7afa9f3/docs/prozess/anhang.md#L128): Abfrage alle 10 Minuten, 6 bis 8 Stunden. [anhang.md:101-102](https://github.com/kaaasi/eishockey-manager-redone/blob/b294e18f20179c21895c744b97297ba2c7afa9f3/docs/prozess/anhang.md#L101): „eine Warteschleife“ mit Intervall 60 s, Obergrenze rund zwei Stunden. Kein Geltungsbereich genannt. Ebenso „`send_later` stand nicht verlässlich bereit“ (L102) gegen „funktionieren auch ohne den Nutzer“ (L127). Vorschlag: alte Regel auf die Leitstellen-Sitzung begrenzen oder angleichen.

**P2-3 – Vorab-Kette passt nicht zu den Kurzaufrufen.** Die Regel sagt: Head steht nicht im Prompt. Die Vorlagen verlangen ihn: [review-anfrage.md:6](https://github.com/kaaasi/eishockey-manager-redone/blob/b294e18f20179c21895c744b97297ba2c7afa9f3/docs/vorlagen/review-anfrage.md#L6) (`Head: <sha>`), [spur-start.md:46-47](https://github.com/kaaasi/eishockey-manager-redone/blob/b294e18f20179c21895c744b97297ba2c7afa9f3/docs/vorlagen/spur-start.md#L46) (`<IDs>`, `<review-datei>`, `Head vorher <sha>`), Nachprüfung `<alt>..<neu>`. Beim Anlegen der Kette sind auch PR-Nummer, IDs und Review-Datei unbekannt; woher der Lauf sie nimmt, steht nirgends. Das Erstreview schreibt keine Übergabe (review-anfrage Schritt 6), der Fixlauf kann Datei und Head also nicht „aus der Übergabe“ nehmen. Außerdem legt laut [anhang.md:95](https://github.com/kaaasi/eishockey-manager-redone/blob/b294e18f20179c21895c744b97297ba2c7afa9f3/docs/prozess/anhang.md#L95), zusammenarbeit §5 Punkt 8 und leitstelle-start Schritt 7 die Leitstelle die Nachprüfung erst **nach** dem Fixlauf an: Doppellauf möglich. Vorschlag: Kurzaufruf-Variante „vorab angelegt“ (PR über Branch `paket/<spur>`, Head/IDs aus Review-Datei bzw. Übergabe) und „ist sie vorab angelegt, keine zweite“.

**P2-4 – Regeln 2 und 5 stehen nicht im Lesepfad der Spur.** [spur-start.md:60](https://github.com/kaaasi/eishockey-manager-redone/blob/b294e18f20179c21895c744b97297ba2c7afa9f3/docs/vorlagen/spur-start.md#L60): Die Spur liest `AGENTS.md`, zusammenarbeit **§2–4** und ihren Abschnitt. Regel 2 („vergleicht die Spur zuerst den ganzen Bereich … dann entscheidet der Nutzer“) steht nur in [leitstelle-start.md:44](https://github.com/kaaasi/eishockey-manager-redone/blob/b294e18f20179c21895c744b97297ba2c7afa9f3/docs/vorlagen/leitstelle-start.md#L44). Regel 5 („Wer es sieht (Spur, …)“) steht in [zusammenarbeit.md:106](https://github.com/kaaasi/eishockey-manager-redone/blob/b294e18f20179c21895c744b97297ba2c7afa9f3/docs/prozess/zusammenarbeit.md#L106), also §5. Bei Regel 2 fehlt zudem, wie ein unbeaufsichtigter Lauf nach der Liste endet (blockiert? `spur-wartet`?) und wie das zur Vorab-Kette passt (Erstreview eines reinen Vergleichs). Vorschlag: je ein Satz in spur-start „Ablauf für den Agenten“.

**P3-1** [zusammenarbeit.md:130](https://github.com/kaaasi/eishockey-manager-redone/blob/b294e18f20179c21895c744b97297ba2c7afa9f3/docs/prozess/zusammenarbeit.md#L130): „CI auf `main` abwarten“ nennt den Fall reine Doku nicht; `build.yml` hat auch beim Push `paths-ignore`, es startet kein Lauf. §6 Nr. 3 regelt „entfällt“ nur für den Head.

**P3-2** [zusammenarbeit.md:106-108](https://github.com/kaaasi/eishockey-manager-redone/blob/b294e18f20179c21895c744b97297ba2c7afa9f3/docs/prozess/zusammenarbeit.md#L106): Issue für unzuverlässigen Test ohne Vorgabe für das P-Label; „derselben Runde“ gegen „sofort nur P0/P1“ (leitstelle-start Schritt 5) nur durch Auslegung vereinbar.

## 3. Ausgeführte Prüfungen

- `git diff 26d51746 b294e18f`: 4 Dateien, nur `docs/**`; Checkout am Head, `git status --porcelain` leer.
- `grep -rniE "nacht vorbereiten|Vorablauf|vorab|Reserve" --include=*.md .` (ohne reviews/archiv): kein Verweis auf den alten Abschnitt; einziger Verweis „Vorab angelegt“ (spur-start → anhang F) stimmt.
- Regeln 1–8 der PR-Beschreibung: alle vorhanden (leitstelle-start Schritte 5 und 8, anhang F, zusammenarbeit §5 und §6).
- `CLAUDE.md` und `AGENTS.md` gegen die neuen Regeln gelesen: kein Widerspruch.
- Kein Build, keine Tests (Auftrag); akzeptierte `[APPROX]`: keine.
