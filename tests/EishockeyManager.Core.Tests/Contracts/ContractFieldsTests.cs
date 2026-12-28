using EishockeyManager.Formats;

namespace EishockeyManager.Core.Tests;

/// <summary>
/// Felder des Verhandlungsfensters 0x4A1DB. Die Erwartungen der Tabelle hat <c>tools/reverse-engineering/abweichungen/vertragsfenster.py</c>
/// aus den Bytes von em.exe gerechnet: Wert(Gehalt) 9.000 Drittel, Faktor 100, Rest der Saison 98 %, Alter 25.
/// </summary>
public class ContractFieldsTests
{
    private static ContractFields Enter(ContractFields fields, string input, bool afterSeason, int level)
    {
        if (input.Length == 0)
            return fields;
        int? value = input.Length > 1 ? int.Parse(input[1..], System.Globalization.CultureInfo.InvariantCulture) : null;
        return input[0] == 'L'
            ? fields.EnterYears(value, y => ContractRules.DemandThirds(9_000, 100, 98, y, afterSeason, 25, fields.SlotSalaryThirds), level < 5, afterSeason)
            : fields.EnterSalary(value);
    }

    /// <summary>
    /// L = Laufzeit, G = Gehalt in DM, ohne Zahl eine leere Eingabe. „fragt“: 0x49A3B entscheidet über die genannten Werte, sonst steht der
    /// Vertrag damit ohne Zufall.
    /// </summary>
    [Theory]
    [InlineData(false, 3, 2, 9_000, "", "", "steht", 2, 9_000)]
    [InlineData(false, 3, 2, 9_001, "", "", "steht", 2, 9_001)]
    [InlineData(false, 3, 2, 9_000, "G", "", "steht", 2, 9_000)]
    [InlineData(false, 3, 2, 9_001, "G", "", "steht", 2, 9_001)]
    [InlineData(false, 3, 2, 9_000, "G3000", "", "steht", 2, 9_000)]
    [InlineData(false, 3, 2, 9_001, "G3000", "", "fragt", 2, 9_000)]
    [InlineData(false, 3, 2, 9_001, "G3001", "", "steht", 2, 9_003)]
    [InlineData(false, 3, 2, 9_000, "G0", "", "fragt", 2, 9_000)]
    [InlineData(false, 3, 2, 9_000, "L0", "", "steht", 2, 9_090)]
    [InlineData(false, 5, 2, 9_000, "L0", "", "steht", 2, 9_000)]
    [InlineData(false, 3, 2, 9_000, "L0", "G0", "steht", 2, 9_000)]
    [InlineData(false, 3, 2, 9_000, "L0", "G3500", "fragt", 2, 10_500)]
    [InlineData(false, 3, 2, 9_000, "L", "", "steht", 2, 9_000)]
    [InlineData(false, 3, 2, 9_001, "L", "G", "steht", 2, 9_001)]
    [InlineData(false, 3, 2, 9_000, "L1", "", "kürzer", 1, 0)]
    [InlineData(false, 3, 2, 9_000, "L5", "", "länger", 5, 0)]
    [InlineData(false, 3, 2, 9_000, "L3", "G", "fragt", 3, 9_000)]
    [InlineData(true, 3, 1, 9_000, "", "", "steht", 1, 9_000)]
    [InlineData(true, 3, 1, 9_000, "L3", "", "steht", 3, 16_002)]
    [InlineData(true, 3, 1, 9_000, "L3", "L", "steht", 3, 16_002)]
    [InlineData(true, 3, 1, 9_000, "L3", "G", "steht", 3, 16_002)]
    [InlineData(true, 5, 1, 9_000, "L3", "G", "steht", 3, 16_002)]
    [InlineData(true, 3, 1, 9_000, "L3", "G3000", "fragt", 3, 9_000)]
    [InlineData(true, 3, 1, 9_000, "L0", "", "steht", 0, 11_544)]
    public void Settle_LikeOriginal(bool afterSeason, int level, int years, int salary, string first, string second, string expected,
        int expectedYears, int expectedSalary)
    {
        var fields = Enter(Enter(ContractFields.Open(years, salary), first, afterSeason, level), second, afterSeason, level);

        var (result, newYears, newSalary) = fields.Settle();

        Assert.Equal(expected, result switch
        {
            null => "fragt",
            NegotiationResult.Accepted => "steht",
            NegotiationResult.TooShort => "kürzer",
            NegotiationResult.TooLong => "länger",
            _ => result.ToString(),
        });
        Assert.Equal(expectedYears, newYears);
        if (expectedSalary != 0)
            Assert.Equal(expectedSalary, newSalary);
    }
}
