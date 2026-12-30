namespace EishockeyManager.Core;

/// <summary>
/// Ankündigung eines Spielers im letzten Vertragsjahr (Posteingang, Texte aus em.exe). Gilt bis zum Saisonwechsel.
/// </summary>
public enum ContractNotice
{
    /// <summary>Noch nichts angekündigt.</summary>
    None,

    /// <summary>„… bietet Ihnen an, von 1 auf n Jahre zu verlängern.“</summary>
    Offered,

    /// <summary>„… kündigt an, daß er seinen Vertrag nicht mehr verlängern wird.“ – nicht verhandlungsbereit.</summary>
    Refused,

    /// <summary>Wie <see cref="Refused"/>, setzt sich aber mit Ablauf des Vertrages zur Ruhe.</summary>
    Retiring,
}
