using System.Text;
using System.Text.Json.Nodes;
using EishockeyManager.Core;
using EishockeyManager.Formats;
using EishockeyManager.Tests.Support;

namespace EishockeyManager.Core.Tests;

/// <summary>
/// Spielstandformat: Roundtrip, Zwillingsspiel, Vollständigkeit sowie Kennung und Version.
/// </summary>
public class SaveGameTests
{
    // ---------- Abnahme 5: Vollständigkeit ----------

    /// <summary>Jedes Feld von GameState und aller erreichbaren Zustandsklassen ist speicherbar; ausgenommen ist nichts.</summary>
    [Fact]
    public void SchemaCoverage_EveryStateFieldIsSaved() => Assert.Empty(SaveGame.CheckSchemaCoverage());

    /// <summary>
    /// Schemawächter: Ändert sich ein Zustandsfeld (neu, umbenannt, anderer Typ), ändert sich dieser Abdruck. Dann
    /// <see cref="SaveGame.SchemaVersion"/> erhöhen und den Abdruck hier nachführen (Migrationen gibt es nicht).
    /// </summary>
    [Fact]
    public void SchemaFingerprint_MatchesSchemaVersion()
    {
        Assert.Equal(80, SaveGame.SchemaVersion);
        Assert.Equal(ExpectedSchemaFingerprint, SaveGame.SchemaFingerprint());
    }

