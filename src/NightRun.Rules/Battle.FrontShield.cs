using System;

namespace NightRun.Rules
{







    public sealed partial class Battle
    {

        public static bool InFront(Unit def, Pos from)
        {
            return def != null && DirUtil.Toward(def.Pos, from, def.Facing) == def.Facing;
        }


        public static bool HoldsShield(Unit u)
        {
            if (u == null || u.Hands == null) return false;
            foreach (HeldItem h in u.Hands) if (h != null && h.IsShield) return true;
            return false;
        }





        internal ArmorKit KitAgainst(Unit t, Pos? from)
        {
            if (from == null || !t.IsAlly || !HoldsShield(t) || !InFront(t, from.Value)) return t.Kit;
            int n = t.Kit != null ? t.Kit.Pieces.Length : 0;
            var pieces = new ArmorPiece[n + 1];
            if (n > 0) Array.Copy(t.Kit.Pieces, pieces, n);
            pieces[n] = new ArmorPiece { Id = Abilities.RiotShieldId, Dur = 1, Max = 1, Prot = Cfg.ShieldProt, Eff = Cfg.ShieldEffPermille };
            return new ArmorKit { Pieces = pieces };
        }


        public bool ShieldBlocks(Unit t, Unit from)
        {
            return from != null && t != null && t.IsAlly && HoldsShield(t) && InFront(t, from.Pos);
        }
    }
}
