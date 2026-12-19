using System;
using System.Collections.Generic;

namespace NightRun.Rules
{



    public static class Menlu
    {

        public static int Price(int steps, RulesConfig c)
        {
            double p = c.MenluBaseCost;
            for (int i = 0; i < steps && p < 1000000; i++) p = p * c.MenluStepPct / 100.0;
            return (int)Math.Round(p / 5.0, MidpointRounding.AwayFromZero) * 5;
        }





        public static List<int> Carriers(IList<Unit> units, Rng rng, RulesConfig c)
        {
            var list = new List<int>();
            foreach (Unit u in units)
                if (Spared(u) && rng.Percent(c.MenluKnockoutPct)) list.Add(u.Id);
            return list;
        }

        public static bool Spared(Unit u)
        {
            if (u.IsAlly || u.Pest) return false;
            return u.Body == BodyState.Unconscious || (u.Body == BodyState.Fled && u.Surrendered);
        }


        public static int AddToTargetBoxes(Route route, string itemId, Rng rng, RulesConfig c)
        {
            int added = 0;
            foreach (RouteNode n in route.Nodes)
            {
                if (!n.Core || n.Boxes == null) continue;
                List<bool> marks = BoxLoot.Marks(n.Layout);
                for (int i = 0; i < n.Boxes.Count && i < marks.Count; i++)
                {
                    if (!marks[i] || n.Boxes[i].Exists(b => b.Id == itemId) || !rng.Percent(c.MenluTargetBoxPct)) continue;
                    n.Boxes[i].Add(new BoxItem { Id = itemId, Tier = 0 });
                    added++;
                }
            }
            return added;
        }
    }
}
