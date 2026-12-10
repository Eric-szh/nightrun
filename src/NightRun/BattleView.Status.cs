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





        private static readonly Color StatusAim = new Color(0.90f, 0.76f, 0.30f);
        private static readonly Color StatusBleed = new Color(0.82f, 0.28f, 0.26f);
        private static readonly Color StatusPain = new Color(0.86f, 0.52f, 0.30f);

        private static void DrawStatus(Unit p)
        {
            Clear(_statusLayer);
            Clear(_tipLayer);
            _statusRects.Clear();
            _devHead.Clear();
            _devHeadNames.Clear();
            if (_b.IsOver) return;
            if (!_playing) { _statusBefore.Clear(); _statusDownBefore.Clear(); }
            foreach (Unit u in _b.Units)
            {


                List<StatusEntry> was;
                bool frozen = _playing && _statusBefore.TryGetValue(u.Id, out was) && StatusPending(u.Id);
                if (!frozen && (u.Body == BodyState.Dead || u.Body == BodyState.Fled)) continue;



                var marks = new List<StatusEntry>();
                if (frozen) marks.AddRange(_statusBefore[u.Id]);
                else if (u.IsAlly)
                {

                    foreach (StatusEntry e in StatusList.Player(_b))
                        if (e.Icon == "nr_icon_aim" || e.Key == "bleed" || e.Key == "watch" || e.Key == "retaliate" || e.Key == "guard" || e.Key == "stun") marks.Add(e);
                }
                else foreach (StatusEntry e in StatusList.Other(_b, u)) if (e.Icon != null) marks.Add(e);
                if (!_playing) _statusBefore[u.Id] = new List<StatusEntry>(marks);
                if (marks.Count == 0) continue;
                Pos upos = PosOf(u.Id);


                float size = Mathf.Round(_cell * 0.30f), gap = 2f;
                string downLeft;
                if (frozen) _statusDownBefore.TryGetValue(u.Id, out downLeft);
                else downLeft = u.Body == BodyState.Bleeding ? u.BleedOutLeft.ToString() : null;
                if (!_playing && downLeft != null) _statusDownBefore[u.Id] = downLeft;

                string tail = downLeft;
                Color tailCol = StatusBleed;
                foreach (StatusEntry me in marks) if (me.Num > 0) { tail = "×" + me.Num; tailCol = StatusAim; }
                bool downNum = tail != null;
                float tailW = tail == null ? 0f : tail.Length > 1 ? size * 0.5f * tail.Length + size * 0.3f : size * 0.8f;


                float cx = _ox + upos.X * _cell, cy = _oy + upos.Y * _cell;
                HeadRow.Box pipsRel, pips;
                if (_headPips.TryGetValue(u.Id, out pipsRel)) pips = new HeadRow.Box(cx + pipsRel.X, cy + pipsRel.Y, pipsRel.W, pipsRel.H);
                else
                {

                    float pip = HeadBar.Height(HeadBar.Ap(_cell));
                    pips = new HeadRow.Box(cx + _cell / 2f, cy + _cell * 0.88f - _cell * 1.02f - pip - 5f, 0f, pip);
                }
                var obstacles = new List<HeadRow.Box>();
                float columnTop = pips.Y;
                foreach (HeadIcon h in _headIcons)
                {
                    obstacles.Add(new HeadRow.Box(h.X, h.Y, h.Size, h.Size));
                    if ((h.Cell == u.Pos || h.Cell == upos) && h.Y < columnTop) columnTop = h.Y;
                }
                foreach (Unit v in _b.Units)
                {
                    if (v == u || v.Body == BodyState.Dead || v.Body == BodyState.Fled) continue;
                    Pos vp = PosOf(v.Id);
                    float vx = _ox + vp.X * _cell, vy = _oy + vp.Y * _cell;
                    HeadRow.Box rel;
                    if (_headPips.TryGetValue(v.Id, out rel)) obstacles.Add(new HeadRow.Box(vx + rel.X, vy + rel.Y, rel.W, rel.H));
                    if (_headBody.TryGetValue(v.Id, out rel)) obstacles.Add(new HeadRow.Box(vx + rel.X, vy + rel.Y, rel.W, rel.H));
                }
                foreach (Rect sr in _statusRects) obstacles.Add(new HeadRow.Box(sr.x, sr.y, sr.width, sr.height));
                float mapL = Mathf.Max(VLeft + 2f, _ox), mapR = Mathf.Min(VLeft + AreaW - 2f, _ox + _b.Grid.W * _cell);
                HeadRow.Result place = HeadRow.Place(cx, _cell, pips, size, gap, marks.Count, downNum ? tailW : 0f, mapL, mapR, VTop, obstacles, columnTop);
                int shown = place.Shown;
                string moreTip = null;
                if (place.More)
                {
                    var rest = new List<string>();
                    for (int i = shown; i < marks.Count; i++) rest.Add(marks[i].Tip);
                    moreTip = string.Join("\n", rest.ToArray());
                }
                int n = shown + (moreTip != null ? 1 : 0);
                float x0 = place.X0, y = Mathf.Round(place.Y);
                var drawn = new List<string>();
                for (int i = 0; i < n; i++)
                {
                    float x = x0 + i * (size + gap);
                    bool more = i == shown;
                    Ui.Box(_statusLayer, x - 1f, y - 1f, size + 2f, size + 2f, new Color(Ui.PanelDark.r, Ui.PanelDark.g, Ui.PanelDark.b, 0.85f));
                    _statusRects.Add(new Rect(x - 1f, y - 1f, size + 2f, size + 2f));
                    Image img;
                    if (more)
                    {
                        img = Ui.Box(_statusLayer, x, y, size, size, new Color(Ui.PanelDark.r, Ui.PanelDark.g, Ui.PanelDark.b, 0.01f), true);
                        Ui.Text(_statusLayer, x - 2f, y - 1f, size + 4f, size + 2f, _cell * 0.20f, TextAlignmentOptions.Center, Ui.Cyan, "+" + (marks.Count - shown));
                        drawn.Add("+" + (marks.Count - shown));
                    }
                    else
                    {
                        StatusEntry e = marks[i];
                        Sprite sprite = Art.Get(e.Icon);
                        img = Ui.Box(_statusLayer, x, y, size, size, HeadColor(e), true);
                        if (sprite != null) img.sprite = sprite;
                        drawn.Add(e.Name);
                    }
                    StatusIcon icon = img.gameObject.AddComponent<StatusIcon>();
                    icon.Tip = more ? moreTip : marks[i].Tip;
                    icon.X = upos.X; icon.Y = upos.Y;
                    icon.TipX = x + size / 2f; icon.TipY = y;
                    _devHead.Add(new KeyValuePair<int, StatusIcon>(u.Id, icon));
                }

                if (downNum)
                    Ui.Text(_statusLayer, x0 + n * (size + gap), y - 2f, Mathf.Max(size * 1.4f, tailW), size + 4f, _cell * 0.24f, TextAlignmentOptions.Left, tailCol, tail);
                _devHeadNames[u.Id] = string.Join("、", drawn.ToArray());
            }
        }


        private static Color HeadColor(StatusEntry e)
        {
            if (e.Icon == "nr_icon_aim" || e.Icon == "nr_icon_stun" || e.Icon == "nr_icon_watch" || e.Icon == "nr_icon_retaliate" || e.Icon == "nr_icon_dazzle"
                || e.Icon == "nr_icon_guard" || (e.Icon != null && e.Icon.StartsWith("nr_icon_suppress"))) return StatusAim;
            if (e.Icon == "nr_icon_bleed" || e.Icon == "nr_icon_alarm") return StatusBleed;
            if (e.Icon == "nr_icon_pain") return e.Tone == 2 ? StatusBleed : StatusPain;
            if (e.Icon == "nr_icon_witness") return StatusAim;
            return Ui.Cyan;
        }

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
            _statusDue = true;
        }
        private static readonly List<Rect> _iconRects = new List<Rect>();


        private static List<Rect> HeadIconRects()
        {
            _iconRects.Clear();
            _iconRects.AddRange(_statusRects);
            foreach (HeadIcon h in _headIcons) _iconRects.Add(new Rect(h.X, h.Y, h.Size, h.Size));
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
                + (string.IsNullOrEmpty(h.Num) ? "" : " 数'" + h.Num + "'");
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
                Image img = Ui.Box(_statusLayer, h.X - 2f, h.Y - 2f, h.Size + 4f, h.Size + 4f, new Color(0f, 0f, 0f, 0f), true);
                StatusIcon icon = img.gameObject.AddComponent<StatusIcon>();
                icon.Tip = h.Tip;
                icon.X = h.Cell.X; icon.Y = h.Cell.Y;
                icon.TipX = h.X + h.Size / 2f; icon.TipY = h.Y;
            }
        }


        private struct HeadIcon { public float X, Y, Size; public Pos Cell; public string Tip; }
        private static readonly List<HeadIcon> _headIcons = new List<HeadIcon>();

        private static readonly Dictionary<int, HeadRow.Box> _headPips = new Dictionary<int, HeadRow.Box>();
        private static readonly Dictionary<int, HeadRow.Box> _headBody = new Dictionary<int, HeadRow.Box>();

        private static readonly Dictionary<int, HeadRow.Shift> _barShift = new Dictionary<int, HeadRow.Shift>();


        private static IEnumerable<Unit> ShownAt(Pos c)
        {
            if (!_playing)
            {
                Unit u = _b.UnitAt(c);
                if (u != null) yield return u;
                yield break;
            }
            foreach (Unit u in _b.Units)
            {
                Pos at;
                if (!_visPos.TryGetValue(u.Id, out at) || at != c) continue;
                if (_visHidden.Contains(u.Id)) continue;
                if (u.Down && !_visStanding.Contains(u.Id)) continue;
                yield return u;
            }
        }


        private static HeadRow.Box BarBase(Unit u, float px, float py)
        {
            float ap = HeadBar.Ap(_cell);
            float bodyH = _cell * BodyFrac(u), by = py + _cell * 0.88f - bodyH;
            float total = u.IsAlly ? MeBlockW(u, ap) : HeadBar.Width(u.MaxHp, ap), barH = u.IsAlly ? MeBlockH(u, ap) : HeadBar.Height(ap);
            return new HeadRow.Box(px + Mathf.Round((_cell - total) / 2f), Mathf.Round(by - barH - 5f), total, barH);
        }


        private static void BarShifts()
        {
            _barShift.Clear();
            _barAt.Clear();
            var ids = new List<int>();
            var bars = new List<HeadRow.Box>();
            Grid g = _b.Grid;
            for (int y = 0; y < g.H; y++)
                for (int x = 0; x < g.W; x++)
                {
                    Pos c = new Pos(x, y);
                    foreach (Unit u in ShownAt(c))
                    {
                        ids.Add(u.Id);
                        bars.Add(BarBase(u, _ox + x * _cell, _oy + y * _cell));
                    }
                }
            if (bars.Count == 0) return;
            float ap = HeadBar.Ap(_cell);
            float mapL = Mathf.Max(VLeft + 2f, _ox), mapR = Mathf.Min(VLeft + AreaW - 2f, _ox + g.W * _cell);
            HeadRow.Shift[] s = HeadRow.StackBars(bars, StackStep(ap), StackPad(ap), mapL, mapR);
            for (int i = 0; i < ids.Count; i++) _barShift[ids[i]] = s[i];

            for (int i = 0; i < ids.Count; i++) _barAt[ids[i]] = new HeadRow.Box(bars[i].X + s[i].Dx, bars[i].Y - s[i].Lift, bars[i].W, bars[i].H);
        }

        private static string HeadTip(Unit u)
        {

            if (!u.Pest)
            {
                if (u.Mood == Mood.Challenging) return Loc.TN("nightrun.battle.mood_challenge", u.ChallengeLeft, u.ChallengeLeft);

                if (u.Barters && _b != null && _b.Barter && (u.Mood == Mood.Waiting || u.Mood == Mood.Unaware)) return Loc.T("nightrun.battle.mood_barter");
                if (u.Mood == Mood.Waiting) return Loc.T("nightrun.battle.mood_waiting");
                if (u.Mood == Mood.Pacified)
                    return u.Patrol == null ? Loc.T("nightrun.battle.mood_pacified", StillLook(u)) : Loc.T("nightrun.battle.mood_pacified_patrol");
                if (u.Mood == Mood.Unaware)
                    return UnawareLine(u) + TraitTail(u);
            }
            if (u.Intent.Card != CardKind.None) return CardHeadTip(u);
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
                if (h.Cell == u.Pos && !string.IsNullOrEmpty(h.Tip)) { OnStatusHover(h.Tip, h.X + h.Size / 2f, h.Y, true); return true; }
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
