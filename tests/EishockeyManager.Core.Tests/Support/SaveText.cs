using System.Text;
using System.Text.Json.Nodes;
using EishockeyManager.Core;

namespace EishockeyManager.Core.Tests;

/// <summary>
/// Spielstand mit absichtlich geändertem Inhalt und passender Prüfsumme: So prüft ein Test, was der Leser zu diesem Inhalt sagt, und
/// nicht nur, dass die Prüfsumme die Änderung bemerkt.
/// </summary>
internal static class SaveText
{
    public static byte[] Sealed(string text)
    {
        var data = Encoding.UTF8.GetBytes(text);
        SaveGame.Seal(data);
        return data;
    }

    public static byte[] Sealed(JsonNode root) => Sealed(root.ToJsonString());
}
