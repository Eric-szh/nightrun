using System.Collections.Generic;

namespace NightRun.Rules
{



    public struct StationOption
    {
        public RoomKind Kind;
        public int Danger;
        public string Group;

        public StationOption(RoomKind kind, int danger, string group) { Kind = kind; Danger = danger; Group = group; }
    }





    public sealed class StationDef
    {
        public int Col;
        public float Row;
        public bool Core;
        public bool Side;




        public bool Boss;

        public string Theme;
        public StationOption[] Options;
    }





    public enum LinkPath { Auto, HV, VH, HVH, VHV }






    public struct LinkDef
    {
        public int A, B;
        public EdgeKind Kind;
        public LinkPath Path;

        public float Mid;

        public LinkDef(int a, int b, EdgeKind kind = EdgeKind.Normal) { A = a; B = b; Kind = kind; Path = LinkPath.Auto; Mid = 0f; }
        public LinkDef(int a, int b, EdgeKind kind, LinkPath path, float mid = 0f) { A = a; B = b; Kind = kind; Path = path; Mid = mid; }
    }


    public struct NetPoint
    {
        public int Col, Row;
        public NetPoint(int col, int row) { Col = col; Row = row; }
    }





    public struct ExitDef
    {
        public int Col, Row;
        public string Goods;
        public ExitDef(int col, int row, string goods) { Col = col; Row = row; Goods = goods; }
    }





    public sealed class RouteMapDef
    {
        public string Id;
        public string Name;
        public StationDef[] Stations;
        public LinkDef[] Links;

        public int[] AlertOrder;




        public bool Net;
        public NetPoint[] Entries;
        public ExitDef[] Exits;
    }


    public sealed class LayoutGroup
    {
        public string Key;
        public string Name;
        public string Slug;
        public RoomKind Kind;
        public int Danger;
        public bool Core;

        public bool Boss;
        public RoomLayout[] Layouts;
    }


    public sealed class SiteDef
    {
        public string Id;

        public string Name { get { return Sites.NameOf(Id); } }




        public RouteMapDef[] Maps;
        public LayoutGroup[] Groups;

        public LayoutGroup Group(string key)
        {
            foreach (LayoutGroup g in Groups) if (g.Key == key) return g;
            throw new System.ArgumentException("地点 " + Id + " 没有布局组 " + key);
        }
    }






    public static class Sites
    {
#if NIGHTRUN_HOST
        // Director.ConfigureHive owns this binding for the lifetime of the host.
        internal static SiteDef ActiveHive;
#endif
        public const string HiveId = "local.rat_director.hive09";
        public const string RatId = "nightrun.rat_storage";
        public const string ScavId = "nightrun.scav_camp";
        public const string DenId = "nightrun.thieves_den";

        public const string CartelId = "nightrun.cartel_stash";

        public const string UpperId = "nightrun.upper_storage";


        public static string NameOf(string id)
        {
            switch (id)
            {
                case HiveId: return "改造体据点";
                case RatId: return Loc.T("nightrun.site.rat_storage_name");
                case ScavId: return Loc.T("nightrun.site.scav_camp_name");
                case DenId: return Loc.T("nightrun.site.thieves_den_name");
                case CartelId: return Loc.T("nightrun.site.cartel_stash_name");
                case UpperId: return Loc.T("nightrun.site.upper_storage_name");
                default: return id;
            }
        }

        private static StationDef S(int col, float row, RoomKind kind, int danger, string group, bool core = false, bool side = false)
        {
            return new StationDef { Col = col, Row = row, Core = core, Side = side, Options = new[] { new StationOption(kind, danger, group) } };
        }


        internal static StationDef BossStation(int col, float row, int danger, string group)
        {
            return new StationDef { Col = col, Row = row, Side = true, Boss = true, Options = new[] { new StationOption(RoomKind.Clear, danger, group) } };
        }


        public static string BossLabel { get { return Loc.T("nightrun.route.boss"); } }


        public const int BossExtraDanger = 1;

