using System.Buffers.Binary;
using EishockeyManager.Formats;

namespace EishockeyManager.Core;

public sealed partial class SquadModule
{
    /// <summary>
    /// [ORIGINAL] Trainingsplan DGROUP 0xA8A1 + 28 · Manager, Einheit Tag · 4 + Einheit, Wert = Art (FILE05: Standardplan wie
    /// <see cref="TrainingPlan.Prepare"/>). Preisindex DGROUP 0x2BC (an allen Ständen 100). [APPROX] Die Preisstufe bleibt aus dem
    /// Nachspielen (Liga beim Spielstart).
    /// </summary>
    internal void ApplyTraining(OriginalSaveGame save, int m)
    {
        var plan = _game.Managers[m].Training;
        var units = save.Block("A8A1").AsSpan(28 * m, 28);
        for (var day = 0; day < TrainingPlan.Days; day++)
            for (var unit = 0; unit < TrainingPlan.UnitsPerDay; unit++)
                plan[day, unit] = (TrainingKind)Math.Min((int)units[day * TrainingPlan.UnitsPerDay + unit], TrainingPlan.Kinds - 1);
        plan.PriceIndex = BinaryPrimitives.ReadInt32LittleEndian(save.Block("02BC"));
    }

    /// <summary>
    /// [ORIGINAL] Taktik des Managervereins: Modi DGROUP 0xA6FB (Einsatz), 0xA707 (Angriff), 0xA701 (Reihenwechsel) je Manager; Werte
    /// 0xCAE9 + 0x30 · Manager (Einsatz, Block · 6 + Spielstand) und + 0x18 (Angriff); Minuten 0xCC43 + 8 · Manager + 4 · Teil + Reihe
    /// (Feld 0 Abwehr, 1 Sturm; re-geld.md); „automatisch aufstellen“ 0x375 + 2 · Manager (re-runde-14.md, Taktik 375h).
    /// FILE24/FILE40: Block 0 trägt die Werte der Automatik, Blöcke 1–3 stehen auf 0.
    /// </summary>
    internal void ApplyTactics(OriginalSaveGame save, Club club, int m)
    {
        ApplyTacticValues(save, club.Tactics, m);
        // [ORIGINAL] nach dem Laden gilt das gesicherte Byte 0x376 + 2 · m. Laden setzt den Tageslauf 0x54C9F am Schleifenkopf
        // fort (Datei 0x54CC2 → 0x54CEE), der am Ereignistag vor den Managerzügen 0x375 := 0x376 zurückholt und mit 0x426BC neu
        // aufstellt (Datei 0x54D84–0x54D9E). Ein Umschalten im gesicherten Zug (0x375 ≠ 0x376: FILE06, FILE24, FILE32) ist damit
        // verworfen (FILE24 → FILE25, FILE47 „beim erneuten Laden wieder eingesetzt“). [APPROX] Lädt der Stand an einem Tag ohne
        // Ereignis mit Menü (0x54EA0, [bp-0x1A]), zeigt das Original bis zum nächsten Ereignistag noch 0x375; nicht nachgebildet.
        // Der Import bildet das Laden nach, nicht das Weiterspielen in derselben Sitzung. FILE72
        // (Manager 1: 0x375/0x376 = 0/1, Reihentausch) → FILE73 (0/0, Tausch bleibt) ist ohne Laden entstanden: Nach einem Laden
        // holte der Schleifenkopf 0x376 = 1 zurück und stellte neu auf (Datei 0x54D84–0x54D9E), der Spieltag sicherte dann 0x376 = 1
        // (Datei 0x54FDC). Beleg ZusehenRestAufstellungTests.
        ApplyAutoLineupSetting(save, club, m);
    }

    /// <summary>
    /// Gesicherte Einstellung „automatisch aufstellen“ 0x376 + 2 · m. [ORIGINAL] Auch im Modus „nur Weltkugel“: Der Tageslauf 0x07169 stellt Satz
    /// 0 nach dem Training neu auf (Datei 0x07C07 → 0x426BC; file80-weltkugel TAG06 → TAG07: Poolplatz 102 verdrängt 103).
    /// </summary>
    internal void ApplyAutoLineupSetting(OriginalSaveGame save, Club club, int m)
    {
        club.SetAutoLineupEnabled(save.Block("0375")[2 * m + 1] != 0);
        _game.Managers[m].SetAutoLineupEnabled(club.AutoLineupEnabled); // A936: Einstellung des Managers (Squad.AutoLineup.Manager.cs)
    }

    /// <summary>Modi, Werte und Minuten des Satzes <paramref name="m"/> (0–3 Manager, 5 Bundestrainer).</summary>
    internal static void ApplyTacticValues(OriginalSaveGame save, Tactics tactics, int m)
    {
        tactics.EffortMode = (TacticMode)Math.Min((int)save.Block("A6FB")[m], 2);
        tactics.AttackMode = (TacticMode)Math.Min((int)save.Block("A707")[m], 2);
        tactics.LineChange = (LineChangeMode)Math.Min((int)save.Block("A701")[m], (int)LineChangeMode.FullyManual);
        var values = save.Block("CAE9").AsSpan(0x30 * m, 0x30);
        for (var b = 0; b < Tactics.Blocks; b++)
        {
            // Erst leeren, dann Grundwert, dann Zuschläge: die Grenzen hängen jeweils von den anderen Feldern ab.
            for (var i = 0; i < Tactics.Situations; i++)
            {
                tactics.SetEffort(b, (ScoreSituation)i, 0);
                tactics.SetAttack(b, (ScoreSituation)i, 0);
            }
            for (var i = 0; i < Tactics.Situations; i++)
            {
                tactics.SetEffort(b, (ScoreSituation)i, values[6 * b + i]);
                tactics.SetAttack(b, (ScoreSituation)i, values[0x18 + 6 * b + i]);
            }
        }
        var minutes = save.Block("CC43").AsSpan(8 * m, 8);
        for (var part = 0; part < 2; part++)
            for (var line = 0; line < Lineup.Blocks; line++)
                tactics.SetMinutes(line, part == 1, 0);
        for (var part = 0; part < 2; part++)
            for (var line = 0; line < Lineup.Blocks; line++)
                tactics.SetMinutes(line, part == 1, minutes[4 * part + line]);
        tactics.KeepSavedMinuteQuota(save.Block("CC73").AsSpan(8 * m, 8));
    }

    /// <summary>[ORIGINAL] DGROUP 0xCAE3 + Zug: gewählter Block des Taktikbildschirms (Squad.Tactics.cs).</summary>
    internal void ApplyTacticsBlocks(OriginalSaveGame save)
    {
        var blocks = save.Block("CAE3");
        for (var turn = 0; turn < blocks.Length; turn++)
            SetTacticsBlockOfTurn(turn, blocks[turn]);
    }
}
