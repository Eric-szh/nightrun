using System;

namespace NightRun.Rules
{





    public sealed partial class Battle
    {

        public static bool IsGrunt(Unit u) { return u != null && !u.IsAlly && u.Tier < 0; }


        public static bool IsVeteran(Unit u) { return u != null && !u.IsAlly && u.Tier >= 1; }


        internal void NoteFoeBait(EventType type, int unitId)
        {
            if (type != EventType.Reloaded && type != EventType.JamCleared && type != EventType.Jammed) return;
            Unit a = Find(unitId);
            if (a != null && a.IsAlly) a.StumbleRound = Round;
        }


        private bool PlayerStumbledNow()
        {
            Unit p = Player;
            if (p == null) return false;
            if (Round > 0 && p.StumbleRound == Round) return true;
            return IsHeld(p);
        }





        private int YourCoverFrom(Unit u, Pos q, Pos playerAt)
        {
            if (Cheb(q, playerAt) <= 1) return 2;
            return ShotCover(u, q, playerAt, u) > 0 ? 1 : 0;
        }


        private bool PlayerHoldsShortRange(Unit target)
        {
            if (target == null) return false;
            if (target.Gun != null && target.Gun.Weapon != null && target.Gun.Weapon.Shotgun) return true;
            if (target.Hands != null)
                foreach (HeldItem h in target.Hands)
                    if (h != null && h.Weapon != null && (h.Weapon.IsMelee || h.Weapon.Shotgun)) return true;
            return false;
        }





        private bool[] PlayerThreatCells(Unit target)
        {
            int[] d = Grid.Flood(target.Pos, c => IsOccupied(c) && c != target.Pos, MoveCellsOf(target), null);
            var threat = new bool[d.Length];
            for (int i = 0; i < d.Length; i++)
            {
                if (d[i] < 0) continue;
                Pos p = Grid.At(i);
                threat[i] = true;
                for (int dx = -1; dx <= 1; dx++)
                    for (int dy = -1; dy <= 1; dy++)
                    {
                        Pos q = new Pos(p.X + dx, p.Y + dy);
                        if (Grid.InBounds(q)) threat[Grid.Index(q)] = true;
                    }
            }
            return threat;
        }





        private bool VeteranHide(Unit u, int[] dist, Pos playerAt, Pos from, Pos toward, int half, out Pos spot)
        {
            spot = u.Pos;
            int[] toYou = PathToYou(u, playerAt);
            int best = -1, bestTo = int.MaxValue, bestSteps = int.MaxValue;
            for (int i = 0; i < dist.Length; i++)
            {
                if (dist[i] < 0 || toYou[i] < 0) continue;
                Pos q = Grid.At(i);
                if (!InCone(from, toward, q, half)) continue;
                if (dist[i] > 0 && IsOccupied(q)) continue;
                if (CanSee(playerAt, q)) continue;
                if (toYou[i] < bestTo || (toYou[i] == bestTo && dist[i] < bestSteps)) { best = i; bestTo = toYou[i]; bestSteps = dist[i]; }
            }
            if (best < 0) return false;
            spot = Grid.At(best);
            return true;
        }
    }
}
