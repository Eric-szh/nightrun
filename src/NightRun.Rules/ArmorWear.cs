using System;

namespace NightRun.Rules
{









    public static class ArmorWear
    {

        public static int PoolOf(int perUnit, int layers)
        {
            if (perUnit <= 0 || layers <= 0) return 0;
            return perUnit * layers;
        }





        public static int PerUnitAfter(int pool, int layers, int unitCount, int before, int max)
        {
            if (unitCount <= 0) return Math.Max(0, Math.Min(max, before));
            layers = Math.Max(0, Math.Min(layers, unitCount));
            long total = (long)Math.Max(0, pool) + (long)Math.Max(0, before) * (unitCount - layers);
            long per = total / unitCount;
            if (per > max) per = max;
            return (int)per;
        }







        public static int[] SplitBack(int pool, int[] before)
        {
            int n = before == null ? 0 : before.Length;
            var after = new int[n];
            long total = 0;
            for (int i = 0; i < n; i++) { after[i] = Math.Max(0, before[i]); total += after[i]; }
            long loss = total - Math.Max(0, pool);
            if (loss <= 0) return after;
            var order = new int[n];
            for (int i = 0; i < n; i++) order[i] = i;
            int[] start = (int[])after.Clone();
            Array.Sort(order, (a, b) => start[a] != start[b] ? start[a].CompareTo(start[b]) : b.CompareTo(a));
            foreach (int i in order)
            {
                if (loss <= 0) break;
                int take = (int)Math.Min(loss, after[i]);
                after[i] -= take;
                loss -= take;
            }
            return after;
        }





        public static int LayersOf(int[] pieces, int layers)
        {
            if (pieces == null || layers <= 0) return 0;
            int n = 0;
            for (int i = 0; i < pieces.Length && i < layers; i++) if (pieces[i] > 0) n++;
            return n;
        }




        public static int[] PiecesOf(int pool, int per, int layers)
        {
            var a = new int[Math.Max(0, layers)];
            int left = Math.Max(0, pool);
            for (int i = 0; i < a.Length; i++)
            {
                a[i] = per > 0 ? Math.Min(per, left) : 0;
                left -= a[i];
            }
            return a;
        }




        public static int[] PiecesOf(int pool, int[] maxes)
        {
            int n = maxes == null ? 0 : maxes.Length;
            var a = new int[n];
            int left = Math.Max(0, pool);
            for (int i = 0; i < n; i++)
            {
                a[i] = Math.Max(0, Math.Min(maxes[i], left));
                left -= a[i];
            }
            return a;
        }


        public static int HpMaxOf(int[] maxes, int perDur, RulesConfig c)
        {
            long sum = 0;
            if (maxes != null) foreach (int x in maxes) sum += Math.Max(0, x);
            return HpOf((int)sum, perDur, c);
        }







        public static int DurPer10Hp(int perDur, RulesConfig c) { return Math.Max(1, DurFor(10, perDur, c)); }


        public static int HpOf(int dur, int perDur, RulesConfig c) { return dur <= 0 ? 0 : (int)((long)dur * Math.Max(0, c.ArmorHpPerPiece) / Math.Max(1, perDur)); }


        public static int DurFor(int n, int perDur, RulesConfig c)
        {
            if (n <= 0) return 0;
            long per = Math.Max(1, c.ArmorHpPerPiece);
            return (int)(((long)n * Math.Max(1, perDur) + per - 1) / per);
        }


        public static int HpMaxOf(int layers, RulesConfig c) { return Math.Max(0, layers) * Math.Max(0, c.ArmorHpPerPiece); }


        public static int[] WearPieces(int[] before, int loss)
        {
            long sum = 0;
            if (before != null) foreach (int x in before) sum += Math.Max(0, x);
            return SplitBack((int)Math.Max(0, sum - Math.Max(0, loss)), before);
        }


        public static int WearFor(int points, RulesConfig c)
        {
            if (points <= 0 || c.ArmorWearPer10 <= 0) return 0;
            return (points * c.ArmorWearPer10 + 9) / 10;
        }


        public static int PointsLeft(int pool, RulesConfig c)
        {
            if (pool <= 0 || c.ArmorWearPer10 <= 0) return 0;
            return (pool * 10 + c.ArmorWearPer10 - 1) / c.ArmorWearPer10;
        }
    }
}
