using System;
using System.Collections.Generic;

namespace NightRun.Rules
{





    public static class Barrels
    {
        public const int Min = 2, Max = 4;

        private static readonly Dictionary<string, int> Table = new Dictionary<string, int>
        {
            { "double_barrel_shotgun", 2 },
            { "gsx_slug_gun", 2 }, { "gsx_riot_gun", 2 },
            { "mf_gun_s686", 2 },
            { "bma_sawnoff", 2 },
            { "gse_w014", 2 }, { "gse_w106", 2 }, { "gse_w128", 2 },
        };


        public static bool Valid(int mark) { return mark >= Min && mark <= Max; }


        public static int Of(string id, int mark)
        {
            if (Valid(mark)) return mark;
            int n;
            return id != null && Table.TryGetValue(id, out n) ? n : 0;
        }
    }

    public sealed partial class Battle
    {

        public static bool AllBarrelsNow(HeldItem g) { return g != null && g.Weapon != null && g.Weapon.ModeNow == FireMode.AllBarrels && g.Loaded > 1; }


        public int ShotStamina(int hand)
        {
            HeldItem g = hand >= 0 && hand < ActingAlly.Hands.Length ? ActingAlly.Hands[hand] : null;
            return AllBarrelsNow(g) ? ShotsNow(g.Weapon, g.Loaded) * Cfg.BarrelStamina : 0;
        }


        public int AllBarrelsStamina(int hand)
        {
            HeldItem g = hand >= 0 && hand < ActingAlly.Hands.Length ? ActingAlly.Hands[hand] : null;
            return g == null || g.Weapon == null ? 0 : Together(g) * Cfg.BarrelStamina;
        }


        private static int Together(HeldItem g) { return g.Loaded > 0 ? Math.Min(g.Loaded, g.Weapon.Barrels) : g.Weapon.Barrels; }

        private bool NeedShotStamina(int hand, out string why)
        {
            why = ActingAlly.Stamina >= ShotStamina(hand) ? null : "stamina";
            return why == null;
        }


        private bool BarrelFollows(WeaponSpec w)
        {
            return w.Barrels > 0 && Array.Exists(ActingAlly.Hands, h => h != null && h.Weapon == w && h.BarrelRound == Round);
        }


        private static bool CanPickAll(RulesConfig c, Unit actor, HeldItem g, out string why)
        {
            int together = Together(g);
            why = together == 1 ? "onebarrel" : actor.Stamina < together * c.BarrelStamina ? "stamina" : null;
            return why == null;
        }


        private int BarrelDuds(Unit shooter, HeldItem g, int barrels)
        {
            int n = 0;
            for (int i = 0; i < barrels; i++) if (GunJam(shooter, g, JamChance(g.Weapon))) n++;
            return n;
        }





        private void FireBarrels(int hand, HeldItem held, Unit t, Pos aim, Pos origin, bool aimed, int sneakMul, int live)
        {
            if (live > 1) { _burstDepth++; HoldShouts(); }
            for (int i = 0; i < live; i++) FireShotgun(hand, held, t != null && t.Down ? null : t, aim, origin, aimed && i == 0, i == 0 ? sneakMul : 1);
            if (live > 1) { _burstDepth--; ReleaseShouts(); AnnounceClear(); }
        }
    }
}
