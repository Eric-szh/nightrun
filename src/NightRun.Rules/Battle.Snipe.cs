using System;
using System.Collections.Generic;

namespace NightRun.Rules
{



    public sealed partial class Battle
    {

        public static bool SnipeCandidate(Unit t) { return t != null && !t.IsAlly && !t.Down && (t.Mood == Mood.Hostile || t.Pest); }


        public int SnipeHandFor(int prefer = -1)
        {
            if (HasSnipeGun(prefer)) return prefer;
            for (int h = 0; h < ActingAlly.Hands.Length; h++) if (HasSnipeGun(h)) return h;
            return -1;
        }

        private bool HasSnipeGun(int hand) { return HasWatchGun(hand) && ActingAlly.Hands[hand].Weapon.PartFx.Snipe; }





        public bool PreviewSnipe(int hand, Unit t, out Pos cell, out ShotPreview shot)
        {
            cell = default(Pos);
            shot = default(ShotPreview);
            int h = SnipeHandFor(hand);
            if (h < 0 || !SnipeCandidate(t)) return false;
            Unit p = ActingAlly;
            bool watching = p.Watching;
            int watchHand = p.WatchHand, target = p.WatchTarget;
            p.Watching = true; p.WatchHand = h; p.WatchTarget = t.Id;
            try
            {
                var cells = new List<Pos> { t.Pos };
                cells.AddRange(SnipePath(t));
                int best = BestSnipeCell(p, t, cells, out shot);
                if (best < 0) return false;
                cell = cells[best];
                return true;
            }
            finally { p.Watching = watching; p.WatchHand = watchHand; p.WatchTarget = target; }
        }


        public List<Pos> SnipePath(Unit u)
        {
            var none = new List<Pos>();
            Pos to = u.Pos;
            bool reaches;
            int steps;
            switch (u.Intent.Kind)
            {
                case IntentKind.Pursue: case IntentKind.LockOn: case IntentKind.Snatch: to = PursuePreview(u, out reaches); break;
                case IntentKind.Reposition: to = RepositionPreview(u); break;
                case IntentKind.Flee: to = FleeStep(u); break;
                case IntentKind.Charge: return IntentCells(u);
                case IntentKind.Dash: case IntentKind.Devour: to = u.Intent.Dest; break;
                case IntentKind.AlarmRun: to = AlarmStep(u, out steps); break;
            }
            if (to == u.Pos) return none;
            return FloodPath(u.Pos, to, Grid.Count) ?? none;
        }


        private List<Pos> FloodPath(Pos from, Pos to, int budget)
        {
            if (from == to || !Grid.InBounds(to)) return null;
            int[] parent = new int[Grid.Count];
            int[] dist = Grid.Flood(from, _occupied, Math.Max(budget, 1), parent);
            int ti = Grid.Index(to), start = Grid.Index(from);
            if (dist[ti] <= 0) return null;
            var path = new List<Pos>();
            for (int i = ti; i != start && path.Count <= Grid.Count; i = parent[i]) path.Add(Grid.At(i));
            path.Reverse();
            return path;
        }





        private int BestSnipeCell(Unit p, Unit u, List<Pos> cells, out ShotPreview shot)
        {
            shot = default(ShotPreview);
            int best = -1;
            double bestScore = -1;
            Pos keep = u.Pos;
            int acting = _actingAllyId, penalty = _shotPenalty;
            _actingAllyId = p.Id;
            try
            {
                for (int i = 0; i < cells.Count; i++)
                {
                    u.Pos = cells[i];
                    if (!WatchTriggers(p, u, true, true)) continue;
                    _shotPenalty = Cfg.WatchHitPenalty;
                    ShotPreview v = PreviewShot(p.WatchHand, u);
                    double score = v.Chance;
                    if (v.Shotgun && v.Fan != null)
                    {
                        score = 0;
                        foreach (FanHit f in v.Fan) if (f.UnitId == u.Id) { score = f.PelletOdds * f.Pellets; break; }
                    }
                    if (score > bestScore) { bestScore = score; best = i; shot = v; }
                }
            }
            finally { u.Pos = keep; _actingAllyId = acting; _shotPenalty = penalty; }
            return best;
        }


        private Unit SniperOn(Unit u)
        {
            for (int i = 0; i < Units.Count; i++)
                if (Units[i].IsAlly && Units[i].Watching && Units[i].WatchTarget == u.Id) return Units[i];
            return null;
        }





        internal bool SnipeMidway(Unit u, ref Pos from, List<Pos> path, ref int steps)
        {
            if (IsOver || u.IsAlly || path == null || path.Count == 0) return false;
            Unit p = SniperOn(u);
            if (p == null) return false;
            var cells = new List<Pos> { from };
            Pos prev = from;
            bool knife = AnyKnifeReady() && u.Mood == Mood.Hostile;
            foreach (Pos c in path)
            {
                cells.Add(c);
                if (knife && KnifeAllyFor(u, prev, c) != null) break;
                prev = c;
            }
            ShotPreview shot;
            int best = BestSnipeCell(p, u, cells, out shot);
            if (best < 0) return false;
            if (best > 0)
            {
                u.Facing = DirUtil.Toward(cells[best - 1], cells[best], u.Facing);
                u.Pos = cells[best];
                Emit(EventType.Moved, u.Id, 0, best, from, u.Pos);
                from = u.Pos;
                steps = path.Count - best;
            }
            React(p, u);
            return u.Down || IsOver;
        }




        private void SnipeAtStart(Unit u)
        {
            Unit p = SniperOn(u);
            if (p != null && WatchTriggers(p, u, false, true) && SnipePath(u).Count == 0) React(p, u);
        }


        internal bool SnipeNow(Unit u)
        {
            if (IsOver || u.IsAlly) return u.Down;
            Unit p = SniperOn(u);
            if (p != null && WatchTriggers(p, u, true, true)) React(p, u);
            return u.Down;
        }
    }
}