    // Schema 11: Börse (9 → 10) und Torhüterzähler (10 → 11); 12 Taktik des Nationalteams;
    // 13 Club.LeaguePenaltyMinutes und SeasonEvent BestGoalie/TopScorer/FairPlay; 14 Teamwerte des Laders;
    // 15 Club.SeriesCurrent, Manager.SeriesRecords und Manager.PowerPlayCounts; 16 Platzierungen der Weltmeisterschaften;
    // 17 Verhandlungs- und Gebotssperre; 18 Rekorde, Kopf-an-Kopf-Liste und Bilanz der Länder (Gegner-Fenster).
    // 19 Spielstand-Optionen GameSetup.Options.
    // 20 Versicherungsprämie und Abschluss je Spieler, 21 unaufgefordertes Angebot
    // je Spieler, 22 Spielerpool des Transfermarkts.
    // 23 Stadionausbau mit parallelen Baustellen, 24 Platzverlauf je Verein für
    // die Werbebewertung, 25 Stärke je Jugendteam, 26 Zähler und Preis der Talentsuche.
    // 27 SeasonEvent.ForcedRelegation (Zwangsabstieg).
    // 28 Kaufpreis und Verletzungsart je Spieler.
    // 29 Tendenzwert, Steuerbyte je Spieler und GameState._trendRandom.
    // 30 Übertrag der Spiele beim Verein je Spieler und Zähler der Poolumverteilung.
    // 31 Ergebnismarken der Pokalspiele CupTie.Marks und WorldCup._knockoutMarks.
    // 32 Einstellung „automatisch aufstellen“ Club._autoLineup.
    // 33 Belastung Player.Strain statt Energy (A184).
    // 34 Satzfolge der Vereine je Liga GameState._leagueSlots.
    // 35 Manager._newMessage, GameState._contractTurnFactor und _turnRandom.
    // 36 Nachrichtenspeicher wie im Original, Message.Read entfällt.
    // 37 ohne Änderung: Lücke in der Schemafolge (L5; SaveGame.Migration.Saison.cs).
    // 38 Satzfolge der nächsten Saison GameState._nextLeagueSlots (S-K6-a).
    // 39 ohne neues Feld: Nr. = Kaderplatz + 1 für alle Vereine beim Laden; Abdruck unverändert.
    // 40 GameOptions.ManagerDayMinuteLoop.
    // 41 NationalCoach._autoLineup/_autoLineupSaved/_turnOpen und GameState._nationalAutoLineupSaved (A009).
    // 42 GameSetup._startLeague: Start-Liga ohne Manager.
    // 43 Club._tableRank (A046) und Tore/Spiele je Wettbewerb am Player (A135).
    // 44 PlayoffSeries.HomeClub/AwayClub statt HigherSeed/LowerSeed (Abdruck neu nur durch die Umbenennung),
    // dazu Viertelfinale älterer Stände in Platzfolge (Migration ohne neues Feld).
    // 45 GameState.DayOpened: Tageswechsel vor dem Halt.
    // 46 Manager.DebtDays entfällt: keine Entlassung wegen Schulden (im Original nicht vorhanden).
    // 47 GameState.LoadCounterOffset: Ladeeigenheit des Markierungstags beim HOK-Import.
    // 48 Tactics._matchEffort/_matchAttack: Vereinsfelder 0x26/0x2C nach dem letzten Spiel.
    // 49 PoolSlot.Manager (Besitzer verlorener Plätze) und Managerkader im Spielerpool, Schritt nach dem Laden.
    // 50 Player.PoolForm: Form im Spielerpool nach einer Verletzung (A066; vorläufig);
    // GameState._seasonEndYouthPending: Jugend am Saisonende nachholen (Ereignissymbol 9).
    // 51 Tactics._matchDefenseLine/_matchAttackLine: Reihen auf dem Eis 0x2E/0x30 nach dem letzten Spiel.
    // 52 Club.WatchMode: Markierung zum Zusehen, Vereinsfeld 0x34 Bits 6–7.
    //    GameState._worldCupOptionBackup: Sicherung 0x22C des Schalters „WM-Spiele“ (A541).
    // 53 GameState._trendRandom und _turnRandom entfallen: gemeinsamer Zufallsstrom (A725, A533).
    // 54 GameState._cupRandom und _financeRandom entfallen.
    // 55 Player.PoolCondition/PoolTechnique: Poolwerte +0x15/+0x16 neben dem Kaderplatz (A714; vorläufig).
    //    Player.PlayedLine: eingespielte Reihe, Kaderplatz +0x02 (A093; dieselbe Migration).
    // 56 PlayoffSeries.Marks: Marken der Play-off-Spiele (A612; vorläufig).
    // 57 NationalCoach.PowerPlayCounts: Über-/Unterzahl-Zähler des Satzes 5 (A097);
    // GameState._worldCupLastPenaltyCoachDay: WM-Tag der letzten Strafe beim Land des Bundestrainers (A498),
    // WorldCup._nextOrder: am 29. April gemischte Länderreihenfolge (A825),
    // NationalSquadMember.Source: Spieler im Verein/Pool zum eigenen Kaderplatz des Satzes 5 (A412).
    // 58 GameSetup._level/_startStrength: Level und Start-Stärke ein Wert je Spiel (A054/A518).
    // 59 Manager.OneSeasonFlag (A847, Managerbyte 0x9744) und Lineup.GoalieStandIn (A672, Feldspieler im Tor).
    // 60 SponsorContract.Cancellable: „Kündbar.“ nach Aufstieg, Bit 0x80 der Option (A582).
    // 61 SeasonRecord.InnerMoves: Platztausch innerhalb der unteren Liga einer Aufstiegsrunde (A665).
    // 62 Tactics._goaliePulledAtEnd: Vereinsfeld 0x2C Bit 3 nach dem letzten Spiel (A838).
    // GameState._youthOfDayDone: Jugend des Tages im alten Stand schon gerechnet (A384/A670; dieselbe Migration).
    // 63 Lineup._goalieStandIn → Lineup._sixthSkater: sechster Feldspielerplatz (A937; vorläufig).
    // 64 Manager.AutoLineupEnabled (A936) und Player.LastLine (A939) (K07).
    // 65 Player._roleValue: Rollenwert Pool +0x18.
    // 66 GameState._importedPlaceList/_importedPlaceListSeason: Platzliste 0x5CCB des HOK-Imports vor dem ersten Spieltag;
    //    GameState._importedTitleHolders/_importedTitleHoldersSeason: Titelträger 0x387/0xD0E6/0x388 des HOK-Imports.
    // 67 Beträge in Drittel-DM (Felder …Thirds): Konto, Finanzbuch, Gehalt, Versicherung, Werbung, Bank, Manager-Kredite,
    //    Kaufpreis der Aktien.
    // 68 GameState.OriginalRandom: Zustand der Original-Ströme rand (DGROUP 0x5984) und lrandom (DGROUP 0xE017).
    // 69 Club._lineEnergy (Vereinsfelder 0x1E–0x25), GameState._shownRowHome (0xA88D), _tacticsBlock (0xCAE3), _worldCupOptionSaved (0x22C), _debCupRunnerUp (0x38B), Manager._storedManagerValue (965B+0xF0), GameState._dayRunMonth (0xA8A0),
    //    _friendlyResidue (0xD0DB ff.), _nationalPowerPlayResidue (Satz 5 +0x177), _friendlyRow (0x5CAB),
    //    TransferMarket._marketResidue (Markt-Plätze hinter der Liste).
    // 70 GameState.Random entfällt; Computerkader-Ströme (ComputerSquadSource) aus OriginalRandom.
    // 71 Felder vom Spielende: Tactics._matchLineMode, _matchFavorite, _matchDefenseLineMinutes, _matchAttackLineMinutes,
    //    _matchSkaters, _matchPenaltyBox (Vereinssatz 0x2C, 0x2F, 0x31–0x33); Player._matchEnergy, _playedLastMatch (Kaderplatz +0x1A/+0x1B).
    // 72 Reste der HOK-Felder: GameState._poolResidue, _poolResidueKept (Poolsätze: Name hinter dem Nullbyte, +0x13, +0x19),
    //    Sponsoring._offerResidue (Angebotsplätze ohne Angebot), ManagerFinance.LastIncomeThirds (965B+0x197),
    //    GameState._squadResidue (freie Kaderplätze), TransferListing.SlotGoals/SlotGames (Zähler des Markt-Platzes),
    //    DebCup._slotResidue (Plätze hinter dem Endbyte), Tactics._minuteQuotaSaved (0xCC73), Player._unsolicitedOffer und
    //    OfferClubResidue (Kaderplatz +0x16), TransferListing.SlotContract (+0x0B des Markt-Platzes), GameState._nationSlotOrder,
    //    GameState._groupResidue (Gruppentabellen), _outsideSlotOrder, _outsideSlotOrderSeason, _tableResidue, _recordOpponentFill,
    //    _nationRecordResidue, _nationalPriceResidue, _historyEmptyManagers, _importedPlaceListPlayed, _tableBackupCurrentSeason,
    //    _messageResidue, _messageResiduePrint, _pairsResidue, _pairsResidueAt, _seasonEndFlagsResidue, _seasonEndFlagsSeason,
    //    _autoLineupResidue, _autoLineupResidueAt, _lineResidue, _importedHighscoreKey, _debCupReachedResidue,
    //    _debCupRoundAtImport, _debCupReachedSeason (965B+0xE6); Player.PlayoffGames (Pool +0x1C ohne Play-offs/Aufstiegsrunde).
    // 74 Message.DateBack (Datumswurf random(0, 3) der Nachricht, 0x4B2F6).
    // 75 GameState._foreignNames (Ausländernamen der Datenbank für Pool +0x13 am Saisonwechsel, 0x5ACA0).
    // 76 SeasonPhase.Renewals; am Bildschirm „Saisonende“ sind Alter und Laufzeit schon weitergezählt (Datei 0x274A7, 0x27500).
    // 77 Manager.Scrolling: Option „Scrolling“ (DGROUP 0x120 + Manager).
    // 78 GameState._penaltyBoxEntered/_penaltyBoxDressed (Strafbanksätze 0xD095), Manager.DebCupStage (965B+0xE6) statt
    //    _debCupReachedResidue, _debCupRoundAtImport und _debCupReachedSeason, Player._matchEnergy ohne „nicht festgehalten“,
    //    Manager.SeasonEndFlags (965B+0xF3) statt _seasonEndFlagsResidue und _seasonEndFlagsSeason.
    // 79 PlayerLoan.FromMarket (Pool +0x1A = 4 bei einer Leihe vom Computermarkt).
    // 80 Playoffs.DatesPlayed (Meister erst am fünften Endspieltermin, 0x31C8F) und SeasonEvent.CareerEnded (Symbol 11, 0x27677).
    private const string ExpectedSchemaFingerprint = "83BB1CC86BA0C211";