        private static LinkDef L(int a, int b, EdgeKind kind = EdgeKind.Normal) { return new LinkDef(a, b, kind); }


        private static int En(int i) { return RouteNet.EntryRef(i); }
        private static int Ex(int j) { return RouteNet.ExitRef(j); }
        private static LinkDef LP(int a, int b, LinkPath path, EdgeKind kind = EdgeKind.Normal, float mid = 0f) { return new LinkDef(a, b, kind, path, mid); }
        private static NetPoint P(int col, int row) { return new NetPoint(col, row); }
        private static ExitDef X(int col, int row, string goods) { return new ExitDef(col, row, goods); }




        public static readonly SiteDef Rat = new SiteDef
        {
            Id = RatId,
            Maps = RatNet(),
            Groups = new[]
            {
                new LayoutGroup { Key = "clear1", Name = "清场（第一层）", Slug = "rat-clear1", Kind = RoomKind.Clear, Danger = 1, Layouts = RatStorage.ClearEasy },
                new LayoutGroup { Key = "clear2", Name = "清场（第二层）", Slug = "rat-clear2", Kind = RoomKind.Clear, Danger = 2, Layouts = RatStorage.ClearMid },
                new LayoutGroup { Key = "fetch", Name = "取货（第二层）", Slug = "rat-fetch", Kind = RoomKind.Fetch, Danger = 2, Layouts = RatStorage.FetchMid },
                new LayoutGroup { Key = "core", Name = "核心·取货", Slug = "rat-core", Kind = RoomKind.Fetch, Danger = 3, Core = true, Layouts = RatStorage.FetchCore },
                new LayoutGroup { Key = "rat_boss", Name = "难关·废弃的养鼠间", Slug = "rat-boss", Kind = RoomKind.Clear, Danger = 3 + BossExtraDanger, Boss = true, Layouts = RatStorage.Boss },
            },
        };




        public static readonly SiteDef Scav = new SiteDef
        {
            Id = ScavId,
            Maps = ScavNet(),
            Groups = new[]
            {
                new LayoutGroup { Key = "sneak", Name = "潜行", Slug = "scav-sneak", Kind = RoomKind.Sneak, Danger = 2, Layouts = ScavCamp.Sneak },
                new LayoutGroup { Key = "trade", Name = "交易", Slug = "scav-trade", Kind = RoomKind.Trade, Danger = 1, Layouts = ScavCamp.Trade },
                new LayoutGroup { Key = "core", Name = "核心·盗窃", Slug = "scav-core", Kind = RoomKind.Fetch, Danger = 2, Core = true, Layouts = ScavCamp.FetchCore },
                new LayoutGroup { Key = "scav_boss", Name = "难关·对同伴下手的人", Slug = "scav-boss", Kind = RoomKind.Clear, Danger = 2 + BossExtraDanger, Boss = true, Layouts = ScavCamp.Boss },
            },
        };









        public static readonly SiteDef Den = new SiteDef
        {
            Id = DenId,
            Maps = DenNet(),
            Groups = new[]
            {
                new LayoutGroup { Key = "clear", Name = "清场", Slug = "den-clear", Kind = RoomKind.Clear, Danger = 2, Layouts = ThievesDen.Clear },
                new LayoutGroup { Key = "entry", Name = "入口清场", Slug = "den-entry", Kind = RoomKind.Clear, Danger = 2, Layouts = ThievesDen.Entry },
                new LayoutGroup { Key = "fetch", Name = "取货", Slug = "den-fetch", Kind = RoomKind.Fetch, Danger = 2, Layouts = ThievesDen.Fetch },
                new LayoutGroup { Key = "core", Name = "核心·取货", Slug = "den-core", Kind = RoomKind.Fetch, Danger = 3, Core = true, Layouts = ThievesDen.Core },
                new LayoutGroup { Key = "den_boss", Name = "难关·转移赃物", Slug = "den-boss", Kind = RoomKind.Clear, Danger = 3 + BossExtraDanger, Boss = true, Layouts = ThievesDen.Boss },
            },
        };

















