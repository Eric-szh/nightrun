using System;
using System.Collections.Generic;
using NightRun.Rules;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NightRun
{










    internal static partial class TargetBoard
    {
        private const float MapW = ListW + Gap + InfoW;
        private const float MapThick = 10f, MapEdge = 2f;
        private static readonly Color MapOutline = new Color(0.13f, 0.12f, 0.14f);

        private static readonly Color DeckUpper = new Color(52f / 255f, 47f / 255f, 66f / 255f);
        private static readonly Color DeckMid = new Color(46f / 255f, 41f / 255f, 59f / 255f);
        private static readonly Color DeckLower = new Color(38f / 255f, 33f / 255f, 47f / 255f);
        private static readonly Color DeckEdge = new Color(70f / 255f, 62f / 255f, 86f / 255f);




        private const float MidTop = 0.32f, LowerTop = 0.62f;

        private const float LabelColW = 88f;

        private static float Even(float v) { return Mathf.Round(v / 2f) * 2f; }


        private static readonly Color LockedVeil = new Color(0.13f, 0.12f, 0.14f, 0.55f);


        private static float DrawMap(RectTransform win, float x, LocationCard card, int alert, RulesConfig cfg, Action<LocationCard, int> onGo, Action<BoardSide> side, Action onSkip)
        {
            float my = Ui.Section(win, x, SecTop, MapW, SecH, Loc.T("nightrun.board.sites")) - 8f;
            float mx = x, mw = MapW, mh = SecTop + SecH - my;
            Decks(win, mx, my, mw, mh);
            DevLayoutExport.ClearMarks("site");
            int n = Cards.Length;
            if (n == 0) return my;


            var at = new Vector2[n];
            for (int i = 0; i < n; i++)
            {
                Vector2 f = n == 3 ? new[] { new Vector2(0.17f, 0.72f), new Vector2(0.50f, 0.93f), new Vector2(0.83f, 0.72f) }[i]
                    : new Vector2(0.12f + 0.76f * i / Mathf.Max(1, n - 1), i % 2 == 0 ? 0.72f : 0.93f);
                at[i] = new Vector2(Even(mx + mw * f.x), Even(my + mh * f.y));
            }

            float inset = MapThick / 2f + MapEdge;
            const float stub = 70f;
            var pts = new List<Vector2> { new Vector2(mx + inset, at[0].y), at[0] };
            for (int i = 1; i < n; i++)
            {
                Vector2 a = at[i - 1], b = at[i];
                float dy = Mathf.Abs(b.y - a.y), dir = Mathf.Sign(b.x - a.x);
                if (dy > 0.5f && Mathf.Abs(b.x - a.x) >= stub * 2f + dy)
                {

                    float mid = (a.x + b.x) / 2f;
                    pts.Add(new Vector2(mid - dir * dy / 2f, a.y));
                    pts.Add(new Vector2(mid + dir * dy / 2f, b.y));
                }
                pts.Add(b);
            }
            pts.Add(new Vector2(mx + mw - inset, at[n - 1].y));
            Polyline(win, pts.ToArray(), MapThick, Ui.MapLine, true);
            for (int i = 0; i < n; i++) Ui.Station(win, at[i].x, at[i].y, 14f, i == _selected ? Ui.Cyan : DeckLower);


            var tagTop = new float[n];
            for (int i = 0; i < n; i++)
            {
                bool lowest = n > 1 && (i == 0 || at[i - 1].y < at[i].y) && (i == n - 1 || at[i + 1].y < at[i].y);
                tagTop[i] = StationTag(win, i, at[i], lowest, cfg, onGo, side, onSkip);
            }


            float fw = FloatW, fh = FloatH(card, alert, cfg);
            Vector2 s = at[_selected];
            float fx = Even(Mathf.Clamp(s.x - fw / 2f, mx + LabelColW, mx + mw - 8f - fw)), fy = Even(my + 8f);
            float from = Mathf.Min(s.y - 16f, tagTop[_selected] - 2f);
            if (from > fy + fh) Ui.Box(win, Even(s.x - 1f), fy + fh, 2f, Even(from - fy - fh), Ui.Cyan);
            float bottom = DrawFloat(win, fx, fy, fw, fh, card, alert, cfg);
            _devFloat = "浮窗 x " + fx + "–" + (fx + fw) + "、y " + fy + "–" + (fy + fh) + "；站 " + Mathf.Round(s.x) + "," + Mathf.Round(s.y) + "，站牌顶 " + Mathf.Round(tagTop[_selected])
                + (fy + fh <= from + 0.5f ? "，浮窗没压住选中的站" : "，!! 浮窗压住了选中的站");
            return Mathf.Max(bottom, at[0].y);
        }


        private static void Decks(RectTransform win, float x, float y, float w, float h)
        {
            float midY = Even(y + h * MidTop), lowY = Even(y + h * LowerTop);
            Ui.Box(win, x, y, w, midY - y, DeckUpper);
            Ui.Box(win, x, midY, w, lowY - midY, DeckMid);
            Ui.Box(win, x, lowY, w, y + h - lowY, DeckLower);
            Color[] c = Ui.MapStripes;
            Ui.Box(win, Even(x + w * 0.23f), y, 20f, h, c[1]);
            Ui.Box(win, Even(x + w * 0.75f), y, 20f, h, c[1]);
            Ui.Box(win, x, Even(y + h * 0.84f), w, 20f, c[0]);
            Ui.Box(win, x, midY, w, 4f, DeckEdge);
            Ui.Box(win, x, lowY, w, 4f, DeckEdge);
            string[] names = { Loc.T("nightrun.faction.upper"), Loc.T("nightrun.board.deck_mid"), Loc.T("nightrun.faction.lower") };
            float[] tops = { y, midY, lowY };
            for (int i = 0; i < 3; i++)
                Ui.Text(win, x + 12f, tops[i] + 8f, 120f, 24f, 15f, TextAlignmentOptions.Left, Ui.Dim, names[i]).enableWordWrapping = false;
        }


        private static float StationTag(RectTransform win, int i, Vector2 s, bool above, RulesConfig cfg, Action<LocationCard, int> onGo, Action<BoardSide> side, Action onSkip)
        {
            LocationCard c = Cards[i];
            bool sel = i == _selected;
            const float w = 164f, h = 58f;
            float x = Even(s.x - w / 2f), y = Even(above ? s.y - 24f - h : s.y + 24f);
            Ui.Box(win, x - 2f, y - 2f, w + 4f, h + 4f, MapOutline);
            Ui.Box(win, x, y, w, h, Ui.CardBody);
            Ui.Box(win, x, y, w, 26f, Ui.CardHead);
            Ui.Text(win, x + 4f, y, w - 8f, 26f, 15f, TextAlignmentOptions.Center, sel ? Ui.Cyan : CanGo(c) ? Ui.White : Ui.Dim, c.Name).enableWordWrapping = false;

            bool closed = Closed(c);
            float sw = 3f * 20f + 2f * 2f;
            TextMeshProUGUI kind = Ui.Text(win, x + 8f, y + 30f, Mathf.Min(closed ? 84f : 70f, w - 16f - sw - 2f), 24f, 14f, TextAlignmentOptions.Left, closed ? Ui.Warn : Ui.Dim,
                closed ? Loc.T("nightrun.board.closed_tag") : c.Sweep ? Loc.T("nightrun.board.sweep") : Loc.T("nightrun.board.infiltrate"));
            kind.enableWordWrapping = false;

            kind.enableAutoSizing = true; kind.fontSizeMin = 8f; kind.fontSizeMax = 14f;
            if (Ui.Skulls(win, x + w - 8f - sw, y + 32f, c.Tier, 20f) <= 0f)
                Ui.Text(win, x + w - 88f, y + 30f, 80f, 24f, 14f, TextAlignmentOptions.Right, Ui.Dim, Loc.T("nightrun.board.danger_tier", c.Tier));

            if (c.Locked || closed) Ui.Box(win, x, y, w, h, LockedVeil);
            Ui.Frame(win, x, y, w, h, 2f, sel ? Ui.Cyan : Ui.CardEdge);
            float top = above ? y : s.y - 16f, bottom = above ? s.y + 16f : y + h;
            MarkSite(win, i, x, top, w, bottom - top, cfg, onGo, side, onSkip);
            return y;
        }


        private static void MarkSite(RectTransform win, int i, float x, float y, float w, float h, RulesConfig cfg, Action<LocationCard, int> onGo, Action<BoardSide> side, Action onSkip)
        {
            LocationCard c = Cards[i];
            bool sel = i == _selected;
            DevLayoutExport.Mark(win, x, y, w, h, "site", c.Name, c.Id + ",selected=" + (sel ? 1 : 0) + ",open=" + (CanGo(c) ? 1 : 0));
            _devTexts.Add("卡片 " + c.Name + (sel ? "（选中）" : "") + (Closed(c) ? "（今晚不开放）" : "") + "｜" + (c.Sweep ? "清剿" : "潜入") + "｜骷髅 " + c.Tier);
            if (sel) return;
            int index = i;
            Image hit = Ui.Box(win, x, y, w, h, new Color(1f, 1f, 1f, 0f), true);
            CardClick cc = hit.gameObject.AddComponent<CardClick>();
            cc.Hover = hit;
            cc.OnClick = () => { _selected = index; Show(cfg, onGo, side, onSkip); };
        }



        private const float FloatW = 640f, FloatHeadH = 30f, FloatPicW = 220f, FloatRowsW = FloatW - 8f - FloatPicW - 8f - 8f;


        private static float FloatH(LocationCard card, int alert, RulesConfig cfg)
        {
            RectTransform host = Ui.Host();
            if (host == null) return FloatHeadH + 8f + 7f * (Ui.RowH + Ui.RowGap) + 8f;
            RectTransform scratch = Ui.Rect(host, "float_measure", -6000f, 0f, FloatW, 10f);
            int texts = _devTexts.Count;
            Action tonightTip = _devTonightTip, scoutTip = _devScoutTip;
            float y = FloatHeadH + 8f, bottom = y;
            ProbeLog.Try("目标板：量浮窗", () => bottom = InfoRows(scratch, 0f, y, FloatRowsW, card, alert, cfg));
            UnityEngine.Object.Destroy(scratch.gameObject);
            _devTexts.RemoveRange(texts, _devTexts.Count - texts);
            _devTonightTip = tonightTip;
            _devScoutTip = scoutTip;
            return Even(bottom + 8f);
        }


        private static float DrawFloat(RectTransform win, float x, float y, float w, float h, LocationCard card, int alert, RulesConfig cfg)
        {
            Ui.Box(win, x + 6f, y + 6f, w, h, new Color(0f, 0f, 0f, 0.35f));
            Ui.Box(win, x - 2f, y - 2f, w + 4f, h + 4f, MapOutline);
            Ui.Box(win, x, y, w, h, Ui.SecBg);
            Ui.Box(win, x, y, w, FloatHeadH, Ui.SecHead);
            Ui.Text(win, x + 8f, y, w - 16f, FloatHeadH, 16f, TextAlignmentOptions.Center, Ui.White, card.Name).enableWordWrapping = false;
            float iy = y + FloatHeadH + 8f, ph = h - FloatHeadH - 16f;
            CardPicture(win, card, x + 8f, iy, FloatPicW, ph);
            Ui.Frame(win, x + 8f, iy, FloatPicW, ph, 2f, Ui.CyanDim);
            float bottom = InfoRows(win, x + 8f + FloatPicW + 8f, iy, FloatRowsW, card, alert, cfg);
            Ui.Frame(win, x, y, w, h, 2f, Ui.Cyan);
            return Mathf.Max(y + h, bottom);
        }

        private static string _devFloat = "";


        public static string DevFloat { get { return _holder == null ? "（没开）" : _devFloat; } }




        private static void Polyline(RectTransform win, Vector2[] pts, float thick, Color color, bool outline)
        {
            if (outline) Polyline(win, pts, thick + 2f * MapEdge, MapOutline, false);
            for (int i = 0; i + 1 < pts.Length; i++)
            {
                Vector2 a = pts[i], b = pts[i + 1];
                bool diag = Mathf.Abs(b.x - a.x) > 0.5f && Mathf.Abs(b.y - a.y) > 0.5f;
                if (diag) { Stairs(win, a, b, thick, color); continue; }
                float half = thick / 2f;
                if (Mathf.Abs(a.y - b.y) < 0.5f)
                    Ui.Box(win, Even(Mathf.Min(a.x, b.x) - half), Even(a.y - half), Even(Mathf.Abs(b.x - a.x) + thick), thick, color);
                else
                    Ui.Box(win, Even(a.x - half), Even(Mathf.Min(a.y, b.y) - half), thick, Even(Mathf.Abs(b.y - a.y) + thick), color);
            }
        }

        private static void Stairs(RectTransform win, Vector2 a, Vector2 b, float thick, Color color)
        {
            int steps = Mathf.RoundToInt(Mathf.Max(Mathf.Abs(b.x - a.x), Mathf.Abs(b.y - a.y)) / 2f);
            if (steps <= 0) return;
            float sx = (b.x - a.x) / steps, sy = (b.y - a.y) / steps, half = thick / 2f;
            for (int k = 0; k <= steps; k++) Ui.Box(win, Even(a.x + sx * k - half), Even(a.y + sy * k - half), thick, thick, color);
        }
    }
}
