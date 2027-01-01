using System;
using System.Collections.Generic;
using NightRun.Rules;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using EventType = NightRun.Rules.EventType;

namespace NightRun
{










    internal static partial class BattleView
    {
        private static RectTransform _alertRoot;
        private static string _alertSig;

        private static Battle.AlertPreview _alertPv;

        private const float AlertSegW = 11f, AlertSegGap = 2f, AlertZoneGap = 5f, AlertInset = 4f, AlertBarH = 24f, AlertLabelW = 40f, AlertClockMaxW = 270f;


        internal static Rect? DevAlertRect { get; private set; }

        internal static Rect? DevAlertBarRect { get; private set; }

        internal static string DevAlertClock { get; private set; }
        internal static bool DevAlertClockRed { get; private set; }
        internal static bool DevAlertClockGrace { get; private set; }

        internal static int DevAlertSolid { get; private set; }
        internal static int DevAlertSoft { get; private set; }
        internal static int DevAlertHatched { get; private set; }

        private static readonly List<KeyValuePair<Vector2, Color>> _devAlertCells = new List<KeyValuePair<Vector2, Color>>();

        internal static string DevAlertDrawn
        {
            get
            {
                if (_alertRoot == null || DevAlertBarRect == null) return "";
                var s = new System.Text.StringBuilder();
                foreach (KeyValuePair<Vector2, Color> cell in _devAlertCells)
                {
                    char top = '?';
                    for (int i = 0; i < _alertRoot.childCount; i++)
                    {
                        var rt = (RectTransform)_alertRoot.GetChild(i);
                        if (!rt.gameObject.activeSelf || rt.GetComponent<FadeFx>() != null) continue;
                        if ((rt.sizeDelta - new Vector2(AlertSegW, AlertBarH - 2f * AlertInset)).sqrMagnitude > 0.1f ||(rt.anchoredPosition - new Vector2(cell.Key.x, -cell.Key.y)).sqrMagnitude > 0.1f) continue;
                        Image img = rt.GetComponent<Image>();
                        if (img == null) continue;
                        Color c = cell.Value;
                        top = img.color == c ? 'S' : img.color == AlertSoftColor(c) ? 's' : img.color == AlertEmptyColor(c) ? '.' : '?';
                    }
                    s.Append(top);
                }
                return s.ToString();
            }
        }

        internal static float DevObjectiveW { get { return _objective != null ? _objective.rectTransform.sizeDelta.x : 0f; } }
        internal static float DevLifeLeft { get { return _lifeLeft; } }

        internal static float DevObjectiveTextW
        {
            get
            {
                if (_objective == null) return 0f;
                _objective.ForceMeshUpdate();
                return _objective.textBounds.size.x;
            }
        }

        internal static List<Pos> DevInvestigateLeg { get; private set; }
        internal static readonly List<KeyValuePair<Pos, int>> DevInvestigateMarks = new List<KeyValuePair<Pos, int>>();


        private static void BuildAlertBar(RectTransform root)
        {
            _alertRoot = Ui.Rect(root, "alert_bar", Edge, TopY + 3f, TaskMinW, 30f);
            _alertSig = null;
            DevAlertRect = null;
            DevAlertBarRect = null;
        }

        private static Color AlertZoneColor(int level)
        {
            if (_b.AlertFullAt(level)) return Ui.Bad;
            return _b.AlertSuspectAtLevel(level) ? Ui.Warn : Ui.Cyan;
        }

        private static Color AlertSoftColor(Color c) { return Color.Lerp(c, Color.white, 0.55f); }
        private static Color AlertEmptyColor(Color c) { return new Color(c.r * 0.22f, c.g * 0.22f, c.b * 0.22f, 1f); }

        private static float AlertBarW(int max) { return max * AlertSegW + (max - 1) * AlertSegGap + 2f * (AlertZoneGap - AlertSegGap) + 2f * AlertInset; }


        private static string AlertClockText(int grace)
        {
            int tier = _b.AlertTier;
            string clockN = _b.AlertRateShown(AlertSource.Clock, _b.AlertClock);
            return tier >= 3 ? Loc.T("nightrun.battle.alert_clock_combat", clockN)
                 : tier == 2 ? Loc.T("nightrun.battle.alert_clock_downed", clockN)
                 : grace > 0 ? Loc.TN("nightrun.battle.alert_clock_grace", grace, grace, _b.AlertRateShown(AlertSource.Clock, _b.Cfg.AlertClockDowned))
                 : Loc.T("nightrun.battle.alert_clock", clockN, _b.AlertIdleDivisor);
        }