    // ---------- Abnahme 3: Roundtrip ----------

    [Fact]
    public void NewGame_RoundTripIsByteIdentical_AndSavingChangesNothing()
    {
        var game = TestGames.Create();
        var rng = game.CaptureRng();
        var first = SaveGame.Save(game);
        Assert.Equal(first, SaveGame.Save(game));
        Assert.Equal(rng, game.CaptureRng());
        AssertRoundTrip(game);
    }

    /// <summary>
    /// Sichern → laden → sichern ergibt an jedem Tag zweier Saisons dieselben Bytes – darunter unmittelbar vor und
    /// nach einer Pokalrunde, am letzten Haltepunkt vor der WM, unmittelbar vor und nach dem Saisonwechsel und mit offener Frist.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void EveryDayOfTwoSeasons_RoundTripIsByteIdentical(bool active)
    {
        var game = TestGames.Create(11);
        var seen = new HashSet<string>();
        var cupMatches = 0;
        RngTwinProbeTests.Run(game, active, Check, changes: 2, beforeChange: g =>
        {
            Assert.Equal(SeasonPhase.SeasonOver, g.Seasons.Phase);
            seen.Add("vor dem Saisonwechsel");
            AssertRoundTrip(g);
        });
        string[] required = active
            ? ["Pokalrunde", "vor der WM", "nach dem Saisonwechsel", "offene Frist", "vor dem Saisonwechsel"]
            : ["Pokalrunde", "nach dem Saisonwechsel", "offene Frist", "vor dem Saisonwechsel"];
        Assert.Equal(required, required.Where(seen.Contains));

        void Check(GameState g)
        {
            // Aktiv: Der Manager ist Bundestrainer, damit „und tschüß…“ an den WM-Tagen anhält.
            if (active && g.National.NationalCoach is null && g.Seasons.Phase == SeasonPhase.Running)
            {
                g.National.AppointNationalCoach(g.Managers[0]);
                g.National.AutoNominate();
            }
            var matches = g.Cups.DebCup?.Matches.Count() ?? 0;
            if (matches > cupMatches)
                seen.Add("Pokalrunde"); // der vorige Tag war unmittelbar vor, dieser unmittelbar nach der Runde
            cupMatches = matches;
            // „und tschüß…“ spielt die WM in einem Schritt durch; letzter Haltepunkt davor ist das Ende der
            // Vereinssaison mit ausgeloster WM und (aktiv) nominiertem Kader des Bundestrainers.
            if (g.Seasons.Phase == SeasonPhase.ClubSeasonOver && g.Cups.WorldCup is { Winner: null }
                && (!active || g.National.NationalCoach?.Squad.Count == NationalCoach.MaxSquad))
                seen.Add("vor der WM");
            if (g.CurrentDay == 0 && g.Seasons.Phase == SeasonPhase.Running && g.Season > GameState.FirstSeason)
            {
                seen.Add("nach dem Saisonwechsel");
                cupMatches = 0;
            }
            if (g.Managers.Any(m => g.Finances.Inbox(m).Any(x => x.IsQuestion))
                || g.Clubs.SelectMany(c => c.Players).Any(p => p.Notice == ContractNotice.Offered))
                seen.Add("offene Frist");
            AssertRoundTrip(g);
        }
    }

