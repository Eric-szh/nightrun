using System.Collections.Generic;
using NightRun.Rules;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NightRun
{









    internal static partial class BattleView
    {

        private static readonly Color WatchLineCol = new Color(0.98f, 0.84f, 0.26f, 0.95f);
        private static readonly Color ChainLabelBg = new Color(0.10f, 0.08f, 0.12f, 0.88f);


        internal static readonly List<string> DevChainDrawn = new List<string>();

        private struct ChainMark
        {
            public int Kind;
            public Pos From, To;
            public bool Solid;
            public Pos[] Loop;
            public List<Pos> Steps;
            public string Label;
        }




        private static string WatchTraitLine(Unit u)
        {
            Battle.WatchLine w = _b.WatchOf(u);
            if (!w.Shown) return null;

            Unit p = _b.FindAny(w.PartnerId);
            string who = p == null ? Name(w.PartnerId) : p.Id == Battle.HeroId ? Loc.T("nightrun.log.you") : Loc.T("nightrun.log.unit_label", KindName(p), p.Id);
            return w.Looking ? Loc.TN("nightrun.battle.trait_watch_look", w.Rounds, who, w.Rounds)
                             : Loc.TN("nightrun.battle.trait_watch_away", w.Rounds, w.Rounds, who);
        }


        private static string CheckTraitLine(Unit u)
        {
            List<int> rounds;
            List<KeyValuePair<int, Pos>> posts = _b.CheckPostsOf(u, out rounds);
            string s = null;
            for (int i = 0; i < posts.Count; i++)
            {
                if (rounds[i] < 0) continue;
                string one = Loc.TN("nightrun.battle.trait_check", rounds[i], rounds[i], Name(posts[i].Key));
                s = s == null ? one : Loc.T("nightrun.run.join2", s, one);
            }
            return s ?? Loc.T("nightrun.battle.trait_check_none");
        }




        private static List<ChainMark> ChainMarks(System.Text.StringBuilder sig)
        {
            var list = new List<ChainMark>();
            if (_b == null || _b.IsOver || _playing) return list;
            foreach (Unit u in _b.Units)
            {
                if (u.IsAlly || u.Down) continue;
                Battle.WatchLine w = _b.WatchOf(u);
                if (w.Shown && !_b.MissingKnown(w.PartnerId))
                {
                    string label = w.Looking ? Loc.TN("nightrun.battle.chain_watch_look", w.Rounds, w.Rounds) : Loc.TN("nightrun.battle.chain_watch_away", w.Rounds, w.Rounds);
                    list.Add(new ChainMark { Kind = 0, From = u.Pos, To = w.Post, Solid = w.Looking, Label = label });
                    sig.Append("|cw").Append(u.Id).Append(u.Pos.X).Append(',').Append(u.Pos.Y).Append('>').Append(w.Post.X).Append(',').Append(w.Post.Y)
                       .Append(w.Looking ? 's' : 'd').Append(w.Rounds);
                }
                Pos[] loop = _b.CheckLoopOf(u);
                if (loop == null || loop.Length < 2) continue;
                list.Add(new ChainMark { Kind = 1, From = u.Pos, Loop = loop });
                sig.Append("|cl").Append(u.Id).Append(loop.Length);
                List<Pos> steps = _b.CheckSteps(u);
                if (steps.Count > 0)
                {
                    list.Add(new ChainMark { Kind = 2, From = u.Pos, Steps = steps });
                    sig.Append("|cs").Append(u.Id).Append(u.Pos.X).Append(',').Append(u.Pos.Y);
                    foreach (Pos c in steps) sig.Append('>').Append(c.X).Append(',').Append(c.Y);
                }
                List<int> rounds;
                List<KeyValuePair<int, Pos>> posts = _b.CheckPostsOf(u, out rounds);
                for (int i = 0; i < posts.Count; i++)
                {
                    string label = rounds[i] > 0 ? Loc.TN("nightrun.battle.chain_check_in", rounds[i], rounds[i]) : null;
                    list.Add(new ChainMark { Kind = 3, From = u.Pos, To = posts[i].Value, Label = label });
                    sig.Append("|cp").Append(u.Id).Append('>').Append(posts[i].Key).Append('@').Append(posts[i].Value.X).Append(',').Append(posts[i].Value.Y).Append(':').Append(rounds[i]);
                }
            }
            return list;
        }


        private static void DrawChains(List<ChainMark> marks)
        {
            DevChainDrawn.Clear();
            float t = 3f, edge = t + 2f * WanderEdgePx;

            for (int pass = 0; pass < 2; pass++)
            {
                foreach (ChainMark m in marks)
                {
                    float th = pass == 0 ? edge : t;
                    switch (m.Kind)
                    {
                        case 0:
                            {
                                Color c = pass == 0 ? WanderEdge : WatchLineCol;
                                Vector2 a = Center(m.From), b = Center(m.To);
                                if (m.Solid) Ui.Line(_rangeLayer, a.x, a.y, b.x, b.y, th, c);
                                else Dashed(a, b, th, c);
                                break;
                            }
                        case 1:
                            {

                                Color c = pass == 0 ? WanderEdge : new Color(NextVisionCol.r, NextVisionCol.g, NextVisionCol.b, 0.70f);
                                float lt = pass == 0 ? 2f + 2f * WanderEdgePx : 2f;
                                for (int i = 0; i < m.Loop.Length; i++)
                                    Dashed(Center(m.Loop[i]), Center(m.Loop[(i + 1) % m.Loop.Length]), lt, c);
                                break;
                            }
                        case 2:
                            {
                                Color c = pass == 0 ? WanderEdge : NextVisionCol;
                                var line = new List<Pos> { m.From };
                                line.AddRange(m.Steps);
                                for (int i = 1; i < line.Count; i++)
                                {
                                    Vector2 a = Center(line[i - 1]), b = Center(line[i]);
                                    if (i == line.Count - 1)
                                    {
                                        Vector2 dir = (b - a).normalized;
                                        Vector2 tip = b - dir * (_cell * 0.30f);
                                        Dashed(a, tip, th, c);
                                        Vector2 side = new Vector2(-dir.y, dir.x), back = tip - dir * (_cell * 0.18f);
                                        Ui.Line(_rangeLayer, tip.x, tip.y, back.x + side.x * _cell * 0.11f, back.y + side.y * _cell * 0.11f, th, c);
                                        Ui.Line(_rangeLayer, tip.x, tip.y, back.x - side.x * _cell * 0.11f, back.y - side.y * _cell * 0.11f, th, c);
                                    }
                                    else Dashed(a, b, th, c);
                                }
                                break;
                            }
                        case 3:
                            {

                                float inset = Mathf.Round(_cell * 0.06f);
                                Ui.Frame(_rangeLayer, _ox + m.To.X * _cell + inset, _oy + m.To.Y * _cell + inset, _cell - 2f * inset, _cell - 2f * inset,
                                    pass == 0 ? th : t - 1f, pass == 0 ? WanderEdge : NextVisionCol);
                                break;
                            }
                    }
                }
            }
            foreach (ChainMark m in marks)
            {
                switch (m.Kind)
                {
                    case 0:
                        {
                            Vector2 a = Center(m.From), b = Center(m.To);
                            ChainLabel(WatchLabelAt(a, b, m.Label), m.Label, WatchLineCol);
                            DevChainDrawn.Add("watch " + m.From.X + "," + m.From.Y + ">(" + m.To.X + "," + m.To.Y + ") " + (m.Solid ? "solid" : "dashed") + " " + m.Label);
                            break;
                        }
                    case 1: DevChainDrawn.Add("loop " + m.From.X + "," + m.From.Y + " " + m.Loop.Length + "格"); break;
                    case 2:
                        {
                            Pos end = m.Steps[m.Steps.Count - 1];
                            DevChainDrawn.Add("step " + m.From.X + "," + m.From.Y + ">(" + end.X + "," + end.Y + ")");
                            break;
                        }
                    case 3:
                        {

                            if (m.Label != null) ChainLabel(new Vector2(_ox + (m.To.X + 0.5f) * _cell, _oy + (m.To.Y + 1f) * _cell + _cell * 0.18f), m.Label, NextVisionCol);
                            DevChainDrawn.Add("post " + m.From.X + "," + m.From.Y + ">(" + m.To.X + "," + m.To.Y + ") " + (m.Label ?? "-"));
                            break;
                        }
                }
            }
        }


        private static Vector2 WatchLabelAt(Vector2 a, Vector2 b, string text)
        {
            float lift = _cell * 0.30f;
            Vector2 first = (a + b) / 2f + new Vector2(0f, -lift);
            foreach (float along in new[] { 0.5f, 0.75f, 0.25f })
                foreach (float dy in new[] { -lift, lift })
                {
                    Vector2 at = Vector2.Lerp(a, b, along) + new Vector2(0f, dy);
                    if (!OnCasingRoute(at, text)) return at;
                }
            return first;
        }

        private static bool OnCasingRoute(Vector2 at, string text)
        {
            float size = Mathf.Max(12f, Mathf.Round(_cell * 0.20f));
            float hw = (Mathf.Ceil(Ui.TextW(text, size)) + 10f) / 2f, hh = (size + 6f) / 2f;
            foreach (List<Pos> leg in DevCasingLegs)
                for (int i = 1; i < leg.Count; i++)
                    for (int s = 0; s <= 10; s++)
                    {
                        Vector2 p = Vector2.Lerp(Center(leg[i - 1]), Center(leg[i]), s / 10f);
                        if (Mathf.Abs(p.x - at.x) < hw && Mathf.Abs(p.y - at.y) < hh) return true;
                    }
            float r = _cell * 0.16f;
            foreach (KeyValuePair<Pos, int> m in DevCasingMarks)
            {
                Vector2 p = Center(m.Key);
                if (Mathf.Abs(p.x - at.x) < hw + r && Mathf.Abs(p.y - at.y) < hh + r) return true;
            }
            return false;
        }


        private static void ChainLabel(Vector2 at, string text, Color col)
        {
            if (string.IsNullOrEmpty(text)) return;
            float size = Mathf.Max(12f, Mathf.Round(_cell * 0.20f));
            float w = Mathf.Ceil(Ui.TextW(text, size)) + 10f, h = size + 6f;
            float x = Mathf.Round(at.x - w / 2f), y = Mathf.Round(at.y - h / 2f);
            Image bg = Ui.Box(_tagLayer, x, y, w, h, ChainLabelBg);
            bg.raycastTarget = false;
            TextMeshProUGUI tm = Ui.Text(_tagLayer, x, y - 1f, w, h, size, TextAlignmentOptions.Center, col, text);
            tm.enableWordWrapping = false;
            tm.raycastTarget = false;
        }
    }
}