        private static float DrawAlertClock(RectTransform root, float cx, float top, out string clock)
        {
            int grace = _b.AlertGraceLeft;
            bool red = _b.AlertTier >= 2, yellow = !red && grace > 0, boxed = red || yellow;
            clock = AlertClockText(grace);
            Image back = boxed ? Ui.Box(root, cx, top + 3f, 1f, 22f, red ? new Color(0.58f, 0.17f, 0.16f, 1f) : Ui.Warn) : null;
            TextMeshProUGUI text = Ui.Text(root, cx + (boxed ? 6f : 0f), top, AlertClockMaxW, 28f, 15f, TextAlignmentOptions.Left, red ? Ui.Ink : yellow ? new Color(0.10f, 0.08f, 0.04f, 1f) : Ui.Dim, clock);
            text.enableWordWrapping = false;
            float w = Mathf.Min(AlertClockMaxW, Mathf.Ceil(text.GetPreferredValues(clock, 999f, 28f).x) + (boxed ? 12f : 2f));
            if (back != null) back.rectTransform.sizeDelta = new Vector2(w, 22f);
            text.rectTransform.sizeDelta = new Vector2(w - (boxed ? 12f : 2f) + 2f, 28f);
            text.enableAutoSizing = true;
            text.fontSizeMin = 11f;
            text.fontSizeMax = 15f;
            return w;
        }


        private static int DrawAlertCells(RectTransform root, float barX, float y, int solid, int total, int hatchLo, int hatchHi, int flo, int fhi)
        {

            int max = Math.Max(1, _b.Cfg.AlertBarMax);
            float barW = AlertBarW(max);
            Image frame = Ui.Box(root, barX, y, barW, AlertBarH, Color.white);
            Sprite fs = null;
            try { fs = MachineryStyle.ProgressFrame; } catch (Exception) { }
            if (fs != null)
            {
                frame.sprite = fs;
                frame.type = Image.Type.Sliced;
                frame.pixelsPerUnitMultiplier = 0.5f;
            }
            else
            {
                frame.color = Ui.Off;
                Ui.Frame(root, barX, y, barW, AlertBarH, 2f, Ui.Dim);
            }
            float segH = AlertBarH - 2f * AlertInset, sx = barX + AlertInset, sy = y + AlertInset;
            int hatched = 0;
            RulesConfig cfg = _b.Cfg;
            _devAlertCells.Clear();
            for (int i = 0; i < max; i++)
            {
                int level = i + 1;
                Color c = AlertZoneColor(level);
                _devAlertCells.Add(new KeyValuePair<Vector2, Color>(new Vector2(sx, sy), c));
                if (level <= solid) Ui.Box(root, sx, sy, AlertSegW, segH, c);
                else if (level <= total) Ui.Box(root, sx, sy, AlertSegW, segH, AlertSoftColor(c));
                else
                {
                    Ui.Box(root, sx, sy, AlertSegW, segH, AlertEmptyColor(c));
                    if (level >= hatchLo && level <= hatchHi)
                    {
                        hatched++;
                        Ui.Frame(root, sx, sy, AlertSegW, segH, 1f, c);
                        Hatch(root, sx + 1f, sy + 1f, AlertSegW - 2f, segH - 2f, c);
                    }
                }

                if (level >= flo && level <= fhi && level <= total && !DevFeelOff)
                {
                    Image fl = Ui.Box(root, sx, sy, AlertSegW, segH, new Color(1f, 1f, 1f, 0.85f));
                    fl.raycastTarget = false;
                    fl.gameObject.AddComponent<FadeFx>().Begin(0.06f, 0.24f, 0.85f);
                    DevAlertFlashes++;
                }
                sx += AlertSegW + (level == cfg.AlertSuspectAt - 1 || level == max - 1 ? AlertZoneGap : AlertSegGap);
            }
            return hatched;
        }




