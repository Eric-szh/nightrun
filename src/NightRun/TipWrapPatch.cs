using System;
using HarmonyLib;
using NightRun.Rules;

namespace NightRun
{





    [HarmonyPatch(typeof(RichTextBuilder), "Build")]
    internal static class TipWrapPatch
    {
        private static bool _warned;

        private static void Postfix(ref RichText __result)
        {
            try
            {
                RichText r = __result;
                if (r == null || r.richTextForeground == null) return;

                var layers = new[] { r.richTextForeground, r.nakedText, r.richTextStrikethrough, r.richTextUnderline, r.richTextBackground };
                int removed = LineHead.Hang(layers);
                if (layers[0] == r.richTextForeground) return;

                int width = r.recommendedWidth;
                foreach (string line in layers[0].Split('\n')) width = Math.Max(width, LineHead.Width(line));
                __result = new RichText(layers[1], layers[2], layers[3], layers[0], layers[4], width, r.recommendedHeight - removed, r.isTruncated);
            }
            catch (Exception e)
            {
                if (!_warned) { _warned = true; ProbeLog.Line("!! 提示框断行补丁出错 " + e.GetType().Name + ": " + e.Message); }
            }
        }

        private static Exception Cleanup(Exception ex)
        {
            if (ex != null) ProbeLog.Line("!! 提示框断行补丁装不上（RichTextBuilder.Build），标点可能落在行首: " + ex.Message);
            return null;
        }
    }
}
