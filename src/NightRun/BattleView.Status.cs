using System;
using System.Collections.Generic;
using NightRun.Rules;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

using EventType = NightRun.Rules.EventType;

namespace NightRun
{
    internal static partial class BattleView
    {


        private static readonly List<KeyValuePair<int, StatusIcon>> _devHead = new List<KeyValuePair<int, StatusIcon>>();
        private static readonly Dictionary<int, string> _devHeadNames = new Dictionary<int, string>();
        private static readonly List<KeyValuePair<HeadFrame, Rect>> _statusRects = new List<KeyValuePair<HeadFrame, Rect>>();
        private static readonly List<Rect> _iconRects = new List<Rect>();


        private static List<Rect> HeadIconRects()
        {
            _iconRects.Clear();
            _iconRects.AddRange(StatusRectsNow());
            foreach (HeadIcon h in _headIcons) _iconRects.Add(HeadPut(h.Id, new Rect(h.X, h.Y, h.W, h.H)));
            foreach (KeyValuePair<int, HeadRow.Stack> s in _headStack)
            {
                if (s.Value.Armor.H > 0f) _iconRects.Add(HeadPut(s.Key, R(s.Value.Armor)));
                if (s.Value.Bar.H > 0f) _iconRects.Add(HeadPut(s.Key, R(s.Value.Bar)));
            }
            return _iconRects;
        }

        private static List<Rect> StatusRectsNow()
        {
            var l = new List<Rect>();
            foreach (KeyValuePair<HeadFrame, Rect> r in _statusRects) l.Add(HeadPut(r.Key, r.Value));
            return l;
        }


        internal static string DevHeadNames(Unit u)
        {
            string s;
            return u != null && _devHeadNames.TryGetValue(u.Id, out s) ? s : "";
        }

#if !NR_RELEASE

        internal static string DevHeadIcon(Unit u)
        {
            HeadLook h;
            if (u == null || !_devHeadDrawn.TryGetValue(u.Id, out h) || h.Icon == null) return "";
            return h.Icon + (h.Icon2 != null ? "+" + h.Icon2 : "") + " #" + ColorUtility.ToHtmlStringRGB(h.Color) + (h.Color == Ui.Warn ? "（黄，同追击）" : "")
                + " 写'" + ActsText(h.Acts) + "'";
        }
#endif


        internal static string DevHeadStatusHover(Unit u, int i)
        {
            int k = 0;
            foreach (KeyValuePair<int, StatusIcon> kv in _devHead)
            {
                if (u == null || kv.Key != u.Id) continue;
                if (k++ != i) continue;
                Vector2 p = HeadAnchor(kv.Value);
                OnStatusHover(kv.Value.Tip, p.x, p.y, true);
                return kv.Value.Tip;
            }
            return null;
        }


        private static void DrawHeadHovers()
        {
            if (_playing) return;
            foreach (HeadIcon h in _headIcons)
            {
                if (string.IsNullOrEmpty(h.Tip)) continue;
                Image img = Ui.Box(HeadNode(_statusLayer, _headFrames[h.Id]), h.X, h.Y, h.W, h.H, new Color(0f, 0f, 0f, 0f), true);
                StatusIcon icon = img.gameObject.AddComponent<StatusIcon>();
                icon.Tip = h.Tip;
                icon.X = h.Cell.X; icon.Y = h.Cell.Y;
                icon.TipX = h.X + h.W / 2f; icon.TipY = h.Y;
            }
        }


        private struct HeadIcon { public int Id; public float X, Y, W, H; public Pos Cell; public string Tip; }
        private static readonly List<HeadIcon> _headIcons = new List<HeadIcon>();

        private static readonly Dictionary<int, HeadRow.Box> _headBody = new Dictionary<int, HeadRow.Box>();

        private static string GapeLine(Unit u) { return SantaHatState.Gaping(_b, u) ? Loc.T("nightrun.battle.intent_gaping") : null; }

