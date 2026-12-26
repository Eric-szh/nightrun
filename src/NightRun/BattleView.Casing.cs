using System.Collections.Generic;
using NightRun.Rules;

namespace NightRun
{






    internal static partial class BattleView
    {

        private struct LookLeg
        {
            public List<Pos> Leg;
            public List<KeyValuePair<Pos, int>> Marks;
        }


        internal static readonly List<List<Pos>> DevCasingLegs = new List<List<Pos>>();
        internal static readonly List<KeyValuePair<Pos, int>> DevCasingMarks = new List<KeyValuePair<Pos, int>>();


        private static List<LookLeg> CasingLegs(System.Text.StringBuilder sig)
        {
            var list = new List<LookLeg>();
            if (_b == null || _b.IsOver || _playing) return list;
            if (_throwKind != null && _hoverX >= 0 && Throwables.Of(_throwKind.Value).Walks)
            {
                Pos c = new Pos(_hoverX, _hoverY);
                string why;
                List<Pos> path, schedule;
                if (CanDo(BattleAction.Throw(_throwKind.Value, c), out why))
                {
                    Unit u = _b.PreviewLureWalk(_throwKind.Value, c, out path, out schedule);
                    if (u != null) AddLeg(list, u, path, 0, path.Count <= 1 ? 1 : 0, schedule);
                }
            }
            foreach (LookWalk w in _b.CasingWalks)
            {
                Unit u = _b.Find(w.UnitId);
                if (u == null || u.Down || u.Mood != Mood.Unaware || !IntentShown(u)) continue;
                AddLeg(list, u, _b.RouteOf(w), w.Idx, w.Stage, _b.WalkSchedule(w));
            }
            foreach (LookLeg l in list)
            {
                sig.Append("|csn");
                foreach (Pos c in l.Leg) sig.Append(c.X).Append(',').Append(c.Y).Append(';');
                foreach (KeyValuePair<Pos, int> m in l.Marks) sig.Append(m.Value).Append('@').Append(m.Key.X).Append(',').Append(m.Key.Y);
            }
            return list;
        }

        private static void AddLeg(List<LookLeg> list, Unit u, List<Pos> path, int idx, int stage, List<Pos> schedule)
        {
            var marks = new List<KeyValuePair<Pos, int>>();
            List<Pos> leg = WalkLeg(u, path, idx, stage, schedule, marks);
            if (leg != null) list.Add(new LookLeg { Leg = leg, Marks = marks });
        }

        private static void DrawCasingLegs(List<LookLeg> legs)
        {
            DevCasingLegs.Clear();
            DevCasingMarks.Clear();
            foreach (LookLeg l in legs)
            {
                DrawLookLeg(l.Leg, l.Marks);
                DevCasingLegs.Add(l.Leg);
                DevCasingMarks.AddRange(l.Marks);
            }
        }


        internal static void CasingsOutside(int n)
        {
            LogLine(Loc.T("nightrun.log.casing_ground", n));
        }
    }
}
