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





        public static FireMode NextMode(WeaponSpec w)
        {
            if (w == null || !w.HasModes) return FireMode.Burst;
            List<FireMode> list = w.ModesList();
            return list[(list.IndexOf(w.ModeNow) + 1) % list.Count];
        }


        public FireMode NextModeOf(WeaponSpec w)
        {
            if (!w.HasModes) return FireMode.Burst;
            List<FireMode> list = w.ModesList();
            int at = list.IndexOf(ModeOf(w).Mode);
            for (int i = 1; i < list.Count; i++) if (!ModeOff(list[(at + i) % list.Count])) return list[(at + i) % list.Count];
            return ModeOf(w).Mode;
        }




        public FireModeDef ModeOf(WeaponSpec w) { return ModeOff(w.ModeNow) ? ModeDef(w.PlainMode) : ModeDef(w.ModeNow); }


        internal static void ModeHitRow(ref ShotPreview v, FireModeDef d, int add)
        {
            if (add != 0) v.Rows.Add(d.HitRow(add));
        }


        internal FireModeDef ModeDef(FireMode m)
        {
            FireModeDef d = Guns.ModeOf(m);
            return d == null || Guns.IsOff(d) ? FireModes.OwnOf(m) ?? d : d;
        }


        internal bool ModeOff(FireMode m)
        {
            FireModeDef d = ModeDef(m);
            return d == null || Guns.IsOff(d);
        }


        public FireModeDef AutoOf(FireModeDef mode)
        {
            FireModeDef to = mode.AutoMode == null ? null : FireModeDef.ById(mode.AutoMode);
            if (to != null) to = ModeOff(to.Mode) ? null : ModeDef(to.Mode);
            return to == null || !FireModes.Stands(to) ? null : to;
        }


        internal static int OpenShots(WeaponSpec w, bool single, int left) { return single ? 1 : Math.Min(w.ShotsPerAction, left); }





        internal static int CardOpens(Unit u, CardDef c)
        {
            if (c == null) return 0;
            if (c.Kind == CardKind.Volley && u.Gun2 != null) return 1;
            return c.Kind == CardKind.ShotgunBlast || c.Kind == CardKind.ShotgunDouble ? Math.Max(1, c.Shots) : c.Shots;
        }





        internal static int FoeShots(WeaponSpec w, int shots, bool single, int left)
        {
            if (w.Grenade) return 1;
            if (w.Shotgun) return w.Barrels > 0 ? EnemyBlasts(w, shots, left) : shots > 0 ? shots : w.ShotsPerAction;
            return shots > 0 ? Math.Min(shots, left) : OpenShots(w, single, left);
        }




        private int FoeOpenShots(Unit u, HeldItem g, CardDef card, bool single, int left)
        {
            return Math.Min(left, FoeShots(g.Weapon, CardOpens(u, card), single || (Cfg.EnemySingleShot && g.Weapon.CanSingle && left <= g.Weapon.ShotsPerAction), left));
        }





        private int FoeSureAt(Unit u, HeldItem g, int left, int n, int before)
        {
            int at = AttackResolver.LastRoundAt(this, AttackRules.ForFoeCard(u.Intent.Card, g.Weapon, false), u, g, left, g.FullMag || g.Loaded >= g.Capacity, n);
            return at < 0 ? -1 : before + at;
        }


        private static void LastRound(ref ShotPreview v, int at)
        {
            v.LastRoundShot = at + 1;
            if (at == 0) v.CritPermille = 1000;
        }


        public int ShotsNow(Unit by, HeldItem g, FireModeDef d, int loaded, Unit t = null)
        {
            WeaponSpec w = g.Weapon;

            int n = d.Mode == FireMode.AllBarrels ? w.Barrels : w.Barrels > 0 ? 1 : (w.Shotgun || w.Grenade) && d.Mode != FireMode.Grenade ? 0 : d.FixedShots;
            int per = d.RoundsOn(w), want = n > 0 ? n : w.ShotsPerAction;
            if (by.IsAlly && !w.Shotgun && !w.Grenade && d.Mode != FireMode.Grenade && !d.Ground)
            {
                int more = StatLines.Add(Stat.Shots, new StatAsk(this, Ways.None, by, null) { W = w, Hand = Array.IndexOf(by.Hands, g), Mode = d.Id, Loaded = loaded, Per = per });
                if (more != 0) want = Math.Max(1, Math.Min(GunFields.MaxShots, want + more));
                want += GunParts.CloseBurst(this, by, w, d, t);
            }
            return Math.Min(want, Math.Max(1, loaded / per));
        }


        internal int AgainPct(Unit by, WeaponSpec w, Unit t)
        {
            if (!by.IsAlly || t == null || t == by || ModeOf(w).Ground) return 0;
            return Math.Max(0, Math.Min(100, StatLines.Add(Stat.Again, new StatAsk(this, Ways.None, by, t) { W = w, Hand = Array.FindIndex(by.Hands, h => h != null && h.Weapon == w), Mode = ModeOf(w).Id, Stand = by.Pos, At = t.Pos })));
        }





        public int ShotCost(WeaponSpec w) { return ShotCost(Player, w); }
        internal int ShotCost(Unit by, WeaponSpec w) { return Priced(by, Stat.Ap, Ways.PayShot, ShotBase(by, w), w); }


        private int ShotBase(Unit by, WeaponSpec w)
        {
            if (w == null || !w.IsGun || w.FiresGrenade || w.Zap != ZapKind.None) return Cfg.CostAttack;
            if (BarrelFollows(by, w)) return Cfg.BarrelNextCost;
            return AttackWays.ShotAp(Cfg, w, ModeOf(w));
        }



        private double WaterIn(HeldItem g) { return Recoil.Left(g, Round); }


        private int PullOf(Unit by, HeldItem g, int shotIndex, int pull) { return pull > 0 ? pull : Math.Max(ShotsNow(by, g, ModeOf(g.Weapon), g.Loaded), shotIndex + 1); }





        internal int KickWater(Unit by, WeaponSpec w, int pull)
        {
            if (w == null) return 0;
            var pcts = new PctList();
            StatLines.Pcts(Stat.Kick, new StatAsk(this, Ways.None, by, null) { W = w, Pull = pull }, ref pcts);
            int water = pcts.Each(w.RecoilWater);
            return by.IsAlly && pull > 1 && ModeOf(w).ClassRecoil ? water * Cfg.Class(w.Kind).BurstRecoilPct / 100 : water;
        }


        private static HeldItem HeldGun(Unit by, WeaponSpec w)
        {
            if (!by.IsAlly) return by.Gun != null && by.Gun.Weapon == w ? by.Gun : by.Gun2 != null && by.Gun2.Weapon == w ? by.Gun2 : null;
            foreach (HeldItem h in by.Hands) if (h != null && h.Weapon == w) return h;
            return null;
        }


        internal int RecoilHit(Unit by, WeaponSpec w, int shotIndex, int pull)
        {
            if (KickCells.Has(w)) return 0;
            HeldItem g = HeldGun(by, w);
            if (g == null) return RecoilOf(by, w, shotIndex);
            pull = PullOf(by, g, shotIndex, pull);
            return Recoil.Penalty(Recoil.At(Cfg, WaterIn(g), KickWater(by, w, pull), w.RecoilReleasePermille, shotIndex, pull));
        }


        internal void KeepRecoil(HeldItem g, int add, int fired, int pull)
        {
            WeaponSpec w = g.Weapon;
            if (KickCells.Has(w)) return;
            Recoil.Keep(g, Round, Recoil.After(Cfg, WaterIn(g), add, w.RecoilReleasePermille, fired, pull));
        }


        internal int RecoilOf(Unit by, WeaponSpec w, int shotIndex)
        {
            return w == null || shotIndex <= 0 ? 0 : Weapons.RecoilAt(KickWater(by, w, shotIndex + 1), w.RecoilReleasePermille, shotIndex);
        }
        public int RecoilOf(WeaponSpec w, int shotIndex) { return RecoilOf(Player, w, shotIndex); }





        public RecoilPreview PreviewRecoil(int hand)
        {
            var p = new RecoilPreview { After = -1 };
            HeldItem g = hand >= 0 && hand < Player.Hands.Length ? Player.Hands[hand] : null;
            WeaponSpec w = g != null ? g.Weapon : null;
            if (w == null || KickCells.Has(w) || w.Shotgun || w.Grenade || w.RecoilWater <= 0) return p;
            p.Has = true;
            int loaded = g.Loaded > 0 ? g.Loaded : w.Magazine;
            AttackResolver.ShotPlan plan = w.UnderNow ? null : AttackResolver.PlanIf(this, Player, hand, loaded);
            int pull = plan == null ? Math.Max(1, w.ShotsPerAction) : plan.Shots > 0 ? plan.Pulls[0] : 1;
            p.Now = Recoil.Penalty(Recoil.At(Cfg, WaterIn(g), KickWater(Player, w, pull), w.RecoilReleasePermille, 0, pull));
            if (w.UnderNow) return p;
            double water = WaterIn(g);
            foreach (int n in plan.Pulls) water = Recoil.After(Cfg, water, KickWater(Player, w, n), w.RecoilReleasePermille, n, n);
            AttackResolver.ShotPlan then = AttackResolver.PlanIf(this, Player, hand, g.Loaded > plan.Shots ? g.Loaded - plan.Shots : w.Magazine);
            int next = then.Shots > 0 ? then.Pulls[0] : 1;
            p.After = Recoil.Penalty(Recoil.At(Cfg, water, KickWater(Player, w, next), w.RecoilReleasePermille, 0, next));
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





        private List<Unit> SweepTargets(Unit by, WeaponSpec w, Pos origin, Unit t)
        {
            var list = new List<Unit> { t };
            if (t == null) return list;
            var cand = new List<Unit>();
            foreach (Unit u in Units)
            {
                if (u == t || !SweepsWith(t, u)) continue;
                int dx = u.Pos.X - t.Pos.X, dy = u.Pos.Y - t.Pos.Y;
                if (Math.Max(Math.Abs(dx), Math.Abs(dy)) != 1) continue;
                if (u.Pos == origin || !CanShootFrom(by, w, by.Pos, origin, u.Pos) || BipodBlocks(by, u)) continue;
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
        public List<Unit> SweepTargets(Pos origin, Unit t) { return SweepTargets(Player, WeaponInHand(0), origin, t); }


        internal Unit[] SweepOrder(Unit by, WeaponSpec w, Pos origin, Unit t, int shots)
        {
            var who = new Unit[Math.Max(0, shots)];
            List<Unit> tg = SweepTargets(by, w, origin, t);
            int[] plan = SweepPlan(tg.Count, who.Length);
            for (int i = 0; i < who.Length; i++) who[i] = tg[plan[i]];
            return who;
        }


        internal static double Dist(Pos a, Pos b) { double dx = a.X - b.X, dy = a.Y - b.Y; return Math.Sqrt(dx * dx + dy * dy); }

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


        public int RunawayHalfAngle(WeaponSpec w)
        {
            int rc = w != null ? Math.Max(0, w.RecoilControl) : 0;
            int half = Cfg.RunawayConeBase - rc * Cfg.RunawayConePerRecoilPermille / 1000;
            int lo = Math.Min(Cfg.RunawayConeMin, Cfg.RunawayConeBase);
            return Math.Max(lo, Math.Min(Cfg.RunawayConeBase, half));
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





        public static int SuppressLayersFor(int hits, int halves)
        {
            return hits > 0 ? hits + Math.Max(0, halves) / 2 : Math.Max(0, halves) / 4;
        }







        public bool EnemyWantsSingle(Unit u, Pos stand, Pos at) { return EnemyWantsSingle(u, u != null ? u.Gun : null, stand, at); }


        public bool EnemyWantsSingle(Unit u, HeldItem g, Pos stand, Pos at, Unit t = null)
        {
            if (!Cfg.EnemySingleShot || g == null || g.Weapon == null || !g.Weapon.CanSingle) return false;
            WeaponSpec w = g.Weapon;
            if (t == null) t = TargetFor(u);
            if (g.Loaded <= w.ShotsPerAction) return true;
            int dmg = AttackMath.ArmorCut(this, DamageLine.FoeShot(this, u, w, t, Grid.RangeCells(stand, at), stand: stand, at: at), t, EnemyStrike(u, w), stand);
            return AttackMath.Fells(this, u, t, dmg, 1);
        }
    }
}