        private static RouteMapDef[] RatNet()
        {
            return new[]
            {















                new RouteMapDef
                {
                    Id = "n1", Name = "货架环", Net = true,
                    Stations = new[]
                    {
                        S(1, 1f, RoomKind.Clear, 1, "clear1"),
                        S(3, 1f, RoomKind.Clear, 1, "clear1"),
                        S(5, 2f, RoomKind.Clear, 1, "clear1"),
                        S(3, 3f, RoomKind.Fetch, 3, "core", core: true),
                        S(1, 3f, RoomKind.Clear, 2, "clear2"),
                        S(5, 4f, RoomKind.Fetch, 2, "fetch"),
                        S(2, 5f, RoomKind.Clear, 1, "clear1"),
                        S(4, 5f, RoomKind.Clear, 1, "clear1"),
                        S(1, 5f, RoomKind.Rest, 0, null),
                        S(6, 4f, RoomKind.Fetch, 2, "fetch", side: true),
                        BossStation(0, 3f, 3 + BossExtraDanger, "rat_boss"),
                    },
                    Entries = new[] { P(0, 1), P(6, 2), P(2, 6) },
                    Exits = new[] { X(3, 0, SiteLoot.ClassMaterial), X(4, 6, SiteLoot.ClassHousehold) },
                    Links = new[]
                    {
                        L(En(0), 0), L(0, 1), L(Ex(0), 1), LP(1, 2, LinkPath.HV), L(En(1), 2),
                        L(0, 4), L(2, 5), L(4, 3), LP(5, 3, LinkPath.HV),
                        LP(2, 3, LinkPath.HVH, EdgeKind.Rubble, 4f), L(3, 1, EdgeKind.Known),
                        L(4, 8), L(8, 6), L(En(2), 6), L(6, 7), L(Ex(1), 7), LP(5, 7, LinkPath.VH),
                        L(5, 9), L(4, 10),
                    },
                    AlertOrder = new[] { 3, 5, 4, 9, 0, 2, 6, 1, 7 },
                },















                new RouteMapDef
                {
                    Id = "n2", Name = "长廊", Net = true,
                    Stations = new[]
                    {
                        S(1, 1f, RoomKind.Clear, 1, "clear1"),
                        S(5, 1f, RoomKind.Clear, 1, "clear1"),
                        S(1, 4f, RoomKind.Clear, 1, "clear1"),
                        S(2, 5f, RoomKind.Clear, 1, "clear1"),
                        S(5, 3f, RoomKind.Clear, 1, "clear1"),
                        S(3, 3f, RoomKind.Fetch, 3, "core", core: true),
                        S(1, 2f, RoomKind.Rest, 0, null),
                        S(4, 4f, RoomKind.Fetch, 2, "fetch"),
                        S(1, 0f, RoomKind.Fetch, 2, "fetch", side: true),
                        BossStation(0, 2f, 3 + BossExtraDanger, "rat_boss"),
                    },
                    Entries = new[] { P(0, 1), P(0, 4), P(6, 3) },
                    Exits = new[] { X(5, 0, SiteLoot.ClassHousehold), X(2, 6, SiteLoot.ClassMaterial) },
                    Links = new[]
                    {
                        L(En(0), 0), L(0, 8), L(0, 1), L(Ex(0), 1), L(En(1), 2), LP(2, 3, LinkPath.VH), L(Ex(1), 3),
                        L(En(2), 4), L(4, 1), L(0, 6), L(6, 2), LP(6, 5, LinkPath.HV),
                        L(4, 5, EdgeKind.Rubble), LP(5, 3, LinkPath.HV, EdgeKind.Known),
                        LP(5, 7, LinkPath.VH), LP(7, 3, LinkPath.VH), L(6, 9),
                    },
                    AlertOrder = new[] { 5, 7, 4, 8, 0, 1, 2, 3 },
                },
            };
        }


