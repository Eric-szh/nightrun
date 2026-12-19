using System;
using System.Collections.Generic;

namespace NightRun.Rules
{

    public enum TonightKind
    {
        None,

        Crowded, Sparse, Armed,

        Blackout, LowerBlackout, MobJustice, NewGuns, GunBuyers, Pickpockets, Barter, Relief, FreshTrash,

        Packed, Testing
    }












    public static class Tonight
    {

        public sealed class Def
        {
            public TonightKind Kind;
            public string Key;
            public string[] Sites;
            public string[] News;
        }


        public const string FreshDump = "fresh_dump";






        public static readonly string[] LowerLevelSites = { Sites.ScavId, Sites.DenId };

        public static readonly Def[] All =
        {
            new Def { Kind = TonightKind.Crowded, Key = "crowded" },
            new Def { Kind = TonightKind.Sparse, Key = "sparse" },
            new Def { Kind = TonightKind.Armed, Key = "armed", Sites = new[] { Sites.DenId, Sites.CartelId } },
            new Def { Kind = TonightKind.Blackout, Key = "blackout", News = new[] { "stationWideBlackout" } },
            new Def { Kind = TonightKind.LowerBlackout, Key = "lower_blackout", Sites = LowerLevelSites, News = new[] { "powerShortage" } },
            new Def { Kind = TonightKind.MobJustice, Key = "mob_justice", Sites = new[] { Sites.DenId }, News = new[] { "lower_level_mob_justice" } },
            new Def { Kind = TonightKind.NewGuns, Key = "new_guns", Sites = new[] { Sites.DenId }, News = new[] { "bm_illegal_weapon_shipment" } },
            new Def { Kind = TonightKind.GunBuyers, Key = "gun_buyers", Sites = new[] { Sites.DenId }, News = new[] { "rev_mobilization_secret" } },
            new Def { Kind = TonightKind.Pickpockets, Key = "pickpockets", Sites = new[] { Sites.DenId }, News = new[] { "cruiseShipDocked" } },
            new Def { Kind = TonightKind.Barter, Key = "barter", Sites = new[] { Sites.ScavId },
                News = new[] { "badNutrifruitHarvest", "seedShortage", "water_treatment_breakdown", "scheduled_treatment_maintenance" } },
            new Def { Kind = TonightKind.Relief, Key = "relief", Sites = new[] { Sites.ScavId }, News = new[] { "ul_household_relief", "storeroom_excavated" } },
            new Def { Kind = TonightKind.FreshTrash, Key = "fresh_trash", Sites = new[] { Sites.RatId }, News = new[] { FreshDump } },

            new Def { Kind = TonightKind.Packed, Key = "packed", Sites = new[] { Sites.CartelId }, News = new[] { "medicalSuppliesShortage" } },
            new Def { Kind = TonightKind.Testing, Key = "testing", Sites = new[] { Sites.CartelId }, News = new[] { "oxymoreWave" } },
        };


        public static readonly string[] BarterGoods =
        {
            "hemostatic_bandage_item", "topical_bandage_item", "water_filter", "smelling_salt", "scratcher",
            "screwdriver", "wire_cutter", "rubbing_alcohol", "packet_red_cigarette", "salve",
        };


        public static readonly string[] TrashMaterials = { "nuts_metal", "wire", "printer_plastic" };


        public static readonly string[] ReliefGoods = { "toilet_paper", "paper_towel", "shampoo" };

        public static Def Of(TonightKind k)
        {
            foreach (Def d in All) if (d.Kind == k) return d;
            return null;
        }

        public static TonightKind ByKey(string key)
        {
            if (string.IsNullOrEmpty(key) || key == "none") return TonightKind.None;
            foreach (Def d in All) if (d.Key == key) return d.Kind;
            return TonightKind.None;
        }

        public static string KeyOf(TonightKind k) { Def d = Of(k); return d != null ? d.Key : "none"; }

        public static bool At(Def d, string siteId)
        {
            if (d.Sites == null) return true;
            foreach (string s in d.Sites) if (s == siteId) return true;
            return false;
        }





