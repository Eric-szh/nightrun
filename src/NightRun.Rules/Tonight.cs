using System;
using System.Collections.Generic;

namespace NightRun.Rules
{











    public static partial class Tonight
    {

        public const string FreshDump = "fresh_dump";


        public static TonightDef[] All { get { return ModRegistry.Cached(RegKinds.Tonights); } }


        public static readonly string[] BarterGoods =
        {
            "hemostatic_bandage_item", "topical_bandage_item", "water_filter", "smelling_salt", "scratcher",
            "screwdriver", "wire_cutter", "rubbing_alcohol", "packet_red_cigarette", "salve",
        };


        public static TonightDef Of(TonightKind k)
        {
            foreach (TonightDef d in All) if (d.Kind == k) return d;
            return null;
        }


        public static string SiteOf(TonightKind k)
        {
            foreach (SiteDef s in Sites.All) if (Array.IndexOf(s.Tonights, k) >= 0) return s.Id;
            return null;
        }

        public static bool At(TonightKind k, string siteId) { TonightDef d = Of(k); return d != null && d.At(siteId); }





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






        public static bool IsTier0(string siteId) { SiteDef s = Sites.ById(siteId); return s != null && s.Tier == 0; }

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


            Predicate<int> easy = i => IsTier0(all[i]) && Array.Exists(Sites.Own, s => s.Id == all[i]);
            if (!keep.Exists(easy))
            {
                var tier0 = pool.FindAll(easy);
                if (tier0.Count > 0) keep[rng.Next(keep.Count)] = tier0[rng.Next(tier0.Count)];
            }

            Predicate<int> sure = i => { SiteDef s = Sites.ById(all[i]); return s != null && s.Board.DayOne == true; };
            for (int i = 0; day == 1 && i < all.Count; i++)
            {
                if (!sure(i) || keep.Contains(i)) continue;
                keep.Sort();
                int swap = keep.FindLastIndex(k => !sure(k) && !IsTier0(all[k]));
                if (swap < 0) swap = keep.FindLastIndex(k => !sure(k));
                if (swap < 0) break;
                keep[swap] = i;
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
            var news = new List<KeyValuePair<TonightDef, string>>();
            foreach (TonightDef d in All)
            {
                if (d.News == null || !d.At(siteId) || activeEvents == null) continue;
                foreach (string id in d.News)
                    if (activeEvents.Contains(id)) { news.Add(new KeyValuePair<TonightDef, string>(d, id)); break; }
            }
            if (news.Count > 0)
            {
                KeyValuePair<TonightDef, string> pick = news[rng.Next(news.Count)];
                newsId = pick.Value;
                return pick.Key.Kind;
            }
            if (rng.Percent(c.TonightNonePct)) return TonightKind.None;
            var generic = new List<TonightDef>();
            foreach (TonightDef d in All) if (d.News == null && d.At(siteId)) generic.Add(d);
            return generic.Count == 0 ? TonightKind.None : generic[rng.Next(generic.Count)].Kind;
        }







        public static List<RouteNode> Order(Route r)
        {
            var list = new List<RouteNode>();
            foreach (RouteNode n in r.Nodes) if (n.Layout != null && RoomKinds.Fights(n.Kind) && !n.Layout.Dummies && !n.Boss && Sites.ZoneOf(r.SiteId, n).Crowd == true) list.Add(n);
            list.Sort((a, b) =>
            {
                if (a.Vault != b.Vault) return a.Vault ? -1 : 1;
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



        internal const string Armable = Melee + "sw";
        public const string Melee = "tkcy", Pistols = "gGq" + Merc.GunChars, Thieves = "tkgG";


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
            if (!Sites.FromHoles(r.SiteId) || site == null) return order;
            foreach (RouteMapDef m in site.Maps)
                if (m.Id == r.MapId && m.AlertOrder != null && m.AlertOrder.Length > 0)
                {
                    var ratOrder = new List<RouteNode>();
                    foreach (int i in m.AlertOrder) if (i >= 0 && i < r.Nodes.Count) ratOrder.Add(r.Nodes[i]);
                    return ratOrder;
                }
            return order;
        }


        internal static void MorePeople(Route r, List<RouteNode> order, int count)
        {
            bool rats = Sites.FromHoles(r.SiteId);
            Spread(order, count, (n, g) => true, n => { if (rats) { n.Extra++; n.TonightRats++; } else n.TonightExtra++; });
        }





        internal static int LayoutHeads(RouteNode n, bool rats) { return MapFoes.Heads(n.Layout) + (rats ? n.Layout.Reinforcements + n.Extra : 0); }


        public static void Apply(Route r, TonightKind k, SiteDef site, RulesConfig c)
        {
            if (r == null) return;
            r.Tonight = k;
            if (k == TonightKind.None) return;
            TonightDef d = Of(k);
            if (d == null) return;
            List<RouteNode> order = Order(r);
            bool rats = Sites.FromHoles(r.SiteId);

            RouteNode front = d.DoorGuards.Never ? null : PackedRoom(r);
            if (front != null) front.TonightExtra += d.DoorGuards.Of(c);
            MorePeople(r, RatOrder(r, site, order), d.More.Of(c));

            Func<RouteNode, int> there = n => d.Thieves ? Count(n.Layout, Thieves) : LayoutHeads(n, rats);
            Spread(order, d.Fewer.Of(c), (n, g) => there(n) > g, n => { n.TonightFewer++; if (d.ComeBack) n.TonightReturners++; });
            Spread(order, d.ToGun.Of(c), (n, g) => Count(n.Layout, Challenge.ArmedIn(r.SiteId, n)) > g, n => n.TonightToGun++);
            Spread(order, d.ToPipe.Of(c), (n, g) => Count(n.Layout, Pistols) > g, n => n.TonightToPipe++);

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


        public static void Setup(Route r, RouteNode n, RoomSetup s)
        {
            if (r == null || n == null || s == null) return;
            s.MoreFoes = n.MoreFoes;
            s.TonightExtra = n.TonightExtra;
            s.TonightExtraGoods = n.TonightExtraGoods;
            s.TonightFewer = n.TonightFewer;
            s.TonightToGun = n.TonightToGun;
            s.TonightToPipe = n.TonightToPipe;
            s.Returners = n.TonightReturners;
            TonightDef d = Of(r.Tonight);
            if (d == null) return;
            s.Dark = d.Dark;
            s.Wary = d.Wary;
            s.Barter = d.Barter;
            if (n.Boss) return;
            s.TonightHigh = d.High && d.At(r.SiteId);
            d.Lend(s.States, StateOn.Room);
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