    internal static GameState AssertRoundTrip(GameState game)
    {
        var first = SaveGame.Save(game);
        var loaded = SaveGame.Load(first);
        Assert.True(loaded.Success, loaded.Error);
        var second = SaveGame.Save(loaded.Game!);
        if (!first.AsSpan().SequenceEqual(second))
            Assert.Fail(FirstDifference(first, second));
        Assert.Equal(RngTwinProbeTests.Snapshot(game), RngTwinProbeTests.Snapshot(loaded.Game!));
        return loaded.Game!;
    }

    private static string FirstDifference(byte[] a, byte[] b)
    {
        var i = 0;
        while (i < a.Length && i < b.Length && a[i] == b[i])
            i++;
        var from = Math.Max(0, i - 200);
        return $"Unterschied ab Byte {i}:\n{Encoding.UTF8.GetString(a, from, Math.Min(a.Length - from, 400))}\n---\n"
               + Encoding.UTF8.GetString(b, from, Math.Min(b.Length - from, 400));
    }

    // ---------- Abnahme 4: Zwillingsspiel ----------

    public static TheoryData<bool, int, int> Twins => new()
    {
        { false, 3, 5 }, { true, 3, 5 }, { false, 11, 40 }, { true, 11, 40 }, { true, 3, 0 },
    };

    /// <summary>
    /// Gesichert + geladen + 4 Saisonwechsel über <see cref="GameState.Continue"/> = ununterbrochen gespielt:
    /// Abdruck (Konten, Finanzbuch, Tabellen, Kader, Titel, Statistik, Zufall) und Spielstanddatei identisch.
    /// </summary>
    [Theory]
    [MemberData(nameof(Twins))]
    public void TwinGame_LoadedPlaysExactlyLikeUninterrupted(bool active, int seed, int steps) =>
        AssertTwin(TestGames.Create(seed), active, steps);

