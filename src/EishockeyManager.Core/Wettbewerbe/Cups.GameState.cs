namespace EishockeyManager.Core;

/// <summary>Spielstand – Teil des Pakets „wettbewerbe“: Anmeldung und Abrechnung der Pokalwettbewerbe.</summary>
public sealed partial class CompetitionModule
{
    /// <summary>
    /// Nur während <see cref="NewGame.Create(Formats.ClubDatabase, GameSetup, int)"/> gesetzt (kein Spielzustand): Das neue Spiel lost
    /// Europapokal und DEB-Pokal an den Stellen des Originals aus (<see cref="DrawStartEuropeanCup"/>,
    /// <see cref="DrawStartDebCup"/>) und würfelt dort auch Werbeangebote und Börse; <see cref="InitializeCompetitions"/> und
    /// <see cref="GameState.InitializeManagerSystems"/> ziehen dann nicht.
    /// </summary>
    [ThreadStatic]
    internal static bool s_startDrawsAtOriginalPlace;

    /// <summary>DEB-Pokal dieser Saison oder null (Spielmodus „DEB-Pokal aus“).</summary>
    public DebCup? DebCup => _game.Seasons.Competitions.OfType<DebCup>().FirstOrDefault();

    /// <summary>Wettbewerbe nach dem Spielmodus der Spielvorbereitung anmelden, ohne auszulosen.</summary>
    private void RegisterCompetitions()
    {
        if (_game.Seasons.Competitions.Count > 0)
            return;
        // [ORIGINAL] Spielmodus (DGROUP 0xD0B9): Fahne = Vereinssaison mit Liga, DEB-Pokal und Europapokal, Weltkugel = WM. Den
        // Europapokal spielt der Tageslauf an jedem Tag mit Ereignis 0x20, ohne den Modus zu prüfen (Datei 0x55053–0x5505D →
        // 0x3139F(1)). Im Modus „nur Weltkugel“ gibt es keine Vereinssaison und damit auch keinen Europapokal (seine Termine liegen
        // vor dem Sprung zur WM, Datei 0x54CEE).
        if (_game.Setup.ClubCompetitions && _game.Setup.DebCup)
            _game.Seasons.Competitions.Add(new DebCup());
        if (_game.Setup.ClubCompetitions)
            _game.Seasons.Competitions.Add(new EuropeanCup());
        if (_game.Setup.EuropeAndWorldCup)
            _game.Seasons.Competitions.Add(new WorldCup());
    }

    /// <summary>
    /// Europapokal auslosen. [ORIGINAL] 0x3139F(0) → 0x30427(2) → 0x341AB(1, 0) ohne Prüfung des Spielmodus: beim Spielstart in
    /// der Spielvorbereitung nach dem Poolaufbau und vor der Managerschleife (Datei 0x298B1), zum Saisonwechsel Datei 0x565FF.
    /// Ohne angemeldeten Europapokal zieht die Auslosung trotzdem (in ein verworfenes Objekt), damit der Strom gleich weiterläuft; ihre Plätze behält
    /// nur der Export (<see cref="CompetitionModule.KeepUnplayedDraw"/>).
    /// </summary>
    private void DrawEuropeanCup()
    {
        if (EuropeanCup is { } cup)
            cup.StartSeason(_game);
        else if (EuropeanCup.CanDraw(_game))
        {
            var unplayed = new EuropeanCup();
            unplayed.StartSeason(_game);
            KeepUnplayedDraw((w, slotOf) => unplayed.ExportOriginal(w, slotOf, _game.Clubs));
        }
    }

    /// <summary>
    /// Erste Runde des DEB-Pokals auslosen. [ORIGINAL] 0x341AB(0, 0) ohne Prüfung des Spielmodus (nur die Anzeige 0x33B83 prüft
    /// ihn, Datei 0x33BAB): beim Spielstart zwischen dem Verteilen des Pools (Datei 0x43A83) und dem ersten Listenwechsel (Datei
    /// 0x43A9F), Aufruf Datei 0x43A8C; zum Saisonwechsel Datei 0x56609 nach dem Europapokal. Ohne angemeldeten DEB-Pokal wie
    /// <see cref="DrawEuropeanCup"/>.
    /// </summary>
    private void DrawDebCup()
    {
        if (DebCup is { } cup)
            cup.StartSeason(_game);
        else if (Core.DebCup.CanDraw(_game))
        {
            var unplayed = new DebCup();
            unplayed.StartSeason(_game);
            KeepUnplayedDraw((w, slotOf) => unplayed.ExportOriginal(w, slotOf, _game));
        }
    }

    /// <summary>Spielstart: Europapokal an der Stelle des Originals (Datei 0x298B1).</summary>
    internal void DrawStartEuropeanCup()
    {
        RegisterCompetitions();
        DrawEuropeanCup();
    }

