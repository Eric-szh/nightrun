using System.Collections.Generic;

namespace NightRun.Rules
{




    internal static class OldMarks
    {

        internal static bool Hobble(Battle b, Unit t)
        {
            if (!AllyRules.Takes(b, t, AllyFields.Hobble)) return false;
            t.HobbledRound = b.Round + 1;
            return true;
        }


        internal static bool Trip(Battle b, Unit t)
        {
            if (!AllyRules.Takes(b, t, AllyFields.Trip)) return false;
            t.TrippedRound = b.Round + 1;
            return true;
        }


        internal static bool Grab(Battle b, Unit by, Unit t, int cost)
        {
            if (!AllyRules.Takes(b, t, AllyFields.Hold)) return false;
            t.HeldBy1 = by.Id + 1;
            t.HeldCost = cost;
            return true;
        }


        internal static List<Unit> Flash(Battle b, Unit by, List<Unit> near)
        {
            List<Unit> hit = near.FindAll(t => AllyRules.Takes(b, t, AllyFields.Flash));
            if (hit.Count == 0) return hit;
            by.Cards.FlashRound = b.Round + 1;
            by.Cards.FlashWho = hit.Count == 1 && b.IsYou(hit[0]) ? null : hit.ConvertAll(t => t.Id);
            return hit;
        }


        internal static bool FlashedBy(CardState s, Unit t) { return s.FlashWho == null ? t.Id == Battle.HeroId : s.FlashWho.Contains(t.Id); }
    }
}
