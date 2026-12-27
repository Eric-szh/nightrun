using System;
using System.Collections.Generic;
using NightRun.Rules;

namespace NightRun
{




    internal static class BottledWine
    {
        private struct Row
        {
            public int Booze;
            public FoodFx Fx;
        }


        private static readonly Row[] Rows =
        {
            new Row { Booze = 2, Fx = new FoodFx { Unappetizing = true } },
            new Row { Booze = 2 },
            new Row { Booze = 1, Fx = new FoodFx { Sweet = true } },
            new Row { Booze = 1, Fx = new FoodFx { Sweet = true } },
            new Row { Booze = 1, Fx = new FoodFx { Delicious = true } },
            new Row { Booze = 1, Fx = new FoodFx { Delicious = true, Luxury = true } },
            new Row { Booze = 1 },
        };
        private const int CounterfeitRow = 6;


        private static readonly Dictionary<int, Mixture> _poured = new Dictionary<int, Mixture>();


        public static bool Is(GameItem item) { return Composition(item) != null; }


        public static Mixture Composition(GameItem item)
        {
            if (item == null || !WineHelper.IsFinishedWine(item)) return null;
            TagState score = item.GetTagReadonly("WINE_SCORE_INT");
            int key = (score != null ? score.GetInt() : 0) * 2 + (Counterfeit(item) ? 1 : 0);
            Mixture m;
            if (!_poured.TryGetValue(key, out m))
            {
                m = Pour(item);
                _poured[key] = m;
            }
            return m;
        }




        private static Mixture Pour(GameItem wine)
        {
            Mixture m = null;
            ProbeLog.Try("果酿：试倒一次读成分", () =>
            {
                GameItem glass = GameBridge.SpawnById("wine_bottle");
                if (glass == null) return;
                try
                {
                    WineHelper.PourWineIntoContainer(wine, glass);
                    Mixture read = Drugs.Composition(glass);
                    if (read.TotalMl > 0) m = read;
                }
                finally { glass.Destroy(); }
            });
            if (m == null) ProbeLog.Line("!! [果酿] 读不出倒出来的成分，这一瓶不能直接喝");
            return m;
        }

        private static bool Counterfeit(GameItem item) { return item.IsTag("WINE_COUNTERFEIT_TAG"); }

        private static Row RowOf(GameItem item)
        {
            if (Counterfeit(item)) return Rows[CounterfeitRow];
            return Rows[Math.Max(0, Math.Min(CounterfeitRow - 1, WineHelper.GetWineQualityTier(item)))];
        }


        public static void Season(GameItem item, Dose d)
        {
            if (!Is(item)) return;
            Row r = RowOf(item);
            d.Booze = r.Booze;
            d.Fx = r.Fx;
        }




        public static bool Drain(GameItem item)
        {
            if (!Is(item)) return false;
            WineHelper.ResetToEmptyBottle(item);
            return true;
        }
    }
}