        public static ulong Seed(string siteId, int day, int save = 0)
        {
            ulong h = 14695981039346656037UL;
            foreach (char ch in siteId ?? "") { h ^= ch; h *= 1099511628211UL; }
            h ^= (ulong)(uint)day * 0x9E3779B97F4A7C15UL;
            h *= 1099511628211UL;
            if (save != 0)
            {
                h ^= (ulong)(uint)save * 0x9E3779B97F4A7C15UL;
                h *= 1099511628211UL;
            }
            return h == 0 ? 1 : h;
        }






        public static bool IsTier0(string siteId) { return siteId == Sites.RatId || siteId == Sites.ScavId; }

        public static List<string> DrawSites(IList<string> openIds, int day, int count, int save = 0)
        {
            var all = new List<string>(openIds);
            if (all.Count <= count) return all;
            var rng = new Rng(Seed("nightrun.board", day, save));
            var pool = new List<int>();
            for (int i = 0; i < all.Count; i++) pool.Add(i);
            var keep = new List<int>();
            for (int k = 0; k < count; k++)
            {
                int j = rng.Next(pool.Count);
                keep.Add(pool[j]);
                pool.RemoveAt(j);
            }


            if (!keep.Exists(i => IsTier0(all[i])))
            {
                var tier0 = pool.FindAll(i => IsTier0(all[i]));
                if (tier0.Count > 0) keep[rng.Next(keep.Count)] = tier0[rng.Next(tier0.Count)];
            }

            int rat = all.IndexOf(Sites.RatId);
            if (day == 1 && rat >= 0 && !keep.Contains(rat))
            {
                keep.Sort();
                int swap = keep.FindLastIndex(i => !IsTier0(all[i]));
                keep[swap >= 0 ? swap : keep.Count - 1] = rat;
            }
            keep.Sort();
            var picked = new List<string>();
            foreach (int i in keep) picked.Add(all[i]);
            return picked;
        }





        public static TonightKind Pick(string siteId, int day, ICollection<string> activeEvents, RulesConfig c, out string newsId, int save = 0)
        {
            newsId = null;
            var rng = new Rng(Seed(siteId, day, save));
            var news = new List<KeyValuePair<Def, string>>();
            foreach (Def d in All)
            {
                if (d.News == null || !At(d, siteId) || activeEvents == null) continue;
                foreach (string id in d.News)
                    if (activeEvents.Contains(id)) { news.Add(new KeyValuePair<Def, string>(d, id)); break; }
            }
            if (news.Count > 0)
            {
                KeyValuePair<Def, string> pick = news[rng.Next(news.Count)];
                newsId = pick.Value;
                return pick.Key.Kind;
            }
            if (rng.Percent(c.TonightNonePct)) return TonightKind.None;
            var generic = new List<Def>();
            foreach (Def d in All) if (d.News == null && At(d, siteId)) generic.Add(d);
            return generic.Count == 0 ? TonightKind.None : generic[rng.Next(generic.Count)].Kind;
        }







        public static List<RouteNode> Order(Route r)
        {
            var list = new List<RouteNode>();
            foreach (RouteNode n in r.Nodes) if (n.Layout != null && n.Kind != RoomKind.Rest && !n.Layout.Dummies && !n.Boss) list.Add(n);
            list.Sort((a, b) =>
            {
                if (a.Core != b.Core) return a.Core ? -1 : 1;
                if (a.Layer != b.Layer) return a.Layer.CompareTo(b.Layer);
                if (a.Side != b.Side) return a.Side ? 1 : -1;
                return a.Id.CompareTo(b.Id);
            });
            return list;
        }


        public static int Count(RoomLayout l, string chars)
        {
            int n = 0;
            if (l == null || l.Map == null) return 0;
            foreach (string row in l.Map) foreach (char ch in row) if (chars.IndexOf(ch) >= 0) n++;
            return n;
        }


        public const string People = "rtkgGswcqy" + Merc.Chars, Melee = "tkcy", Pistols = "gGq" + Merc.GunChars, Thieves = "tkgG";


