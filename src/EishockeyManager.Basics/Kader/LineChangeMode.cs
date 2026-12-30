namespace EishockeyManager.Core;

/// <summary>Torwartwechsel (Taktik oben links): „AUTOM.“ oder „MANUELL“.</summary>
public enum GoalieMode
{
    Auto,
    Manual,
}

/// <summary>Linienwechsel-Modi in der Reihenfolge des Originals (Texte aus em.exe).</summary>
public enum LineChangeMode
{
    /// <summary>„Automatisch“</summary>
    Automatic,

    /// <summary>„Spiel nur mit 2 Reihen“</summary>
    TwoLinesOnly,

    /// <summary>„Energiestärkster Block“</summary>
    StrongestBlock,

    /// <summary>„Nach Gegnerreihe“</summary>
    ByOpponentLine,

    /// <summary>„Minuten-Vorgabe (s.u.)“ – Minuten je Reihe in den Feldern darunter.</summary>
    MinutesPreset,

    /// <summary>„Voll manuell“</summary>
    FullyManual,
}

/// <summary>Einstellung von Einsatz und Angriff: „AUTOM.“, „SEMI“, „MANUELL“.</summary>
public enum TacticMode
{
    Auto,
    Semi,
    Manual,
}

/// <summary>Spielstände, für die Einsatz und Angriff eingestellt werden (Zeilen der Taktik).</summary>
public enum ScoreSituation
{
    /// <summary>„Grundwert“</summary>
    Base,

    /// <summary>„hohe Führung“</summary>
    HighLead,

    /// <summary>„knappe Führung“</summary>
    NarrowLead,

    /// <summary>„Unentschieden“</summary>
    Tied,

    /// <summary>„knapper Rückstand“</summary>
    NarrowDeficit,

    /// <summary>„hoher Rückstand“</summary>
    HighDeficit,
}
