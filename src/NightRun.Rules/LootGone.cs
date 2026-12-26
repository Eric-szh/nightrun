using System;
using System.Collections.Generic;

namespace NightRun.Rules
{





    public static class LootGone
    {

        private static volatile HashSet<string> _now = new HashSet<string>();


        internal static HashSet<string> Now { get { return _now; } }

        public static bool Has(string id) { return id != null && _now.Contains(id); }


        private static readonly string[] Dropped = { "canister_mbs" };


        public static bool Set(IEnumerable<string> gone)
        {
            var now = new HashSet<string>(gone);
            foreach (KeyValuePair<string, string[]> g in SiteLoot.Groups)
                if (Array.TrueForAll(g.Value, now.Contains)) now.Add(g.Key);
            if (now.SetEquals(_now)) return false;
            _now = now;
            SiteLoot.ForgetClassTables();
            Challenge.ForgetTables();
            return true;
        }


        public static string[] Keep(string[] ids)
        {
            return ids == null || _now.Count == 0 ? ids : Array.FindAll(ids, id => !_now.Contains(id));
        }




        public static List<string> EmptyTiers()
        {
            var l = new List<string>();
            foreach (Dictionary<string, SiteLootTable> all in new[] { SiteLoot.Tables, SiteLoot.ThemedTables })
                foreach (SiteLootTable t in all.Values)
                    for (int k = 0; k < 4; k++)
                        if (t.Wiped((LootTier)k)) l.Add(t.Id + " " + (LootTier)k);
            return l;
        }


        public static List<string> Names()
        {
            var all = new HashSet<string>();
            Action<string> add = id =>
            {
                if (id == null) return;
                string[] g;
                if (SiteLoot.Groups.TryGetValue(id, out g)) all.UnionWith(g); else all.Add(id);
            };
            foreach (SiteLootTable t in SiteLoot.Tables.Values) foreach (string id in t.AllIds()) add(id);
            foreach (SiteLootTable t in SiteLoot.ThemedTables.Values) foreach (string id in t.AllIds()) add(id);
            foreach (Challenge.Supply s in Challenge.Supplies) add(s.Id);
            foreach (Challenge.Oddity o in Challenge.Oddities) add(o.Id);
            foreach (SiteDef s in Sites.All)
            {
                foreach (string id in s.Boss.GunMods) add(id);
                foreach (BossDrop d in s.Boss.Extras) foreach (string id in d.Ids()) add(id);
            }
            foreach (string id in Abilities.VanillaPrizeNames()) add(id);
            foreach (string id in RestSupplies.Bandages) add(id);
            foreach (string id in Tonight.TrashMaterials) add(id);
            foreach (string id in Tonight.ReliefGoods) add(id);
            foreach (string id in SiteLoot.CartonAmmoPool) add(id);
            foreach (string id in Tonight.BarterGoods) add(id);
            foreach (string id in Abilities.JunkIds) add(id);
            foreach (string id in Dropped) add(id);
            add(SiteLoot.JunkId);
            add(TurretLoot.Shelf);
            add(Festival.GiftId);
            return new List<string>(all);
        }
    }
}
