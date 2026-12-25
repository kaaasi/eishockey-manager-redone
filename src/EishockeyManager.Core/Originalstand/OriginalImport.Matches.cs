using EishockeyManager.Formats;

namespace EishockeyManager.Core;

public sealed partial class MatchModule
{
    /// <summary>
    /// Teamwerte far:9657 + 0x17 … 0x1D aller Vereinssätze (Feldkarte „ClubTeamValues“). Kondition und Technik 0x18–0x1B stehen im
    /// Original absolut, das Remake führt die Abweichung vom Datenbankwert (<see cref="MatchEngine.ClubFieldValues"/>): Import
    /// Originalwert − <see cref="MatchEngine.ComputerTeamValue"/> (Gegenstück zum Export). Dazu Einsatz und
    /// Angriff des letzten Spiels (+0x26, +0x2C Bits 4–6) und die Anzeige „AUTOM.“ (+0x2D, +0x27–0x2B, +0x35–0x3A).
    /// </summary>
    internal void ApplyTeamValues(OriginalSaveGame save, int[] clubOf)
    {
        var records = save.Block("far:9657");
        for (var slot = 0; slot < clubOf.Length; slot++)
        {
            var r = records.AsSpan(slot * OriginalSaveGame.ClubRecordLength, OriginalSaveGame.ClubRecordLength);
            var club = _game.Clubs[clubOf[slot]];
            var value = MatchEngine.ComputerTeamValue(club);
            club.SetTeamValues(new ClubTeamValues(r[0x18] - value, r[0x19] - value, r[0x1A] - value, r[0x1B] - value, r[0x1C], r[0x1D], r[0x17]));
            // [ORIGINAL] Energie der Reihen 0x1E–0x25 (am Vereinsplatz, Squad.Strength.cs).
            for (var i = 0; i < Club.LineEnergyFields; i++)
                club.SetStoredLineEnergy(i, r[0x1E + i]);
            if (_game.National.WorldOnly && _game.Seasons.IsClubManaged(club.Index))
            {
                // Satz des Managervereins trägt im Modus „nur Weltkugel“ das Land (Regel 1): keine Werte des Nachspielens
                // (sonst hinge der Wert vom Tag des Stands ab: FILE18 leer, FILE48 gezogen). [ORIGINAL] A671:
                // Kondition und Technik 0x18–0x1B aber schon – die Grundeinnahmen des Monatsabschlusses lesen sie ohne Modusprüfung
                // (0x3E657), die Wanderung am 29. April bewegt sie (Datei 0x56448). Beleg FILE92 → FILE93: Satz 28/28/28/28 →
                // 21/21/21/23, Grundeinnahmen 5 · 20 · 86 Drittel je Monat (a671_konto.py); die Datenbankstärke
                // (4 · 82 statt 112) ließe das Konto nach einem Jahr um rund 32.000 DM zu hoch liegen.
                continue;
            }
            // [ORIGINAL] Einsatz 0x26 und Angriff 0x2C Bits 4–6 des letzten Spiels (Tactics.MatchEffort/MatchAttack; Schreiber
            // 0x8365, 0x939A, 0x38D96) stehen im Vereinssatz zwischen den Spielen; ohne sie hinge die nächste Spielvorbereitung vom
            // Nachspielen ab (FILE03/FILE16A/FILE44/FILE53). Länder: ApplyNationFields.
            if (!TransferMarket.IsNationalTeam(club))
            {
                club.Tactics.ImportMatchFields(r); // (OriginalImport.National.cs)
            }
        }
    }
}