        private static RouteMapDef[] ScavNet()
        {
            return new[]
            {















                new RouteMapDef
                {
                    Id = "n1", Name = "哨口", Net = true,
                    Stations = new[]
                    {
                        S(2, 1f, RoomKind.Sneak, 1, "sneak"),
                        S(4, 1f, RoomKind.Trade, 1, "trade"),
                        S(1, 3f, RoomKind.Sneak, 1, "sneak"),
                        S(1, 5f, RoomKind.Trade, 1, "trade"),
                        S(5, 3f, RoomKind.Sneak, 1, "sneak"),
                        S(3, 3f, RoomKind.Fetch, 2, "core", core: true),
                        S(3, 2f, RoomKind.Trade, 1, "trade"),
                        S(5, 4f, RoomKind.Trade, 1, "trade"),
                        S(4, 3f, RoomKind.Rest, 0, null),
                        BossStation(5, 5f, 2 + BossExtraDanger, "scav_boss"),
                    },
                    Entries = new[] { P(2, 0), P(0, 3), P(6, 3) },
                    Exits = new[] { X(4, 0, SiteLoot.ClassMedical), X(0, 5, SiteLoot.ClassHousehold) },
                    Links = new[]
                    {
                        L(En(0), 0), L(0, 1), L(Ex(0), 1), L(En(1), 2), L(2, 3), L(Ex(1), 3),
                        L(En(2), 4), LP(4, 1, LinkPath.VH), LP(0, 6, LinkPath.VH), L(6, 5),
                        L(2, 5, EdgeKind.Rubble), LP(5, 3, LinkPath.VH, EdgeKind.Known),
                        L(4, 8), L(8, 5), L(4, 7), L(7, 9),
                    },
                },














                new RouteMapDef
                {
                    Id = "n2", Name = "后坡", Net = true,
                    Stations = new[]
                    {
                        S(1, 2f, RoomKind.Sneak, 1, "sneak"),
                        S(2, 1f, RoomKind.Trade, 1, "trade"),
                        S(3, 4f, RoomKind.Sneak, 1, "sneak"),
                        S(4, 4f, RoomKind.Trade, 1, "trade"),
                        S(5, 1f, RoomKind.Sneak, 1, "sneak"),
                        S(4, 2f, RoomKind.Fetch, 2, "core", core: true),
                        S(3, 2f, RoomKind.Rest, 0, null),
                        S(5, 3f, RoomKind.Trade, 1, "trade"),
                        S(2, 3f, RoomKind.Trade, 1, "trade"),
                        S(6, 3f, RoomKind.Trade, 1, "trade", side: true),
                        BossStation(1, 3f, 2 + BossExtraDanger, "scav_boss"),
                    },
                    Entries = new[] { P(0, 2), P(3, 5), P(5, 0) },
                    Exits = new[] { X(2, 0, SiteLoot.ClassHousehold), X(4, 5, SiteLoot.ClassMedical) },
                    Links = new[]
                    {
                        L(En(0), 0), LP(0, 1, LinkPath.VH), L(Ex(0), 1), L(En(1), 2), L(2, 3), L(Ex(1), 3),
                        L(En(2), 4), L(4, 1), L(0, 6), L(6, 5),
                        LP(4, 5, LinkPath.VH, EdgeKind.Rubble), L(5, 3, EdgeKind.Known),
                        LP(7, 3, LinkPath.VH), L(7, 9), LP(2, 8, LinkPath.HV), LP(8, 6, LinkPath.HV), L(8, 10),
                    },
                },
            };
        }





