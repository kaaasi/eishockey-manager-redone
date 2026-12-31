namespace EishockeyManager.Core;

public sealed partial class NationalModule
{
    /// <summary>
    /// Neuer Kaderplatz des Satzes 5 für einen Kandidaten (siehe <see cref="NationalSquadMember"/>, A412). [ORIGINAL] Würfe von
    /// 0x42CB1 in dieser Reihenfolge: Belastung random(80, 120) (Datei 0x42E4C–0x42E5E), Tendenz 0x4907A (Datei 0x42E6B), mit
    /// +0x0C = 0x63 (Aufruf Datei 0x3CAFF) der Gehaltswurf random(90, 115) (Datei 0x42F1F–0x42F34): Gehalt = Wert(Gehalt) des neuen
    /// Platzes (0x49D36, Datei 0x42F11) in der Spielklasse seines Vereins <paramref name="club"/> (Pool +0x1D, noch nicht das Land) ·
    /// Wurf / 100 in Drittel-DM; alle 29 Gehälter wie AUTO08. Niemand zahlt es.
    /// </summary>
    private Player NewNationalSlot(Player source, int club)
    {
        var slot = source.CopyForNationalSlot();
        _game.Squads.AssignPlayerId(slot);
        var random = _game.OriginalRandom;
        slot.SetStrain(TransferRules.Random16(random, PlayerFactory.StartStrainMin, PlayerFactory.StartStrainMax));
        slot.RollTrend(random);
        var start = new SlotStart(slot.Strain, slot.TrendScore, slot.TrendControl);
        var level = NationalCoach is { } coach ? _game.Managers[coach.Manager].Level : _game.Managers[0].Level;
        var value = PlayerValue.Compute(PlayerValue.NewSlotInputs(source, start, _game.Clubs[club], level, _game.Managers.Any(m => m.ClubIndex == club)) with { ClubClass = ValueClass(_game.Clubs[club]) },
            PlayerValueKind.Salary, PlayerValue.NoDraw);
        slot.SetMonthlySalaryThirds(value * TransferRules.Random16(random, Contracts.LoanSalaryMinPercent, Contracts.LoanSalaryMaxPercent) / 100);
        return slot;
    }
}
