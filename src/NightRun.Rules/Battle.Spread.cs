using System;
using System.Collections.Generic;

namespace NightRun.Rules
{






    public sealed partial class Battle
    {

        public readonly GunBook Guns;

        private Rng _spread;

        private static Rng SpreadRng(ulong seed) { return new Rng(seed ^ 0x5DEECE66DUL); }





        public int BaseDamage(WeaponSpec w, int distance)
        {
            if (w == null) return 0;
            if (!w.Shotgun || w.PelletByCaliber) return w.Damage;
            int d = distance <= 1 ? Cfg.Damage12Near : distance == 2 ? Cfg.Damage12Mid : Cfg.Damage12Far, pct = w.ShellPctOf(Cfg);
            return pct == 100 ? d : (int)(((long)d * pct + 99) / 100);
        }


        public int ShotgunBand(Unit shooter, Pos stand, Pos target)
        {
            int d = Grid.RangeCells(stand, target);
            if (PainLevels.Of(shooter, Cfg) >= PainTier.Severe) d++;
            return d;
        }








        public List<Pos> ShotgunCells(Pos stand, Pos origin, Pos target, WeaponSpec w)
        {
            var list = new List<Pos>();
            if (!Grid.InBounds(target) || target == origin) return list;
            int len = w != null ? w.RangeMax : Cfg.ShotgunRangeMax;
            double a0 = Math.Atan2(target.Y - origin.Y, target.X - origin.X);
            double half = GunGrowth.ConeHalfDeg(Cfg, w) * Math.PI / 180.0 + 1e-9;
            Terrain tt = Grid.Get(target);
            bool targetOk = target != stand && tt != Terrain.FullCover && tt != Terrain.Void && !ClosedDoorAt(target);
            var rest = new List<Pos>();
            for (int y = origin.Y - len; y <= origin.Y + len; y++)
                for (int x = origin.X - len; x <= origin.X + len; x++)
                {
                    Pos p = new Pos(x, y);
                    if (p == target || !Grid.InBounds(p) || p == stand || p == origin) continue;
                    if (Grid.RangeCells(origin, p) > len) continue;
                    double d = Math.Abs(Math.Atan2(y - origin.Y, x - origin.X) - a0);
                    if (d > Math.PI) d = 2 * Math.PI - d;
                    if (d > half) continue;
                    Terrain t = Grid.Get(p);
                    if (t == Terrain.FullCover || t == Terrain.Void || ClosedDoorAt(p)) continue;
                    if (!Grid.LineOfSight(origin, p, ClosedDoorAt)) continue;
                    rest.Add(p);
                }
            rest.Sort((p, q) =>
            {
                int dp = (p.X - origin.X) * (p.X - origin.X) + (p.Y - origin.Y) * (p.Y - origin.Y);
                int dq = (q.X - origin.X) * (q.X - origin.X) + (q.Y - origin.Y) * (q.Y - origin.Y);
                return dp != dq ? dp.CompareTo(dq) : p.Y != q.Y ? p.Y.CompareTo(q.Y) : p.X.CompareTo(q.X);
            });

            Unit onTarget = UnitAt(target);
            if (targetOk && (Grid.RangeCells(origin, target) <= len || (onTarget != null && !onTarget.Down))) list.Add(target);
            list.AddRange(rest);
            return list;
        }





        private void EnemyBlastAt(Unit u, Pos aim, int blasts, Unit at = null)
        {
            Unit t = at ?? TargetFor(u);
            if (AttackStopped(AttackRules.ForFoeGun(u.Gun != null ? u.Gun.Weapon : null, true), u, t, CanFire(u.Gun), aim)) return;
            u.Facing = DirUtil.Toward(u.Pos, aim, u.Facing);
            Pos origin = ShotOrigin(u, u.Pos, aim);
            ResolveAttack(AttackSpecs.FoeBlast(this, u, t, origin, aim, blasts));
        }






        internal ShotPreview PreviewShotAt(Unit by, int hand, Pos aim)
        {
            List<Unit> up = StandCaptives();
            try { return PreviewShotAtNow(by, hand, aim); }
            finally { SeatCaptives(up); }
        }


        internal ShotPreview GunCard(Hitter h, int hand, Unit target, int hitCut)
        {
            List<Unit> up = StandCaptives();
            try { return GunCardNow(h, hand, target, hitCut); }
            finally { SeatCaptives(up); }
        }

        private ShotPreview PreviewShotAtNow(Unit by, int hand, Pos aim)
        {
            Unit t = ShotTargetAt(aim);
            if (t != null) return PreviewShotBy(by, hand, t);
            Pos origin;
            bool ok = CanAimAt(by, aim, out origin);
            var v = new ShotPreview { From = origin, Stand = by.Pos, Peek = origin != by.Pos, BlockedAt = aim, Aim = aim, Visible = ok,
                Distance = Grid.InBounds(aim) ? Grid.RangeCells(by.Pos, aim) : 0, FanCells = new List<Pos>(), Fan = new List<FanHit>(), Strays = new List<StrayOdds>(), PierceId = -1 };
            HeldItem held = hand >= 0 && hand < by.Hands.Length ? by.Hands[hand] : null;
            if (held == null || held.Weapon == null || !held.Weapon.IsGun) return v;
            WeaponSpec w = held.Weapon;
            v.HasGun = true;
            v.Loaded = held.Loaded > 0;
            v.Jammed = held.Jammed;
            v.NeedsBolt = held.NeedsBolt;
            v.JamPermille = JamChance(w);
            v.Care = w.Care;
            v.Rounds = held.Rounds;
            v.Mode = ModeOf(w).Mode;
            v.Shots = AttackResolver.PlanOf(this, by, hand).Shots;
            bool aimed = AimedAt(by, hand, UnitAt(aim));
            v.AimStacks = aimed ? AimLayersOf(by) : 0;
            v.BipodBlocked = Grid.InBounds(aim) && UtilFx(by).NoPointBlank && Grid.PointBlank(by.Pos, aim);
            if (w.FiresGrenade && ok) { GrenadePreview(ref v, by, hand, held, origin, aim); return v; }
            if (!w.Shotgun || !ok) return v;
            v.Shotgun = true;
            v.AimBonus = aimed ? AimHitFor(by, w) : 0;
            v.FanCells = ShotgunCells(by.Pos, origin, aim, w);
            int sneak;
            v.Fan = YourPelletFan(by, w, aimed, held.Rounds, origin, aim, null, v.FanCells, v.Shots, out sneak, out v.FanLost);
            return v;
        }
        public ShotPreview PreviewShotAt(int hand, Pos aim) { return PreviewShotAt(Player, hand, aim); }
    }
}
