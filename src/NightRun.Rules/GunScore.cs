using System;
using System.Collections.Generic;

namespace NightRun.Rules
{







    public static class GunScore
    {

        private const int MaxDist = 24, SelMax = 16;




        public static double Measure(WeaponSpec w, RulesConfig c, int sel, int runs, GunTable table = null)
        {
            if (w == null || c == null) return 0;
            RulesConfig range = c.Clone();
            range.MaxRounds = 0;
            range.ThiefHp = 100000;
            range.CareLossPerShot = 0;
            range.ComposureThief = c.GunScoreComposure;
            var guns = new GunBook(range, table ?? GunRegistry.Basic(c), BareList.None);
            string key = KeyOf(w);
            if (w.Barrels > 0)
            {


                double top = 0;
                foreach (FireMode m in new[] { FireMode.OneBarrel, FireMode.AllBarrels })
                    for (int aim = 0; aim <= 1; aim++)
                        for (int d = 1; d <= Math.Min(SelMax, w.RangeMax); d++) top = Math.Max(top, Weighted(guns, c, w, key, d, m, aim, runs));
                return top;
            }
            double bestDpa = -1;
            int bestDist = 0, bestAim = 0;
            FireMode bestMode = FireMode.Single;
            foreach (FireMode m in w.ModesOf())
            {
                FireModeDef d0 = FireModes.OwnOf(m);
                if (d0 == null || w.ShotsPerAction < d0.MinShots || d0.Ground) continue;
                for (int aim = 0; aim <= 1; aim++)
                    for (int d = 1; d <= SelMax; d++)
                    {
                        double dpa = (double)Run(guns, w, d, d, m, aim, sel, Seed(c, key, d, (int)m * 2 + aim, 0)) / (sel * range.ActionPoints);
                        if (dpa > bestDpa + 1e-9) { bestDpa = dpa; bestDist = d; bestMode = m; bestAim = aim; }
                    }
            }
            if (bestDist == 0) return 0;
            return Weighted(guns, c, w, key, bestDist, bestMode, bestAim, runs);
        }


        private static double Weighted(GunBook guns, RulesConfig c, WeaponSpec w, string key, int stop, FireMode mode, int aim, int runs)
        {
            double value = 0, total = 0;
            int turns = Math.Max(1, c.GunScoreTurns);
            for (int d = 1; d <= MaxDist && d <= c.GunScoreStartWeights.Length; d++)
            {
                int weight = c.GunScoreStartWeights[d - 1];
                if (weight <= 0) continue;
                double sum = 0;
                for (int t = 0; t < runs; t++) sum += Run(guns, w, d, stop, mode, aim, turns, Seed(c, key, d, 99, t + 1));
                value += weight * (sum / (runs * turns));
                total += weight;
            }
            return total > 0 ? value / total : 0;
        }





        private static long Run(GunBook guns, WeaponSpec gun, int start, int stop, FireMode mode, int aim, int turns, ulong seed)
        {
            int width = Math.Max(start, stop) + 3;
            var map = new string[5];
            for (int y = 0; y < 5; y++)
            {
                char[] line = new string('.', width).ToCharArray();
                if (y == 2) { line[0] = 't'; line[start] = 'P'; }
                map[y] = new string(line);
            }
            WeaponSpec w = gun.Clone();
            w.Mode = mode;
            var lo = new Loadout { Left = HeldItem.Of(w) };
            lo.Ammo[w.Caliber] = 1000000;
            var b = new Battle(new RoomSetup { Map = map, Loadout = lo }, guns.Cfg, seed, guns);
            b.RecordEvents = false;
            Unit foe = null;
            foreach (Unit u in b.Units) if (!u.IsAlly) { foe = u; break; }
            foe.Mood = Mood.Hostile; foe.FeelsPain = false; foe.Brain = null; foe.Gun = null; foe.MeleeStyle = 0;
            foe.Intent = new Intent { Kind = IntentKind.Wait, Dest = foe.Pos };
            BattleAction fire = BattleAction.Shoot(0, foe.Id);
            long got = 0;
            for (int turn = 0; turn < turns && !b.IsOver; turn++)
            {
                for (int guard = 0; guard < 30; guard++)
                {
                    int x = b.Player.Pos.X;
                    if (x != stop)
                    {
                        int reach = b.MoveReachNow;
                        if (reach > 0 && b.Player.AP >= b.MoveCost())
                        {
                            int nx = x > stop ? Math.Max(stop, x - reach) : Math.Min(stop, x + reach);
                            if (b.Apply(BattleAction.Move(new Pos(nx, 2)))) continue;
                        }
                    }
                    HeldItem h = b.Player.Hands[0];
                    BattleAction a = h.Jammed ? BattleAction.ClearJam(0)
                        : h.Loaded < 1 ? BattleAction.Reload(0)
                        : h.Weapon.BoltOpen ? BattleAction.Bolt(0)
                        : b.AimLayers < aim ? BattleAction.Aim(0) : fire;
                    int before = foe.Hp;
                    if (!b.Apply(a))
                    {
                        string why;
                        if (a.Type != ActionType.Shoot || b.CanApply(a, out why) || why != "stamina") break;
                        h.Weapon.Mode = FireMode.OneBarrel;
                        continue;
                    }
                    if (a.Type == ActionType.Shoot) got += Math.Max(0, before - foe.Hp);
                }
                if (!b.IsOver) b.Apply(BattleAction.EndTurn());
            }
            return got;
        }

        private static ulong Seed(RulesConfig c, string key, int a, int b, int t)
        {
            ulong h = 1469598103934665603UL;
            foreach (char ch in key) { h ^= ch; h *= 1099511628211UL; }
            return c.GunScoreSeed ^ h ^ ((ulong)a * 0x9E3779B97F4A7C15UL) ^ ((ulong)b * 0xC2B2AE3D27D4EB4FUL) ^ ((ulong)t * 0x165667B19E3779F9UL);
        }


        public static string KeyOf(WeaponSpec w)
        {
            return w.Id + "|" + w.Caliber + "|" + w.Damage + "|" + w.ShotsPerAction + "|" + w.HitPct + "|" + w.RecoilWater + "|" + w.RecoilReleasePermille + "|" + w.JamPermille + (w.RevolverFeed ? "|revolver" : "")
                + "|" + w.Reliability + "|" + w.Magazine + "|" + w.Style + "|" + w.RangeMax + "|" + w.FalloffPerCell + "|" + w.Kind + "|" + w.Noise + "|" + w.Suppressed + "|" + w.Pellets + "|" + w.DodgeLess + "|" + w.DodgeKeepPermille + "|" + w.OverflowHitExtra + (w.Barrels > 0 ? "|barrels" + w.Barrels : "") + (KickCells.Has(w) ? "|kick" + w.RecoilControl : "");
        }


        public static string FullKey(WeaponSpec w)
        {
            return KeyOf(w) + "|" + (int)w.Parts + "|" + w.RedDot + "|" + w.GripGel + "|" + w.NightOwl + "|" + w.LaserOnGun + "|" + w.LaserPointer + "|" + w.UnderGL + "|" + w.TwoHanded + "|" + w.Attachments;
        }
    }
}
