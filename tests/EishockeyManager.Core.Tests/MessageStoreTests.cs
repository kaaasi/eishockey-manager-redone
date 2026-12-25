using System.Text.Json.Nodes;
using EishockeyManager.Core;

namespace EishockeyManager.Core.Tests;

/// <summary>
/// (R-K6): Nachrichtenspeicher wie im Original – 24 gemeinsame
/// Plätze (em.exe Datei 0x4B101), Meldungen ohne Spieler räumen nach drei Tagen mit Menüs (Datei 0x54EF7–0x54F94), Sortierung
/// (0x4B127), Löschen der Meldung eines Spielers (0x4B270). Kein Feld „gelesen“ je Nachricht.
/// </summary>
public class MessageStoreTests
{
    private static GameState TwoManagers(int seed = 3)
    {
        var setup = new GameSetup();
        setup.Managers.Add(new ManagerSetup { Name = "A", Head = 0, ClubIndex = 2 });
        setup.Managers.Add(new ManagerSetup { Name = "B", Head = 1, ClubIndex = 7 });
        return NewGame.Create(TestGames.CreateDatabase(), setup, seed);
    }

    /// <summary>Ein Tag mit Managermenüs: Restlaufzeit nach den Menüs (Datei 0x54EF7–0x54F94), dann der Tageswechsel.</summary>
    private static void Day(GameState game)
    {
        game.Finances.AgeMessagesAfterMenus();
        game.AdvanceFinanceTo(game.Finances.FinanceDay + 1);
    }

    /// <summary>Der 25. Platz entfällt (Datei 0x4B544: kein freier Satz, Rückgabe 0); die 24 Plätze teilen sich alle Manager.</summary>
    [Fact]
    public void Store_HasTwentyFourSharedSlots_FullStoreDropsNewMessage()
    {
        var game = TwoManagers();
        var (a, b) = (game.Managers[0], game.Managers[1]);
        for (var i = 0; i < 20; i++)
            Assert.NotNull(game.Finances.Notify(a, $"A {i}"));
        for (var i = 0; i < 4; i++)
            Assert.NotNull(game.Finances.Notify(b, $"B {i}"));
        Assert.Equal(FinanceModule.MessageCapacity, game.Finances.MessagesStored);
        game.OnMainMenu(a, isReturn: false);
        game.OnMainMenu(b, isReturn: false);

        Assert.Null(game.Finances.Notify(a, "zu viel"));
        Assert.Null(game.Finances.Notify(b, "zu viel"));
        Assert.Null(game.Finances.RequestLoan(0, 1, 100_000));
        Assert.Equal(FinanceModule.MessageCapacity, game.Finances.MessagesStored);
        Assert.False(a.HasNewMessage); // kein Platz, kein Kennzeichen (Datei 0x4B544 springt vor 0x4B5E6)
        Assert.False(b.HasNewMessage);
    }

    /// <summary>Meldungen ohne Spieler zählen im Tageslauf von 3 herunter und geben den Platz bei 0 frei.</summary>
    [Fact]
    public void InfoMessage_LeavesTheStoreAfterThreeDays()
    {
        var game = TwoManagers();
        var a = game.Managers[0];
        var message = game.Finances.Notify(a, "Der Stadion-Ausbau (Test)", "ist abgeschlossen.")!;
        Assert.Equal(3, message.DaysLeft);

        Day(game);
        Day(game);
        Assert.Contains(message, game.Finances.Inbox(a));
        Day(game);
        Assert.Empty(game.Finances.Inbox(a));
        Assert.Equal(0, game.Finances.MessagesStored);
        Assert.NotNull(game.Finances.Notify(a, "neu")); // Platz wieder frei
    }

    /// <summary>
    /// Tage ohne Menüs (Kalendermarke 0xFF, Datei 0x54E8C → 0x55374) zählen die Restlaufzeit nicht: Der Tageswechsel allein lässt die
    /// Meldung stehen (Verlauf FILE84 TAG02: 10.09. → 13.09. mit Menüs nur am 10.09., Restlaufzeit 3 → 2).
    /// </summary>
    [Fact]
    public void InfoMessage_DaysWithoutMenus_DoNotAge()
    {
        var game = TwoManagers();
        var a = game.Managers[0];
        var message = game.Finances.Notify(a, "Der Stadion-Ausbau (Test)", "ist abgeschlossen.")!;
        for (var i = 0; i < 5; i++)
            game.AdvanceFinanceTo(game.Finances.FinanceDay + 1);
        Assert.Contains(message, game.Finances.Inbox(a));
        Assert.Equal(3, message.DaysLeft);
    }

    /// <summary>Fragen altern nicht, solange sie offen sind; danach (beantwortet oder verfallen) wie jede Meldung.</summary>
    [Fact]
    public void Question_StaysUntilAnswered_ThenAges()
    {
        var game = TwoManagers();
        var lender = game.Managers[1];
        var request = game.Finances.RequestLoan(0, 1, 100_000)!;
        for (var i = 0; i < 5; i++)
            Day(game);
        Assert.True(request.IsQuestion);
        Assert.Contains(request, game.Finances.Inbox(lender));

        Assert.True(game.Finances.Answer(lender, request, yes: false));
        for (var i = 0; i < 3; i++)
            Day(game);
        Assert.DoesNotContain(request, game.Finances.Inbox(lender));
    }

