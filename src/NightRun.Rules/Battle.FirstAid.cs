using System;

namespace NightRun.Rules
{




    public sealed partial class Battle
    {

        public static bool WearsFirstAidVest(Unit u)
        {
            if (u == null || u.Kit == null) return false;
            foreach (ArmorPiece p in u.Kit.Pieces)
                if (p != null && p.Id == Abilities.FirstAidVestId && p.Dur > 0) return true;
            return false;
        }


        public bool FirstAidFree(Unit u)
        {
            if (!WearsFirstAidVest(u)) return false;
            return u.FirstAidRound != Round || u.FirstAidUses < Math.Max(0, Cfg.FirstAidFreePerTurn);
        }


        public int FirstAidCost(Unit u, int baseCost) { return FirstAidFree(u) ? 0 : Priced(u, Stat.Ap, Ways.PayMedic, baseCost); }


        private void SpendFirstAid(Unit u)
        {
            if (u.FirstAidRound != Round) { u.FirstAidRound = Round; u.FirstAidUses = 0; }
            u.FirstAidUses++;
        }
    }
}