        private static void DrawAlertBar()
        {
            if (_alertRoot == null || _b == null) return;
            RulesConfig cfg = _b.Cfg;
            int max = Math.Max(1, cfg.AlertBarMax);
            bool shown = _b.AlertShown && !_b.IsOver;
            int total = _b.AlertLevel, soft = _b.AlertSoft;
            total = Mathf.Clamp(total, 0, max);
            soft = Mathf.Clamp(soft, 0, total);
            int solid = total - soft;
            int tier = _b.AlertTier;
            string clockN = _b.AlertRateShown(AlertSource.Clock, _b.AlertClock);
            Battle.AlertPreview pv = _playing ? default(Battle.AlertPreview) : _alertPv;
            int hatchLo = 0, hatchHi = -1;
            if (pv.Shown) { hatchLo = Math.Max(total + 1, pv.From + 1); hatchHi = Math.Min(max, pv.Hi); }
            int grace = _b.AlertGraceLeft;

            int reporters;
            using (PlayScreen.Before()) reporters = _b.IsOver ? 0 : _b.Reporters().Count;
            string sig = shown + "|" + grace + "|" + solid + "|" + soft + "|" + tier + "|" + clockN + "|" + hatchLo + "-" + hatchHi + "|" + reporters;
            if (sig == _alertSig) return;
            _alertSig = sig;
            int flo = _alertFlashLo, fhi = _alertFlashHi;
            _alertFlashLo = 1; _alertFlashHi = 0;
            Clear(_alertRoot);
            DevAlertHatched = 0;
            DevAlertReporters = null;
            if (!shown)
            {
                DevAlertRect = null; DevAlertBarRect = null; DevAlertClock = null; DevAlertClockRed = false; DevAlertClockGrace = false;

                if (reporters > 0)
                {
                    float rw = ReportersWidth(reporters);
                    DrawReporters(12f, reporters, rw);
                    DrawTaskBox(true, Mathf.Max(TaskMinW, rw + 24f));
                }
                else DrawTaskBox(false, TaskMinW);
                return;
            }


            float barW = AlertBarW(max);
            bool red = tier >= 2, yellow = !red && grace > 0;


            const float left = 12f;
            float barX = left + AlertLabelW + 6f;
            float cx = barX + barW + 10f;
            string clock;
            float clockW = DrawAlertClock(_alertRoot, cx, 4f, out clock);
            float right = cx + clockW;
            float repW = reporters > 0 ? ReportersWidth(reporters) : 0f;
            if (reporters > 0) right += 10f + repW;
            DrawTaskBox(true, Mathf.Max(TaskMinW, right + 12f));

            const float y = 6f;
            Ui.Text(_alertRoot, left, 4f, AlertLabelW, 28f, 17f, TextAlignmentOptions.Left, Ui.Ink, Loc.T("nightrun.battle.alert_label")).enableWordWrapping = false;
            int hatched = DrawAlertCells(_alertRoot, barX, y, solid, total, hatchLo, hatchHi, flo, fhi);
            Ui.PonderArea(_alertRoot, left, y, barX + barW - left, AlertBarH, "bar:alert");
            if (reporters > 0) DrawReporters(cx + clockW + 10f, reporters, repW);

            DevAlertRect = new Rect(Edge + left, TopY + 7f, right - left, 28f);
            DevAlertBarRect = new Rect(Edge + barX, TopY + 3f + y, barW, AlertBarH);
            DevAlertClock = clock;
            DevAlertClockRed = red;
            DevAlertClockGrace = yellow;
            DevAlertSolid = solid;
            DevAlertSoft = soft;
            DevAlertHatched = hatched;
        }


        private static int _alertFlashLo = 1, _alertFlashHi;

        internal static int DevAlertFlashes;


        internal static string DevAlertReporters { get; private set; }


        private static float ReportersWidth(int n)
        {
            string s = Loc.T("nightrun.cartel.alert_reporters", n);
            TextMeshProUGUI t = Ui.Text(_alertRoot, -4000f, 4f, 400f, 28f, 15f, TextAlignmentOptions.Left, Ui.Ink, s);
            t.enableWordWrapping = false;
            float w = Mathf.Ceil(t.GetPreferredValues(s, 999f, 28f).x) + 12f;
            UnityEngine.Object.Destroy(t.gameObject);
            return w;
        }




        private static void DrawReporters(float x, int n, float w)
        {
            string s = Loc.T("nightrun.cartel.alert_reporters", n);
            Ui.Box(_alertRoot, x, 7f, w, 22f, new Color(0.58f, 0.17f, 0.16f, 1f));
            Ui.Text(_alertRoot, x + 6f, 4f, w - 10f, 28f, 15f, TextAlignmentOptions.Left, Ui.Ink, s).enableWordWrapping = false;
            DevAlertReporters = s;
        }


