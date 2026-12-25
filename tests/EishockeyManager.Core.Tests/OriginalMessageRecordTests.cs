using System.Text;

namespace EishockeyManager.Core.Tests;

/// <summary>Kopf und Datumszeile eines Nachrichtensatzes DGROUP 0xD294 (<see cref="OriginalImport.ReadMessage"/>), ohne Originaldaten.</summary>
public sealed class OriginalMessageRecordTests
{
    private static byte[] Record(byte key, string text)
    {
        var record = new byte[OriginalImport.MessageRecordLength];
        (record[0], record[1]) = (0x38, key);
        Encoding.ASCII.GetBytes(text).CopyTo(record, 3);
        return record;
    }

    /// <summary>
    /// Ab Tageszähler 255 ist der Schlüssel abgeschnitten (Datei 0x4B581–0x4B587): Es gilt der Tag der Datumszeile, das Datum liegt nicht
    /// zurück. Knapp darunter gilt der Schlüssel, und der Abstand zum Datum ist der Wurf random(0, 3).
    /// </summary>
    [Fact]
    public void Key255_DayFromDateLine()
    {
        const int day = 286; // hinter dem abgeschnittenen Schlüssel
        var cut = OriginalImport.ReadMessage(Record(255, $"{SeasonCalendar.FormatShort(day, 1993)}^Der Stadion-Ausbau^ist fertig.^"));
        Assert.Equal((day, 0, 1993), (cut.Day, cut.DateBack, cut.Season));
        Assert.Equal(["Der Stadion-Ausbau", "ist fertig."], cut.Lines);

        var full = OriginalImport.ReadMessage(Record(254, $"{SeasonCalendar.FormatShort(251, 1993)}^Text^"));
        Assert.Equal((253, 2, 1993), (full.Day, full.DateBack, full.Season));
    }

    /// <summary>Satz und Nachricht gehören nur bei gleichem Tag, Text, Saison und Datum zusammen; ohne Datumszeile zählen Tag und Text.</summary>
    [Fact]
    public void Matches_ComparesSeasonAndDate()
    {
        var record = new OriginalMessage(40, 2, 1994, ["Text"]);
        Message Make(int day = 40, int back = 2, int season = 1994, string text = "Text") =>
            new() { Kind = MessageKind.Info, Day = day, DateBack = back, Season = season, Lines = [text] };
        Assert.True(record.Matches(Make()));
        Assert.False(record.Matches(Make(season: 1993)));
        Assert.False(record.Matches(Make(back: 1)));
        Assert.False(record.Matches(Make(day: 41)));
        Assert.False(record.Matches(Make(text: "Anderer")));
        Assert.True(new OriginalMessage(40, 0, null, ["Text"]).Matches(Make(back: 1, season: 1990)));
    }
}
