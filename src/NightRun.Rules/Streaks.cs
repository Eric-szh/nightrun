using System;
using System.Collections.Generic;

namespace NightRun.Rules
{




    public sealed class Streaks
    {

        public int Hit;


        public Dictionary<string, int> Jam = new Dictionary<string, int>();





        public Streaks Clone()
        {
            var keys = new List<string>(Jam.Keys);
            keys.Sort(System.StringComparer.Ordinal);
            var jam = new Dictionary<string, int>();
            foreach (string k in keys) jam[k] = Jam[k];
            return new Streaks { Hit = Hit, Jam = jam };
        }







        public static int Roll(int raw, int chance, int scale, int pct, int cap, ref int debt)
        {
            int c = chance < 0 ? 0 : chance > scale ? scale : chance;
            int q = c == 0 || c == scale ? c : Math.Max(0, Math.Min(scale, c + debt * pct / 100));


            bool hit = raw < q;
            int roll = hit ? raw * c / q : c + (raw - q) * (scale - c) / (scale - q);
            debt += c - (hit ? scale : 0);
            if (debt > cap) debt = cap;
            if (debt < -cap) debt = -cap;
            return roll;
        }
    }
}
