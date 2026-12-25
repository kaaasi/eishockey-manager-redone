using System.Text;
using EishockeyManager.UI.Screens;
using EishockeyManager.UI.Screens.Competitions;
using EishockeyManager.UI.Screens.Live;
using EishockeyManager.UI.Screens.ManagerArea;
using EishockeyManager.UI.Screens.SaveLoad;
using EishockeyManager.UI.Screens.Statistics;
using EishockeyManager.UI.Screens.Team;

namespace EishockeyManager.UI.BugReport;

/// <summary>
/// [REMAKE] Deutscher Name des Fensters für Ordner und Text eines Berichts, möglichst wie auf dem Bildschirm oder der Menükachel. Einzige Stelle
/// der Zuordnung; ein Test verlangt für jeden Bildschirm einen Eintrag.
/// </summary>
public static class BugReportScreens
{
    /// <summary>Höchstlänge des Namens im Ordner.</summary>
    public const int MaxFolderLength = 40;

    /// <summary>Name der Meldung vor dem ersten Bildschirm, solange der Spielordner fehlt (<see cref="GameFolderNotice"/>).</summary>
    public const string NoGameFolder = "Spielordner fehlt";

    public static IReadOnlyDictionary<Type, string> Names { get; } = new Dictionary<Type, string>
    {
        [typeof(AdvertisingScreen)] = "Werbung",
        [typeof(ClubStatisticsScreen)] = "Totale",
        [typeof(ContractsScreen)] = "Verträge",
        [typeof(CreditsScreen)] = "Abspann",
        [typeof(CupPairingsScreen)] = "WM-Paarungen",
        [typeof(DebCupDrawLiveScreen)] = "DEB-Pokal-Auslosung",
        [typeof(DebCupDrawScreen)] = "DEB-Pokal-Paarungen",
        [typeof(DebCupGamesScreen)] = "DEB-Pokalspiele",
        [typeof(EternalTableScreen)] = "Ewige Tabelle",
        [typeof(EuropeanCupScreen)] = "Europapokal",
        [typeof(FairplayScreen)] = "Fairplay",
        [typeof(FinanceBookScreen)] = "Finanzbuch",
        [typeof(FinanceScreen)] = "Finanzen",
        [typeof(FriendliesScreen)] = "Freundschaftsspiele",
        [typeof(GameOptionsScreen)] = "Einstellungen",
        [typeof(GoalSceneScreen)] = "Torszene",
        [typeof(HighscoreScreen)] = "Highscore",
        [typeof(HistoryScreen)] = "Verein",
        [typeof(InboxScreen)] = "Posteingang",
        [typeof(InfoFileScreen)] = "Infofile",
        [typeof(LeaguePairingsScreen)] = "Ligapaarungen",
        [typeof(LineupScreen)] = "Aufstellung",
        [typeof(LiveInterventionFrame)] = "Live-Spiel",
        [typeof(LiveMatchScreen)] = "Live-Spiel",
        [typeof(LivePenaltyScreen)] = "Penaltyschießen",
        [typeof(MainMenuScreen)] = "Hauptmenü",
        [typeof(MatchDayScreen)] = "Spieltag",
        [typeof(MogelguruScreen)] = "Mogelguru",
        [typeof(NationalLineupScreen)] = "Aufstellung Nationalteam",
        [typeof(NationalSquadScreen)] = "WM-Kader",
        [typeof(PlaceholderScreen)] = "Platzhalter",
        [typeof(PlayerStatisticsScreen)] = "Spieler",
        [typeof(PlayoffGamesScreen)] = "Play-Off-Spiele",
        [typeof(PromotionRoundScreen)] = "Aufstiegsrunde",
        [typeof(SaveLoadScreen)] = "Laden und Sichern",
        [typeof(SeasonEndGameOverScreen)] = "Spielende",
        [typeof(SeasonEndScreen)] = "Saisonende Titelträger",
        [typeof(SeasonEndSummaryScreen)] = "Saisonende",
        [typeof(SeasonEndTrophyScreen)] = "Meisterfoto",
        [typeof(SettingsScreen)] = "Geräteeinstellungen",
        [typeof(SetupScreen)] = "Spielvorbereitung",
        [typeof(StadiumScreen)] = "Stadion",
        [typeof(StrengthScreen)] = "Stärken",
        [typeof(TableScreen)] = "Tabelle",
        [typeof(TacticsScreen)] = "Taktik",
        [typeof(TitleScreen)] = "Titelbild",
        [typeof(TrainingScreen)] = "Training",
        [typeof(TransferScreen)] = "Transfer",
        [typeof(WorldCupKnockoutScreen)] = "WM-Endrundenspiele",
        [typeof(WorldCupScreen)] = "WM",
        [typeof(WorldCupStatisticsScreen)] = "WM-Statistik",
        [typeof(YouthScreen)] = "Jugend",
    };

    /// <summary>
    /// Name des aktiven Bildschirms oder null, wenn keiner aktiv ist; ohne Eintrag der Klassenname ohne „Screen“. Ein Eingriff im Live-Spiel
    /// nennt dazu seinen eigenen Bildschirm („Live-Spiel Aufstellung“). Liest nur Felder, damit es auch nach einem Absturz geht.
    /// </summary>
    /// <param name="host">Oberfläche oder null, solange der Spielordner fehlt.</param>
    public static string? NameOf(ScreenHost? host) => host is null ? NoGameFolder : host.Current is { } screen ? NameOf(screen) : null;

    private static string NameOf(Screen screen)
    {
        var type = screen.GetType();
        var name = Names.TryGetValue(type, out var known) ? known : type.Name.Replace("Screen", "", StringComparison.Ordinal);
        return screen is LiveInterventionFrame frame ? name + " " + NameOf(frame.Inner) : name;
    }

    /// <summary>Name für den Ordner: nur Buchstaben, Ziffern und einzelne Bindestriche, höchstens <see cref="MaxFolderLength"/> Zeichen.</summary>
    public static string FolderPart(string? name)
    {
        var text = new StringBuilder();
        foreach (var c in name ?? "")
        {
            if (char.IsLetterOrDigit(c))
                text.Append(c);
            else if (c is ' ' or '-' && text.Length > 0 && text[^1] != '-')
                text.Append('-');
            if (text.Length == MaxFolderLength)
                break;
        }
        return text.ToString().TrimEnd('-');
    }

    /// <summary>Angabe „Bildschirm“ im Bericht: Klasse, dahinter der Name.</summary>
    internal static string Line(string screen, string? name) => name is null ? screen : $"{screen} ({name})";
}
