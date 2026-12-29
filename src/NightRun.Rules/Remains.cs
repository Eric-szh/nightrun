using System;
using System.Collections.Generic;

namespace NightRun.Rules
{





    public static class PredecessorRemains
    {

        public const string WornLiningId = "nightrun.remains_lining";


        public static List<BoxItem> Contents(RulesConfig c)
        {
            return new List<BoxItem>
            {
                new BoxItem { Id = "kitchen_knife" },
                new BoxItem { Id = "pipe_weapon" },
                new BoxItem { Id = WornLiningId },
                new BoxItem { Id = "bandage_item", Units = c.RemainsBandages },
                new BoxItem { Id = SiteLoot.WaterBottle },
                new BoxItem { Id = "satchel" }
            };
        }






        public static bool PickCell(RoomLayout layout, RulesConfig c, Pos? avoid, out Pos cell)
        {
            cell = default(Pos);
            if (layout == null || layout.Map == null || layout.Map.Length == 0 || layout.Corridor || layout.Dummies) return false;
            var plan = new FloorPlan(layout, c);
            if (plan.Entry.X < 0) return false;
            int[] fromEntry = plan.FromEntry();
            int best = int.MaxValue;
            for (int i = 0; i < plan.Grid.Count; i++)
            {
                Pos p = plan.Grid.At(i);
                if (fromEntry[i] < c.RemainsMinFromEntry || !plan.Free(p) || (avoid.HasValue && avoid.Value == p)) continue;
                int score = Math.Abs(fromEntry[i] - c.RemainsFromEntry) * 2 + (Alarms.WallBeside(plan.Grid, p) ? 0 : 1);
                if (score >= best) continue;
                if (!plan.KeepsPaths(p)) continue;
                best = score;
                cell = p;
            }
            return best != int.MaxValue;
        }
    }
}
