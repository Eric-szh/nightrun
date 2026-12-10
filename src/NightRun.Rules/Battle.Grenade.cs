using System;
using System.Collections.Generic;

namespace NightRun.Rules
{












    public sealed partial class Battle
    {

        public int GrenadeRaw(Pos c, Pos at)
        {
            if (!InBlast(c, at)) return 0;
            return at == c ? Cfg.GrenadeDamageCenter : Cfg.GrenadeDamageEdge;
        }


        public int GrenadeDamageTo(Pos c, Unit u) { return u == null ? 0 : ArmorCut(GrenadeRaw(c, u.Pos), u.Armor); }





        public List<Unit> GrenadeHits(Pos c)
        {
            var list = new List<Unit>();
            Unit mid = UnitAt(c);
            if (mid != null && !mid.Down) list.Add(mid);
            for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    if (dx == 0 && dy == 0) continue;
                    for (int i = 0; i < Units.Count; i++)
                    {
                        Unit u = Units[i];
                        if (u.Down || u.Pos.X != c.X + dx || u.Pos.Y != c.Y + dy || list.Contains(u)) continue;
                        list.Add(u);
                    }
                }
            return list;
        }


        public List<Pos> GrenadeCells(Pos c)
        {
            var list = new List<Pos>();
            foreach (Pos p in Blast3(c)) if (Grid.Get(p) != Terrain.Void) list.Add(p);
            return list;
        }




        public bool GrenadeReach(Pos stand, Pos c, out string why)
        {
            why = null;
            if (!Grid.InBounds(c)) { why = "target"; return false; }
            Terrain t = Grid.Get(c);
            if (t == Terrain.FullCover || t == Terrain.Void || ClosedDoorAt(c)) { why = "target"; return false; }
            if (InBlast(c, stand)) { why = "close"; return false; }
            if (!Grid.Within(stand, c, Cfg.GrenadeRangeMax)) { why = "far"; return false; }
            return true;
        }




        public static bool ReadyToFire(HeldItem held)
        {
            if (held == null || held.Weapon == null || !held.Weapon.IsGun) return false;
            if (held.Weapon.UnderNow) return held.Weapon.UnderLoaded > 0;
            return held.FireBlock == null;
        }






        private bool DoGrenadeAt(Unit actor, int hand, HeldItem held, Pos c, bool dry, out string why)
        {
            bool under = held.Weapon.UnderNow;
            if (under) { if (held.Weapon.UnderLoaded <= 0) { why = "underempty"; return false; } }
            else
            {
                if (held.Jammed) { why = "jammed"; return false; }
                if (held.Loaded <= 0) { why = "empty"; return false; }
            }
            if (!GrenadeReach(actor.Pos, c, out why)) return false;
            Pos origin;
            if (!CanAimAt(c, out origin)) { why = "sight"; return false; }
            if (dry) return true;
            actor.AP -= Cfg.CostAttack;
            Attacked();
            if (under) FireUnder(hand, held, c, origin);
            else FireCore(hand, held, ShotTargetAt(c), c, origin);
            return true;
        }





        private void FireUnder(int hand, HeldItem held, Pos c, Pos origin)
        {
            WeaponSpec w = held.Weapon;
            ActingAlly.Facing = DirUtil.Toward(ActingAlly.Pos, c, ActingAlly.Facing);
            Stats.ShootActions++;
            w.UnderLoaded = Math.Max(0, w.UnderLoaded - 1);
            GrenadeBlastBy(hand, c, origin, 2, true);
        }





        private void FireGrenade(int hand, HeldItem held, Pos c, Pos origin)
        {
            WeaponSpec w = held.Weapon;
            held.Loaded -= 1;
            w.Care = Math.Max(0, w.Care - Weapons.CareLossPerShot(w, Cfg));
            GrenadeBlastBy(hand, c, origin, 1, w.Suppressed <= 0);
        }


        private void GrenadeBlastBy(int hand, Pos c, Pos origin, int kind, bool flash)
        {
            bool calmBefore = AnyoneCalmNear(c);
            bool aimed = AimedWith(hand);
            Stats.BulletsFired++;
            LoudShots++;
            _silentGun = false;
            List<Unit> hit = GrenadeHits(c);
            foreach (Unit u in hit) if (!u.IsAlly && u.Mood != Mood.Unaware) HitAware = true;
            Emit(EventType.GrenadeBlast, ActingAlly.Id, kind, hit.Count, origin, c);
            _burstDepth++;
            foreach (Unit u in hit)
            {
                if (u.Down) continue;
                int raw = GrenadeRaw(c, u.Pos);
                if (!u.IsAlly) Stats.BulletsHit++;
                Hurt(u, ArmorCut(raw, u), WeaponClass.Gun, false, Absorbed(raw, u));
            }
            _burstDepth--;
            foreach (Unit u in hit) if (!u.IsAlly && !u.Pest) OnPlayerAttacked(u);
            AnnounceClear();
            if (aimed) { ActingAlly.Aimed = false; ActingAlly.AimStacks = 0; }
            else if (!_dualKeepAim) DropAim(ActingAlly);
            MakeNoise(Cfg.GrenadeNoise, c, NoiseKind.Bang, calmBefore);
            if (flash) Flash(ActingAlly.Pos);
        }