        internal static int Spread(List<RouteNode> order, int count, Func<RouteNode, int, bool> cap, Action<RouteNode> give)
        {
            var given = new Dictionary<RouteNode, int>();
            int done = 0;
            bool any = true;
            while (done < count && any)
            {
                any = false;
                foreach (RouteNode n in order)
                {
                    if (done >= count) break;
                    int g;
                    given.TryGetValue(n, out g);
                    if (!cap(n, g)) continue;
                    give(n);
                    given[n] = g + 1;
                    done++;
                    any = true;
                }
            }
            return done;
        }


        internal static List<RouteNode> RatOrder(Route r, SiteDef site, List<RouteNode> order)
        {
            if (r.SiteId != Sites.RatId || site == null) return order;
            foreach (RouteMapDef m in site.Maps)
                if (m.Id == r.MapId && m.AlertOrder != null && m.AlertOrder.Length > 0)
                {
                    var ratOrder = new List<RouteNode>();
                    foreach (int i in m.AlertOrder) if (i >= 0 && i < r.Nodes.Count) ratOrder.Add(r.Nodes[i]);
                    return ratOrder;
                }
            return order;
        }


        public static void Apply(Route r, TonightKind k, SiteDef site, RulesConfig c)
        {
            if (r == null) return;
            if (r.SiteId == Sites.HiveId) k = TonightKind.None;
            r.Tonight = k;
            if (k == TonightKind.None) return;
            List<RouteNode> order = Order(r);
            bool rats = r.SiteId == Sites.RatId;
            List<RouteNode> ratOrder = RatOrder(r, site, order);
            Func<RouteNode, int, bool> anyRoom = (n, g) => true;
            switch (k)
            {
                case TonightKind.Crowded:
                    if (rats) Spread(ratOrder, c.TonightCrowd, anyRoom, n => { n.Extra++; n.TonightRats++; });
                    else Spread(order, c.TonightCrowd, anyRoom, n => n.TonightExtra++);
                    break;
                case TonightKind.Sparse:

                    Spread(order, c.TonightCrowd, (n, g) => Count(n.Layout, People) + (rats ? n.Layout.Reinforcements + n.Extra : 0) > g, n => n.TonightFewer++);
                    break;
                case TonightKind.Armed:
                case TonightKind.NewGuns:
                    Spread(order, c.TonightArmed, (n, g) => Count(n.Layout, Melee) > g, n => n.TonightToGun++);
                    break;
                case TonightKind.GunBuyers:
                    Spread(order, c.TonightGunsSold, (n, g) => Count(n.Layout, Pistols) > g, n => n.TonightToPipe++);
                    break;
                case TonightKind.MobJustice:
                    Spread(order, c.TonightLynched, (n, g) => Count(n.Layout, Thieves) > g, n => n.TonightFewer++);
                    break;
                case TonightKind.Pickpockets:
                    Spread(order, c.TonightOut, (n, g) => Count(n.Layout, Thieves) > g, n => { n.TonightFewer++; n.TonightReturners++; });
                    break;
                case TonightKind.Barter:
                    Spread(order, c.TonightTraders, anyRoom, n => n.TonightExtra++);
                    break;
                case TonightKind.Relief:
                    Spread(order, c.TonightReliefPeople, anyRoom, n => n.TonightExtra++);
                    break;
                case TonightKind.FreshTrash:
                    Spread(ratOrder, c.TonightRats, anyRoom, n => { n.Extra++; n.TonightRats++; });
                    break;
                case TonightKind.Packed:
                {

                    RouteNode front = PackedRoom(r);
                    if (front != null) front.TonightExtra += c.TonightPackedGuards;
                    break;
                }

            }
        }


        public static RouteNode PackedRoom(Route r)
        {
            if (r == null || !r.Net || r.Entry < 0) return null;
            int er = RouteNet.EntryRef(r.Entry);
            foreach (RouteEdge e in r.Edges)
            {
                int other = e.A == er ? e.B : e.B == er ? e.A : -999;
                if (other < 0 || other >= r.Nodes.Count) continue;
                RouteNode n = r.Nodes[other];
                if (n.Layout != null && RoomGoods.HasContainers(n.Layout)) return n;
            }
            return null;
        }