        private static RouteMapDef[] DenNet()
        {
            return new[]
            {
















                new RouteMapDef
                {
                    Id = "n1", Name = "前后门", Net = true,
                    Stations = new[]
                    {
                        S(1, 2f, RoomKind.Clear, 1, "entry"),
                        S(1, 4f, RoomKind.Clear, 1, "entry"),
                        S(4, 1f, RoomKind.Clear, 1, "entry"),
                        S(6, 1f, RoomKind.Clear, 1, "entry"),
                        S(2, 5f, RoomKind.Clear, 1, "entry"),
                        S(3, 3f, RoomKind.Fetch, 3, "core", core: true),
                        S(3, 2f, RoomKind.Rest, 0, null),
                        S(5, 3f, RoomKind.Fetch, 2, "fetch"),
                        S(4, 4f, RoomKind.Clear, 2, "clear"),
                        S(1, 1f, RoomKind.Fetch, 2, "fetch", side: true),
                        BossStation(4, 5f, 3 + BossExtraDanger, "den_boss"),
                    },
                    Entries = new[] { P(0, 2), P(4, 0), P(2, 6) },
                    Exits = new[] { X(0, 4, SiteLoot.ClassAmmo), X(7, 1, SiteLoot.ClassMedical) },
                    Links = new[]
                    {
                        L(En(0), 0), L(0, 1), L(Ex(0), 1), L(En(1), 2), L(2, 3), L(Ex(1), 3),
                        L(En(2), 4), LP(4, 1, LinkPath.HV), L(0, 6), L(6, 5), LP(2, 6, LinkPath.HV),
                        L(5, 7), LP(7, 3, LinkPath.HV), LP(6, 7, LinkPath.HV),
                        LP(4, 5, LinkPath.HV, EdgeKind.Rubble), LP(5, 1, LinkPath.HVH, EdgeKind.Known, 2f),
                        LP(8, 7, LinkPath.HV), L(8, 10), L(0, 9),
                    },
                },
















                new RouteMapDef
                {
                    Id = "n2", Name = "货仓", Net = true,
                    Stations = new[]
                    {
                        S(1, 3f, RoomKind.Clear, 1, "entry"),
                        S(3, 5f, RoomKind.Clear, 1, "entry"),
                        S(1, 1f, RoomKind.Clear, 1, "entry"),
                        S(2, 1f, RoomKind.Clear, 1, "entry"),
                        S(5, 5f, RoomKind.Clear, 1, "entry"),
                        S(3, 3f, RoomKind.Fetch, 3, "core", core: true),
                        S(3, 1f, RoomKind.Rest, 0, null),
                        S(5, 3f, RoomKind.Fetch, 2, "fetch"),
                        S(5, 1f, RoomKind.Fetch, 2, "fetch"),
                        BossStation(6, 3f, 3 + BossExtraDanger, "den_boss"),
                    },
                    Entries = new[] { P(0, 3), P(0, 1), P(6, 5) },
                    Exits = new[] { X(3, 6, SiteLoot.ClassAccessCard), X(2, 0, SiteLoot.ClassAmmo) },
                    Links = new[]
                    {
                        L(En(0), 0), LP(0, 1, LinkPath.VH), L(Ex(0), 1), L(En(1), 2), L(2, 3), L(Ex(1), 3),
                        L(En(2), 4), L(4, 1), L(2, 0),
                        L(0, 5, EdgeKind.Rubble), L(5, 1, EdgeKind.Known),
                        L(3, 6), L(6, 5), L(6, 8), L(8, 7), L(5, 7), L(7, 4), L(7, 9),
                    },
                },
            };
        }


        public static readonly SiteDef CartelSite = CartelStash.Site();


        public static readonly SiteDef UpperSite = UpperStorage.Site();

        public static readonly SiteDef[] All = { Rat, Scav, Den, CartelSite, UpperSite };


        public static SiteDef ById(string id)
        {
#if NIGHTRUN_HOST
            if (id == HiveId) return ActiveHive;
#endif
            foreach (SiteDef s in All) if (s.Id == id) return s;
            return null;
        }


        public static Route Generate(string siteId, Rng rng, int alert, RulesConfig c = null)
        {
            SiteDef site = ById(siteId);
            if (site == null) throw new System.ArgumentException("没有这个地点: " + siteId);
            return GenerateNet(site, rng, alert, c);
        }

        public static Route Generate(SiteDef site, Rng rng, int alert, RulesConfig c = null) { return GenerateNet(site, rng, alert, c); }


