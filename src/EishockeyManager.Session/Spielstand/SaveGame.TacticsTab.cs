using System.Text.Json.Nodes;

namespace EishockeyManager.Core;

public static partial class SaveGame
{
    /// <summary>
    /// [REMAKE] Umrechnung 81 → 82 des gewählten Blockreiters je Zug. In Ständen der Stufe 81 zählte im Spiel immer Block 1, der angesehene Reiter
    /// stand aber schon im Stand. Jetzt zählt der gewählte Block: Hat er keinen Einsatz, wird Reiter 1 gewählt, sonst spielte das Team
    /// nach dem Laden ohne Einsatz.
    /// </summary>
    private static JsonNode? FirstTabIfEmpty(JsonNode? tabs, SaveTree tree)
    {
        var managers = tree.Objects("Manager");
        var clubs = tree.Objects("Club");
        var tactics = tree.Objects("Tactics");
        var items = tabs!["items"]!.AsArray();
        for (var turn = 0; turn < items.Count; turn++)
            if (TacticsOf(turn) is { } own && items[turn]!.GetValue<int>() is > 0 and < Tactics.Blocks and var block
                && Enumerable.Range(block * Tactics.Situations, Tactics.Situations).All(i => own["_effort"]!["items"]![i]!.GetValue<int>() == 0))
                items[turn] = 0;
        return tabs;

        JsonNode? TacticsOf(int turn)
        {
            if (turn == GameState.NationalCoachTurn)
                return Resolve(tree.Objects("NationalCoach").FirstOrDefault()?["Tactics"] ?? tree.Objects("GameState")[0]["_vacantNationalTactics"]);
            var club = turn < managers.Count ? managers[turn]["ClubIndex"]!.GetValue<int>() : -1;
            return Resolve(clubs.FirstOrDefault(c => c["Index"]!.GetValue<int>() == club)?["Tactics"]);
        }

        JsonNode? Resolve(JsonNode? node) =>
            node?["$ref"] is { } id ? tactics.First(t => t["$id"]!.GetValue<int>() == id.GetValue<int>()) : node;
    }
}