    /// <summary>
    /// Zwilling am letzten Haltepunkt vor der WM (Ende der Vereinssaison), der Manager ist Bundestrainer mit Kader.
    /// Die WM selbst läuft in einem einzigen <see cref="GameState.Continue"/>, mittendrin gibt es keinen Haltepunkt.
    /// </summary>
    [Fact]
    public void TwinGame_SavedBeforeWorldCup_AsNationalCoach()
    {
        var game = TestGames.Create(3);
        game.National.AppointNationalCoach(game.Managers[0]);
        game.National.AutoNominate();
        var steps = 0;
        for (; game.Seasons.Phase != SeasonPhase.ClubSeasonOver; steps++)
        {
            Assert.True(steps < 500, "WM nicht erreicht");
            game.Continue();
        }
        AssertTwin(game, active: true, steps: 0);
    }

    [GameDataTheory]
    [InlineData(false, 25)]
    [InlineData(true, 25)]
    public void TwinGame_OriginalDatabase(bool active, int steps)
    {
        var setup = new GameSetup();
        setup.Managers.Add(new ManagerSetup { Name = "Probe", ClubIndex = 42 });
        AssertTwin(NewGame.Create(ClubDatabase.Load(TestGameData.Load()), setup, seed: 3), active, steps);
    }

    private static void AssertTwin(GameState game, bool active, int steps)
    {
        for (var i = 0; i < steps; i++)
            game.Continue();
        var twin = AssertRoundTrip(game);

        var played = RngTwinProbeTests.Run(game, active);
        var loaded = RngTwinProbeTests.Run(twin, active);
        Assert.Equal(played, loaded);
        Assert.Equal(SaveGame.Save(game), SaveGame.Save(twin));
    }

    // ---------- Abnahme 6: Kennung und Version ----------

    [Theory]
    [InlineData("")]
    [InlineData("Hallo")]
    [InlineData("{}")]
    [InlineData("[1,2,3]")]
    [InlineData("{\"kennung\":\"ANDERES SPIEL\",\"schema\":1}")]
    [InlineData("{\"kennung\":42,\"schema\":1}")]
    public void ForeignFile_IsRejectedWithMessage(string text)
    {
        var result = SaveGame.Load(Encoding.UTF8.GetBytes(text));
        Assert.False(result.Success);
        Assert.Null(result.Game);
        Assert.Equal("Die Datei ist kein Spielstand dieses Spiels.", result.Error);
    }

    [Fact]
    public void BinaryFile_IsRejectedWithMessage()
    {
        var result = SaveGame.Load([0x48, 0x4F, 0x4B, 0x00, 0xFF, 0x13, 0x37]);
        Assert.False(result.Success);
        Assert.Equal("Die Datei ist kein Spielstand dieses Spiels.", result.Error);
    }

    [Fact]
    public void NewerSchema_IsRejectedBeforeReading()
    {
        // Höhere Version mit sonst unlesbarem Inhalt: Die Version wird vor allem anderen geprüft.
        var text = $"{{\"kennung\":\"{SaveGame.Identifier}\",\"schema\":{SaveGame.SchemaVersion + 1},\"spiel\":\"neu\"}}";
        var result = SaveGame.Load(Encoding.UTF8.GetBytes(text));
        Assert.False(result.Success);
        Assert.Contains("neueren Version", result.Error);
    }

    /// <summary>
    /// Lader: Es gibt keine Migrationen mehr. Ein sonst vollständiger Spielstand mit einem
    /// älteren Schema endet in der Versionsmeldung, ohne gelesen zu werden; derselbe Stand mit dem aktuellen Schema lädt.
    /// </summary>
    [Theory]
    [InlineData(76)]
    [InlineData(77)]
    public void OlderSchema_CanNoLongerBeLoaded(int schema)
    {
        var text = Encoding.UTF8.GetString(SaveGame.Save(TestGames.Create()));
        var current = $"\"schema\": {SaveGame.SchemaVersion},";
        Assert.Contains(current, text);
        var old = text.Replace(current, $"\"schema\": {schema},", StringComparison.Ordinal);

        var result = SaveGame.Load(Encoding.UTF8.GetBytes(old));

        Assert.False(result.Success);
        Assert.True(result.WrongVersion);
        Assert.Equal($"Spielstände mit Schema {schema} können nicht mehr geladen werden.", result.Error);
        Assert.True(SaveGame.Load(Encoding.UTF8.GetBytes(text)).Success);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("-3")]
    [InlineData("\"1\"")]
    public void InvalidSchema_IsRejected(string schema)
    {
        var result = SaveGame.Load(Encoding.UTF8.GetBytes($"{{\"kennung\":\"{SaveGame.Identifier}\",\"schema\":{schema}}}"));
        Assert.False(result.Success);
        Assert.Equal("Der Spielstand hat keine gültige Version.", result.Error);
    }

