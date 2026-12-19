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
        private static readonly List<Rect> _statusRects = new List<Rect>();

        private static readonly Dictionary<int, List<StatusEntry>> _statusBefore = new Dictionary<int, List<StatusEntry>>();

        private static readonly Dictionary<int, string> _statusDownBefore = new Dictionary<int, string>();


        private static bool StatusEvent(EventType t)
        {
            return BurstResult(t) || t == EventType.ShotHit || t == EventType.ShotMiss || t == EventType.EnemyShotHit || t == EventType.EnemyShotMiss || t == EventType.Flashed || t == EventType.BleedTick || t == EventType.Healed
                || t == EventType.Dosed || t == EventType.Aimed;
        }


        private static bool StatusPending(int id)
        {
            for (int i = _queueAt; i < _queue.Count; i++)
            {
                BattleEvent e = _queue[i];
                if ((e.UnitId == id || e.TargetId == id) && StatusEvent(e.Type)) return true;
            }
            return false;
        }


        private static void StatusAfterBeat(BattleEvent e)
        {
            if (!_playing || _b == null || !StatusEvent(e.Type) || IsBullet(e)) return;
            _rebuildDue = true;
            _statusDue = true;
        }
        private static readonly List<Rect> _iconRects = new List<Rect>();


        private static List<Rect> HeadIconRects()
        {
            _iconRects.Clear();
            _iconRects.AddRange(_statusRects);
            foreach (HeadIcon h in _headIcons) _iconRects.Add(new Rect(h.X, h.Y, h.W, h.H));
            return _iconRects;
        }


        internal static string DevHeadNames(Unit u)
        {
            string s;
            return u != null && _devHeadNames.TryGetValue(u.Id, out s) ? s : "";
        }


        internal static string DevHeadIcon(Unit u)
        {
            HeadLook h;
            if (u == null || !_headBefore.TryGetValue(u.Id, out h) || h.Icon == null) return "";
            return h.Icon + (h.Icon2 != null ? "+" + h.Icon2 : "") + " #" + ColorUtility.ToHtmlStringRGB(h.Color) + (h.Color == Ui.Warn ? "（黄，同追击）" : "")
                + " 写'" + ActsText(h.Acts) + "'";
        }


        internal static string DevHeadStatusHover(Unit u, int i)
        {
            int k = 0;
            foreach (KeyValuePair<int, StatusIcon> kv in _devHead)
            {
                if (u == null || kv.Key != u.Id) continue;
                if (k++ != i) continue;
                OnStatusHover(kv.Value.Tip, kv.Value.TipX, kv.Value.TipY, true);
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
                Image img = Ui.Box(_statusLayer, h.X, h.Y, h.W, h.H, new Color(0f, 0f, 0f, 0f), true);
                StatusIcon icon = img.gameObject.AddComponent<StatusIcon>();
                icon.Tip = h.Tip;
                icon.X = h.Cell.X; icon.Y = h.Cell.Y;
                icon.TipX = h.X + h.W / 2f; icon.TipY = h.Y;
            }
        }


        private struct HeadIcon { public float X, Y, W, H; public Pos Cell; public string Tip; }
        private static readonly List<HeadIcon> _headIcons = new List<HeadIcon>();

        private static readonly Dictionary<int, HeadRow.Box> _headBody = new Dictionary<int, HeadRow.Box>();
        private static string HeadTip(Unit u)
        {
            if (NRD.DirectorHost.Native)
            {
                string outcome = default;
                if (!NRD.CalStateTip.Allow(u, _b, ref outcome)) return outcome;
            }

            if (!u.Pest)
            {
                if (u.Mood == Mood.Challenging) return Loc.TN("nightrun.battle.mood_challenge", u.ChallengeLeft, u.ChallengeLeft);

                if (u.Barters && _b != null && _b.Barter && (u.Mood == Mood.Waiting || u.Mood == Mood.Unaware)) return Loc.T("nightrun.battle.mood_barter");
                if (u.Mood == Mood.Waiting) return Loc.T("nightrun.battle.mood_waiting");
                if (u.Mood == Mood.Pacified)
                    return u.Patrol == null ? Loc.T("nightrun.battle.mood_pacified", StillLook(u)) : Loc.T("nightrun.battle.mood_pacified_patrol");
                if (_b != null && _b.Dazed(u)) return Loc.T("nightrun.battle.intent_stunned");
                if (u.Mood == Mood.Unaware)
                    return UnawareLine(u) + TraitTail(u);
            }
            if (u.Intent.Card != CardKind.None || CaptainShows(u)) return CardHeadTip(u);
            switch (u.Intent.Kind)
            {
                case IntentKind.Pursue: return Loc.T("nightrun.battle.intent_pursue");
                case IntentKind.Charge: return Loc.T("nightrun.battle.intent_charge");
                case IntentKind.Sweep: return Loc.T("nightrun.battle.intent_sweep");
                case IntentKind.Stunned: return Loc.T("nightrun.battle.intent_stunned");
                case IntentKind.Dash: return Loc.T("nightrun.battle.intent_dash");
                case IntentKind.Devour: return Loc.T("nightrun.battle.intent_devour");

                case IntentKind.Fire: return Loc.T("nightrun.battle.intent_fire");
                case IntentKind.Reposition: return Loc.T("nightrun.battle.intent_reposition");
                case IntentKind.Reload: return Loc.T("nightrun.battle.intent_reload");
                case IntentKind.ClearJam: return Loc.T("nightrun.battle.intent_clearjam");
                case IntentKind.AlarmRun: return Loc.T("nightrun.battle.intent_alarm_run");
                case IntentKind.AlarmPull: return Loc.T("nightrun.battle.intent_alarm_pull");
                case IntentKind.Throw: return ThrowIntentText(u);
                case IntentKind.Haul: return Loc.T("nightrun.battle.intent_haul");
            }
            return "";
        }


        internal static string DevStatusTip { get; private set; }


        internal static bool DevHeadTip(Unit u)
        {
            if (u == null) return false;
            foreach (HeadIcon h in _headIcons)
                if (h.Cell == u.Pos && !string.IsNullOrEmpty(h.Tip)) { OnStatusHover(h.Tip, h.X + h.W / 2f, h.Y, true); return true; }
            return false;
        }


        internal static void OnStatusHover(string tip, float cx, float top, bool dev = false)
        {
            if (_tipLayer == null || (RealInputBlocked && !dev)) return;
            DevLayoutExport.NoteTipLayer(_tipLayer);
            Clear(_tipLayer);
            if (string.IsNullOrEmpty(tip)) return;



            if (FanOn()) { DevStatusTip = null; return; }
            if (CardTipBox(tip, cx, top)) return;
            const float w = 300f, pad = 8f, size = 14f;

            TextMeshProUGUI text = Ui.Text(_tipLayer, 0f, 0f, w - 2f * pad, 600f, size, TextAlignmentOptions.TopLeft, Ui.Ink, tip);
            float h = Mathf.Ceil(text.GetPreferredValues(tip, w - 2f * pad, 0f).y) + 2f * pad;
            float x = Mathf.Clamp(cx - w / 2f, VLeft + 2f, VLeft + AreaW - w - 2f);
            float y = top - h - 4f;
            if (y < VTop + 2f) y = top + Mathf.Round(_cell * 0.30f) + 4f;
            Ui.Box(_tipLayer, x, y, w, h, Ui.Panel);
            Ui.Frame(_tipLayer, x, y, w, h, 2f, Ui.Cyan);
            RectTransform trt = text.rectTransform;
            trt.SetAsLastSibling();
            trt.anchoredPosition = new Vector2(x + pad, -(y + pad - 2f));
            trt.sizeDelta = new Vector2(w - 2f * pad, h - 2f * pad + 4f);
            DevStatusTip = tip;
        }

        private static Color ChanceColor(int chance) { return chance >= 70 ? Ui.Good : chance >= 40 ? Ui.Warn : Ui.Bad; }





        private static void Badge(Pos at, string big, string small, Color color, params string[] extra)
        {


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



            float px = _ox + at.X * _cell, py = _oy + at.Y * _cell, mid = px + _cell * 0.5f;
            float minY = VTop + 2f, maxY = Mathf.Max(minY, VBar - h - 4f), maxX = Mathf.Max(VLeft + 2f, VLeft + AreaW - w - 2f);
            float topY = py - _cell * BadgeHead - h - 2f, belowY = py + _cell + 6f, sideY = py + _cell * 0.5f - h / 2f - _cell * 0.25f;
            var avoid = new List<Rect>();
            foreach (Rect q in PeopleRects(BadgeHead)) avoid.Add(Grow(q, 2f));
            if (before.HasValue) avoid.Add(Grow(before.Value, 6f));
            foreach (Rect q in _badgeRects) avoid.Add(Grow(q, 6f));
            if (_badgeKeep.HasValue) avoid.Add(_badgeKeep.Value);
            foreach (Rect q in _badgeKeepMore) avoid.Add(q);

            if (_menu != null && _menuRect.HasValue) avoid.Add(Grow(_menuRect.Value, 4f));
            float x = Mathf.Clamp(mid - w / 2f, VLeft + 2f, maxX), y = Mathf.Clamp(topY, minY, maxY), best = float.MaxValue;
            for (int ring = 0; ring < 3; ring++)
            {
                float s = ring * _cell;
                float[] xs = { mid - w / 2f, mid - w / 2f, px + _cell + 6f + s, px - w - 6f - s, px + _cell + 6f + s, px - w - 6f - s, px + _cell + 6f + s, px - w - 6f - s };
                float[] ys = { topY - s, belowY + s, sideY, sideY, topY - s, topY - s, belowY + s, belowY + s };
                for (int k = 0; k < xs.Length; k++)
                {
                    float tx = Mathf.Clamp(xs[k], VLeft + 2f, maxX), ty = Mathf.Clamp(ys[k], minY, maxY);
                    Rect r = new Rect(tx, ty, w, h);
                    float pressed = 0f;
                    foreach (Rect q in avoid) pressed += Overlap(r, q);
                    foreach (Rect q in _tagRects) pressed += Overlap(r, q) * 0.2f;
                    float pushed = Mathf.Abs(tx - xs[k]) + Mathf.Abs(ty - ys[k]);
                    float score = pressed * 1000f + ring * _cell * 40f + pushed * 2f + k;
                    if (score < best) { best = score; x = tx; y = ty; }
                }
            }


            if (_badgeTight || _badgeLead)
            {
                Vector2 bc = new Vector2(x + w / 2f, y + h / 2f);
                Vector2 edge = new Vector2(Mathf.Clamp(bc.x, px, px + _cell), Mathf.Clamp(bc.y, py, py + _cell));
                Vector2 from = new Vector2(Mathf.Clamp(edge.x, x, x + w), Mathf.Clamp(edge.y, y, y + h));
                if (Vector2.Distance(edge, from) > _cell * 0.35f)
                {
                    Color lc = color; lc.a = 0.75f;
                    Ui.Line(_boxLayer, from.x, from.y, edge.x, edge.y, 2f, lc);
                    Ui.Box(_boxLayer, edge.x - 3f, edge.y - 3f, 6f, 6f, lc);
                    DevBadgeLeads++;
                }
            }
            Image badgeBg = Ui.Box(_boxLayer, x, y, w, h, new Color(0.06f, 0.05f, 0.06f, 0.92f));
            badgeBg.raycastTarget = more.Contains(PartRow);
            if (badgeBg.raycastTarget) badgeBg.gameObject.AddComponent<PartCardHit>();
            DevLayoutExport.MarkWhole(badgeBg.rectTransform, "badge", big, at.X + ":" + at.Y + "," + small);
            Ui.Box(_boxLayer, x, y, 4f, h, color);
            Ui.Text(_boxLayer, x + 10f, y + 1f, w - 14f, 28f, 20f, TextAlignmentOptions.Left, color, big).enableWordWrapping = false;
            if (small.Length > 0) Ui.Text(_boxLayer, x + 10f, y + 27f, w - 14f, 20f, 13f, TextAlignmentOptions.Left, Ui.Ink, small).enableWordWrapping = false;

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
            DevBadgeCoversKeep = _badgeKeep.HasValue && Overlap(_badgeRect.Value, _badgeKeep.Value) > 0f;
            DevBadgeCoversMore = 0;
            foreach (Rect q in _badgeKeepMore) if (Overlap(_badgeRect.Value, q) > 0f) DevBadgeCoversMore++;
        }
    }
}
