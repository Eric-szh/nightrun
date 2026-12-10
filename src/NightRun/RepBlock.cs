using System.Collections.Generic;
using NightRun.Rules;
using TMPro;
using UnityEngine;

namespace NightRun
{




    internal static class RepBlock
    {
        private const float HeadH = 26f, RowH = 20f, PadB = 6f;


        internal static string LastText = "";


        public static float Draw(RectTransform parent, float x, float y, float w, RepTrip trip)
        {
            LastText = "";
            if (parent == null || trip == null || trip.Final.Count == 0) return 0f;
            var keys = new List<string>(trip.Final.Keys);
            keys.Sort((a, b) => string.CompareOrdinal(a, b));
            float h = HeadH + keys.Count * RowH + PadB;
            Ui.Box(parent, x, y, w, h, Ui.Panel);
            Ui.Text(parent, x + 10f, y + 4f, w - 20f, 22f, 15f, TextAlignmentOptions.Left, Ui.Cyan, Loc.T("nightrun.rep.block_title"));
            var parts = new List<string>();
            float ry = y + HeadH;
            foreach (string f in keys)
            {
                int v = trip.Final[f];
                bool capped = trip.Capped.Contains(f) || trip.GainCapped.Contains(f) || trip.Final[f] < 0 && trip.Final[f] <= -trip.LossCap;
                string num = (v > 0 ? "+" : v < 0 ? "-" : "") + Mathf.Abs(v) + (capped ? Loc.T("nightrun.rep.block_capped") : "");
                Ui.Text(parent, x + 10f, ry, w * 0.45f, RowH, 14f, TextAlignmentOptions.Left, Ui.White, Aftermath.FactionName(f));
                Ui.Text(parent, x + w * 0.45f, ry, w * 0.55f - 10f, RowH, 14f, TextAlignmentOptions.Right, v > 0 ? Ui.Good : capped ? Ui.Warn : Ui.Bad, num);
                parts.Add(Aftermath.FactionName(f) + " " + num);
                ry += RowH;
            }
            LastText = string.Join("；", parts.ToArray());
            return h;
        }


        public static string Sig(RepTrip trip)
        {
            if (trip == null || trip.Final.Count == 0) return "";
            var parts = new List<string>();
            foreach (var kv in trip.Final) parts.Add(kv.Key + kv.Value + (trip.Capped.Contains(kv.Key) || trip.GainCapped.Contains(kv.Key) || kv.Value < 0 && kv.Value <= -trip.LossCap ? "c" : ""));
            parts.Sort(string.CompareOrdinal);
            return string.Join(",", parts.ToArray());
        }
    }
}
