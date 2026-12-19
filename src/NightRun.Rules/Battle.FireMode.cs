using System;
using System.Collections.Generic;

namespace NightRun.Rules
{











    public struct RecoilPreview
    {
        public bool Has;
        public int Now, After;
    }

    public sealed partial class Battle
    {



        private bool DoFireMode(Unit actor, BattleAction a, bool dry, out string why)
        {
            why = null;
            HeldItem held = a.Hand >= 0 && a.Hand < actor.Hands.Length ? actor.Hands[a.Hand] : null;
            if (held == null || held.Weapon == null || !(held.Weapon.IsGun || held.Weapon.Zap == ZapKind.Baton)) { why = "weapon"; return false; }
            WeaponSpec w = held.Weapon;
            if (!w.HasModes) { why = "mode"; return false; }
            FireMode next = a.Amount >= 0 ? (FireMode)a.Amount : NextMode(w);
            if (!w.Has(next)) { why = "mode"; return false; }
            if (next == FireMode.AllBarrels && !CanPickAll(Cfg, actor, held, out why)) return false;
            if (dry) return true;
            w.Mode = next;
            return true;
        }




        public static FireMode NextMode(WeaponSpec w)
        {
            if (w == null || !w.HasModes) return FireMode.Burst;
            if (w.Zap == ZapKind.Baton) return w.ModeNow == FireMode.Stun ? FireMode.Harm : FireMode.Stun;
            var list = new List<FireMode>();
            foreach (FireMode m in GunClassDef.Of(w.Kind).Modes)
                if (w.Has(m)) list.Add(m);
            if (w.Barrels > 0) { list.Add(FireMode.OneBarrel); list.Add(FireMode.AllBarrels); }
            else if (!list.Contains(FireMode.Burst)) list.Add(FireMode.Burst);
            if (w.Has(FireMode.Pour)) list.Add(FireMode.Pour);
            if (w.CanUnder) list.Add(FireMode.Grenade);
            return list[(list.IndexOf(w.ModeNow) + 1) % list.Count];
        }


        public static int ShotsNow(WeaponSpec w, int loaded)
        {
            if (w == null) return 0;
            int n = w.ModeNow == FireMode.AllBarrels ? w.Barrels : FireModeDef.Of(w.ModeNow).FixedShots;
            return Math.Min(n > 0 ? n : w.ShotsPerAction, Math.Max(1, loaded));
        }





        public int ShotCost(WeaponSpec w)
        {
            if (w == null || !w.IsGun || w.FiresGrenade || w.Zap != ZapKind.None) return Cfg.CostAttack;
            if (BarrelFollows(w)) return Cfg.BarrelNextCost;
            return AttackWays.ShotAp(Cfg, w, w.ModeNow);
        }



        private double WaterIn(HeldItem g) { return Recoil.Left(g, Round); }


        private static int PullOf(HeldItem g, int shotIndex, int pull) { return pull > 0 ? pull : Math.Max(ShotsNow(g.Weapon, g.Loaded), shotIndex + 1); }


        internal int YourAdd(WeaponSpec w, int pull)
        {
            if (pull <= 1) return w.RecoilWater;
            int water = RecoilWaterOf(w);
            return FireModeDef.Of(w.ModeNow).ClassRecoil ? water * Cfg.Class(w.Kind).BurstRecoilPct / 100 : water;
        }


        private int YourRecoil(WeaponSpec w, int shotIndex, int pull = 0)
        {
            if (KickCells.Has(w)) return 0;
            HeldItem g = Array.Find(ActingAlly.Hands, h => h != null && h.Weapon == w);
            if (g == null) return RecoilOf(w, shotIndex);
            pull = PullOf(g, shotIndex, pull);
            return Recoil.Penalty(Recoil.At(Cfg, WaterIn(g), YourAdd(w, pull), w.RecoilReleasePermille, shotIndex, pull));
        }


        private int FoeRecoil(Unit u, WeaponSpec w, int shotIndex, int pull = 0)
        {
            if (KickCells.Has(w)) return 0;
            HeldItem g = u.Gun != null && u.Gun.Weapon == w ? u.Gun : u.Gun2 != null && u.Gun2.Weapon == w ? u.Gun2 : null;
            if (g == null) return Weapons.RecoilAt(w.RecoilWater, w.RecoilReleasePermille, shotIndex);
            pull = PullOf(g, shotIndex, pull);
            return Recoil.Penalty(Recoil.At(Cfg, WaterIn(g), w.RecoilWater, w.RecoilReleasePermille, shotIndex, pull));
        }


        internal void KeepRecoil(HeldItem g, int add, int fired, int pull)
        {
            WeaponSpec w = g.Weapon;
            if (KickCells.Has(w)) return;
            Recoil.Keep(g, Round, Recoil.After(Cfg, WaterIn(g), add, w.RecoilReleasePermille, fired, pull));
        }