        public static string ApplyBoxes(Route r, Rng rng, RulesConfig c = null)
        {
            if (r == null || r.Tonight == TonightKind.None) return null;
            List<RouteNode> order = Order(r);
            if (r.Tonight == TonightKind.Packed) return Pack(r, order, c ?? Placements.Default);
            string[] add = r.Tonight == TonightKind.FreshTrash ? TrashMaterials : r.Tonight == TonightKind.Relief ? ReliefGoods : null;
            if (add != null)
            {
                foreach (RouteNode n in order)
                {
                    if (n.Boxes == null || n.Boxes.Count == 0) continue;
                    int mi = BoxLoot.Marks(n.Layout).IndexOf(true);
                    if (mi < 0 || mi >= n.Boxes.Count) mi = 0;
                    string id = add[rng.Next(add.Length)];
                    n.Boxes[mi].Add(new BoxItem { Id = id, Tier = 0 });
                    return "#" + n.Id + " 第 " + mi + " 个箱子多一件 " + id;
                }
                return null;
            }
            if (r.Tonight == TonightKind.Sparse)
            {
                foreach (RouteNode n in order)
                {
                    if (n.Boxes == null) continue;
                    List<bool> marks = BoxLoot.Marks(n.Layout);
                    for (int i = 0; i < n.Boxes.Count && i < marks.Count; i++)
                    {
                        if (marks[i] || n.Boxes[i].Count == 0) continue;
                        int was = n.Boxes[i].Count;
                        n.Boxes[i].Clear();
                        return "#" + n.Id + " 第 " + i + " 个箱子清空（原有 " + was + " 件）";
                    }
                }
            }
            return null;
        }





        private static string Pack(Route r, List<RouteNode> order, RulesConfig c)
        {
            RouteNode front = PackedRoom(r);
            if (front == null || front.Boxes == null || front.Boxes.Count == 0) return null;
            int mi = BoxLoot.Marks(front.Layout).IndexOf(true);
            if (mi < 0 || mi >= front.Boxes.Count) mi = 0;
            List<BoxItem> dest = front.Boxes[mi];
            int moved = 0;
            foreach (RouteNode n in order)
            {
                if (n == front || n.Boxes == null) continue;
                foreach (List<BoxItem> box in n.Boxes)
                {
                    int real = 0;
                    foreach (BoxItem it in box) if (!it.Filler) real++;
                    int take = real * c.TonightPackedPct / 100;
                    for (int i = box.Count - 1; i >= 0 && take > 0 && moved < c.TonightPackedMax; i--)
                    {
                        if (box[i].Filler) continue;
                        int at = dest.FindIndex(x => x.Filler);
                        dest.Insert(at < 0 ? dest.Count : at, box[i]);
                        box.RemoveAt(i);
                        take--; moved++;
                    }
                }
            }
            return moved > 0 ? "货已装箱：搬了 " + moved + " 件到 #" + front.Id + " 第 " + mi + " 个箱子" : null;
        }


        public static void Setup(Route r, RouteNode n, RoomSetup s)
        {
            if (r == null || n == null || s == null) return;
            TonightKind k = r.Tonight;
            s.TonightExtra = n.TonightExtra;
            s.TonightExtraGoods = n.TonightExtraGoods;
            s.TonightFewer = n.TonightFewer;
            s.TonightToGun = n.TonightToGun;
            s.TonightToPipe = n.TonightToPipe;
            s.Returners = n.TonightReturners;
            s.Dark = k == TonightKind.Blackout || k == TonightKind.LowerBlackout;
            s.Wary = k == TonightKind.MobJustice;
            s.Barter = k == TonightKind.Barter;
            Challenge.Setup(r, n, s);
            Cartel.Setup(r, n, s);
        }


        public static void AfterRoom(RouteNode n, Battle b)
        {
            if (n == null || b == null) return;

            int goods = 0;
            foreach (Unit u in b.Units) if (u.CarriesGoods && !u.Down) goods++;
            n.TonightExtraGoods = goods;
            if (b.ReturnersArrived <= 0) return;
            n.TonightReturners = Math.Max(0, n.TonightReturners - b.ReturnersArrived);
            n.TonightExtra += b.ReturnersArrived;
        }
    }
}
