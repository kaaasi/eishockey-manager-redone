using System.Globalization;
using EishockeyManager.Core;
using EishockeyManager.Formats;

namespace EishockeyManager.Core.Tests;

/// <summary>
/// Texte des Spiels hängen nicht von der Spracheinstellung des Systems ab: das Original zeigt Beträge immer
/// mit Punkt als Tausendertrenner („1.234.567 DM“).
/// </summary>
public class KulturTests
{
    [Theory]
    [InlineData("de-DE")]
    [InlineData("en-US")]
    [InlineData("fr-FR")]
    [InlineData("de-CH")]
    public void CompensationMessage_SameInEveryCulture(string culture)
    {
        var renewal = new ContractRenewal(new Player { Name = "X", Role = PlayerRole.Forward }, Stays: false, Compensation: 1_234_567);
        var before = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(culture);
            Assert.Equal(["Sie erhalten eine", "Ablösesumme von", "1.234.567 DM"], renewal.Messages[1]);
        }
        finally
        {
            CultureInfo.CurrentCulture = before;
        }
    }
}
