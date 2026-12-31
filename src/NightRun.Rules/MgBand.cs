using System;
using System.Collections.Generic;

namespace NightRun.Rules
{

    public struct BandVictim
    {
        public int UnitId;
        public Pos Cell;
        public int Shots;

        public HitOdds Odds;

        internal ShotLine Line;
        public int Hit { get { return Odds.P; } }
        internal BandVictim Aim(ShotLine line) { Line = line; Odds = line.Odds; return this; }
    }


    public sealed class BandPlan
    {
        public string Why;

        public List<Pos> Cells = new List<Pos>();

        public List<Pos> Fed = new List<Pos>(), From = new List<Pos>();
        public List<int> Shots = new List<int>();
        public List<BandVictim> Victims = new List<BandVictim>();

        public int Total;
    }





    public static class MgBand
    {

        public static List<Pos> Line(Pos a, Pos b)
        {
            var list = new List<Pos>();
            int dx = Math.Abs(b.X - a.X), dy = -Math.Abs(b.Y - a.Y), sx = a.X < b.X ? 1 : -1, sy = a.Y < b.Y ? 1 : -1, err = dx + dy, x = a.X, y = a.Y;
            while (true)
            {
                list.Add(new Pos(x, y));
                if (x == b.X && y == b.Y) return list;
                int e2 = 2 * err;
                if (e2 >= dy) { err += dy; x += sx; }
                if (e2 <= dx) { err += dx; y += sy; }
            }
        }


        public static int Shots(RulesConfig c, WeaponSpec w, int loaded)
        {
            return Math.Min(w.ShotsPerAction * c.Class(w.Kind).BandShotsMult, Math.Max(0, loaded));
        }

        public static BandPlan Plan(Battle b, Unit actor, int hand, Pos a, Pos z)
        {
            var p = new BandPlan();
            HeldItem held = hand >= 0 && hand < actor.Hands.Length ? actor.Hands[hand] : null;
            if (held == null || held.Weapon == null || !held.Weapon.IsGun) { p.Why = "weapon"; return p; }
            WeaponSpec w = held.Weapon;
            FireModeDef mode = b.ModeOf(w);
            if (!mode.Ground) { p.Why = "mode"; return p; }
            if (actor.WalkedRound == b.Round) { p.Why = "walked"; return p; }
            if ((p.Why = held.FireBlock(b)) != null) return p;
            p.Total = Shots(b.Cfg, w, held.Loaded / mode.RoundsOn(w));
            p.Cells = Line(a, z);
            if (Dist2(actor.Pos, z) < Dist2(actor.Pos, a)) p.Cells.Reverse();
            Pos origin;
            if (!Ground(b, a) || !Ground(b, z)) p.Why = "target";
            else if (!b.CanAimAt(actor, a, out origin) || !b.CanAimAt(actor, z, out origin)) p.Why = "sight";
            else if (b.UtilFx(actor).NoPointBlank && (Grid.PointBlank(actor.Pos, a) || Grid.PointBlank(actor.Pos, z))) p.Why = "bipod";
            else if (p.Cells.Count < b.Cfg.Class(w.Kind).BandMinCells) p.Why = "short";
            else if (p.Cells.Count > p.Total) p.Why = "long";
            if (p.Why != null) return p;
            foreach (Pos c in p.Cells)
            {
                if (!Ground(b, c) || !b.CanAimAt(actor, c, out origin)) continue;
                p.Fed.Add(c);
                p.From.Add(origin);
            }
            for (int i = 0; i < p.Fed.Count; i++) p.Shots.Add(Battle.Share(p.Total, p.Fed.Count, i));
            foreach (Unit u in b.Units)
            {
                if (u == actor || u.Down) continue;
                int i = p.Fed.IndexOf(u.Pos);
                if (i < 0) continue;
                p.Victims.Add(new BandVictim { UnitId = u.Id, Cell = u.Pos, Shots = p.Shots[i] }.Aim(b.LineAtCell(b.NextHit(actor, b.Cfg.CostAttack), w, u)));
            }
            return p;
        }

        private static bool Ground(Battle b, Pos c)
        {
            if (!b.Grid.InBounds(c)) return false;
            Terrain t = b.Grid.Get(c);
            return t != Terrain.FullCover && t != Terrain.Void && !b.ClosedDoorAt(c);
        }

        private static int Dist2(Pos a, Pos b) { int dx = a.X - b.X, dy = a.Y - b.Y; return dx * dx + dy * dy; }
    }
}