    /// <summary>Beschädigte Dateien: Meldung statt Ausnahme oder Teilzustand; der laufende Spielstand bleibt unverändert.</summary>
    [Theory]
    [InlineData("truncate")]
    [InlineData("\"Age\": ", "\"Alter\": ")]
    [InlineData("\"Age\": 1", "\"Age\": \"x\"")]
    [InlineData("\"Goals\": 0,\n", "")]
    [InlineData("\"$spieler\": 1", "\"$spieler\": 99999")]
    [InlineData("\"$verein\": 2", "\"$verein\": 999")]
    [InlineData("\"Role\": \"Goalkeeper\"", "\"Role\": \"Schiedsrichter\"")]
    [InlineData("\"$ref\": ", "\"$ref\": 1")]
    public void DamagedFile_IsRejected_RunningGameUnchanged(string find, string? replace = null)
    {
        var running = TestGames.Create();
        TestSeason.PlayMatchDay(running);
        var before = SaveGame.Save(running);
        var text = Encoding.UTF8.GetString(before);
        text = find == "truncate" ? text[..(text.Length / 2)] : ReplaceFirst(text, find, replace!);

        var result = SaveGame.Load(Encoding.UTF8.GetBytes(text));

        Assert.False(result.Success, "beschädigte Datei wurde geladen");
        Assert.NotNull(result.Error);
        Assert.Equal(before, SaveGame.Save(running));
    }

    /// <summary>
    /// Die Datei ist auf jedem Betriebssystem byte-gleich: Zeilenende immer „\n“, nicht <see cref="Environment.NewLine"/>
    /// („\r\n“ unter Windows).
    /// </summary>
    [Fact]
    public void SavedFile_UsesLineFeedOnEveryPlatform()
    {
        var text = Encoding.UTF8.GetString(SaveGame.Save(TestGames.Create()));
        Assert.Contains("\n", text);
        Assert.DoesNotContain("\r", text);
    }

    /// <summary>„$type“ darf nur Zustandsklassen aus Core und Formats nennen, nie fremde Typen.</summary>
    [Fact]
    public void ForeignTypeName_IsRejected()
    {
        var game = TestGames.Create();
        game.Continue();
        var text = Encoding.UTF8.GetString(SaveGame.Save(game));
        Assert.Contains("\"$type\": \"", text);
        var index = text.IndexOf("\"$type\": \"", StringComparison.Ordinal) + 10;
        var end = text.IndexOf('"', index);
        text = text[..index] + "System.IO.FileInfo" + text[end..];
        var result = SaveGame.Load(Encoding.UTF8.GetBytes(text));
        Assert.False(result.Success);
        Assert.Contains("Unbekannter Typ", result.Error);
    }

    /// <summary>
    /// #79 (S71-01): Ein Verein, der in der Datei fehlt (<c>null</c>), wird mit Meldung abgelehnt – vorher lief das
    /// Laden in eine <see cref="NullReferenceException"/> in <c>ValidatePlayerIdentity()</c>.
    /// </summary>
    [Fact]
    public void NullClub_IsRejectedWithMessage()
    {
        var root = JsonNode.Parse(SaveGame.Save(TestGames.Create()))!;
        root["spiel"]!["Clubs"]!["items"]![0] = null;

        var result = SaveGame.Load(Encoding.UTF8.GetBytes(root.ToJsonString()));

        Assert.False(result.Success);
        Assert.Contains("darf nicht leer sein", result.Error);
    }