        public static RouteMapDef MapOf(Route r)
        {
            SiteDef site = r != null && r.SiteId != null ? ById(r.SiteId) : null;
            if (site == null || site.Maps == null) return null;
            foreach (RouteMapDef m in site.Maps) if (m.Id == r.MapId) return m;
            return null;
        }


        public static Route Build(SiteDef site, RouteMapDef m, Rng rng, int alert, RulesConfig c = null)
        {

            ulong tripSeed = rng.State;
            var r = new Route
            {
                SiteId = site.Id, MapId = m.Id, MapName = m.Name,
                ShortcutKey = site.Id + "." + m.Id + ".cleared",
                Seed = tripSeed
            };

            Rng bossRng = new Rng(tripSeed ^ 0xB0551B0551UL);
            foreach (StationDef st in m.Stations)
            {
                Rng pick = st.Boss ? bossRng : rng;
                StationOption o = st.Options.Length > 1 ? st.Options[pick.Next(st.Options.Length)] : st.Options[0];
                RoomLayout layout = null;
                if (o.Group != null)
                {
                    RoomLayout[] options = site.Group(o.Group).Layouts;
                    layout = options[pick.Next(options.Length)];
                }
                RouteNode n = r.Add(st.Col, st.Row, o.Kind, o.Danger, layout);
                n.Core = st.Core;
                n.Side = st.Side;
                n.Boss = st.Boss;
                n.Theme = st.Theme;

                if (st.Boss && Ledger.IsLedger(layout)) Ledger.Roll(layout.Map, pick, c ?? Placements.Default, out n.ShutterPhases, out n.LedgerSpawns);
            }

            foreach (LinkDef l in m.Links)
            {
                int a = l.A, b = l.B;
                if (b < 0) { int t = a; a = b; b = t; }
                r.LinkRef(a, b, l.Kind);
            }
            if (m.AlertOrder != null && m.AlertOrder.Length > 0)
                for (int i = 0; i < alert; i++) r.Nodes[m.AlertOrder[i % m.AlertOrder.Length]].Extra++;
            if (m.Net) SetUpNet(r, m, tripSeed);
            UpperSecurity.Place(r);
            Placements.Assign(r, site.Id, tripSeed, c);
            Cartel.AssignPhases(r, c);
            return r;
        }






        public static Route GenerateNet(SiteDef site, Rng rng, int alert, RulesConfig c = null)
        {
            if (site.Maps == null || site.Maps.Length == 0) throw new System.ArgumentException("地点 " + site.Id + " 没有路网图");
            RouteMapDef m = site.Id == HiveId ? NightRunRatDirector.HiveDistrict.Pick(site, rng)
                : site.Maps[rng.Next(site.Maps.Length)];
            return BuildNet(site, m, rng, alert, c);
        }





        public static Route BuildNet(SiteDef site, RouteMapDef m, Rng rng, int alert, RulesConfig c = null)
        {
            if (!m.Net) throw new System.ArgumentException("图 " + m.Id + " 不是路网图");
            return Build(site, m, rng, alert, c);
        }


        private static void SetUpNet(Route r, RouteMapDef m, ulong tripSeed)
        {
            r.Net = true;
            foreach (NetPoint p in m.Entries) r.Entries.Add(new NetPoint(p.Col, p.Row));
            for (int j = 0; j < m.Exits.Length; j++)
            {
                int room = -1;
                foreach (LinkDef l in m.Links)
                {
                    if (l.A == RouteNet.ExitRef(j)) room = l.B;
                    else if (l.B == RouteNet.ExitRef(j)) room = l.A;
                }
                r.Exits.Add(new RouteExit { Index = j, Col = m.Exits[j].Col, Row = m.Exits[j].Row, Room = room, Goods = m.Exits[j].Goods });
            }

            r.SetEntry(new Rng(tripSeed ^ 0xE47A11CE5UL).Next(m.Entries.Length));
        }
    }
}
