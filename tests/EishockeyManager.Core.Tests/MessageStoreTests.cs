using System.Text.Json.Nodes;
using EishockeyManager.Core;

namespace EishockeyManager.Core.Tests;

/// <summary>
/// Nachrichtenspeicher: 40 gemeinsame Plätze (im Original 24, em.exe Datei 0x4B101), sonst wie im Original: Meldungen ohne Spieler räumen nach drei Tagen mit Menüs (Datei 0x54EF7–0x54F94), Sortierung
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

    /// <summary>
    /// Die 40. Nachricht findet Platz, die 41. entfällt ([ORIGINAL] Datei 0x4B544: kein freier Satz, Rückgabe 0; dort schon die 25.); die Plätze
    /// teilen sich alle Manager.
    /// </summary>
    [Fact]
    public void Store_HasFortySharedSlots_FullStoreDropsNewMessage()
    {
        var game = TwoManagers();
        var (a, b) = (game.Managers[0], game.Managers[1]);
        for (var i = 0; i < 36; i++)
            Assert.NotNull(game.Finances.Notify(a, $"A {i}"));
        for (var i = 0; i < 4; i++)
            Assert.NotNull(game.Finances.Notify(b, $"B {i}"));
        Assert.Equal(40, game.Finances.MessagesStored);
        game.OnMainMenu(a, isReturn: false);
        game.OnMainMenu(b, isReturn: false);

        Assert.Null(game.Finances.Notify(a, "zu viel"));
        Assert.Null(game.Finances.Notify(b, "zu viel"));
        Assert.Null(game.Finances.RequestLoan(0, 1, 100_000));
        Assert.Equal(FinanceModule.MessageCapacity, game.Finances.MessagesStored);
        Assert.False(a.HasNewMessage); // kein Platz, kein Kennzeichen (Datei 0x4B544 springt vor 0x4B5E6)
        Assert.False(b.HasNewMessage);
    }

    /// <summary>
    /// Auch eine Meldung der Poolschleife am Saisonende braucht einen freien Satz (Datei 0x4B544 springt vor den Aufruf der Leiste 0x4B5C7): Bei
    /// vollem Speicher erscheint sie nicht, der Datumswurf ist trotzdem gezogen (0x4B33E).
    /// </summary>
    [Fact]
    public void FullStore_DropsMessageShownAtOnce()
    {
        var game = TwoManagers();
        var a = game.Managers[0];
        Assert.NotNull(game.Finances.Notify(a, showNow: true, ["sofort"]));
        Assert.Equal(0, game.Finances.MessagesStored);
        for (var i = 0; i < FinanceModule.MessageCapacity; i++)
            Assert.NotNull(game.Finances.Notify(a, $"A {i}"));
        var before = game.OriginalRandom.Capture();
        Assert.Null(game.Finances.Notify(a, showNow: true, ["zu viel"]));
        Assert.NotEqual(before, game.OriginalRandom.Capture());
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
        p.SetNotice(ContractNotice.Offered);
        q.SetNotice(ContractNotice.Offered);
        var offerP = game.Finances.NotifyAbout(a, p, "Spieler P bietet Ihnen an", "zu verlängern.")!;
        var offerQ = game.Finances.NotifyAbout(a, q, "Spieler Q bietet Ihnen an", "zu verlängern.")!;
        for (var i = 0; i < 5; i++)
            Day(game);
        Assert.Contains(offerP, game.Finances.Inbox(a));
        Assert.Contains(offerQ, game.Finances.Inbox(a));

        game.Finances.RemoveMessagesOf(p);
        Assert.DoesNotContain(offerP, game.Finances.Inbox(a));
        Assert.Contains(offerQ, game.Finances.Inbox(a));

        q.SetNotice(ContractNotice.None); // Angebot erledigt (angenommen, verfallen): Tageslauf räumt die Meldung
        Day(game);
        Assert.DoesNotContain(offerQ, game.Finances.Inbox(a));
    }

    private static Message Make(int day, string text, int season = 0) =>
        new() { Kind = MessageKind.Info, Day = day, Season = season, Lines = [text] };

    /// <summary>Gezeigte Folge (erster Satz zuerst); der Posteingang führt sie umgekehrt.</summary>
    private static IEnumerable<string> Shown(IEnumerable<Message> inbox) => inbox.Reverse().Select(m => m.Lines[0]);

    /// <summary>
    /// [ORIGINAL] Tauschsortierung 0x4B127, nicht stabil: Der höhere Schlüssel in Satz 3 tauscht mit Satz 0, „A“ landet hinter den beiden
    /// anderen; ohne höheren Schlüssel bleibt die Satzfolge gleicher Schlüssel.
    /// </summary>
    [Fact]
    public void Sort_SwapsRecords_LikeOriginal()
    {
        List<Message> inbox = [Make(12, "C"), Make(10, "D"), Make(10, "B"), Make(10, "A")];
        FinanceModule.SortInbox(inbox);
        Assert.Equal(["C", "B", "D", "A"], Shown(inbox));
        FinanceModule.SortInbox(inbox);
        Assert.Equal(["C", "B", "D", "A"], Shown(inbox));
    }

    /// <summary>
    /// [ORIGINAL] Geordnet wird nur unmittelbar vor den Menüs eines Tages (Datei 0x54EA9), nicht beim Tageswechsel der Finanzen: Eine
    /// neue Meldung steht bis dahin im ersten freien Satz hinter den alten. Tage ohne Menü und Tage der WM-Schleife ordnen nicht.
    /// </summary>
    [Fact]
    public void Sort_OnlyBeforeMenus()
    {
        var game = TwoManagers();
        var a = game.Managers[0];
        var inbox = game.Finance(a).WritableInbox;
        inbox.Add(Make(1, "alt"));
        Assert.NotNull(game.Finances.Notify(a, "neu 1"));
        Assert.NotNull(game.Finances.Notify(a, "neu 2"));
        foreach (var m in inbox.Where(m => m.Lines[0] != "alt").ToList())
            inbox[inbox.IndexOf(m)] = Make(20, m.Lines[0]);
        string[] unsorted = ["alt", "neu 1", "neu 2"];

        game.AdvanceFinanceTo(game.Finances.FinanceDay + 1);
        Assert.Equal(unsorted, Shown(inbox));
        var days = Enumerable.Range(1, 200).ToList();
        Assert.False(game.HasMainPathMenus(days.First(d => SeasonCalendar.Events(d) == DayEvents.None)));
        Assert.False(game.HasMainPathMenus(SeasonCalendar.ClubSeasonEnd + 1));
        Assert.False(game.HasMainPathMenus( // Ereignis ohne Managerspiel: kein Menü (Datei 0x54EA0)
            days.First(d => SeasonCalendar.Events(d) == DayEvents.EuropeanCup && !game.Seasons.ManagerPlaysOn(d))));
        Assert.True(game.HasMainPathMenus(days.First(d => SeasonCalendar.Events(d).HasFlag(DayEvents.League))));

        game.Finances.SortMessages();
        Assert.Equal(["neu 1", "neu 2", "alt"], Shown(inbox)); // i = 0 tauscht mit Satz 1, i = 1 mit Satz 2
    }

    /// <summary>
    /// [ORIGINAL] Der Schlüssel +1 kennt keine Saison (Datei 0x4B184–0x4B191): Eine Meldung aus dem April bleibt nach dem Saisonwechsel
    /// vor denen vom September (Verlauf FILE84 TAG02: Schlüssel 217 in Satz 0, Schlüssel 4 ab Satz 2). Ab Tageszähler 255 ist der
    /// Schlüssel gleich (Datei 0x4B581–0x4B587), die Reihenfolge bleibt.
    /// </summary>
    [Fact]
    public void Sort_IgnoresSeason_AndCapsKey()
    {
        List<Message> inbox = [Make(3, "September", 1994), Make(216, "April", 1993), Make(254, "gekappt", 1993), Make(286, "Sommer", 1993)];
        FinanceModule.SortInbox(inbox);
        Assert.Equal(["Sommer", "gekappt", "April", "September"], Shown(inbox));
    }

    /// <summary>
    /// Mehrsaisonprobe (vier Saisonwechsel, passiver und aktiver Manager): der Speicher überschreitet nie 40 Plätze, Meldungen
    /// ohne Spieler liegen nie länger als drei Tage, stehen in den Menüs des Hauptwegs nach ihrem Schlüssel geordnet, Verweise auf Manager
    /// und Kaderspieler finden im geladenen Stand ihr Gegenstück, und Sichern/Laden ändert nichts.
    /// </summary>
    [Fact]
    public void MultiSeason_FourChanges_StoreStaysWithinLimits()
    {
        var game = TwoManagers(5);
        var active = game.Managers[1];
        var firstSeason = game.Season;
        var (posted, sorted, references) = (0, 0, 0);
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
                // Halt mit Menüs im Hauptweg: gezeigte Folge nach dem Schlüssel absteigend (Datei 0x54EA9)
                if (game.IsListChangeDay(game.CurrentDay) && game.Seasons.Phase == SeasonPhase.Running)
                    foreach (var keys in game.Managers.Select(m => game.Finances.Inbox(m).Select(x => Math.Min(x.Day + 1, 255)).ToList()))
                    {
                        Assert.Equal(keys.Order(), keys);
                        sorted += keys.Count > 1 ? 1 : 0;
                    }
            }
            posted = MessageLog.For(game).All.Count;
            references += CheckReferences(game);
            TestSeason.KeepSquad(game, game.Managers[0]);
            TestSeason.KeepSquad(game, active);
            game.Seasons.StartNextSeason();
        }
        Assert.Equal(firstSeason + 4, game.Season);
        Assert.True(posted > FinanceModule.MessageCapacity, $"nur {posted} Nachrichten in vier Saisons");
        Assert.True(sorted > 20, $"nur {sorted} Halte mit mehreren Nachrichten");
        Assert.True(references > 0, "keine Kaderverweise geprüft");

        var saved = SaveGame.Save(game);
        var loaded = SaveGame.Load(saved);
        Assert.True(loaded.Success, loaded.Error);
        Assert.Equal(saved, SaveGame.Save(loaded.Game!));
    }

    /// <summary>Verweise in den geladenen Stand (wie nach einem Rücksprung): Manager und Kaderspieler finden ihr Gegenstück.</summary>
    private static int CheckReferences(GameState game)
    {
        var loaded = SaveGame.Load(SaveGame.Save(game)).Game!;
        var players = 0;
        for (var m = 0; m < game.Managers.Count; m++)
        {
            Assert.Same(loaded.Managers[m], loaded.Find(game.Managers[m]));
            var squad = loaded.Clubs[game.Managers[m].ClubIndex].Players;
            foreach (var (old, i) in game.Clubs[game.Managers[m].ClubIndex].Players.Select((p, i) => (p, i)))
            {
                Assert.Same(squad[i], loaded.Current(old));
                players++;
            }
        }
        return players;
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
