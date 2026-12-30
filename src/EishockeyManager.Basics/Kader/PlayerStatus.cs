namespace EishockeyManager.Core;

/// <summary>Status eines Spielers in den Listen „Aufstellung“, „Verträge“ (Spalte STATUS).</summary>
public enum PlayerStatus
{
    /// <summary>„IM TEAM“ – in der Aufstellung.</summary>
    InTeam,

    /// <summary>„RESERVE“ – im Kader, aber nicht aufgestellt.</summary>
    Reserve,

    /// <summary>„VERL.“ – verletzt.</summary>
    Injured,

    /// <summary>„GESP.“ – gesperrt.</summary>
    Suspended,
}

/// <summary>Tendenz eines Spielers („Fallend.“, „Konstant.“, „Steigend.“).</summary>
public enum PlayerTrend
{
    Falling,
    Constant,
    Rising,
}
