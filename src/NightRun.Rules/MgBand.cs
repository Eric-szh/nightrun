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
        public int Hit { get { return Odds.P; } }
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
                p.Victims.Add(new BandVictim { UnitId = u.Id, Cell = u.Pos, Shots = p.Shots[i], Odds = b.HitAtCell(w, u) });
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
            var vols = new Dictionary<int, ShotVolley>();
            var rows = new Dictionary<int, ShotPreview>();
            if (b.RecordEvents)
                foreach (BandVictim v in p.Victims)
                {
                    var row = new ShotPreview();
                    Unit u = b.Find(v.UnitId);
                    b.YourHitRows(ref row, hand, u, w, 0, 0, 0, 0);
                    row.Distance = b.Grid.RangeCells(actor.Pos, v.Cell);
                    rows[v.UnitId] = row;
                    vols[v.UnitId] = new ShotVolley { Round = b.Round, ShooterId = actor.Id, TargetId = v.UnitId, Gun = w, Mode = w.ModeNow, Rounds = held.Rounds };
                }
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
                        int roll, dodgeRoll;
                        ShotVolley vol;
                        vols.TryGetValue(u.Id, out vol);
                        ShotReport rep = ShotReport.Add(vol, u.Id, v.Odds, vol != null ? vol.Shots.Count : 0);
                        if (rep != null) { rep.HasCalc = true; rep.Calc = rows[u.Id]; }
                        int ev0 = b.Events.Count;
                        bool hit = b.RollBothSeen(actor, u, v.Odds, out roll, out dodgeRoll);
                        if (rep != null) rep.Rolled(roll, dodgeRoll, hit);
                        b.Emit(hit ? EventType.ShotHit : EventType.ShotMiss, actor.Id, u.Id, fired, p.From[i], v.Cell);
                        b.StampRoll(roll, v.Odds.A);
                        b.StampShot(new BulletEnd { Kind = hit ? ShotOutcome.Hit : ShotOutcome.Pass, EndX = v.Cell.X, EndY = v.Cell.Y, Cell = v.Cell });
                        if (rep != null) rep.Attach(b.Events, ev0);
                        if (!hit) continue;
                        if (!u.IsAlly) b.Stats.BulletsHit++;
                        int dist = b.Grid.RangeCells(actor.Pos, v.Cell);
                        int critP = b.CritChance(w, u);
                        int crit = b.RollCrit(critP, actor, u, fired);
                        if (rep != null) b.NoteShotDamage(rep, w, false, u, held.Rounds, dist, 1, crit, 100, critP);
                        int hev = b.Events.Count;
                        b.ShotHurt(u, w, false, held.Rounds, dist, 1, crit);
                        if (rep != null) rep.After(u, b.Events, hev);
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