        private static void Hatch(Transform parent, float x, float y, float w, float h, Color c)
        {
            const float step = 5f;
            for (float t = -h + 2f; t < w; t += step)
            {

                float s0 = Mathf.Max(0f, -t / h), s1 = Mathf.Min(1f, (w - t) / h);
                if (s1 - s0 < 0.08f) continue;
                Ui.Line(parent, x + t + s0 * h, y + h - s0 * h, x + t + s1 * h, y + h - s1 * h, 1.5f, c);
            }
        }




        private static string AlertRange(int lo, int hi, bool plus)
        {
            string p = plus ? "+" : "";

            Shown.Put(ShownItem.AlertLo, lo, tag: plus ? "rise" : "to");
            if (lo != hi) Shown.Put(ShownItem.AlertHi, hi, tag: plus ? "rise" : "to");
            return lo == hi ? p + lo : p + lo + "~" + hi;
        }





        private static List<KeyValuePair<string, Color>> AlertPreviewLines(Battle.AlertPreview v)
        {
            var lines = new List<KeyValuePair<string, Color>>();
            if (!v.Shown) return lines;
            string range = AlertRange(v.Lo - v.From, v.Hi - v.From, true);
            int src = v.Parts != null && v.Parts.Count > 0 ? v.Parts[0].Source : -1;
            bool crowbar = src == AlertSource.Crowbar;
            string first = crowbar ? Loc.T("nightrun.battle.mp_alert_crowbar", range)
                         : src == AlertSource.Switch ? Loc.T("nightrun.cartel.mp_alert_switch", range)
                         : src == AlertSource.Junk ? Loc.T("nightrun.battle.mp_alert_junk", range)
                         : src == AlertSource.Laser ? Loc.T("nightrun.battle.mp_alert_laser", range)
                         : src == AlertSource.Casing ? Loc.T("nightrun.battle.mp_alert_casing", range)
                         : src == AlertSource.Smoke ? Loc.T("nightrun.battle.mp_alert_smoke", range)
                         : src == AlertSource.Author ? Loc.T("nightrun.battle.mp_alert_author", range)
                         : v.AnyNear ? Loc.T("nightrun.battle.mp_alert_near", range)
                         : Loc.T("nightrun.battle.mp_alert_pass", range);
            lines.Add(new KeyValuePair<string, Color>(first, Ui.Warn));
            string to = AlertRange(v.Lo, v.Hi, false);
            if (v.FullNum > 0)
                lines.Add(new KeyValuePair<string, Color>(v.FullNum >= v.FullDen ? Loc.T("nightrun.battle.mp_alert_full_sure", Shown.Put(ShownItem.Alert, v.From), to)
                    : Shown.T("nightrun.battle.mp_alert_full", Shown.A(ShownItem.Alert, v.From), to, Shown.A(ShownItem.Count, 0, v.FullNum.ToString()), Shown.A(ShownItem.Count, 0, v.FullDen.ToString())), Ui.Bad));
            else if (v.SuspectNum > 0)
                lines.Add(new KeyValuePair<string, Color>(v.SuspectNum >= v.SuspectDen ? Loc.T("nightrun.battle.mp_alert_suspect_sure", Shown.Put(ShownItem.Alert, v.From), to)
                    : Shown.T("nightrun.battle.mp_alert_suspect", Shown.A(ShownItem.Alert, v.From), to, Shown.A(ShownItem.Count, 0, v.SuspectNum.ToString()), Shown.A(ShownItem.Count, 0, v.SuspectDen.ToString())), Ui.Warn));
            return lines;
        }


        private static string CrowbarAlertText(Door d)
        {
            if (_b == null) return "";
            Battle.AlertPreview v = _b.CrowbarAlertAt(d);
            if (!v.Shown) return "";
            _alertPv = v;
            string s = "";
            foreach (KeyValuePair<string, Color> l in AlertPreviewLines(v))
                s += "\n<color=#" + ColorUtility.ToHtmlStringRGB(l.Value) + ">" + l.Key + "</color>";
            return s;
        }


        private static void AlertBeat(BattleEvent e)
        {
            if (e.Type == EventType.AlertRose && e.Amount > 0) { _alertFlashLo = Math.Max(1, e.From.X - e.Amount + 1); _alertFlashHi = e.From.X; _alertSig = null; }
            else if (e.Type != EventType.AlertRose && e.Type != EventType.AlertFell && e.Type != EventType.AlertSpotted) return;
            if (_playing) DrawAlertBar();
        }







