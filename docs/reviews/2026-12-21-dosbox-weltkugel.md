# Review PR #1374 – `dosbox-weltkugel` (Runde 33, #1360, R33-E3 = D)

Erstreview, Claude Code (Opus 5.5), frische Sitzung ohne Implementierungskontext, geplanter Lauf 21.12.2026.
Base `ba4b999b436d735637248667e5c26a59190a4d1a`, Head `a80cb36e2064f529b22f24e5d6028189ec307288` (Checkout:
`git rev-parse HEAD` = Head, `git status --porcelain` leer; Merge mit aktuellem `main` `f07b579` konfliktfrei).
Referenz-Repo erreichbar (`git ls-remote … HEAD` = `85f0356`, Merge von kaaasi/eishockey-manager-referenz#63). Die
PowerShell- und DOSBox-Teile (`tools/dosbox/**`) sind in der Cloud **nicht ausführbar: nur Codelesen**. Nachgerechnet sind die
abgelegten Stände, `felder.txt`, `mitschnitt.tsv.gz` und die Disassembly von `em.exe`.

## 1. Merge-Empfehlung

**Ja** für Head `a80cb36`. Der Beleg ist schlüssig und an Ständen, Mitschnitt und Code nachgerechnet:

- WM-Kader Satz 5 hat in TAG00–TAG06 29 belegte Plätze, ab TAG07 0. AUTO08 (Gegenprobe) hat wieder 29.
- Der Kontostand Satz 5 in der Datei ist TAG06 15.000.000, TAG07 17.700.000, TAG08 19.200.000, TAG09 20.700.000 und
  TAG10 22.200.000 Drittel. Nach dem Laden zeigt `felder.txt` 19.200.000 (TAG07) bzw. 20.700.000 (TAG08). Also bucht das
  Laden +1.500.000 Drittel (= 500.000 DM). „Tag weiter“ bucht nichts (`tag1`/`tag2` gleich `geladen`).
- Kein Stillstand: Bei leerem WM-Kader prüft der Klick aufs Vereinslogo den Kader und springt mit einer Kurzmeldung in die
  Menüschleife zurück. Mit Kader „auto“ geht der Tag weiter: Index 0xD9 → 0xDB, Konto unverändert.
- Die SHA-256 der drei gesicherten Läufe stimmen mit TAG08, TAG08 und TAG09 überein.

`tools/dosbox/**` ergänzt nur einen Schritt und neue Abläufe. Bestehende Abläufe bleiben unberührt. Es gibt keine
Originaldaten im Code-Repo. Die drei Befunde sind P3 und blockieren nicht.

Bestätigt offen (wie erwartet):
- Die Entscheidung des Nutzers zu #1360 steht aus (Varianten neu).
- Die PowerShell- und DOSBox-Läufe sind hier nicht wiederholt. Die Zahlen stammen aus den abgelegten Ergebnissen (siehe Teil 3).

## 2. Befunde

**P3-1 – Die Kurzmeldung ist nicht beobachtet, nur aus dem Code abgeleitet.**
Der Bericht ([dosbox-verlauf.md:30](../../blob/a80cb36e2064f529b22f24e5d6028189ec307288/docs/analyse/dosbox-verlauf.md#L30))
nennt die Kurzmeldung (≈ 1,4 s) als Ablauf. Im Lauf `weltkugel-felder` liegt das erste Bild aber 1,9 s nach dem Klick
(`protokoll.txt`: Klick 27,2 s, `tagesablauf_01 (Hauptmenue)` 30,9 s; zweiter Klick 42,4 s → 46,0 s). Ein Foto der Meldung
ist nicht abgelegt. Auch ein verlorener Klick ließe alle Felder unverändert, und `weiter` wiederholt ihn aus genau diesem
Grund. Ein verlorener Klick ist hier unwahrscheinlich: vier Klicks in drei Läufen blieben ohne Wirkung, derselbe Klick
`294 53` wirkt in `weltkugel-auto`. Die Code-Kette selbst ist eindeutig (P3-2 unten bestätigt).
Vorschlag: In der Umsetzungsspur nach dem Klick `pause 300` und `foto` einfügen, oder den Bericht auf „laut Code (0x454B4 ff.)“
ändern.

**P3-2 – Fundstellen sind richtig, aber nicht alle sind in der Kette beim Laden.** (Nur Hinweis, kein Fehler.)
Nachgeprüft mit `ndisasm -b16 -e <adr> -o <adr> em.exe`:
- **0x454B4–0x454F2:** Es gilt Maus-x im Bereich 0x113…0x138 und y im Bereich 0x22…0x47 (Klick 294/53 trifft).
  Dann `cmp byte [0xa70e],5`, `call 0x120:0x66(5, 0)` und `cmp al,0x0a` / `jnc`. Darauf folgt
  `call 0x38:0x8c8` mit den Zeigern `[0x1241…0x1247]` und `jmp 0x535b`.
  - Stub 0x120 → Segment 0x14CF, Eintrag 14 → Versatz 0xD27, Overlay-Basis 0x255C0 + 0x25B30 → Datei **0x4BE17**.
    Die Funktion zählt 0x1D = 29 Plätze ab 0x5DC3 + 0x618 · Satz, Schritt 0x34, Byte +0xF ≠ 0 (bei Satz 4 nur 12).
  - 0x38:0x8C8 → Segment 0x99F → Datei **0xC0B8**.
  - Die Zeiger lösen auf DGROUP 0x403B „Wollen Sie die WM wirklich“ und 0x4056 „mit SO wenigen Spielern bestreiten ?“ auf.
- **Ladeweg:** `0x43B09 call 0x130:0x98` mit Argument `[bp-3]`. Stub 0x130 → Segment 0x14E1, Eintrag → Datei **0x54C9F**
  (Tageslauf). Argument ≠ 0 springt direkt nach 0x54CEE.
  - Modus 1: Tagesbyte `[0x828 + 0xD9]` = 0x10 (`felder`: 0x900 = `FF 10 …`), daher kein `inc [0xa969]`.
  - 0x54D19 setzt `[0xd0ba] = 1`, dann `jmp 0x53ff`.
  - Bei 0x554A6 steht `add [0xa055], [0x29c]` mit `adc`. 0x554BA löscht `[0xd0ba + Manager]`.
  - 0x554CF prüft `[0x9eda]` = 0xFD; bei 0x3E folgt `jmp 0x5570`. Dort steht `[0xa70d] = [0xa70e] = 5` (0x55581/0x55584).
  - 0x56672 `jmp 0x4cee` bestätigt.
  - Die Reihenfolge in `mitschnitt-tag08` (Zeilen 630–636, alle `schreibt_ohne_halt`) passt dazu:
    `A70E 00>05`, `A969 00>D9`, `A70E 05>00` und `D0BA 00>01`, dann `A70E 00>01`, `D0BA 01>00` und `A055 A0>00`, dann
    `A70E 01>05`. Nach Zeile 637 (Hauptmenü-Zug, 47,9 s Mitschnittzeit) folgt der nächste Eintrag erst bei 97,8 s
    (Zeile 638, `random` des Sicherns). Der Klick auf „Tag weiter“ liegt dazwischen und löst keinen Schreibzugriff aus.
  - Die Zeilen 642–649 (`D0BA 00>AA>00` usw.) stammen vom Sichern. Sie verschlüsseln den Puffer und stellen ihn zurück
    (`spielstand-original.md`, 0x5A894). Der Bericht sagt dazu nichts. Eine Zeile Hinweis würde Fehldeutungen vermeiden.
  - Die Speicher-Haltepunkte (`weltkugel-schreiber.txt`) beobachten nur das **niedrigste Byte** von A055. Das reicht hier:
    17.700.000 = 0x010E14A0 → 19.200.000 = 0x0124F800, also Byte A0 → 00. Bei anderen Beträgen könnte ein Etat-Schritt
    ohne Änderung des niedrigsten Bytes unbemerkt bleiben. Für spätere Läufe Doppelwort oder +2 mitbeobachten.

**P3-3 – `felder` prüft Adressen nicht vorab.**
[ablauf.ps1:52](../../blob/a80cb36e2064f529b22f24e5d6028189ec307288/tools/dosbox/ablauf.ps1#L52)
verlangt nur mindestens zwei Angaben.
- Ein Tippfehler in der Hex-Adresse (z. B. `A9G9`) fällt erst bei der Ausführung in `[Convert]::ToInt32` auf, also nach dem
  Laden (1–2 min Lauf verloren). Der Kommentar in Zeile 54 will das gerade vermeiden.
- Doppelte Adressen oder 0x2C4/0x5984 in der Liste überschreiben still den Schlüssel im `[ordered]`-Objekt.
- Nur Codelesen, nicht ausgeführt (kein PowerShell/DOSBox in der Cloud). Klein, nicht blockierend.

## 3. Ausgeführte Prüfungen

| Prüfung | Befehl | Ergebnis |
|---|---|---|
| Zugriff Referenz | `git ls-remote https://github.com/kaaasi/eishockey-manager-referenz HEAD` | `85f03567…` |
| WM-Kader Satz 5 | Python: HOK ab 0xBA entschlüsseln (`(c−k)^k`, `k += 0xD7`), Block `5DC3` bei 0x06A27, Satz 5, 29 × 0x34, Byte +0xF | TAG00–06: 29; TAG07–10: 0; AUTO08: 29 |
| Konto Satz 5 (Datei) | dasselbe, Block `965B` bei 0x00E87 + 5 · 0x1AF + 0x18F | 15.000.000 / 17.700.000 / 19.200.000 / 20.700.000 / 22.200.000; AUTO08 19.200.000 |
| Konto nach Laden | `felder.txt` (`felder`, `mitschnitt-tag08`, `-tag09`, `auto`), A055 | `00 F8 24 01` = 19.200.000; `60 DB 3B 01` = 20.700.000; nach „Tag weiter“ unverändert |
| Wiederholbarkeit | `sha256sum TAG0[7-9].HOK`, `*/tag.HOK.sha256` | felder, m-tag08 = TAG08 `862d4d37…`; m-tag09 = TAG09 `5f040580…` |
| Disassembly | `ndisasm -b16` an 0x45488, 0x4BE17, 0x43AF8, 0x54C9F, 0x54CEE, 0x553FF, 0x55488, 0x5556A, 0x5665A; Stub-Tabellen 0x163C0 + 0x120/0x130/0x38 | wie P3-2 |
| Mitschnitt | `zcat mitschnitt-tag08/mitschnitt.tsv.gz` (683 Zeilen), Spalte `funktion` | siehe P3-2; `zustand` rand/lrandom gleich (`0x1C85A748`, 3204375) |
| Mergebarkeit | `git merge-tree --write-tree origin/main a80cb36` | konfliktfrei |
| Originaldaten im Diff | `git diff --stat ba4b999 a80cb36` | nur `docs/**`, `tools/dosbox/**` (Text); keine Binär-, Bild- oder HOK-Dateien |
| Prüfung | `tools/pruefen.sh --schnell` (SDK 10.0.402, Originaldaten verlinkt) | 4949 bestanden, 0 fehlgeschlagen, 0 übersprungen; Commit `a80cb36`, „Ergebnis: bestanden“ |

`--schnell` statt drei Läufe: Der Kurzaufruf nennt `--schnell`, und der PR ändert weder `src/**` noch `tests/**` noch die
Test-Infrastruktur.

**Die übersprungene Prüfung im PR ist geklärt:** `SaveLoadScreenTests.WriteAtomic_MissingWritePermissionForDirectory_ThrowsIOException`
ist `[LinuxSysfsFact]` und läuft nur unter Linux. Der PR wurde unter Windows (JK-NUC6CAY) geprüft. Hier unter Linux läuft er mit (4949 = 4948 + 1, 0 übersprungen).

**Akzeptierte `[APPROX]`:** keine (der PR fügt keinen Code mit Marken hinzu).

**Annahmen (nicht geprüft):**
- Die Läufe selbst (Klickfolge, `felder`-Ausgabe) sind nicht wiederholt. Die Ergebnisse sind aus den abgelegten Dateien übernommen.
- Wo der Saisonwechsel den WM-Kader leert, ist auch hier nicht gesucht (im Bericht als offen geführt).
- Der Weg mit „auto“ (0x555B7 → 0x55670 → 0x55724) ist im PR als „nur Code“ gekennzeichnet und hier nicht nachgeprüft.
