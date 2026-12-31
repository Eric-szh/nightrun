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


        private static string _rangeSig;


        private static readonly Color NextVisionCol = new Color(1.00f, 0.60f, 0.20f, 0.95f);
        private static readonly Color RangeCanAct = new Color(0.42f, 0.80f, 0.95f, 0.95f);
        private static readonly Color RangeMoveOnly = new Color(0.93f, 0.76f, 0.28f, 0.85f);

        private static readonly Color GuardRing = new Color(190f / 255f, 120f / 255f, 235f / 255f);
        private static readonly Color PursueHit = new Color(0.90f, 0.26f, 0.22f, 0.95f);
        private static readonly Color PursueMiss = new Color(0.90f, 0.26f, 0.22f, 0.40f);
        private static readonly Color DevourPrey = new Color(0.48f, 0.12f, 0.10f, 0.90f);















        internal static readonly List<int> DevPursuersDrawn = new List<int>();

        internal static readonly List<int> DevDashersDrawn = new List<int>();

        internal static readonly List<int> DevDevourDrawn = new List<int>();

        internal static bool DevYouFramed;

        private static void DrawRange(Unit p, HashSet<Pos> reach, HashSet<Pos> reach2)
        {
            p = _b.Player;
            if (_rangeLayer == null) return;
            var sig = new System.Text.StringBuilder();
            sig.Append(OursSig()).Append(p.Pos.X).Append(',').Append(p.Pos.Y).Append('|').Append(p.AP).Append('|').Append(_playing).Append(_b.IsOver);
            foreach (HashSet<Pos> set in new[] { reach, reach2 })
            {
                int sum = 0;
                foreach (Pos c in set) sum += c.X * 31 + c.Y * 977;
                sig.Append('|').Append(set.Count).Append(':').Append(sum);
            }



            DevPursuersDrawn.Clear();
            List<CardMark> cardMarks = CardMarks(sig);


            var chargers = new List<Unit>();
            var chargeEnds = new List<Pos>();
            if (!_b.IsOver && !_playing)
                foreach (Unit u in _b.Units)
                {
                    if (u.IsAlly || u.Down || u.Intent.Kind != IntentKind.Charge) continue;
                    if (!IntentShown(u)) continue;
                    List<Pos> lane = _b.IntentCells(u);
                    if (lane.Count == 0) continue;
                    chargers.Add(u); chargeEnds.Add(lane[lane.Count - 1]);
                    sig.Append("|c").Append(u.Id).Append(u.Pos.X).Append(',').Append(u.Pos.Y).Append('>').Append(lane[lane.Count - 1].X).Append(',').Append(lane[lane.Count - 1].Y);
                }


            var dashers = new List<Unit>();
            DevDashersDrawn.Clear();
            if (!_b.IsOver && !_playing)
                foreach (Unit u in _b.Units)
                {
                    if (u.IsAlly || u.Down || u.Intent.Kind != IntentKind.Dash || u.Intent.Dest == u.Pos) continue;
                    if (!IntentShown(u)) continue;
                    dashers.Add(u);
                    DevDashersDrawn.Add(u.Id);
                    sig.Append("|d").Append(u.Id).Append(u.Pos.X).Append(',').Append(u.Pos.Y).Append('>').Append(u.Intent.Dest.X).Append(',').Append(u.Intent.Dest.Y);
                }


            var devourers = new List<Unit>();
            var devourPrey = new List<Unit>();
            DevDevourDrawn.Clear();
            if (!_b.IsOver && !_playing)
                foreach (Unit u in _b.Units)
                {
                    if (u.IsAlly || u.Down || u.Intent.Kind != IntentKind.Devour || !IntentShown(u)) continue;
                    Unit prey = _b.Units.Find(r => r.Id == u.Intent.TargetId);
                    if (prey == null || prey.Down) continue;
                    devourers.Add(u); devourPrey.Add(prey);
                    DevDevourDrawn.Add(u.Id);
                    sig.Append("|e").Append(u.Id).Append(u.Pos.X).Append(',').Append(u.Pos.Y).Append('>').Append(u.Intent.Dest.X).Append(',').Append(u.Intent.Dest.Y)
                       .Append('>').Append(prey.Pos.X).Append(',').Append(prey.Pos.Y);
                }




            var nextVision = new HashSet<Pos>();
            var walkers = new List<Unit>();
            var walkTo = new List<Pos>();
            if (!_b.IsOver && !_playing)
            {
                Unit only = HoveredWatcher();
                foreach (Unit u in _b.Units)
                {
                    if (only == null && !_showAllIntents) break;
                    if (only != null && u != only) continue;
                    Pos np; Dir nf;
                    List<Pos> cells = NextVisionOf(u, out np, out nf);
                    if (cells == null) continue;
                    foreach (Pos c in cells) nextVision.Add(c);


                    if (np != u.Pos && !_b.Examining(u.Id) && _b.WanderPath(u) == null) { walkers.Add(u); walkTo.Add(np); }
                    sig.Append("|v").Append(u.Id).Append(u.Pos.X).Append(',').Append(u.Pos.Y).Append('>').Append(np.X).Append(',').Append(np.Y).Append((int)nf);
                }
                if (only != null) sig.Append("|only").Append(only.Id);
            }




            var shooters = new List<Unit>();
            var shots = new List<ShotPreview>();
            if (!_b.IsOver && !_playing)
                foreach (Unit u in _b.Units)
                {
                    if (u.IsAlly || u.Down || !u.Intent.Ranged || !Battle.GunHasRounds(u) || !IntentShown(u) || _b.AttackBroken(u)) continue;
                    ShotPreview v = _b.PreviewEnemyShot(u);
                    shooters.Add(u); shots.Add(v);
                    sig.Append("|g").Append(u.Id).Append(u.Pos.X).Append(',').Append(u.Pos.Y).Append('>').Append(v.From.X).Append(',').Append(v.From.Y)
                       .Append(v.Visible).Append(v.BlockedAt.X).Append(',').Append(v.BlockedAt.Y).Append(':').Append(v.Chance).Append(v.Loaded).Append(v.Gun).Append(v.Grenade)
                       .Append(u.Intent.Card == CardKind.GrenadeShot ? "g" + v.Aim.X + "," + v.Aim.Y + ":" + v.Damage : "");
                }



            Unit runner = !_b.IsOver && !_playing ? _b.AlarmRunner : null;
            List<Pos> runRoute = null;
            if (runner != null && !IntentShown(runner) && !(_b.Alarm != null && _hoverX == _b.Alarm.Cell.X && _hoverY == _b.Alarm.Cell.Y)) runner = null;
            if (runner != null && !runner.Down && (runner.Intent.Kind == IntentKind.AlarmRun || runner.Intent.Kind == IntentKind.AlarmPull))
            {
                runRoute = _b.AlarmRoute(runner);
                sig.Append("|al").Append(runner.Id).Append(runner.Pos.X).Append(',').Append(runner.Pos.Y).Append('>')
                   .Append(runner.Intent.Dest.X).Append(',').Append(runner.Intent.Dest.Y).Append((int)runner.Intent.Kind).Append(':').Append(runRoute.Count);
            }
            else runner = null;


            List<Pos> invLeg = null;
            var invMarks = new List<KeyValuePair<Pos, int>>();
            if (!_b.IsOver && !_playing && _b.InvestigatorId >= 0)
            {
                Unit iu = _b.Find(_b.InvestigatorId);
                if (iu != null && !iu.Down && iu.Mood == Mood.Unaware && IntentShown(iu))
                {
                    invLeg = InvestigateLeg(iu, invMarks);
                    if (invLeg != null)
                    {
                        sig.Append("|inv").Append(iu.Id);
                        foreach (Pos c in invLeg) sig.Append(c.X).Append(',').Append(c.Y).Append(';');
                        foreach (KeyValuePair<Pos, int> m in invMarks) sig.Append(m.Value).Append('@').Append(m.Key.X).Append(',').Append(m.Key.Y);
                        sig.Append('p').Append(p.Pos.X).Append(',').Append(p.Pos.Y);
                    }
                }
            }

            List<LookLeg> casings = CasingLegs(sig);

            List<WanderMark> wanders = !_b.IsOver && !_playing ? WanderMarks(sig) : new List<WanderMark>();

            List<HaulMark> hauls = !_b.IsOver && !_playing ? HaulMarks(sig) : new List<HaulMark>();

            List<Pos> ledgerWarns = LedgerWarnMarks(sig);

            List<ChainMark> chains = ChainMarks(sig);

            HashSet<Pos> guarded = !_b.IsOver ? _b.GuardCells() : null;
            if (guarded != null) foreach (Pos c in guarded) sig.Append(c.X).Append(',').Append(c.Y).Append(';');
            sig.Append("|all").Append(_showAllIntents).Append("|intro").Append(IntroSig());
            string now = sig.ToString();
            if (now == _rangeSig) return;
            _rangeSig = now;

            if (reach2.Count > 0) reach2.Add(p.Pos);
            if (reach.Count > 0) reach.Add(p.Pos);
            Color inner = _b.CanStrikeAfterMoves(1) ? RangeCanAct : RangeMoveOnly;
            Color outer = _b.CanStrikeAfterMoves(2) ? RangeCanAct : RangeMoveOnly;
            string outlineNow = OutlineKey(reach, inner) + "/" + OutlineKey(reach2, outer);
            bool keepOutline = _rangeOutline != null && _rangeOutline.parent == _rangeLayer && outlineNow == _rangeOutlineSig;
            if (keepOutline) _rangeOutline.SetParent(_rangeLayer.parent, false);
            Clear(_rangeLayer);
            Clear(_tagLayer);
            DrawInvestigate(invLeg, invMarks);
            DrawCasingLegs(casings);
            DrawWander(wanders);
            if (guarded != null) OutlineDashed(_rangeLayer, guarded, GuardRing, Mathf.Max(3f, Mathf.Round(_cell * 0.064f)), 5, 0.545f, 0.064f);
            DrawChains(chains);
            if (nextVision.Count > 0) NextVisionDots(nextVision);
            for (int i = 0; i < walkers.Count; i++) Arrow(Center(walkers[i].Pos), Center(walkTo[i]), Mathf.Max(3f, _cell * 0.05f), NextVisionCol);


            if (keepOutline) { _rangeOutline.SetParent(_rangeLayer, false); _rangeOutline.SetAsLastSibling(); }
            else
            {
                _rangeOutline = Ui.Rect(_rangeLayer, "outline", 0f, 0f, CanvasW, CanvasH);
                _rangeOutlineSig = outlineNow;

                if (reach2.Count > 0) OutlineDashed(_rangeOutline, reach2, new Color(outer.r, outer.g, outer.b, 0.65f), 2f, 2, 0.60f, 0f);
                if (reach.Count > 0) Outline(_rangeOutline, reach, inner, 3f);
            }

            bool anyBite = DrawCardMarks(cardMarks);
            DevYouFramed = anyBite;

            for (int i = 0; i < dashers.Count; i++)
            {
                Dashed(Center(dashers[i].Pos), Center(dashers[i].Intent.Dest), 3f, PursueMiss);
                CellFrame(dashers[i].Intent.Dest, PursueMiss, 2f);
            }

            for (int i = 0; i < devourers.Count; i++)
            {
                Unit u = devourers[i];
                Vector2 stop = Center(u.Intent.Dest);
                if (u.Intent.Dest != u.Pos)
                {
                    Dashed(Center(u.Pos), stop, 3f, PursueMiss);
                    CellFrame(u.Intent.Dest, PursueMiss, 2f);
                }

                Vector2 to = Center(devourPrey[i].Pos);
                Vector2 dir = (to - stop).normalized;
                Arrow(stop, to - dir * (_cell * 0.42f), 4f, PursueMiss);
                CellFrame(devourPrey[i].Pos, DevourPrey, 3f);
            }

            for (int i = 0; i < chargers.Count; i++)
            {
                Vector2 from = Center(chargers[i].Pos), to = Center(chargeEnds[i]);
                Vector2 dir = (to - from).normalized;

                Arrow(from + dir * (_cell * 0.40f), to + dir * (_cell * 0.38f), 5f, PursueHit);
            }

            if (runner != null)
            {




                bool running = runner.Intent.Kind == IntentKind.AlarmRun;
                int split = running && !(runner.Intent.Dest == runner.Pos) ? runRoute.IndexOf(runner.Intent.Dest) : -1;
                Color later = new Color(PursueHit.r, PursueHit.g, PursueHit.b, 0.6f);
                Vector2 prev = Center(runner.Pos);
                for (int i = 0; i < runRoute.Count; i++)
                {
                    Vector2 next = Center(runRoute[i]);
                    if (i <= split) Dashed(prev, next, 3f, PursueHit);
                    else Dashed(prev, next, 2f, later);
                    prev = next;
                }
                if (running && !(runner.Intent.Dest == runner.Pos))
                {
                    CellFrame(runner.Intent.Dest, PursueHit, 2f);

                    Pos nextCell = split + 1 < runRoute.Count ? runRoute[split + 1] : _b.Alarm.Cell;
                    Vector2 outDir = Center(nextCell) - Center(runner.Intent.Dest);
                    StepLabel(runner.Intent.Dest, "1", PursueHit, outDir.x < -0.5f && outDir.y < -0.5f);
                }

                Pos pullFrom = runRoute.Count > 0 ? runRoute[runRoute.Count - 1] : runner.Pos;
                if (_b.AlarmPullableFrom(pullFrom))
                {
                    Vector2 a = Center(pullFrom), t = Center(_b.Alarm.Cell);
                    Vector2 dir = (t - a).normalized;
                    Arrow(a, t - dir * (_cell * 0.42f), running ? 2f : 4f, running ? later : PursueHit);
                }
                CellFrame(_b.Alarm.Cell, PursueHit, 3f);
            }

            var shotAt = new HashSet<Pos>();
            _tagRects.Clear();
            _lineSegs.Clear();
            for (int i = 0; i < shooters.Count; i++)
            {
                Unit u = shooters[i];
                ShotPreview v = shots[i];
                bool live = Battle.ShotReady(v) && !(v.Grenade && v.Chance <= 0);
                Color col = live ? PursueHit : PursueMiss;

                float grow = IntroFrac(u);
                if (!(v.Stand == u.Pos) && IntroCellOn(u, v.Stand)) CellFrame(v.Stand, col, 2f);

                if (v.Peek && grow >= 1f)
                {
                    Dashed(Center(v.Stand), Center(v.From), 2f, col);
                    CellFrame(v.From, col, 2f);
                }
                Vector2 a = Chest(v.From);
                bool lobCard = u.Intent.Card == CardKind.GrenadeShot;
                Pos who = TargetPos(u), aimAt = lobCard ? v.Aim : who;
                if (grow >= 1f) AddAlsoReached(u, shotAt);
                if (grow < 1f)
                {

                    Vector2 e = Chest(v.Visible ? aimAt : v.BlockedAt);
                    Vector2 m = Vector2.Lerp(a, e, grow);
                    if (grow > 0f) Ui.Line(_rangeLayer, a.x, a.y, m.x, m.y, v.Visible ? 3f : 2f, col);
                }
                else if (v.Visible)
                {
                    if (live && (!lobCard || v.Damage > 0)) shotAt.Add(who);

                    Vector2 b = Chest(aimAt);
                    Vector2 dir = (b - a).normalized;
                    Ui.Line(_rangeLayer, a.x, a.y, b.x - dir.x * _cell * 0.30f, b.y - dir.y * _cell * 0.30f, 3f, col);
                    _lineSegs.Add(new KeyValuePair<Vector2, Vector2>(a, b));

                    ShotTagOnLine(a, b, v.Grenade ? Loc.T("nightrun.battle.tag_grenade") : _b.TakenShots(u, v).Left(v).Chance + "%", live ? Ui.Bad : Ui.Dim);

                    if (v.Grenade && v.Chance > 0 && v.FanCells != null)
                        foreach (Pos fc in v.FanCells) CellFrame(fc, col, 2f);
                }
                else
                {

                    Vector2 w = Chest(v.BlockedAt);
                    Dashed(a, w, 2f, PursueMiss);
                    _lineSegs.Add(new KeyValuePair<Vector2, Vector2>(a, w));
                    ShotTag(w, Loc.T("nightrun.battle.los_blocked"), Ui.Dim);
                }
            }
            DrawHaulMarks(hauls);
            DrawLedgerWarns(ledgerWarns);
            foreach (Pos c in shotAt) CellFrame(c, PursueHit, 3f);
            DevYouFramed |= shotAt.Contains(_b.Hero.Pos);
        }


        private static readonly List<Rect> _tagRects = new List<Rect>();

        private static readonly List<KeyValuePair<Vector2, Vector2>> _lineSegs = new List<KeyValuePair<Vector2, Vector2>>();
        private static readonly List<KeyValuePair<Vector2, Vector2>> _aimSegs = new List<KeyValuePair<Vector2, Vector2>>();


        private static float SegInside(Vector2 a, Vector2 b, Rect r)
        {
            float t0 = 0f, t1 = 1f, dx = b.x - a.x, dy = b.y - a.y;
            float[] p = { -dx, dx, -dy, dy };
            float[] q = { a.x - r.xMin, r.xMax - a.x, a.y - r.yMin, r.yMax - a.y };
            for (int i = 0; i < 4; i++)
            {
                if (Mathf.Abs(p[i]) < 1e-6f) { if (q[i] < 0f) return 0f; continue; }
                float t = q[i] / p[i];
                if (p[i] < 0f) { if (t > t1) return 0f; if (t > t0) t0 = t; }
                else { if (t < t0) return 0f; if (t < t1) t1 = t; }
            }
            return t1 > t0 ? (t1 - t0) * Mathf.Sqrt(dx * dx + dy * dy) : 0f;
        }

        private static float Overlap(Rect a, Rect b)
        {
            float ox = Mathf.Min(a.xMax, b.xMax) - Mathf.Max(a.xMin, b.xMin), oy = Mathf.Min(a.yMax, b.yMax) - Mathf.Max(a.yMin, b.yMin);
            return ox > 0f && oy > 0f ? ox * oy : 0f;
        }





        private static List<Rect> PeopleRects(float head = PeopleHead)
        {
            var list = new List<Rect>();
            if (_b == null) return list;
            foreach (Unit u in _b.Units)
            {
                if (u.Down) continue;
                list.Add(BodyRect(_playing ? PosOf(u.Id) : u.Pos, head));
            }
            return list;
        }


        private static Rect BodyRect(Pos c, float head)
        {
            return new Rect(_ox + c.X * _cell, _oy + c.Y * _cell - _cell * head, _cell, _cell * (1f + head));
        }



        private const float PeopleHead = 0.75f;

        private const float BadgeHead = 1.0f;

        private static Rect Grow(Rect r, float m) { return new Rect(r.x - m, r.y - m, r.width + 2f * m, r.height + 2f * m); }







        private static void ShotTagOnLine(Vector2 a, Vector2 b, string text, Color color)
        {
            float w = Mathf.Max(44f, text.Length * 15f + 12f), h = 24f;
            List<Rect> people = PeopleRects();
            var walls = new List<Rect>();
            Grid g = _b.Grid;
            for (int gy = 0; gy < g.H; gy++)
                for (int gx = 0; gx < g.W; gx++)
                    if (g.Get(new Pos(gx, gy)) == Terrain.FullCover)
                        walls.Add(new Rect(_ox + gx * _cell, _oy + gy * _cell - _cell * 0.45f, _cell, _cell * 1.45f));
            float best = float.MaxValue, bestPeople = 0f;
            Vector2 at = (a + b) / 2f;

            System.Func<Vector2, float, bool> tryAt = (p, linePenalty) =>
            {
                Rect shown = MapShown();
                Rect r = new Rect(Mathf.Clamp(p.x - w / 2f, shown.xMin + 2f, shown.xMax - w - 2f), p.y - h / 2f, w, h);
                if (r.yMin < shown.yMin + 2f || r.yMax > shown.yMax - 2f) return false;
                float pe = 0f;
                foreach (Rect q in people) pe += Overlap(r, q);



                foreach (Rect q in walls) pe += Overlap(r, q);
                float score = linePenalty + pe * 40f;
                foreach (Rect q in _tagRects) score += Overlap(r, q) * 20f;
                if (score >= best) return false;
                best = score; bestPeople = pe; at = new Vector2(r.center.x, p.y);
                return true;
            };
            for (int i = 0; i <= 12; i++)
            {
                float t = 0.20f + 0.05f * i;
                tryAt(Vector2.Lerp(a, b, t), Mathf.Abs(t - 0.5f) * w * h * 0.2f);
            }



            if (bestPeople > 0f)
            {
                Vector2 dir = (b - a).sqrMagnitude > 1f ? (b - a).normalized : Vector2.right;
                Vector2 nrm = new Vector2(-dir.y, dir.x);
                float[] ts = { 0.5f, 0.35f, 0.65f, 0.2f, 0.8f };
                float[] offs = { 0.6f, 0.9f, 1.2f, 1.6f };
                foreach (float off in offs)
                    foreach (float t in ts)
                        for (int sgn = -1; sgn <= 1; sgn += 2)
                        {
                            Vector2 p = Vector2.Lerp(a, b, t) + nrm * (sgn * off * _cell);
                            tryAt(p, Mathf.Abs(t - 0.5f) * w * h * 0.2f + off * _cell * w * 0.6f);
                        }
            }
            ShotTag(at, text, color);
        }


        private static void ShotTag(Vector2 at, string text, Color color)
        {
            float w = Mathf.Max(44f, text.Length * 15f + 12f), h = 24f;
            Rect shown = MapShown();
            float x = Mathf.Clamp(at.x - w / 2f, shown.xMin + 2f, shown.xMax - w - 2f), y = at.y - h / 2f;
            _tagRects.Add(new Rect(x, y, w, h));
            Ui.Box(_tagLayer, x, y, w, h, new Color(0.06f, 0.05f, 0.06f, 0.88f));
            Ui.Box(_tagLayer, x, y, 3f, h, color);
            Ui.Text(_tagLayer, x + 3f, y, w - 3f, h, 16f, TextAlignmentOptions.Center, color, text).enableWordWrapping = false;
        }


        private static void NextVisionDots(HashSet<Pos> cells)
        {
            float s = Mathf.Max(3f, Mathf.Round(_cell * 0.07f));
            Color col = new Color(NextVisionCol.r, NextVisionCol.g, NextVisionCol.b, 0.85f);
            foreach (Pos c in cells)
            {
                float x0 = _ox + c.X * _cell, y0 = _oy + c.Y * _cell;
                for (int i = 0; i < 2; i++)
                    for (int j = 0; j < 2; j++)
                        Ui.Box(_rangeLayer, x0 + _cell * (0.25f + 0.5f * i) - s / 2f, y0 + _cell * (0.25f + 0.5f * j) - s / 2f, s, s, col);
            }
        }


        private static void StepLabel(Pos c, string text, Color color, bool right = false)
        {
            float inset = Mathf.Round(_cell * 0.10f);

            float lx = right ? _ox + c.X * _cell + _cell - inset - 4f - _cell * 0.4f : _ox + c.X * _cell + inset + 4f;
            Ui.Text(_tagLayer, lx, _oy + c.Y * _cell + inset + 1f, _cell * 0.4f, _cell * 0.3f, Mathf.Round(_cell * 0.20f),
                right ? TextAlignmentOptions.TopRight : TextAlignmentOptions.TopLeft, new Color(color.r, color.g, color.b, Mathf.Max(color.a, 0.75f)), text);
        }


        private static void Arrow(Vector2 from, Vector2 tip, float thick, Color col)
        {
            if ((tip - from).sqrMagnitude < 1f) return;
            Vector2 dir = (tip - from).normalized;
            Vector2 side = new Vector2(-dir.y, dir.x);
            Vector2 back = tip - dir * (_cell * 0.20f);
            Ui.Line(_rangeLayer, from.x, from.y, tip.x, tip.y, thick, col);
            Ui.Line(_rangeLayer, tip.x, tip.y, back.x + side.x * _cell * 0.12f, back.y + side.y * _cell * 0.12f, thick, col);
            Ui.Line(_rangeLayer, tip.x, tip.y, back.x - side.x * _cell * 0.12f, back.y - side.y * _cell * 0.12f, thick, col);
        }

        private static Vector2 Center(Pos c) { return new Vector2(_ox + c.X * _cell + _cell * 0.5f, _oy + c.Y * _cell + _cell * 0.5f); }

        private static RectTransform _rangeOutline;
        private static string _rangeOutlineSig;


        private static string OutlineKey(HashSet<Pos> set, Color color)
        {
            if (set.Count == 0) return "";
            var cells = new List<int>(set.Count);
            foreach (Pos c in set) cells.Add(c.Y * 1000 + c.X);
            cells.Sort();
            var key = new System.Text.StringBuilder();
            key.Append(_cell).Append(',').Append(_ox).Append(',').Append(_oy).Append(',').Append(color.r).Append(',').Append(color.g).Append(',').Append(color.b).Append(',').Append(color.a);
            foreach (int i in cells) key.Append(';').Append(i);
            return key.ToString();
        }


        private static void Outline(RectTransform layer, HashSet<Pos> set, Color color, float t)
        {
            foreach (Pos c in set)
            {
                float x0 = _ox + c.X * _cell, y0 = _oy + c.Y * _cell;
                if (!set.Contains(new Pos(c.X, c.Y - 1))) Ui.Box(layer, x0 - t / 2f, y0 - t / 2f, _cell + t, t, color);
                if (!set.Contains(new Pos(c.X, c.Y + 1))) Ui.Box(layer, x0 - t / 2f, y0 + _cell - t / 2f, _cell + t, t, color);
                if (!set.Contains(new Pos(c.X - 1, c.Y))) Ui.Box(layer, x0 - t / 2f, y0 - t / 2f, t, _cell + t, color);
                if (!set.Contains(new Pos(c.X + 1, c.Y))) Ui.Box(layer, x0 + _cell - t / 2f, y0 - t / 2f, t, _cell + t, color);
            }
        }





        private static void OutlineDashed(RectTransform layer, HashSet<Pos> set, Color color, float t, int n, float fill, float inset)
        {
            float d = _cell * fill / n, s = Mathf.Round(_cell * inset);
            foreach (Pos c in set)
            {
                float x0 = _ox + c.X * _cell, y0 = _oy + c.Y * _cell;
                bool up = !set.Contains(new Pos(c.X, c.Y - 1)), down = !set.Contains(new Pos(c.X, c.Y + 1));
                bool left = !set.Contains(new Pos(c.X - 1, c.Y)), right = !set.Contains(new Pos(c.X + 1, c.Y));
                for (int k = 0; k < n; k++)
                {
                    float o = _cell * (k + (1f - fill) / 2f) / n;
                    if (up) Ui.Box(layer, x0 + o, y0 + s - t / 2f, d, t, color);
                    if (down) Ui.Box(layer, x0 + o, y0 + _cell - s - t / 2f, d, t, color);
                    if (left) Ui.Box(layer, x0 + s - t / 2f, y0 + o, t, d, color);
                    if (right) Ui.Box(layer, x0 + _cell - s - t / 2f, y0 + o, t, d, color);
                }
            }
        }


        private static void CellFrame(Pos c, Color color, float t)
        {
            float inset = Mathf.Round(_cell * 0.10f);
            Ui.Frame(_rangeLayer, _ox + c.X * _cell + inset, _oy + c.Y * _cell + inset, _cell - 2f * inset, _cell - 2f * inset, t, color);
        }

        private static void Dashed(Vector2 a, Vector2 b, float thick, Color color)
        {
            float len = (b - a).magnitude;
            if (len < 1f) return;
            Vector2 dir = (b - a) / len;
            const float on = 10f, off = 7f;
            for (float d = 0f; d < len; d += on + off)
            {
                Vector2 s0 = a + dir * d, s1 = a + dir * Mathf.Min(len, d + on);
                Ui.Line(_rangeLayer, s0.x, s0.y, s1.x, s1.y, thick, color);
            }
        }
    }
}