        private static List<Pos> InvestigateLeg(Unit u, List<KeyValuePair<Pos, int>> marks)
        {
            List<Pos> route = _b.InvestigateRoute();
            if (route == null || route.Count == 0) return null;
            return WalkLeg(u, route, _b.InvestigateFixed ? _b.InvestigateIdx : 0, _b.InvestigateFixed ? _b.InvestigateStage : 0, _b.InvestigateSchedule(), marks);
        }


        private static List<Pos> WalkLeg(Unit u, List<Pos> route, int idx, int stage, List<Pos> sched, List<KeyValuePair<Pos, int>> marks)
        {
            idx = Mathf.Clamp(idx, 0, route.Count - 1);
            var leg = new List<Pos>();
            if (stage == 0) for (int i = idx; i < route.Count; i++) leg.Add(route[i]);
            else for (int i = idx; i >= 0; i--) leg.Add(route[i]);
            if (leg.Count < 2) return null;
            Pos end = leg[leg.Count - 1];
            var seen = new HashSet<Pos>();
            for (int k = 0; k < sched.Count; k++)
            {
                Pos c = sched[k];
                if (!(c == u.Pos) && seen.Add(c)) marks.Add(new KeyValuePair<Pos, int>(c, k + 1));
                if (c == end) break;
            }
            return leg;
        }


        private static void DrawInvestigate(List<Pos> leg, List<KeyValuePair<Pos, int>> marks)
        {
            DevInvestigateLeg = leg;
            DevInvestigateMarks.Clear();
            if (leg == null) return;
            DrawLookLeg(leg, marks);
            foreach (KeyValuePair<Pos, int> m in marks)
                if (!(m.Key == leg[leg.Count - 1] && m.Key == _b.Hero.Pos)) DevInvestigateMarks.Add(m);
        }


        private static void DrawLookLeg(List<Pos> leg, List<KeyValuePair<Pos, int>> marks)
        {
            Color col = NextVisionCol;
            for (int i = 1; i < leg.Count; i++)
            {
                Vector2 a = Center(leg[i - 1]), b = Center(leg[i]);
                if (i == leg.Count - 1)
                {

                    Vector2 dir = (b - a).normalized;
                    Vector2 tip = b - dir * (_cell * 0.30f);
                    Dashed(a, tip, 3f, col);
                    Vector2 side = new Vector2(-dir.y, dir.x), back = tip - dir * (_cell * 0.18f);
                    Ui.Line(_rangeLayer, tip.x, tip.y, back.x + side.x * _cell * 0.11f, back.y + side.y * _cell * 0.11f, 3f, col);
                    Ui.Line(_rangeLayer, tip.x, tip.y, back.x - side.x * _cell * 0.11f, back.y - side.y * _cell * 0.11f, 3f, col);
                }
                else Dashed(a, b, 3f, col);
            }
            Pos end = leg[leg.Count - 1];
            float r = Mathf.Max(8f, Mathf.Round(_cell * 0.16f / 2f) * 2f);
            foreach (KeyValuePair<Pos, int> m in marks)
            {
                if (m.Key == end && m.Key == _b.Hero.Pos) continue;
                Vector2 c = Center(m.Key);
                float cx = Mathf.Round(c.x), cy = Mathf.Round(c.y);
                Ui.Disc(_tagLayer, cx, cy, r, col);
                Ui.Disc(_tagLayer, cx, cy, r - 2f, new Color(0.10f, 0.08f, 0.10f, 0.92f));
                Ui.Text(_tagLayer, cx - r, cy - r - 1f, 2f * r, 2f * r, Mathf.Max(12f, Mathf.Round(r * 1.25f)), TextAlignmentOptions.Center, col, m.Value.ToString()).enableWordWrapping = false;
            }
        }


        private static string InvestigateText(Unit u = null)
        {
            LookWalk w = u != null ? _b.CasingWalkOf(u.Id) : null;
            int stage = w != null ? w.Stage : _b.InvestigateFixed ? _b.InvestigateStage : 0;
            if (stage == 1) return w != null && w.Stay > 1 ? Loc.T("nightrun.battle.gift_open", w.Stay - w.Stood) : Loc.T("nightrun.battle.investigate_stay");
            if (stage == 2) return Loc.T("nightrun.battle.investigate_back");
            return Loc.T("nightrun.battle.investigate_go");
        }
    }
}