    /// <summary>Spielstart: DEB-Pokal an der Stelle des Originals (Datei 0x43A8C).</summary>
    internal void DrawStartDebCup()
    {
        RegisterCompetitions();
        DrawDebCup();
    }

    /// <summary>
    /// Spielstart: Wettbewerbe nach dem Spielmodus der Spielvorbereitung anmelden und die erste Saison beginnen.
    /// Wird einmal aus <see cref="GameState.InitializeManagerSystems"/> aufgerufen; jede weitere Saison startet
    /// <see cref="SeasonModule.StartNextSeason"/> über <see cref="StartCompetitionSeasons"/>. Das neue Spiel lost Europapokal und DEB-Pokal an
    /// den Stellen des Originals aus (<see cref="s_startDrawsAtOriginalPlace"/>); der Import eines Originalspielstands hat keine
    /// solche Stelle und lost hier in der Reihenfolge des Saisonwechsels.
    /// </summary>
    internal void InitializeCompetitions()
    {
        RegisterCompetitions();
        // [ORIGINAL] Datei 0x298A3 → 0x30E7B(0): keine Würfe. Die eigene Quelle CupRandom ist
        // entfernt – Auslosungen und Pokalspiele ziehen aus OriginalRandom.
        // [ORIGINAL] Die Länder mischt 0x35EDD vor der Spielvorbereitung (Datei 0x43A17, mit der Ligamischung NewGame.StartOrder):
        // Züge aus dem Startpfad (OriginalRandom.StartProgram), ohne einen Strom weiterzuschalten.
        var startMix = GameState.s_startMix ?? throw new InvalidOperationException("Startpfad fehlt (s_startMix).");
        WorldCup?.StartSeason(_game, order => WorldCup.Mix(order, startMix.CountryDraws));
        if (!s_startDrawsAtOriginalPlace)
        {
            DrawEuropeanCup();
            DrawDebCup();
        }
        foreach (var competition in _game.Seasons.Competitions)
            if (competition is not (Core.DebCup or Core.EuropeanCup or Core.WorldCup))
                competition.StartSeason(_game);
    }

    /// <summary>
    /// Saisonwechsel: Wettbewerbe in der Reihenfolge des Originals beginnen. [ORIGINAL] Datei 0x565F6 WM 0x30E7B(0) (keine Würfe),
    /// Datei 0x565FF Europapokal 0x3139F(0), Datei 0x56609 DEB-Pokal 0x341AB(0, 0). Vorher in der Reihenfolge der Anmeldung
    /// (DEB-Pokal, Europapokal, WM) aus der eigenen Quelle <c>CupRandom</c>.
    /// </summary>
    internal void StartCompetitionSeasons()
    {
        var recordFill = _game.National.RecordFillClubs();
        WorldCup?.StartSeason(_game);
        _game.National.MoveRecordFill(recordFill); // [REMAKE] Die Ländersätze wechseln hier, die Vereinssätze schon in StartNextSeason
        using (Draws.Scope(DrawScopes.EuropeanCupDraw))
            DrawEuropeanCup();
        using (Draws.Scope(DrawScopes.DebCupDraw))
            DrawDebCup();
        foreach (var competition in _game.Seasons.Competitions)
            if (competition is not (Core.DebCup or Core.EuropeanCup or Core.WorldCup))
                competition.StartSeason(_game);
    }

    /// <summary>
    /// Heimspiele eines Pokaltermins über die gemeinsame Spielabrechnung (genau einmal je Spiel).
    /// <paramref name="importance"/> = Wettbewerbsbonus der Zuschauerformel (1 DEB-Pokal, 2 Europapokal).
    /// </summary>
    internal void SettleCupMatches(IEnumerable<KnockoutMatch> matches, int importance = 0)
    {
        foreach (var match in matches)
            _game.SettleHomeMatch(match.Home, match.Away, PlayedMatchDays + 1, importance);
    }

    /// <summary>Europapokal dieser Saison oder null (Spielmodus „nur Weltkugel“).</summary>
    public EuropeanCup? EuropeanCup => _game.Seasons.Competitions.OfType<EuropeanCup>().FirstOrDefault();

    /// <summary>Weltmeisterschaft dieser Saison oder null (Spielmodus „nur Fahne“).</summary>
    public WorldCup? WorldCup => _game.Seasons.Competitions.OfType<WorldCup>().FirstOrDefault();

    /// <summary>Alle Pokalspiele (DEB-Pokal, Europapokal, WM) dieser Saison.</summary>
    public IEnumerable<KnockoutMatch> CupMatches =>
        (DebCup?.Matches ?? []).Concat(EuropeanCup?.Matches ?? []).Concat(WorldCup?.Matches ?? []);
}
