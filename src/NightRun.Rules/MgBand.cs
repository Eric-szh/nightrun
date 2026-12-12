using System;
using System.Collections.Generic;

namespace NightRun.Rules
{

    public struct BandVictim
    {
        public int UnitId;
        public Pos Cell;
        public int Shots, Hit;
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
            if (!FireModeDef.Of(w.ModeNow).Ground) { p.Why = "mode"; return p; }
            if (actor.WalkedRound == b.Round) { p.Why = "walked"; return p; }
            if ((p.Why = held.FireBlock) != null) return p;
            p.Total = Shots(b.Cfg, w, held.Loaded);
            p.Cells = Line(a, z);
            if (Dist2(actor.Pos, z) < Dist2(actor.Pos, a)) p.Cells.Reverse();
            Pos origin;
            if (!Ground(b, a) || !Ground(b, z)) p.Why = "target";
            else if (!b.CanAimAt(a, out origin) || !b.CanAimAt(z, out origin)) p.Why = "sight";
            else if (p.Cells.Count < b.Cfg.Class(w.Kind).BandMinCells) p.Why = "short";
            else if (p.Cells.Count > p.Total) p.Why = "long";
            if (p.Why != null) return p;
            foreach (Pos c in p.Cells)
            {
                if (!Ground(b, c) || !b.CanAimAt(c, out origin)) continue;
                p.Fed.Add(c);
                p.From.Add(origin);
            }
            for (int i = 0; i < p.Fed.Count; i++) p.Shots.Add(Battle.Share(p.Total, p.Fed.Count, i));
            foreach (Unit u in b.Units)
            {
                if (u == actor || u.Down) continue;
                int i = p.Fed.IndexOf(u.Pos);
                if (i < 0) continue;
                p.Victims.Add(new BandVictim { UnitId = u.Id, Cell = u.Pos, Shots = p.Shots[i], Hit = b.HitAtCell(w, u) });
            }
            return p;
        }


        internal static bool Fire(Battle b, Unit actor, BattleAction a, bool dry, out string why)
        {
            HeldItem held = a.Hand >= 0 && a.Hand < actor.Hands.Length ? actor.Hands[a.Hand] : null;
            int cost = held != null ? b.ShotCost(held.Weapon) : 0;
            if (!b.NeedAp(cost, out why)) return false;
            BandPlan p = Plan(b, actor, a.Hand, a.Cell, a.Cell2);
            if ((why = p.Why) != null) return false;
            if (dry) return true;
            actor.AP -= cost;
            b.Attacked();
            Shoot(b, actor, a.Hand, held, p);
            return true;
        }

        private static void Shoot(Battle b, Unit actor, int hand, HeldItem held, BandPlan p)
        {
            WeaponSpec w = held.Weapon;
            Pos mid = p.Cells[p.Cells.Count / 2];
            actor.Facing = DirUtil.Toward(actor.Pos, mid, actor.Facing);
            b.Stats.ShootActions++;
            int shots = p.Total, jamAt = -1, dud = -1;
            if (b.GunJam(actor, held, b.JamChance(w)))
            {
                jamAt = b.JamShot(w, shots);
                if (w.RevolverFeed && shots > 1) { dud = jamAt; jamAt = -1; }
                else
                {
                    if (jamAt == 0) { b.YouJam(held, null, mid); return; }
                    shots = jamAt;
                }
            }
            held.Loaded -= shots;
            int spent = dud >= 0 ? shots - 1 : shots;
            b.KeepRecoil(held, b.YourAdd(w, shots), spent, shots);
            b.EjectCasings(w, spent);
            bool calmBefore = b.AnyoneCalmNear(actor.Pos);
            bool aimed = b.AimedWith(hand);
            w.Care = Math.Max(0, w.Care - spent * Weapons.CareLossPerShot(w, b.Cfg));
            b._silentGun = w.Suppressed > 0;
            if (w.Suppressed <= 0) b.LoudShots++;
            foreach (BandVictim v in p.Victims)
            {
                Unit u = b.Find(v.UnitId);
                if (!u.IsAlly && u.Mood != Mood.Unaware) b.HitAware = true;
            }
            var hits = new Dictionary<int, int>();
            var struck = new List<Unit>();
            int kills = b.Stats.Kills;
            b._burstDepth++;
            b.HoldShouts();
            int fired = 0;
            for (int i = 0; i < p.Fed.Count && fired < shots; i++)
                for (int k = 0; k < p.Shots[i] && fired < shots; k++, fired++)
                {
                    if (fired == dud) { b.YouMisfire(null, p.Fed[i]); continue; }
                    b.Stats.BulletsFired++;
                    b.Emit(EventType.BandShot, actor.Id, 0, fired, p.From[i], p.Fed[i]);
                    foreach (BandVictim v in p.Victims)
                    {
                        if (v.Cell != p.Fed[i]) continue;
                        Unit u = b.Find(v.UnitId);
                        if (u.Down) continue;
                        int n; hits.TryGetValue(u.Id, out n); hits[u.Id] = n + 1;
                        int roll = b.GunRoll(actor, v.Hit);
                        bool hit = roll < v.Hit;
                        b.Emit(hit ? EventType.ShotHit : EventType.ShotMiss, actor.Id, u.Id, fired, p.From[i], v.Cell);
                        b.StampRoll(roll, v.Hit);
                        b.StampShot(new BulletEnd { Kind = hit ? ShotOutcome.Hit : ShotOutcome.Pass, EndX = v.Cell.X, EndY = v.Cell.Y, Cell = v.Cell });
                        if (!hit) continue;
                        if (!u.IsAlly) b.Stats.BulletsHit++;
                        int dist = b.Grid.RangeCells(actor.Pos, v.Cell);
                        int crit = b.RollCrit(b.CritChance(w, u), actor, u, fired);
                        b.ShotHurt(u, w, false, held.Rounds, dist, 1, crit);
                        if (!u.IsAlly && !struck.Contains(u)) struck.Add(u);
                    }
                }
            b._burstDepth--;
            b.ReleaseShouts();
            HandUse.NoteShot(actor, p.Victims.ConvertAll(v => b.Find(v.UnitId)));
            foreach (Unit u in struck) b.OnPlayerAttacked(u);
            b.AnnounceClear();
            int pinned = 0;
            foreach (BandVictim v in p.Victims)
            {
                Unit u = b.Find(v.UnitId);
                int layers;
                if (u.IsAlly || u.Down || b.Cfg.SuppressCellsPerLayer <= 0 || !hits.TryGetValue(u.Id, out layers)) continue;
                u.PinnedExtraCells += layers * Math.Max(0, b.Cfg.Class(w.Kind).BandCellsPerLayer - b.Cfg.SuppressCellsPerLayer);
                u.SuppressLayers += layers;
                b.Emit(EventType.Suppressed, actor.Id, u.Id, layers, actor.Pos, u.Pos);
                b.Replan(u);
                pinned++;
            }
            b.Emit(EventType.BandDone, actor.Id, 0, pinned, actor.Pos, mid);
            b._silentGun = false;
            if (aimed) { actor.Aimed = false; actor.AimStacks = 0; actor.AimOnId = 0; }
            else b.DropAim(actor);
            GunParts.AfterKills(b, actor, held, b.Stats.Kills - kills, true);
            b.MakeNoise(w.Noise, actor.Pos, NoiseKind.Gunshot, calmBefore);
            if (w.Suppressed <= 0) b.Flash(actor.Pos);
            if (jamAt > 0) b.YouJam(held, null, mid);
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
