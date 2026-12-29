using System;
using System.Collections.Generic;
using NightRunBuiltIn;

namespace NightRun.Rules
{
    using Row = Dictionary<string, object>;


    public static class RatPackLink
    {
        public const string Item = "nightrun.ratpack", AllyName = OwnRatPack.Kind, PartName = OwnRatPack.Part;
        public static Func<object, Dictionary<string, object>> FromItem { get { return OwnRatPack.FromItem; } set { OwnRatPack.FromItem = value; } }
        public static Action<object, Dictionary<string, object>> ToItem { get { return OwnRatPack.ToItem; } set { OwnRatPack.ToItem = value; } }


        public static bool HasButton(TraitDef t)
        {
            string kind = AllyDef.Full(OwnRatTraits.Source, OwnRatPack.Kind);
            return Array.Exists(ModRegistry.Now.Acts, a => a.Source == t.Source && a.State.Name == t.Name && Array.IndexOf(a.Kinds, kind) >= 0);
        }


        public static int[] Shown(Dictionary<string, object> rats) { return OwnRatPack.Shown(rats, Extras(rats, false)); }


        internal static int[] Extras(Row rats, bool fresh)
        {
            TraitDef[] traits = ModRegistry.Now.Traits;
            var hp = (int[])rats["hp"];
            int alive = 0;
            foreach (int h in hp) if (h > 0) alive++;
            return Sum(traits, Counts(traits.Length, (int[])rats["tr"], hp), alive, fresh);
        }


        internal static int[] Counts(int kinds, int[] tr, int[] hp)
        {
            var n = new int[kinds];
            for (int i = 0; tr != null && i + 1 < tr.Length; i += 2) if (tr[i] < hp.Length && hp[tr[i]] > 0 && tr[i + 1] < kinds) n[tr[i + 1]]++;
            return n;
        }




        internal static int[] Sum(TraitDef[] traits, int[] counts, int alive, bool fresh)
        {
            int damage = 0, turns = 0, cells = 0;
            var chances = new List<int>();
            for (int i = 0; i < traits.Length; i++)
            {
                if (counts[i] == 0) continue;
                Row r = traits[i].AskPack(new Row { { "count", counts[i] }, { "alive", alive }, { "pct", counts[i] * 100 / alive }, { "fresh", fresh } });
                if (r == null) continue;
                damage += Whole(r, "damage", -999, 999);
                turns += Whole(r, "turns", -99, 99);
                cells += Whole(r, "cells", -99, 99);
                chances.Add(Whole(r, "bleed", 0, 100));
            }
            chances.Sort();
            int miss = 100;
            foreach (int c in chances) miss = miss * (100 - c) / 100;
            return new[] { damage, 100 - miss, turns, cells };
        }

        private static int Whole(Row r, string key, int lo, int hi)
        {
            object v;
            int? n = r.TryGetValue(key, out v) ? ModRegistry.Whole(v) : null;
            return n == null ? 0 : Math.Max(lo, Math.Min(hi, n.Value));
        }
    }
}