    /// <summary>Meldung zu einem Spieler (Angebot) bleibt, bis sie gelöscht wird (Datei 0x4B270) oder das Angebot erledigt ist.</summary>
    [Fact]
    public void PlayerMessage_StaysUntilRemoved()
    {
        var game = TwoManagers();
        var a = game.Managers[0];
        var club = game.Clubs[a.ClubIndex];
        var (p, q) = (club.Players[0], club.Players[1]);
        (p.Notice, q.Notice) = (ContractNotice.Offered, ContractNotice.Offered);
        var offerP = game.Finances.NotifyAbout(a, p, "Spieler P bietet Ihnen an", "zu verlängern.")!;
        var offerQ = game.Finances.NotifyAbout(a, q, "Spieler Q bietet Ihnen an", "zu verlängern.")!;
        for (var i = 0; i < 5; i++)
            Day(game);
        Assert.Contains(offerP, game.Finances.Inbox(a));
        Assert.Contains(offerQ, game.Finances.Inbox(a));

        game.Finances.RemoveMessagesOf(p);
        Assert.DoesNotContain(offerP, game.Finances.Inbox(a));
        Assert.Contains(offerQ, game.Finances.Inbox(a));

        q.Notice = ContractNotice.None; // Angebot erledigt (angenommen, verfallen): Tageslauf räumt die Meldung
        Day(game);
        Assert.DoesNotContain(offerQ, game.Finances.Inbox(a));
    }

    /// <summary>Tageslauf sortiert nach dem Tag (Datei 0x4B127, Schlüssel +1); gleiche Schlüssel behalten ihre Reihenfolge.</summary>
    [Fact]
    public void DailyRun_SortsByDay_Stable()
    {
        var game = TwoManagers();
        var a = game.Managers[0];
        var inbox = game.Finance(a).WritableInbox;
        Message Make(int day, string text) => new() { Kind = MessageKind.Info, Day = day, Lines = [text] };
        var (late, early1, early2) = (Make(50, "spät"), Make(10, "früh 1"), Make(10, "früh 2"));
        inbox.AddRange([late, early1, early2]);

        Day(game);
        Assert.Equal([early1, early2, late], inbox);
    }

    /// <summary>
    /// [ORIGINAL] Der Schlüssel +1 kennt keine Saison (Datei 0x4B184–0x4B191): Eine Meldung aus dem April bleibt nach dem Saisonwechsel
    /// vor denen vom September (Verlauf FILE84 TAG02: Schlüssel 217 in Satz 0, Schlüssel 4 ab Satz 2). Ab Tageszähler 255 ist der
    /// Schlüssel gleich (Datei 0x4B581–0x4B587), die Reihenfolge bleibt.
    /// </summary>
    [Fact]
    public void Sort_IgnoresSeason_AndCapsKey()
    {
        static Message Make(int season, int day) => new() { Kind = MessageKind.Info, Day = day, Season = season, Lines = [$"{day}"] };
        var (april, september, summer, capped) = (Make(1993, 216), Make(1994, 3), Make(1993, 286), Make(1993, 254));
        List<Message> inbox = [april, september, summer, capped];
        FinanceModule.SortInbox(inbox);
        Assert.Equal([september, april, summer, capped], inbox);
    }

    /// <summary>
    /// Mehrsaisonprobe (vier Saisonwechsel, passiver und aktiver Manager): der Speicher überschreitet nie 24 Plätze, Meldungen
    /// ohne Spieler liegen nie länger als drei Tage, und Sichern/Laden ändert nichts.
    /// </summary>
    [Fact]
    public void MultiSeason_FourChanges_StoreStaysWithinLimits()
    {
        var game = TwoManagers(5);
        var active = game.Managers[1];
        var firstSeason = game.Season;
        var posted = 0;
        for (var change = 0; change < 4; change++)
        {
            for (var guard = 0; game.Seasons.Phase is SeasonPhase.Running or SeasonPhase.ClubSeasonOver; guard++)
            {
                Assert.True(guard < 2000, "Saisonende nicht erreicht");
                foreach (var m in game.Managers)
                    m.SetMoney(10_000_000);
                TestSeason.KeepSquad(game, active);
                game.Continue();
                MessageLog.For(game).Collect(game);
                Assert.InRange(game.Finances.MessagesStored, 0, FinanceModule.MessageCapacity);
                foreach (var m in game.Managers)
                    Assert.All(game.Finances.Inbox(m), x => Assert.InRange(x.DaysLeft, 1, FinanceModule.MessageLifetimeDays));
            }
            posted = MessageLog.For(game).All.Count;
            TestSeason.KeepSquad(game, game.Managers[0]);
            TestSeason.KeepSquad(game, active);
            game.Seasons.StartNextSeason();
        }
        Assert.Equal(firstSeason + 4, game.Season);
        Assert.True(posted > FinanceModule.MessageCapacity, $"nur {posted} Nachrichten in vier Saisons");

        var saved = SaveGame.Save(game);
        var loaded = SaveGame.Load(saved);
        Assert.True(loaded.Success, loaded.Error);
        Assert.Equal(saved, SaveGame.Save(loaded.Game!));
    }

    private static void Visit(JsonNode? node, Action<JsonObject> action)
    {
        switch (node)
        {
            case JsonObject obj:
                action(obj);
                foreach (var child in obj.Select(f => f.Value).ToList())
                    Visit(child, action);
                break;
            case JsonArray array:
                foreach (var child in array.ToList())
                    Visit(child, action);
                break;
        }
    }
}