    /// <summary>
    /// #79: <c>null</c> an beliebiger Stelle eines Objekts oder einer Sammlung führt nie zu einer Ausnahme, sondern
    /// zu einer Meldung (oder ist an dieser Stelle zulässig und wird geladen). Feste Stichprobe über die ganze Datei.
    /// </summary>
    [Fact]
    public void NullAnywhere_NeverThrows()
    {
        var game = TestGames.Create();
        TestSeason.PlayMatchDay(game);
        var text = Encoding.UTF8.GetString(SaveGame.Save(game));
        var count = Positions(JsonNode.Parse(text)!).Count;
        Assert.True(count > 1000, $"nur {count} Stellen");

        var random = OriginalRandom.FromSeed(79);
        var rejected = 0;
        foreach (var index in Enumerable.Range(0, 150).Select(_ => random.Next(count)).Distinct())
        {
            var root = JsonNode.Parse(text)!;
            var (parent, key) = Positions(root)[index];
            if (parent is JsonObject obj)
                obj[(string)key] = null;
            else
                parent.AsArray()[(int)key] = null;

            SaveLoadResult result;
            try
            {
                result = SaveGame.Load(Encoding.UTF8.GetBytes(root.ToJsonString()));
            }
            catch (Exception e)
            {
                Assert.Fail($"Stelle {parent.GetPath()}/{key}: {e.GetType().Name}: {e.Message}");
                return;
            }
            if (!result.Success)
                rejected++;
            else
                SaveGame.Save(result.Game!); // was geladen wurde, muss auch wieder speicherbar sein
        }
        Assert.True(rejected > 0);

        // Alle Objekte und Sammlungen unterhalb der vier Abschnitte, als (Elternknoten, Schlüssel).
        static List<(JsonNode Parent, object Key)> Positions(JsonNode root)
        {
            var result = new List<(JsonNode, object)>();
            Walk(root);
            return result;

            void Walk(JsonNode node)
            {
                if (node is JsonObject obj)
                    foreach (var (name, child) in obj)
                    {
                        if (child is JsonObject or JsonArray)
                        {
                            if (node != root)
                                result.Add((node, name));
                            Walk(child);
                        }
                    }
                else if (node is JsonArray array)
                    for (var i = 0; i < array.Count; i++)
                        if (array[i] is JsonObject or JsonArray)
                        {
                            result.Add((node, i));
                            Walk(array[i]!);
                        }
            }
        }
    }

    // ---------- #81 (S71-03): Vollständigkeit über Writer und Reader ----------

    /// <summary>
    /// Für <b>jeden</b> erreichbaren Zustandstyp – auch solche, die im Beispielspielstand nie vorkommen – schreibt der
    /// Writer genau die Felder des Schemas, und der Reader liest diese Probe ohne Meldung zurück. Vorher prüfte der
    /// Vollständigkeitstest nur, ob die Feldtypen unterstützt werden; ein ausgelassenes Feld fiel nur im Roundtrip
    /// und nur bei tatsächlich belegten Typen auf.
    /// </summary>
    [Fact]
    public void CoverageProbe_WriterAndReaderCoverEveryFieldOfEveryType()
    {
        var probe = SaveGame.CoverageProbe();

        // Jedes Feld des Schemas (Zeilen „Typ.Feld: Feldtyp“; nicht „Schnittstelle : Klasse“) wird genau einmal geschrieben.
        var schemaFields = SaveGame.SchemaDescription()
            .Where(line => line.Contains(": ", StringComparison.Ordinal) && !line.Contains(" : ", StringComparison.Ordinal))
            .Select(line => line[..line.IndexOf(": ", StringComparison.Ordinal)])
            .ToHashSet(StringComparer.Ordinal);
        var written = probe.SelectMany(p => p.Value.WrittenFields.Select(f => $"{p.Key}.{f}")).ToList();
        Assert.Equal(written.Count, written.Distinct(StringComparer.Ordinal).Count());
        Assert.Equal(schemaFields.Order(StringComparer.Ordinal), written.Order(StringComparer.Ordinal));

        foreach (var (type, result) in probe)
            Assert.True(result.ReaderError is null, $"{type}: {result.ReaderError}");
    }

    [Fact]
    public void Save_RefusesBrokenPlayerIdentity()
    {
        var game = TestGames.Create();
        var own = game.Clubs[game.Managers[0].ClubIndex];
        own.WritablePlayers.Add(PlayerFactory.CreateTalent("OHNE ID", PlayerRole.Forward, 50, OriginalRandom.FromSeed(1)));
        Assert.Throws<InvalidOperationException>(() => SaveGame.Save(game));
    }

    private static string ReplaceFirst(string text, string find, string replace)
    {
        var index = text.IndexOf(find, StringComparison.Ordinal);
        Assert.True(index >= 0, $"„{find}“ nicht in der Datei");
        return text[..index] + replace + text[(index + find.Length)..];
    }
}
