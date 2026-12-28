# Review #1508 – Export: Nachrichtenlänge 110 Zeichen

Base `3e19c563850c48adff2538368fc2da15ae93412f` · Head `3624c0343889bc699425a3ae6ffea271d24bb8f6` · Reviewer: Claude (frische Sitzung, ohne Implementierungskontext)

## 1. Merge-Empfehlung: **ja**

Die Regel stimmt mit em.exe überein, beide Aufrufer bleiben in der Satzgrenze, der rote Test wird grün.

## 2. Befunde

Keine (P0–P3).

Geprüft:
- em.exe 0x4B5A5–0x4B5C4: Zähler als Dword 0x6E, Ziel `ds:0xD297 + 0x71·k` (Satz +3), Quelle `ss:bp-0x144`, Fernaufruf `0x38:0x40`.
  Ziel der Routine ist Datei 0xB830 (Segmenttabelle Eintrag 7). Sie kopiert byteweise genau `n` Byte, überlappungssicher,
  ohne Nullbyte und ohne Auffüllen. Bis 0x4B5EB folgt kein Schreiben eines Nullbytes in den Satz. 3 + 110 = 0x71.
- Aufrufer `WriteMessageSlots` (`MessageResidue.cs`) und `WriteMessages` (`OriginalExport.Finance.cs`): beide übergeben einen
  Span von genau 0x71 Byte. Bei vollem Satz entfällt das Nullbyte.
- Import: `MessageLines` liest ab +3 bis zum Nullbyte, sonst bis zum Satzende (`IndexOf < 0`), nie in den Folgesatz.

## 3. Ausgeführte Prüfungen

`EM_REQUIRE_GAMEDATA=1 dotnet test tests/EishockeyManager.Core.Tests -c Release`, SDK 10.0.402, Daten aus Referenz-Repo `95ecd367` (mit PR #69).

| Lauf | bestanden | fehlgeschlagen | übersprungen |
|---|---:|---:|---:|
| Head, `HokNachrichtenDatumTests` + `OriginalMessageRecordTests` | 20 | 0 | 0 |
| Dieselben, `MessageResidue.cs` von der Base (nur `private` → `internal`) | 17 | 3 | 0 |
| Head, ganzes Projekt `EishockeyManager.Core.Tests` | 3980 | 0 | 0 |

Rot ohne Fix: `WriteMessageText_Copies110Characters` (110, 130) und
`HokNachrichtenDatumTests.Export_WithoutImportedBlock_WritesSameRecords_AllOriginalSaves`.

Nicht ausgeführt (laut Auftrag): `tools/pruefen.sh`; den vollen Lauf trägt die Leitstelle im PR nach.

`[APPROX]` (unverändert, akzeptiert): Bytes hinter einem kürzeren Text bleiben stehen; das Original kopiert dort den Rest
seines Stapelpuffers mit.
