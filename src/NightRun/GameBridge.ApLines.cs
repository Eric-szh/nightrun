using System.Collections.Generic;
using NightRun.Rules;

namespace NightRun
{

    internal static partial class GameBridge
    {

        private const int ApPerLine = 3;


        internal static string ApItem(string nameKey, int ap) { return ApItem(new AttackWays.Way(nameKey, ap)); }
        internal static string ApItem(AttackWays.Way way) { return Loc.T("nightrun.tip.ap_item", BattleView.ModeWord(way.Mode, way.NameKey), way.Ap); }


        internal static List<string> ApLines(List<AttackWays.Way> ways)
        {
            var lines = new List<string>();
            for (int i = 0; i < ways.Count; i++)
            {
                string item = ApItem(ways[i]);
                if (i % ApPerLine == 0) lines.Add(item);
                else lines[lines.Count - 1] = Loc.T("nightrun.tip.ap_join", lines[lines.Count - 1], item);
            }
            if (lines.Count > 0) lines[lines.Count - 1] = Loc.T("nightrun.tip.ap_suffix", lines[lines.Count - 1]);
            return lines;
        }
    }
}
