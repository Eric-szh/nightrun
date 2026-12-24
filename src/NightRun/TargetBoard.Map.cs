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
        private const float TagW = 164f, TagH = 58f;

        private const float UpperX = 106f, UpperY = 124f, UpperStep = 110f;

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


            var upper = new List<int>();
            var lower = new List<int>();
            int[] pageOf = Pages(Cards);
            int page = pageOf[_selected];
            for (int i = 0; i < n; i++) if (pageOf[i] == page) (Cards[i].Deck == SiteDeck.Upper ? upper : lower).Add(i);
            var at = new Vector2[n];
            for (int k = 0; k < upper.Count; k++) at[upper[k]] = new Vector2(Even(mx + UpperX), Even(my + UpperY + UpperStep * k));
            float left = upper.Count > 0 ? 0.24f : 0.12f, right = 0.88f;
            int ln = lower.Count;
            for (int k = 0; k < ln; k++)
            {
                Vector2 f = ln == 3 && upper.Count == 0 ? new[] { new Vector2(0.17f, 0.72f), new Vector2(0.50f, 0.93f), new Vector2(0.83f, 0.72f) }[k]
                    : new Vector2(left + (right - left) * k / Mathf.Max(1, ln - 1), k % 2 == 0 ? 0.72f : 0.93f);
                at[lower[k]] = new Vector2(Even(mx + mw * f.x), Even(my + mh * f.y));
            }
            var order = new List<int>(upper);
            order.AddRange(lower);

            float inset = MapThick / 2f + MapEdge;
            const float stub = 70f;
            var pts = new List<Vector2>();
            if (upper.Count == 0) pts.Add(new Vector2(mx + inset, at[order[0]].y));
            pts.Add(at[order[0]]);
            for (int k = 1; k < order.Count; k++)
            {
                Vector2 a = at[order[k - 1]], b = at[order[k]];

                if (Cards[order[k - 1]].Deck == SiteDeck.Upper)
                {
                    if (Cards[order[k]].Deck != SiteDeck.Upper) pts.Add(new Vector2(a.x, b.y));
                    pts.Add(b);
                    continue;
                }
                float dy = Mathf.Abs(b.y - a.y), dir = Mathf.Sign(b.x - a.x);

                if (dy > 0.5f && Mathf.Abs(b.x - a.x) > dy + 8f)
                {

                    float mid = (a.x + b.x) / 2f;
                    pts.Add(new Vector2(mid - dir * dy / 2f, a.y));
                    pts.Add(new Vector2(mid + dir * dy / 2f, b.y));
                }
                pts.Add(b);
            }
            pts.Add(new Vector2(mx + mw - inset, at[order[order.Count - 1]].y));
            Polyline(win, pts.ToArray(), MapThick, Ui.MapLine, true);
            foreach (int i in order) Ui.Station(win, at[i].x, at[i].y, 14f, i == _selected ? Ui.Cyan : DeckLower);


            var tagTop = new float[n];
            foreach (int i in order)
            {
                int k = lower.IndexOf(i);
                bool above = k < 0 || (ln > 1 && (k == 0 || at[lower[k - 1]].y < at[i].y) && (k == ln - 1 || at[lower[k + 1]].y < at[i].y));
                tagTop[i] = StationTag(win, i, at[i], above, cfg, onGo, side, onSkip);
            }

            MapPager(win, mx + 8f, my + mh - 32f, pageOf, page, cfg, onGo, side, onSkip);


            float fw = FloatW, fh = FloatH(card, alert, cfg);
            Vector2 s = at[_selected];
            float minX = upper.Count > 0 ? mx + UpperX + TagW / 2f + 10f : mx + LabelColW;
            float fx = Even(Mathf.Clamp(s.x - fw / 2f, minX, mx + mw - 8f - fw)), fy = Even(my + 8f);
            float from = Mathf.Min(s.y - 16f, tagTop[_selected] - 2f);
            bool beside = Cards[_selected].Deck == SiteDeck.Upper;
            bool clear;
            if (beside)
            {

                float edge = s.x + TagW / 2f + 2f;
                clear = edge <= fx;
                if (clear) Ui.Box(win, edge, Even(tagTop[_selected] + TagH / 2f), fx - edge, 2f, Ui.Cyan);
            }
            else
            {
                clear = fy + fh <= from + 0.5f;
                if (from > fy + fh) Ui.Box(win, Even(s.x - 1f), fy + fh, 2f, Even(from - fy - fh), Ui.Cyan);
            }
            float bottom = DrawFloat(win, fx, fy, fw, fh, card, alert, cfg);

            var wrong = new List<string>();
            foreach (int i in order)
            {
                float v = (at[i].y - my) / mh;
                if (Cards[i].Deck == SiteDeck.Upper ? v >= MidTop : v < LowerTop) wrong.Add(Cards[i].Name);
            }
            _devFloat = "浮窗 x " + fx + "–" + (fx + fw) + "、y " + fy + "–" + (fy + fh) + "；站 " + Mathf.Round(s.x) + "," + Mathf.Round(s.y) + "，站牌顶 " + Mathf.Round(tagTop[_selected])
                + (clear ? "，浮窗没压住选中的站" : "，!! 浮窗压住了选中的站")
                + "；上层区 " + upper.Count + " 站" + (wrong.Count == 0 ? "，站都在自己那一层" : "，!! 不在自己那一层：" + string.Join("、", wrong.ToArray()));
            float lowest = my;
            foreach (int i in order) lowest = Mathf.Max(lowest, at[i].y);
            return Mathf.Max(bottom, lowest);
        }


        private const int PageLower = 4, PageUpper = 1;


        private static int[] Pages(LocationCard[] cards)
        {
            var page = new int[cards.Length];
            int now = 0, up = PageUpper, low = PageLower;
            for (int i = 0; i < cards.Length; i++)
            {
                if (cards[i].From == null) continue;
                bool upper = cards[i].Deck == SiteDeck.Upper;
                if ((upper ? up : low) >= (upper ? PageUpper : PageLower)) { now++; up = low = 0; }
                if (upper) up++; else low++;
                page[i] = now;
            }
            return page;
        }


        private static void MapPager(RectTransform win, float x, float y, int[] pageOf, int page, RulesConfig cfg, Action<LocationCard, int> onGo, Action<BoardSide> side, Action onSkip)
        {
            int pages = 1, elsewhere = 0;
            for (int i = 0; i < pageOf.Length; i++)
            {
                pages = Mathf.Max(pages, pageOf[i] + 1);
                if (pageOf[i] != page && CanGo(Cards[i])) elsewhere++;
            }
            DevMapNext = null;
            if (pages <= 1) return;
            int next = (page + 1) % pages, to = -1;
            for (int i = 0; i < pageOf.Length; i++)
                if (pageOf[i] == next && (to < 0 || !CanGo(Cards[to]) && CanGo(Cards[i]))) to = i;
            string label = Loc.T("nightrun.route.care_page", page + 1, pages), note = Loc.T("nightrun.board.page_open", elsewhere);
            float w = Mathf.Max(96f, Ui.TextW(label, 14f) + 24f);
            DevMapNext = () => { _selected = to; Show(cfg, onGo, side, onSkip); };
            SummaryView.TipButton(win, x, y, w, 24f, label, 14f, DevMapNext, null, () => _tip, 0f, 0f);
            Ui.Text(win, x + w + 8f, y, 170f, 24f, 14f, TextAlignmentOptions.Left, elsewhere > 0 ? Ui.White : Ui.Dim, note).enableWordWrapping = false;
            _devTexts.Add("剖面图第 " + (page + 1) + "/" + pages + " 页｜" + note);
        }


        internal static Action DevMapNext;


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
            {

                TextMeshProUGUI label = Ui.Text(win, x + 12f, tops[i] + 8f, UpperX - 12f - 10f, 24f, 15f, TextAlignmentOptions.Left, Ui.Dim, names[i]);
                label.enableWordWrapping = false;
                label.enableAutoSizing = true; label.fontSizeMin = 8f; label.fontSizeMax = 15f;
            }
        }


        private static float StationTag(RectTransform win, int i, Vector2 s, bool above, RulesConfig cfg, Action<LocationCard, int> onGo, Action<BoardSide> side, Action onSkip)
        {
            LocationCard c = Cards[i];
            bool sel = i == _selected;
            const float w = TagW, h = TagH;
            float x = Even(s.x - w / 2f), y = Even(above ? s.y - 24f - h : s.y + 24f);
            Ui.Box(win, x - 2f, y - 2f, w + 4f, h + 4f, MapOutline);
            Ui.Box(win, x, y, w, h, Ui.CardBody);
            Ui.Box(win, x, y, w, 26f, Ui.CardHead);
            TextMeshProUGUI title = Ui.Text(win, x + 6f, y, w - 12f, 26f, 15f, TextAlignmentOptions.Center, sel ? Ui.Cyan : CanGo(c) ? Ui.White : Ui.Dim, c.Name);
            title.enableWordWrapping = false;
            title.enableAutoSizing = true; title.fontSizeMin = 9f; title.fontSizeMax = 15f;

            bool closed = Closed(c);

            string shut = closed ? Loc.T("nightrun.board.closed_tag") : c.Locked ? Loc.T("nightrun.board.locked_tag") : null;
            float sw = 3f * 20f + 2f * 2f;
            TextMeshProUGUI kind = Ui.Text(win, x + 8f, y + 30f, Mathf.Min(shut != null ? 84f : 70f, w - 16f - sw - 2f), 24f, 14f, TextAlignmentOptions.Left, shut != null ? Ui.Warn : Ui.Dim,
                shut != null ? shut : c.Sweep ? Loc.T("nightrun.board.sweep") : Loc.T("nightrun.board.infiltrate"));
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
            _devTexts.Add("卡片 " + c.Name + (sel ? "（选中）" : "") + (Closed(c) ? "（今晚不开放）" : c.Locked ? "（未开通）" : "") + "｜" + (c.Sweep ? "清剿" : "潜入") + "｜骷髅 " + c.Tier);
            if (sel) return;
            int index = i;
            Image hit = Ui.Box(win, x, y, w, h, new Color(1f, 1f, 1f, 0f), true);
            CardClick cc = hit.gameObject.AddComponent<CardClick>();
            cc.Hover = hit;
            cc.OnClick = () => { _selected = index; Show(cfg, onGo, side, onSkip); };
        }



        private const float FloatW = 640f, FloatHeadH = 30f, FloatPicW = 220f, FloatRowsW = FloatW - 8f - FloatPicW - 8f - 8f;


        private static float StoryBlock(RectTransform win, float x, float y, float w, LocationCard card)
        {
            string s = card.Story;
            if (string.IsNullOrEmpty(s)) return y;
            const float padX = 12f, padY = 4f;
            Image bg = Ui.Box(win, x, y, w, 10f, Ui.PanelDark);
            TextMeshProUGUI t = Ui.Text(win, x + padX, y + padY, w - 2f * padX, 10f, 15f, TextAlignmentOptions.TopLeft, Ui.White, s);
            float th = Ui.WrapH(t, s, w - 2f * padX);
            t.rectTransform.sizeDelta = new Vector2(w - 2f * padX, th);
            float h = Even(th + 2f * padY);
            bg.rectTransform.sizeDelta = new Vector2(w, h);
            _devTexts.Add("情报 背景｜" + s);
            return y + h + Ui.RowGap;
        }


        private static float FloatH(LocationCard card, int alert, RulesConfig cfg)
        {
            RectTransform host = Ui.Host();
            if (host == null) return FloatHeadH + 8f + 7f * (Ui.RowH + Ui.RowGap) + 8f;
            RectTransform scratch = Ui.Rect(host, "float_measure", -6000f, 0f, FloatW, 10f);
            int texts = _devTexts.Count;
            Action tonightTip = _devTonightTip, scoutTip = _devScoutTip;
            float bottom = FloatHeadH + 8f;
            ProbeLog.Try("目标板：量浮窗", () => bottom = InfoRows(scratch, 0f, StoryBlock(scratch, 0f, FloatHeadH + 8f, FloatW - 16f, card), FloatRowsW, card, alert, cfg));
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

            if (!string.IsNullOrEmpty(card.From))
            {
                string from = Loc.T("nightrun.common.from_mod", card.From);
                float room = Mathf.Max(0f, Even((w - Ui.TextW(card.Name, 16f)) / 2f - 24f));
                TextMeshProUGUI t = Ui.Text(win, x + w - 12f - room, y, room, FloatHeadH, 13f, TextAlignmentOptions.Right, Ui.Dim, from);
                t.enableWordWrapping = false;
                t.overflowMode = TextOverflowModes.Ellipsis;
                _devTexts.Add("情报 来自｜" + from);
            }
            float iy = StoryBlock(win, x + 8f, y + FloatHeadH + 8f, w - 16f, card), ph = y + h - 8f - iy;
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
