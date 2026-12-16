namespace EishockeyManager.Core;

/// <summary>Nachrichtenspeicher DGROUP 0xD294 (24 Sätze zu 0x71 Byte) aus dem importierten Stand.</summary>
/// <remarks>
/// [ORIGINAL] Eine neue Nachricht belegt den ersten Satz mit +0 = 0 (0x4B101); Löschen (0x4B270) und Ablauf der Restlaufzeit (Datei
/// 0x54F39–0x54F5D) setzen nur die ersten Bytes auf 0, der Text dahinter bleibt; der Tageslauf ordnet die Sätze durch Tauschen
/// (0x4B127). Satzfolge und Reste früherer Texte (FILE20–FILE48, Verlauf FILE52) sind damit Geschichte des Speichers, die das
/// Remake nicht führt: Es hält je Manager einen Posteingang. Der Import hält den Block und einen Abdruck der übernommenen
/// Nachrichten fest; der Export schreibt den Block unverändert, solange die Posteingänge diesem Abdruck gleichen.
/// [APPROX] Sobald sich eine Nachricht ändert (neu, gelöscht, gealtert), schreibt der Export die offenen Nachrichten ab Satz 0 wie
/// bisher; Reste und Satzfolge des Originals bildet das Remake dann nicht nach.
/// </remarks>
public sealed partial class GameState
{
    /// <summary>Block 0xD294 des importierten Stands.</summary>
    private byte[]? _messageResidue;

    /// <summary>Abdruck der Posteingänge nach dem Import (<see cref="InboxPrint"/>).</summary>
    private string? _messageResiduePrint;

    /// <summary>Import: Block und Abdruck der übernommenen Nachrichten festhalten.</summary>
    private void KeepMessageResidue(byte[] block)
    {
        _messageResidue = block.ToArray();
        _messageResiduePrint = InboxPrint();
    }

    /// <summary>Block des Imports, wenn die Posteingänge seither unverändert sind, sonst null.</summary>
    private byte[]? UnchangedMessageResidue() =>
        _messageResidue is { } residue && _messageResiduePrint == InboxPrint() ? residue : null;

    /// <summary>Abdruck aller Posteingänge: je Nachricht Manager, Art, Saison, Tag, Restlaufzeit, erledigt, Spieler und Text.</summary>
    private string InboxPrint() => string.Join("\n", Managers.SelectMany((manager, m) => Finance(manager).Inbox.Select(message =>
        $"{m}|{message.Kind}|{message.Season}|{message.Day}|{message.DaysLeft}|{message.Done}|{message.Player?.Name}|{string.Join("^", message.Lines)}")));
}