        private void EnemyFireGrenade(Unit u, HeldItem g, Pos origin, Pos c, bool calmBefore)
        {
            WeaponSpec w = g.Weapon;
            string why;
            if (!GrenadeReach(u.Pos, c, out why)) return;
            if (!Dummies && GunJam(u, g, JamChance(w)))
            {
                int ejected = JamGun(g);
                Emit(EventType.EnemyJammed, u.Id, TargetFor(u).Id, ejected, u.Pos, c);
                return;
            }
            g.Loaded -= 1;
            EnemyWear(w, 1);
            EnemyBlast(u, origin, c, calmBefore, 1, w.Suppressed <= 0);
            if (Dummies) g.Loaded = w.Magazine;
        }





        private bool EnemyFireUnder(Unit u, Pos origin, Pos c, bool calmBefore)
        {
            string why;
            if (u.UnderLoaded <= 0 || !GrenadeReach(u.Pos, c, out why)) return false;
            u.UnderLoaded--;
            EnemyBlast(u, origin, c, calmBefore, 2, true);
            return true;
        }


        private void EnemyBlast(Unit u, Pos origin, Pos c, bool calmBefore, int kind, bool flash)
        {
            List<Unit> hit = GrenadeHits(c);
            Emit(EventType.GrenadeBlast, u.Id, kind, hit.Count, origin, c);
            foreach (Unit x in hit)
            {
                if (x.Down) continue;
                if (x.IsAlly) Stats.EnemyHits++;
                HurtBy(x, DamageCalc.Of(GrenadeRaw(c, x.Pos)).Pct(EnemyDamagePct), WeaponClass.Gun);
            }
            MakeNoise(Cfg.GrenadeNoise, c, NoiseKind.Bang, calmBefore);
            if (flash) Flash(u.Pos);
        }


        internal void RollUnderGrenade(Unit u)
        {
            if (Dummies || u == null || u.IsAlly || u.Gun == null) return;
            if (u.LedgerBoss) { if (Cfg.CartelBossUnderGrenade) u.UnderLoaded = 1; return; }
            if (!u.Def.UnderGrenade) return;
            if (Cfg.CartelUnderGrenadeChance > 0 && _gear.Percent(Cfg.CartelUnderGrenadeChance)) u.UnderLoaded = 1;
        }





        public bool UnderReloadDue(int hand)
        {
            HeldItem held = hand >= 0 && hand < ActingAlly.Hands.Length ? ActingAlly.Hands[hand] : null;
            return held != null && held.Weapon != null && held.Weapon.CanUnder && held.Weapon.UnderLoaded <= 0 && ActingAlly.Grenades25 > 0;
        }


        private bool DoUnderReload(Unit actor, int hand, bool dry, out string why)
        {
            HeldItem held = actor.Hands[hand];
            int cost = UnderReloadCost;
            if (!NeedAp(cost, out why)) return false;
            if (dry) return true;
            actor.AP -= cost;
            actor.Grenades25--;
            held.Weapon.UnderLoaded = 1;
            Emit(EventType.UnderLoaded, actor.Id, hand, held.Weapon.UnderLoaded, actor.Pos, actor.Pos);
            return true;
        }


        private void GrenadePreview(ref ShotPreview v, Pos c)
        {
            v.Grenade = true;
            v.Chance = 100;
            v.Shots = 1;
            v.ShotChances = new[] { 100 };
            v.Recoil = new[] { 0 };
            v.Strays = new List<StrayOdds>();
            v.Sneak = false; v.SneakDamage = 0;
            v.PierceId = -1;
            v.ShieldId = 0;
            v.CritPermille = 0; v.CritStyle = 0;
            v.Aim = c;
            v.FanCells = GrenadeCells(c);
            v.Fan = new List<FanHit>();
            foreach (Unit u in GrenadeHits(c))
                v.Fan.Add(new FanHit { UnitId = u.Id, Pos = u.Pos, Chance = 100, Damage = GrenadeDamageTo(c, u) });
            Unit mid = UnitAt(c);
            v.Damage = mid != null && !mid.Down ? GrenadeDamageTo(c, mid) : Cfg.GrenadeDamageCenter;
            v.LaterDamage = v.Damage;
        }
    }
}
