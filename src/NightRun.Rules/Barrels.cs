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


        internal int ShotStamina(Unit by, int hand)
        {
            HeldItem g = hand >= 0 && hand < by.Hands.Length ? by.Hands[hand] : null;
            return AllBarrelsNow(g) ? AttackResolver.PlanOf(this, by, hand).Shots * Cfg.BarrelStamina : 0;
        }
        public int ShotStamina(int hand) { return ShotStamina(Player, hand); }


        public static int AllBarrelsStaminaOf(RulesConfig c, HeldItem g) { int n = Together(g); return n > 1 ? n * c.BarrelStamina : 0; }


        public static int AllBarrelsStaminaOf(RulesConfig c, WeaponSpec w) { return w.Barrels * c.BarrelStamina; }


        private static int Together(HeldItem g) { return g.Loaded > 0 ? Math.Min(g.Loaded, g.Weapon.Barrels) : g.Weapon.Barrels; }


        private bool BarrelFollows(Unit by, WeaponSpec w)
        {
            return w.Barrels > 0 && Array.Exists(by.Hands, h => h != null && h.Weapon == w && h.BarrelRound == Round);
        }


        internal static bool CanPickAll(RulesConfig c, Unit actor, HeldItem g, out string why)
        {
            int together = Together(g);
            why = together == 1 ? "onebarrel" : actor.Stamina < AllBarrelsStaminaOf(c, g) ? "stamina" : null;
            return why == null;
        }
    }
}
