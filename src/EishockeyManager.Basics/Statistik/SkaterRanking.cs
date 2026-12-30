namespace EishockeyManager.Core;

/// <summary>Sortierung der Feldspieler in „Die besten …“ (Knöpfe TORSCH., VORLEGER, SCORER; Texte DGROUP 0x6B1 ff.).</summary>
public enum SkaterRanking
{
    /// <summary>„TORSCH.“: nur Tore.</summary>
    Goals = 0,

    /// <summary>„VORLEGER“: nur Vorlagen.</summary>
    Assists = 1,

    /// <summary>„SCORER“: Tore + Vorlagen (Vorgabe, auch für die Einzelprämie).</summary>
    Scorer = 2,
}
