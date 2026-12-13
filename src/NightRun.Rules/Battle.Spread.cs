using System;
using System.Collections.Generic;

namespace NightRun.Rules
{






    public sealed partial class Battle
    {
        private Rng _spread;

        private static Rng SpreadRng(ulong seed) { return new Rng(seed ^ 0x5DEECE66DUL); }


        internal Unit PickOne(List<Unit> units) { return units[_spread.Next(units.Count)]; }





        public int BaseDamage(WeaponSpec w, int distance)
        {
            if (w == null) return 0;
            if (!w.Shotgun || w.PelletByCaliber) return w.Damage;
            if (distance <= 1) return Cfg.Damage12Near;
            if (distance == 2) return Cfg.Damage12Mid;
            return Cfg.Damage12Far;
        }


        public int ShotgunBand(Unit shooter, Pos stand, Pos target)
        {
            int d = Grid.RangeCells(stand, target);
            if (shooter != null && shooter.FeelsPain && shooter.Pain >= Cfg.PainSevereFrom) d++;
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





        private void EnemyBlastAt(Unit u, Pos aim, int blasts)
        {
            if (u.Down || WaylayCutNow(u) || !CanFire(u.Gun)) { Emit(EventType.EnemyShotVoid, u.Id, TargetFor(u).Id, 0, u.Pos, aim); return; }
            u.Facing = DirUtil.Toward(u.Pos, aim, u.Facing);
            Pos origin = ShotOrigin(u, u.Pos, aim);
            Stats.EnemyAttacks++;
            if (!u.Pest) Stats.Spotted++;
            NoteSawYou(u);
            EnemyFireGun(u, u.Gun, origin, AnyoneCalmNear(u.Pos), blasts, aim);
            SettleKick(u, aim, false, u.Gun);
        }






        public ShotPreview PreviewShotAt(int hand, Pos aim)
        {
            Unit t = ShotTargetAt(aim);
            if (t != null) return PreviewShot(hand, t);
            Pos origin;
            bool ok = CanAimAt(aim, out origin);
            var v = new ShotPreview { From = origin, Stand = ActingAlly.Pos, Peek = origin != ActingAlly.Pos, BlockedAt = aim, Aim = aim, Visible = ok,
                Distance = Grid.InBounds(aim) ? Grid.RangeCells(ActingAlly.Pos, aim) : 0, FanCells = new List<Pos>(), Fan = new List<FanHit>(), Strays = new List<StrayOdds>(), PierceId = -1 };
            HeldItem held = hand >= 0 && hand < ActingAlly.Hands.Length ? ActingAlly.Hands[hand] : null;
            if (held == null || held.Weapon == null || !held.Weapon.IsGun) return v;
            WeaponSpec w = held.Weapon;
            v.HasGun = true;
            v.Loaded = held.Loaded > 0;
            v.Jammed = held.Jammed;
            v.NeedsBolt = held.NeedsBolt;
            v.JamPermille = JamChance(w);
            v.Care = w.Care;
            v.Rounds = held.Rounds;
            v.Shots = ShotsNow(w, held.Loaded);
            bool aimed = AimedAt(hand, UnitAt(aim));
            v.AimStacks = aimed ? AimLayers : 0;
            v.BipodBlocked = Grid.InBounds(aim) && UtilFx().NoPointBlank && Grid.PointBlank(ActingAlly.Pos, aim);
            if (w.FiresGrenade && ok) { GrenadePreview(ref v, hand, held, origin, aim); return v; }
            if (!w.Shotgun || !ok) return v;
            v.Shotgun = true;
            v.AimBonus = aimed ? AimHitFor(w) : 0;
            v.FanCells = ShotgunCells(ActingAlly.Pos, origin, aim, w);
            v.Fan = YourPelletFan(w, aimed, held.Rounds, origin, aim, null, v.FanCells, v.Shots);
            return v;
        }
    }
}
