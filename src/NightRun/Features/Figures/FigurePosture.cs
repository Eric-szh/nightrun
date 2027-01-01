using System;
using System.Collections.Generic;
using NightRun.Rules;

namespace NightRun
{




    internal struct FigurePosture
    {
        internal bool Hurt, Crouch, Lean;

        internal bool Lowered;

        internal int Dx, Dy;

        internal int Low;

        internal float Keep;

        internal string Key { get { return (Hurt ? "h" : "") + (Crouch ? "c" + Low : "") + (Lean ? "l" + Dx : "") + (Lowered ? "d" : ""); } }


        internal void Offset(bool side, out int x, out int y)
        {
            x = y = 0;
            if (!Crouch && !Lean) return;
            x = Dx * (Lean ? side ? 1 : 6 : 11);
            y = Dy > 0 ? Crouch ? 33 : 18 : Dy * 14;
        }


        internal double Apply(FigureStill s, FigureView view, double aim, bool aiming)
        {
            FigurePose p = s.Pose;
            bool side = s.Facing == Facings.Side;
            if (Hurt)
            {
                Add(p, "bob", 2); Add(p, "low", 3); Add(p, "lean", side ? 4 : 1);
                p.Set("head", side ? 2 : 1, side ? 2 : 3);
                if (side) Feet(p, -8, 0, 0, 7);
            }
            if (Crouch)
            {
                if (side)
                {
                    p.Set("bob", Low > 0 ? Low : 10); p.Set("lean", 4); p.Set("head", 1, 1); p.Set("coat", 12); p.Set("low", 1);
                    Feet(p, -13, 1, 62, 9);
                }
                else
                {
                    p.Set("bob", Low > 0 ? Low : 6); p.Set("head", 0, 1); p.Set("kneel", 1);
                    p.Set("low", s.Facing == Facings.Front ? -4 : 0);
                }
            }
            if (Lowered) { p.Set("carry", side ? 55 : 1); p.Set("reach", 11); p.Set("low", 2); }
            if (!Lean || aiming) return aim;
            int toward = view.Flip ? -Dx : Dx;
            Add(p, "bob", 2);
            if (side) { p.Set("lean", toward > 0 ? 4 : -3); p.Set("hand", 14, 7); return -86; }
            p.Set("lean", Dx); p.Set("head", Dx, 1);
            return aim;
        }


        internal void Ease(FigureStill s, FigureView view, double aim, double w)
        {
            var fall = new Dictionary<string, double[]>(s.Pose.Values, StringComparer.Ordinal);
            Apply(s, view, aim, false);
            foreach (string name in new List<string>(s.Pose.Values.Keys))
            {
                double[] to = s.Pose.Values[name], from;
                fall.TryGetValue(name, out from);
                if (from == to) continue;
                var v = new double[to.Length];
                for (int i = 0; i < v.Length; i++)
                {
                    double a = from != null && i < from.Length ? from[i] : 0;
                    v[i] = a + (to[i] - a) * w;
                }
                s.Pose.Values[name] = v;
            }
        }





        internal void Onto(FigureStill s, FigureStill stand, FigureView view, double aim)
        {
            var upright = new Dictionary<string, double[]>(stand.Pose.Values, StringComparer.Ordinal);
            Apply(stand, view, aim, true);
            foreach (KeyValuePair<string, double[]> kv in stand.Pose.Values)
            {
                double[] from, at;
                upright.TryGetValue(kv.Key, out from);
                if (from == kv.Value) continue;
                s.Pose.Values.TryGetValue(kv.Key, out at);
                var v = new double[Math.Max(kv.Value.Length, at != null ? at.Length : 0)];
                bool feet = kv.Key.StartsWith(FigurePose.Feet, StringComparison.Ordinal);
                for (int i = 0; i < v.Length; i++)
                {
                    double was = from != null && i < from.Length ? from[i] : 0, move = (at != null && i < at.Length ? at[i] : 0) - was, bend = (i < kv.Value.Length ? kv.Value[i] : was) - was;
                    v[i] = was + (!feet ? move + bend : Math.Abs(move) > Math.Abs(bend) ? move : bend);
                }
                s.Pose.Values[kv.Key] = v;
            }
        }

        private static void Add(FigurePose p, string name, double v) { p.Set(name, p.Get(name) + v); }

        private static void Feet(FigurePose p, double nearX, double nearY, double nearTurn, double farX)
        {
            p.Set("feet.near", nearX, nearY, nearTurn);
            p.Set("feet.far", farX, 0, 0);
        }
    }
}
