namespace NightRun.Rules
{




    public static class UpperWine
    {

        public const string Aged = "nightrun.loot_wine_aged", Cellar = "nightrun.loot_wine_cellar";


        public static readonly int[] AgedScoreWeights = { 25, 30, 25, 20, 0 };
        public static readonly int[] CellarScoreWeights = { 0, 20, 25, 35, 20 };

        public const int AgedDaysMin = 7, AgedDaysMax = 30, CellarDaysMin = 30, CellarDaysMax = 90;


        public static void Roll(string id, double rollScore, double rollDays, out int score, out int days)
        {
            bool cellar = id == Cellar;
            int[] w = cellar ? CellarScoreWeights : AgedScoreWeights;
            int lo = cellar ? CellarDaysMin : AgedDaysMin, hi = cellar ? CellarDaysMax : AgedDaysMax;
            int total = 0;
            foreach (int x in w) total += x;
            double at = rollScore * total;
            score = 2 + w.Length - 1;
            for (int i = 0; i < w.Length; i++)
            {
                at -= w[i];
                if (at < 0) { score = 2 + i; break; }
            }
            days = lo + (int)(rollDays * (hi - lo + 1));
            if (days > hi) days = hi;
        }
    }
}
