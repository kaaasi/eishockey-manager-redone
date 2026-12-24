namespace EishockeyManager.Core;

/// <summary>Spieler – Kaderplatz im Satz 5 (WM-Kader des Bundestrainers; A412).</summary>
public sealed partial class Player
{
    /// <summary>
    /// Kopie für einen neuen Kaderplatz im Satz 5 (ohne ID, siehe <see cref="NationalModule.NewNationalSlot"/>). [ORIGINAL] 0x42CB1 leert
    /// den Platz (0x34 Byte, Datei 0x42E3A) und schreibt Poolindex, Kondition, Technik und Form aus dem Pool +0x15–0x17 (Datei
    /// 0x42EC3–0x42F06; die Form des Pools, A066), Spiele +0x06 = Pool +0x1C (Ligaspiele der Saison, Datei 0x42EAE–0x42EB5);
    /// 0x3CABF setzt danach Tore +0x03–0x05 = 0 (Datei 0x3CB8C–0x3CBCE) und den Vertrag +0x0B = 1 (Datei 0x3CB4A). Verletzung,
    /// Sperre, Strafen, Spiele in Pokal/Europapokal und die Zähler beim jetzigen Verein beginnen leer, Leihe gibt es nicht (+0x0C =
    /// Verein + 0x80 merkt den Verein, <see cref="NationalSquadMember.Club"/>).
    /// Preis, Versicherung, eingespielte Reihe und Vertragsfelder sind 0 (geleerter Platz), +0x19 = 0x77.
    /// [REMAKE] Name, Alter, Talent und Rolle führt das Remake am Platz mit (im Original im Pool).
    /// </summary>
    internal Player CopyForNationalSlot()
    {
        var slot = (Player)MemberwiseClone();
        slot.Id = 0;
        slot.Loan = null;
        slot.AdoptPoolValues(); // Pool +0x15–0x17, nicht der Kaderplatz im Verein
        slot.InjuredGames = 0;
        slot.SuspendedGames = 0;
        slot.InjuryKind = InjuryKinds.Unknown;
        slot.Games = SeasonGames(CompetitionSlot.League);
        slot.CupGames = slot.EuropeGames = 0;
        slot.Goals = slot.CupGoals = slot.EuropeGoals = 0;
        slot.Penalties2 = slot.Penalties5 = 0;
        slot.StartClubCounters();
        slot.ContractYears = 1;
        slot.PlayedLine = 0;
        slot.LastLine = 0;
        slot.PurchasePrice = 0;
        slot.InsuranceLocked = false;
        slot.InsurancePremiumThirds = 0;
        (slot.Notice, slot.NoticeYears, slot.NegotiationLock) = (ContractNotice.None, 0, 0);
        slot.UnsolicitedOffer = null;
        slot.OfferClubResidue = null;
        slot.HiddenSkill1 = slot.HiddenSkill2 = 7; // +0x19 = 0x77 (Datei 0x3CB2C)
        return slot;
    }
}

public sealed partial class NationalModule
{
    /// <summary>
    /// Neuer Kaderplatz des Satzes 5 für einen Kandidaten (siehe <see cref="NationalSquadMember"/>, A412). [ORIGINAL] Würfe von
    /// 0x42CB1 in dieser Reihenfolge: Belastung random(80, 120) (Datei 0x42E4C–0x42E5E), Tendenz 0x4907A (Datei 0x42E6B), mit
    /// +0x0C = 0x63 (Aufruf Datei 0x3CAFF) der Gehaltswurf random(90, 115) (Datei 0x42F1F–0x42F34): Gehalt = Wert(Gehalt) des neuen
    /// Platzes (0x49D36, Datei 0x42F11) in der Spielklasse seines Vereins <paramref name="club"/> (Pool +0x1D, noch nicht das Land) ·
    /// Wurf / 100 in Drittel-DM; alle 29 Gehälter wie AUTO08. Niemand zahlt es.
    /// </summary>
    internal Player NewNationalSlot(Player source, int club)
    {
        var slot = source.CopyForNationalSlot();
        _game.Squads.AssignPlayerId(slot);
        var random = _game.OriginalRandom;
        slot.Strain = TransferRules.Random16(random, PlayerFactory.StartStrainMin, PlayerFactory.StartStrainMax);
        slot.RollTrend(random);
        var start = new SlotStart(slot.Strain, slot.TrendScore, slot.TrendControl);
        var level = NationalCoach is { } coach ? _game.Managers[coach.Manager].Level : _game.Managers[0].Level;
        var value = PlayerValue.Compute(PlayerValue.NewSlotInputs(source, start, _game.Clubs[club], level),
            PlayerValueKind.Salary, PlayerValue.NoDraw);
        slot.MonthlySalaryThirds = value * TransferRules.Random16(random, Contracts.LoanSalaryMinPercent, Contracts.LoanSalaryMaxPercent) / 100;
        return slot;
    }
}