        public int RecoilOf(WeaponSpec w, int shotIndex)
        {
            if (w == null || shotIndex <= 0) return 0;
            int water = RecoilWaterOf(w);
            if (FireModeDef.Of(w.ModeNow).ClassRecoil) water = water * Cfg.Class(w.Kind).BurstRecoilPct / 100;
            return Weapons.RecoilAt(water, w.RecoilReleasePermille, shotIndex);
        }


        public int RecoilWaterOf(WeaponSpec w)
        {
            if (w == null) return 0;
            return UtilFx().SteadyBurst ? w.RecoilWater * Cfg.StockBurstPct / 100 : w.RecoilWater;
        }





        public RecoilPreview PreviewRecoil(int hand)
        {
            var p = new RecoilPreview { After = -1 };
            HeldItem g = hand >= 0 && hand < ActingAlly.Hands.Length ? ActingAlly.Hands[hand] : null;
            WeaponSpec w = g != null ? g.Weapon : null;
            if (w == null || KickCells.Has(w) || w.Shotgun || w.Grenade || w.RecoilWater <= 0) return p;
            p.Has = true;
            int pull = w.UnderNow ? Math.Max(1, w.ShotsPerAction) : ShotsNow(w, g.Loaded > 0 ? g.Loaded : w.Magazine);
            p.Now = Recoil.Penalty(Recoil.At(Cfg, WaterIn(g), YourAdd(w, pull), w.RecoilReleasePermille, 0, pull));
            if (w.UnderNow) return p;
            double water = Recoil.After(Cfg, WaterIn(g), YourAdd(w, pull), w.RecoilReleasePermille, pull, pull);
            int next = ShotsNow(w, g.Loaded > pull ? g.Loaded - pull : w.Magazine);
            p.After = Recoil.Penalty(Recoil.At(Cfg, water, YourAdd(w, next), w.RecoilReleasePermille, 0, next));
            return p;
        }







        public bool SweepEligible(Unit u)
        {
            if (u == null || u.IsAlly || u.Down) return false;
            if (u.Identity == Identity.Target) return u.Mood != Mood.Pacified;
            return u.Mood == Mood.Hostile;
        }





        private bool SweepsWith(Unit t, Unit u)
        {
            return SweepEligible(u) || (IsComrade(t, u) && !u.Down && u.Mood != Mood.Pacified);
        }





        public List<Unit> SweepTargets(Pos origin, Unit t)
        {
            var list = new List<Unit> { t };
            if (t == null) return list;
            var cand = new List<Unit>();
            foreach (Unit u in Units)
            {
                if (u == t || !SweepsWith(t, u)) continue;
                int dx = u.Pos.X - t.Pos.X, dy = u.Pos.Y - t.Pos.Y;
                if (Math.Max(Math.Abs(dx), Math.Abs(dy)) != 1) continue;
                if (u.Pos == origin || !CanSee(origin, u.Pos) || BipodBlocks(u)) continue;
                cand.Add(u);
            }
            double ax = t.Pos.X - origin.X, ay = t.Pos.Y - origin.Y;
            cand.Sort((p, q) =>
            {
                bool po = p.Pos.X == t.Pos.X || p.Pos.Y == t.Pos.Y, qo = q.Pos.X == t.Pos.X || q.Pos.Y == t.Pos.Y;
                if (po != qo) return po ? -1 : 1;
                double ap = AngleFrom(ax, ay, p.Pos.X - origin.X, p.Pos.Y - origin.Y), aq = AngleFrom(ax, ay, q.Pos.X - origin.X, q.Pos.Y - origin.Y);
                if (Math.Abs(ap - aq) > 1e-9) return ap.CompareTo(aq);
                return p.Id.CompareTo(q.Id);
            });
            for (int i = 0; i < cand.Count && list.Count < Math.Max(1, Cfg.SweepMaxTargets); i++) list.Add(cand[i]);
            return list;
        }


        public Unit[] ShotTargets(Pos origin, Unit t, int shots, FireMode mode)
        {
            var who = new Unit[Math.Max(0, shots)];
            if (mode != FireMode.Sweep || t == null)
            {
                for (int i = 0; i < who.Length; i++) who[i] = t;
                return who;
            }
            List<Unit> tg = SweepTargets(origin, t);
            int[] plan = SweepPlan(tg.Count, who.Length);
            for (int i = 0; i < who.Length; i++) who[i] = tg[plan[i]];
            return who;
        }


        private static double Dist(Pos a, Pos b) { double dx = a.X - b.X, dy = a.Y - b.Y; return Math.Sqrt(dx * dx + dy * dy); }