        private static string HeadTip(Unit u)
        {

            if (CalmText(u) != null) return CalmText(u);
            if (!u.Pest)
            {
                if (u.Mood == Mood.Challenging) return Loc.TN("nightrun.battle.mood_challenge", u.ChallengeLeft, u.ChallengeLeft) + (GapeLine(u) != null ? "\n" + GapeLine(u) : "");

                if (u.Barters && _b != null && _b.Barter && (u.Mood == Mood.Waiting || u.Mood == Mood.Unaware)) return Loc.T("nightrun.battle.mood_barter");
                if (u.Mood == Mood.Waiting) return Loc.T("nightrun.battle.mood_waiting");
                if (u.Mood == Mood.Pacified)
                    return u.Patrol == null ? Loc.T("nightrun.battle.mood_pacified", StillLook(u)) : Loc.T("nightrun.battle.mood_pacified_patrol");
                if (_b != null && _b.Dazed(u)) return Loc.T("nightrun.battle.intent_stunned");
                if (u.Mood == Mood.Unaware)
                    return UnawareLine(u) + TraitTail(u);
            }
            if (u.Intent.Card != CardKind.None || CaptainShows(u)) return CardHeadTip(u);
            if (_b.AttackBroken(u) && _b.IntentHarms(u)) return Loc.T("nightrun.card.attack_broken");
            switch (u.Intent.Kind)
            {
                case IntentKind.Pursue: return Loc.T("nightrun.battle.intent_pursue");
                case IntentKind.Charge: return Loc.T("nightrun.battle.intent_charge");
                case IntentKind.Sweep: return Loc.T("nightrun.battle.intent_sweep");
                case IntentKind.Stunned: return GapeLine(u) ?? Loc.T("nightrun.battle.intent_stunned");
                case IntentKind.Dash: return Loc.T("nightrun.battle.intent_dash");
                case IntentKind.Devour: return Loc.T("nightrun.battle.intent_devour");

                case IntentKind.Fire: return Loc.T("nightrun.battle.intent_fire");
                case IntentKind.Reposition: return Loc.T("nightrun.battle.intent_reposition");
                case IntentKind.Reload: return Loc.T("nightrun.battle.intent_reload");
                case IntentKind.ClearJam: return Loc.T("nightrun.battle.intent_clearjam");
                case IntentKind.AlarmRun: return Loc.T("nightrun.battle.intent_alarm_run");
                case IntentKind.AlarmPull: return Loc.T("nightrun.battle.intent_alarm_pull");
                case IntentKind.Throw: return ThrowIntentText(u);
                case IntentKind.Struggle: return StruggleText(u);
                case IntentKind.Haul: return Loc.T("nightrun.battle.intent_haul");
            }
            return "";
        }


        internal static string DevStatusTip { get; private set; }


        internal static bool DevHeadTip(Unit u)
        {
            if (u == null) return false;
            foreach (HeadIcon h in _headIcons)
                if (h.Cell == u.Pos && !string.IsNullOrEmpty(h.Tip)) { Rect r = HeadPut(h.Id, new Rect(h.X, h.Y, h.W, h.H)); OnStatusHover(h.Tip, r.center.x, r.y, true); return true; }
            return false;
        }


        internal static void OnStatusHover(string tip, float cx, float top, bool dev = false)
        {
            if (_tipLayer == null || (RealInputBlocked && !dev)) return;
            DevLayoutExport.NoteTipLayer(_tipLayer);
            Clear(_tipLayer);
            if (string.IsNullOrEmpty(tip)) return;
            cx = On(cx); top = On(top);



            if (FanOn()) { DevStatusTip = null; return; }
            if (CardTipBox(tip, cx, top)) return;
            const float w = 300f, pad = 8f, size = 14f;

            TextMeshProUGUI text = Ui.Text(_tipLayer, 0f, 0f, w - 2f * pad, 600f, size, TextAlignmentOptions.TopLeft, Ui.Ink, tip);
            float h = Mathf.Ceil(text.GetPreferredValues(tip, w - 2f * pad, 0f).y) + 2f * pad;
            float x = Mathf.Clamp(cx - w / 2f, VLeft + 2f, VLeft + AreaW - w - 2f);
            float y = top - h - 4f;
            if (y < VTop + 2f) y = top + Mathf.Round(OnCell * 0.30f) + 4f;
            Ui.Box(_tipLayer, x, y, w, h, Ui.Panel);
            Ui.Frame(_tipLayer, x, y, w, h, 2f, Ui.Cyan);
            RectTransform trt = text.rectTransform;
            trt.SetAsLastSibling();
            trt.anchoredPosition = new Vector2(x + pad, -(y + pad - 2f));
            trt.sizeDelta = new Vector2(w - 2f * pad, h - 2f * pad + 4f);
            DevStatusTip = tip;
        }

        private static Color ChanceColor(int chance) { return chance >= 70 ? Ui.Good : chance >= 40 ? Ui.Warn : Ui.Bad; }


