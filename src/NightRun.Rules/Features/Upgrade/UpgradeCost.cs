using System;
using System.Collections;
using System.Collections.Generic;

namespace NightRun.Rules
{

    public struct UpgradeNeed
    {
        public readonly string Item;
        public readonly int Count;
        public UpgradeNeed(string item, int count) { Item = item; Count = count; }
    }


    public static class UpgradeCost
    {
        public const string Common = "common_electronic", Rare = "rare_electronic", Hyper = "hypertech_electronic";

        public const int Kinds = 2;


        public static UpgradeNeed[] Of(params object[] pairs)
        {
            var r = new UpgradeNeed[pairs.Length / 2];
            for (int i = 0; i < r.Length; i++) r[i] = new UpgradeNeed((string)pairs[i * 2], (int)pairs[i * 2 + 1]);
            return r;
        }


        public static int Sum(UpgradeNeed[] needs) { int n = 0; foreach (UpgradeNeed x in needs) n += x.Count; return n; }

        public static int Sum(int[] counts) { int n = 0; foreach (int x in counts) n += x; return n; }


        public static int[] Put(UpgradeNeed[] needs, int[] have, int[] add, out bool full)
        {
            var r = (int[])have.Clone();
            full = true;
            for (int i = 0; i < needs.Length; i++)
            {
                if (i < add.Length) r[i] += add[i];
                full &= r[i] >= needs[i].Count;
            }
            return full ? new int[r.Length] : r;
        }





        public static int[] Spread(UpgradeNeed[] needs, params int[] stored)
        {
            var r = new int[needs.Length];
            int room = Sum(needs) - 1, carry = 0;
            for (int i = 0; i < needs.Length; i++)
            {
                int v = (i < stored.Length ? Math.Max(0, stored[i]) : 0) + carry;
                r[i] = Math.Max(0, Math.Min(v, Math.Min(needs[i].Count, room)));
                carry = v - r[i];
                room -= r[i];
            }
            return r;
        }


        internal static UpgradeNeed[] Read(object v)
        {
            var all = v as IEnumerable;
            if (all == null || v is string) return null;
            var l = new List<UpgradeNeed>();
            foreach (object one in all)
            {
                var pair = one as IEnumerable;
                if (pair == null || one is string) return null;
                var x = new List<object>();
                foreach (object o in pair) x.Add(o);
                if (x.Count != 2) return null;
                var item = x[0] as string;
                int? n = ModRegistry.Whole(x[1]);
                if (string.IsNullOrEmpty(item) || n == null || n < 1 || n > 20) return null;
                item = Id(item);
                if (l.Exists(y => y.Item == item)) return null;
                l.Add(new UpgradeNeed(item, n.Value));
            }
            return l.Count >= 1 && l.Count <= Kinds ? l.ToArray() : null;
        }


        internal static string Id(string name) { return name == "common" ? Common : name == "rare" ? Rare : name == "hypertech" ? Hyper : name; }
    }
}