        private static double AngleFrom(double ax, double ay, double bx, double by)
        {
            double la = Math.Sqrt(ax * ax + ay * ay), lb = Math.Sqrt(bx * bx + by * by);
            if (la < 1e-9 || lb < 1e-9) return 0;
            double c = (ax * bx + ay * by) / (la * lb);
            return Math.Acos(Math.Max(-1, Math.Min(1, c)));
        }





        public static int[] SweepPlan(int targets, int shots)
        {
            var plan = new int[Math.Max(0, shots)];
            if (targets <= 0) return plan;
            int k = 0;
            for (int i = 0; i < targets; i++)
            {
                int n = Share(shots, targets, i);
                for (int j = 0; j < n && k < plan.Length; j++) plan[k++] = i;
            }
            return plan;
        }


        internal static int Share(int total, int parts, int i) { return total / parts + (i < total % parts ? 1 : 0); }




        private bool _suppressShot;

        private readonly Dictionary<int, int> _supHits = new Dictionary<int, int>();
        private readonly Dictionary<int, int> _supHalves = new Dictionary<int, int>();


        private void BeginSuppress(WeaponSpec w)
        {
            _supHits.Clear(); _supHalves.Clear();
            _suppressShot = w != null && w.CanSingle && FireModeDef.Of(w.ModeNow).Suppresses && Cfg.Class(w.Kind).Suppresses && Cfg.SuppressCellsPerLayer > 0;
        }


        private void NoteSuppressHit(Unit u)
        {
            if (!_suppressShot || u == null || u.IsAlly) return;
            int n; _supHits.TryGetValue(u.Id, out n); _supHits[u.Id] = n + 1;
        }





        private void NoteBullet(Pos origin, double ex, double ey, int hitId)
        {
            if (!_suppressShot) return;
            foreach (Unit u in Units)
            {
                if (u.IsAlly || u.Down || u.Id == hitId) continue;
                int halves = GrazeHalves(Cfg, SegmentDistance(origin.X, origin.Y, ex, ey, u.Pos.X, u.Pos.Y));
                if (halves == 0) continue;
                int n; _supHalves.TryGetValue(u.Id, out n); _supHalves[u.Id] = n + halves;
            }
        }


        public static int GrazeHalves(RulesConfig c, double d)
        {
            if (d <= c.GrazeFullMilli / 1000.0 + 1e-9) return 2;
            if (d <= c.GrazeHalfMilli / 1000.0 + 1e-9) return 1;
            return 0;
        }





        public static bool RecoilCard(int[] recoil, out int second, out int lastNo, out int last)
        {
            second = last = 0; lastNo = 0;
            if (recoil == null || recoil.Length < 2) return false;
            second = recoil[1];
            lastNo = recoil.Length;
            last = recoil[recoil.Length - 1];
            return true;
        }

        private static double SegmentDistance(double ax, double ay, double bx, double by, double px, double py)
        {
            double vx = bx - ax, vy = by - ay, l2 = vx * vx + vy * vy;
            double t = l2 < 1e-12 ? 0 : Math.Max(0, Math.Min(1, ((px - ax) * vx + (py - ay) * vy) / l2));
            double qx = ax + t * vx - px, qy = ay + t * vy - py;
            return Math.Sqrt(qx * qx + qy * qy);
        }





        public static int SuppressLayersFor(int hits, int halves)
        {
            return hits > 0 ? hits + Math.Max(0, halves) / 2 : Math.Max(0, halves) / 4;
        }


        private void FinishSuppress()
        {
            if (_suppressShot)
            {
                foreach (Unit u in Units)
                {
                    if (u.IsAlly || u.Down) continue;
                    int h, hv;
                    _supHits.TryGetValue(u.Id, out h);
                    _supHalves.TryGetValue(u.Id, out hv);
                    int layers = SuppressLayersFor(h, hv);
                    if (layers <= 0) continue;
                    u.SuppressLayers += layers;
                    Emit(EventType.Suppressed, ActingAlly.Id, u.Id, layers, ActingAlly.Pos, u.Pos);
                    Replan(u);
                }
            }
            _supHits.Clear(); _supHalves.Clear();
            _suppressShot = false;
        }







        public bool EnemyWantsSingle(Unit u, Pos stand, Pos at) { return EnemyWantsSingle(u, u != null ? u.Gun : null, stand, at); }


        public bool EnemyWantsSingle(Unit u, HeldItem g, Pos stand, Pos at)
        {
            if (!Cfg.EnemySingleShot || g == null || g.Weapon == null || !g.Weapon.CanSingle) return false;
            WeaponSpec w = g.Weapon;
            Unit t = TargetFor(u);
            if (g.Loaded <= w.ShotsPerAction) return true;
            int dmg = ArmorCut(EnemyGunRaw(u, w, Grid.RangeCells(stand, at)), t, EnemyStrike(u, w), stand);
            return dmg >= t.Hp + TempOf(t);
        }
    }
}