        private static Image BadgeCore(RectTransform layer, float x, float y, float w, float h, Color color, string big, string small)
        {
            Image bg = Ui.Box(layer, x, y, w, h, new Color(0.06f, 0.05f, 0.06f, 0.92f));
            Ui.Box(layer, x, y, 4f, h, color);
            Ui.Text(layer, x + 10f, y + 1f, w - 14f, 28f, 20f, TextAlignmentOptions.Left, color, big).enableWordWrapping = false;
            if (small.Length > 0) Ui.Text(layer, x + 10f, y + 27f, w - 14f, 20f, 13f, TextAlignmentOptions.Left, Ui.Ink, small).enableWordWrapping = false;
            return bg;
        }





        private static void Badge(Pos at, string big, string small, Color color, params string[] extra)
        {


            int sealFrom = _boxLayer.childCount;
            if (StrikeComing) { Shown.Seal(_boxLayer, sealFrom); return; }
            var more = new List<string>();
            if (extra != null) foreach (string e in extra) if (!string.IsNullOrEmpty(e)) more.Add(e);

            Rect? before = _badgeRect;
            var said = new List<string>();
            if (small.Length > 0) said.Add(small);
            foreach (string e in more) if (e != Rule && e != PartRow) said.Add(e.TrimStart(Head, Faint).Replace(Cell, ' '));
            DevBadgeText = (before.HasValue ? DevBadgeText + "｜" : "") + big + "　" + string.Join("　", said.ToArray());
            const float extraH = 17f, ruleH = 9f, headH = 20f;
            float top0 = small.Length > 0 ? 46f : 29f;
            float h = top0 + 4f;
            foreach (string e in more) h += e == Rule ? ruleH : e == PartRow ? PartRowH : e[0] == Head ? headH : extraH;
            float w = Mathf.Max(172f, small.Length * 14f + 26f);


            if (_badgeTight && more.Count == 0)
            {
                float bw = 0f, sw = 0f;
                foreach (char c in big) bw += c >= '⺀' ? 20f : 11f;
                foreach (char c in small) sw += c >= '⺀' ? 13f : 7.5f;
                w = Mathf.Max(96f, Mathf.Max(bw, sw) + 26f);
            }


            {
                TextMeshProUGUI probe = Ui.Text(_boxLayer, 0f, 0f, 1200f, 28f, 20f, TextAlignmentOptions.Left, color, big);
                probe.enableWordWrapping = false;
                float bigW = probe.GetPreferredValues(big, 1200f, 28f).x;
                probe.gameObject.SetActive(false);
                UnityEngine.Object.Destroy(probe.gameObject);
                w = Mathf.Max(w, bigW + 26f);
            }

            foreach (string e in more)
            {
                float ew = 0f;

                if (e == Rule) continue;
                if (e == PartRow) { w = Mathf.Max(w, PartRowW); continue; }
                string plain = e.IndexOf('<') >= 0 ? System.Text.RegularExpressions.Regex.Replace(e, "<[^>]*>", "") : e;
                float per = plain[0] == Head ? 13.5f : 12.5f;
                foreach (char c in plain.TrimStart(Head, Faint)) ew += c == Cell ? 22f : c >= '⺀' ? per : 7f;
                w = Mathf.Max(w, ew + 26f);
            }



            float cell = OnCell, px = On(_ox) + at.X * cell, py = On(_oy) + at.Y * cell, mid = px + cell * 0.5f;
            float minY = VTop + 2f, maxY = Mathf.Max(minY, VBar - h - 4f), maxX = Mathf.Max(VLeft + 2f, VLeft + AreaW - w - 2f);
            float topY = py - cell * BadgeHead - h - 2f, belowY = py + cell + 6f, sideY = py + cell * 0.5f - h / 2f - cell * 0.25f;
            var avoid = new List<Rect>();
            foreach (Rect q in PeopleRects(BadgeHead)) avoid.Add(Grow(On(q), 2f));
            if (before.HasValue) avoid.Add(Grow(before.Value, 6f));
            foreach (Rect q in _badgeRects) avoid.Add(Grow(q, 6f));
            if (_badgeKeep.HasValue) avoid.Add(On(_badgeKeep.Value));
            foreach (Rect q in _badgeKeepMore) avoid.Add(On(q));

            if (_menu != null && _menuRect.HasValue) avoid.Add(Grow(_menuRect.Value, 4f));
            float x = Mathf.Clamp(mid - w / 2f, VLeft + 2f, maxX), y = Mathf.Clamp(topY, minY, maxY), best = float.MaxValue;
            bool placed = StrikeBadge(at, w, h, ref x, ref y);
            for (int ring = 0; ring < 3 && !placed; ring++)
            {
                float s = ring * cell;
                float[] xs = { mid - w / 2f, mid - w / 2f, px + cell + 6f + s, px - w - 6f - s, px + cell + 6f + s, px - w - 6f - s, px + cell + 6f + s, px - w - 6f - s };
                float[] ys = { topY - s, belowY + s, sideY, sideY, topY - s, topY - s, belowY + s, belowY + s };
                for (int k = 0; k < xs.Length; k++)
                {
                    float tx = Mathf.Clamp(xs[k], VLeft + 2f, maxX), ty = Mathf.Clamp(ys[k], minY, maxY);
                    Rect r = new Rect(tx, ty, w, h);
                    float pressed = 0f;
                    foreach (Rect q in avoid) pressed += Overlap(r, q);
                    foreach (Rect q in _tagRects) pressed += Overlap(r, On(q)) * 0.2f;
                    float pushed = Mathf.Abs(tx - xs[k]) + Mathf.Abs(ty - ys[k]);
                    float score = pressed * 1000f + ring * cell * 40f + pushed * 2f + k;
                    if (score < best) { best = score; x = tx; y = ty; }
                }
            }


            if (_badgeTight || _badgeLead)
            {
                Vector2 bc = new Vector2(x + w / 2f, y + h / 2f);
                Vector2 edge = new Vector2(Mathf.Clamp(bc.x, px, px + cell), Mathf.Clamp(bc.y, py - cell * BadgeHead, py + cell));
                Vector2 from = new Vector2(Mathf.Clamp(edge.x, x, x + w), Mathf.Clamp(edge.y, y, y + h));
                if (Vector2.Distance(edge, from) > cell * 0.35f)
                {
                    Color lc = color; lc.a = 0.75f;
                    Ui.Line(_boxLayer, from.x, from.y, edge.x, edge.y, 2f, lc);
                    Ui.Box(_boxLayer, edge.x - 3f, edge.y - 3f, 6f, 6f, lc);
                    DevBadgeLeads++;
                }
            }
            Image badgeBg = BadgeCore(_boxLayer, x, y, w, h, color, big, small);
            badgeBg.raycastTarget = more.Contains(PartRow);
            if (badgeBg.raycastTarget) badgeBg.gameObject.AddComponent<PartCardHit>();
            DevLayoutExport.MarkWhole(badgeBg.rectTransform, "badge", big, at.X + ":" + at.Y + "," + small);

            float ry = y + top0;
            foreach (string e in more)
            {
                if (e == Rule) { Ui.Box(_boxLayer, x + 10f, ry + 4f, w - 18f, 1f, new Color(1f, 1f, 1f, 0.16f)); ry += ruleH; continue; }
                if (e[0] == Head)
                {
                    Ui.Text(_boxLayer, x + 10f, ry, w - 14f, headH, 13f, TextAlignmentOptions.Left, Ui.Ink, e.Substring(1)).enableWordWrapping = false;
                    ry += headH;
                    continue;
                }
                if (e == PartRow) { PartButtons(x + 10f, ry); ry += PartRowH; continue; }
                int tab = e.IndexOf(Cell);
                string left = tab >= 0 ? e.Substring(0, tab) : e.TrimStart(Faint);
                TextMeshProUGUI lt = Ui.Text(_boxLayer, x + 10f, ry, w - 14f, extraH, 12f, TextAlignmentOptions.Left, Ui.Ink,
                    "<color=" + TipGray + ">" + left + "</color>");
                lt.enableWordWrapping = false;
                if (e[0] == Faint) lt.alpha = 0.6f;
                if (tab >= 0)
                {
                    string val = e.Substring(tab + 1);
                    Color vc = val.StartsWith("+") ? Ui.Good : val.StartsWith("-") || val.StartsWith("−") ? Ui.Bad : Ui.Ink;
                    Ui.Text(_boxLayer, x + 10f, ry, w - 20f, extraH, 12f, TextAlignmentOptions.Right, vc, val).enableWordWrapping = false;
                }
                ry += extraH;
            }
            _badgeRect = new Rect(x, y, w, h);
            _badgeRects.Add(_badgeRect.Value);
            DevBadgeCount++;
            DevBadgeCoversKeep = _badgeKeep.HasValue && Overlap(_badgeRect.Value, On(_badgeKeep.Value)) > 0f;
            DevBadgeCoversMore = 0;
            foreach (Rect q in _badgeKeepMore) if (Overlap(_badgeRect.Value, On(q)) > 0f) DevBadgeCoversMore++;
            Shown.Seal(_boxLayer, sealFrom);
        }
    }
}
