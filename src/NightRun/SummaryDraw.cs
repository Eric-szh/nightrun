using System.Collections.Generic;
using NightRun.Rules;
using TMPro;
using UnityEngine;

namespace NightRun
{

    internal static class SummaryDraw
    {
        private const float PicW = 592f, PicH = 336f, PicFrom = 66f;
        private const float BannerH = 105f, StatStep = 22f, StatSize = 13.5f;


        internal static SumItem Banner(Sprite picture, string label, string number, string unit, Color color, bool dark)
        {
            return new SumItem
            {
                Text = label, Value = number,
                Draw = (p, x, y, w) =>
                {
                    float px = x + (w - PicW) / 2f;
                    Ui.CropPicture(p, picture, px, y, PicW, BannerH, PicH, PicFrom);
                    const float step = 8f;
                    for (float at = 0f; at < PicW; at += step)
                        Ui.Box(p, px + at, y, step, BannerH, new Color(20f / 255f, 16f / 255f, 28f / 255f, Mathf.Clamp((dark ? 1.1f : 0.9f) - at / PicW * 0.95f, 0.12f, 1f)));
                    Ui.Text(p, px + 18f, y + 19f, 300f, 22f, 16f, TextAlignmentOptions.Left, Ui.Ink, label);
                    return y + BannerH + 6f;
                },
                DrawLast = (p, x, y, w) =>
                {
                    float px = x + (w - PicW) / 2f + 18f;
                    TextMeshProUGUI n = Ui.Text(p, px, y + 43f, 400f, 56f, 41f, TextAlignmentOptions.Left, color, "<b>" + number + "</b>");
                    float nw = Mathf.Ceil(n.GetPreferredValues(n.text, 4000f, 0f).x);
                    Ui.Text(p, px + nw + 11f, y + 67f, 200f, 22f, 16f, TextAlignmentOptions.Left, Ui.Ink, unit);
                },
            };
        }

        private static readonly string[] GroupKeys = { "nightrun.run.stat_explore", "nightrun.run.stat_attack", "nightrun.run.stat_hurt" };
        private static readonly Color[] Tones = { Ui.White, Ui.Good, Ui.Warn, Ui.Bad };


        internal static SumItem Stats(TripTally tally)
        {
            var said = new List<string>();
            foreach (TripStat s in TripStat.All) said.Add(Loc.T(s.Key) + "…" + s.Text(tally));
            return new SumItem
            {
                Text = string.Join("｜", said.ToArray()),
                Draw = (p, x, y, w) =>
                {
                    float cw = w / GroupKeys.Length, top = y + 4f;
                    for (int g = 0; g < GroupKeys.Length; g++) Ui.Text(p, x + g * cw + 12f, top, cw - 24f, 22f, 14f, TextAlignmentOptions.Left, Ui.Cyan, Loc.T(GroupKeys[g]));
                    Ui.Box(p, x + 4f, top + 23f, w - 8f, 1f, Ui.CyanDim);
                    var used = new int[GroupKeys.Length];
                    var names = new List<TextMeshProUGUI>();
                    float size = StatSize, first = top + 26f;
                    foreach (TripStat s in TripStat.All)
                    {
                        int g = (int)s.Group;
                        float cx = x + g * cw, cy = first + used[g]++ * StatStep;
                        TextMeshProUGUI v = Ui.Text(p, cx + 12f, cy, cw - 24f, StatStep, StatSize, TextAlignmentOptions.Right, Tones[(int)s.Tone(tally)], s.Text(tally));
                        TextMeshProUGUI n = Ui.Text(p, cx + 12f, cy, cw - 24f, StatStep, StatSize, TextAlignmentOptions.Left, Ui.Dim, Loc.T(s.Key));
                        v.enableWordWrapping = n.enableWordWrapping = false;
                        names.Add(n);

                        float room = cw - 24f - 6f - v.GetPreferredValues(v.text, 4000f, 0f).x, want = n.GetPreferredValues(n.text, 4000f, 0f).x;
                        if (want > room) size = Mathf.Min(size, Mathf.Floor(StatSize * room / want * 2f) / 2f);
                    }
                    foreach (TextMeshProUGUI n in names) n.fontSize = size;
                    float bottom = first + Mathf.Max(used) * StatStep;
                    for (int g = 1; g < GroupKeys.Length; g++) Ui.Box(p, x + g * cw, top + 2f, 1f, bottom - top - 4f, Ui.PanelLight);
                    return bottom + 5f;
                },
            };
        }


        internal static float Sub(RectTransform p, float x, float y, float w, string text, string value, Color color)
        {
            const float indent = 28f, pad = 12f, valueW = 56f, size = 13.5f;
            if (value != null) Ui.Text(p, x + w - pad - valueW, y, valueW, 18f, size, TextAlignmentOptions.TopRight, color, value);
            return Ui.Note(p, x + indent, y, w - indent - pad - (value != null ? valueW : 0f), text, value != null ? Ui.Dim : color, size) - 1f;
        }
    }
}
