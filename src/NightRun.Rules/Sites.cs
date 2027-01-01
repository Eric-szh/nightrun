#pragma warning disable CS0618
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

        public string Zone;

        public string Name;

        public string CardText;

        public bool? Vault;

        public bool NeverBlocks;

        public bool Events;

        public PeopleAsk[] People;
        public StationOption[] Options;

        public string Special;


        internal List<string> GroupKeys()
        {
            var l = new List<string>();
            foreach (StationOption o in Options) if (o.Group != null) l.Add(o.Group);
            if (Special != null) l.Add(Special);
            return l;
        }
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

        public bool EntryExit;

        public MapGoal Goal;

        public int Specials;

        internal static bool IsGoal(MapGoal goal, bool core, bool boss) { return goal == MapGoal.Boss ? boss : core; }
    }


    public enum MapGoal { Core, Boss }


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






    public static class Sites
    {

        private const string Named = "通用代码不点名地点：要的数、字、机制问 Sites.ById(id) 的 SiteDef，没有就加一栏（.claude/rules/sites.md）";

        [System.Obsolete(Named)] public const string RatId = "nightrun.rat_storage";
        [System.Obsolete(Named)] public const string ScavId = "nightrun.scav_camp";
        [System.Obsolete(Named)] public const string DenId = "nightrun.thieves_den";

        [System.Obsolete(Named)] public const string CartelId = "nightrun.cartel_stash";

        [System.Obsolete(Named)] public const string UpperId = "nightrun.upper_storage";


        public static string NameOf(string id)
        {
            SiteDef s = ById(id);
            return s != null ? Loc.T(s.NameKey) : id;
        }


        public static string BossLabel { get { return Loc.T("nightrun.route.boss"); } }


        public const int BossExtraDanger = 1;


        [System.Obsolete(Named)] public static SiteDef Rat { get { return Find(RatId); } }

        [System.Obsolete(Named)] public static SiteDef Scav { get { return Find(ScavId); } }

        [System.Obsolete(Named)] public static SiteDef Den { get { return Find(DenId); } }

        [System.Obsolete(Named)] public static SiteDef Cartel { get { return Find(CartelId); } }

        [System.Obsolete(Named)] public static SiteDef UpperSite { get { return Find(UpperId); } }





        public static SiteDef[] Own { get { Ready(); return _own; } }
        private static SiteDef[] _own;


        private sealed class Roster
        {
            public SiteDef[] All;
            public readonly Dictionary<string, SiteDef> ById = new Dictionary<string, SiteDef>();

            public readonly Dictionary<string, int> Prices = new Dictionary<string, int>();
            public ThemeBook Themes;
        }

        private static volatile Roster _now;
        private static readonly object _gate = new object();

        private static Roster Now { get { return _now ?? Ready(); } }


        private static Roster Ready()
        {
            if (_now == null)
                GunRegistry.WithOwn(() =>
                {
                    lock (_gate)
                    {
                        if (_now != null) return;
                        SiteDef[] own = SiteApi.OwnSites().ToArray();
                        _own = own;
                        _now = Make(own);
                    }
                });
            return _now;
        }


        private static Roster Make(SiteDef[] all)
        {
            var r = new Roster { All = all };
            foreach (SiteDef s in all)
            {
                List<string> bad = s.Problems();
                if (bad.Count > 0) throw new System.ArgumentException("地点 " + (s.Id ?? "（没有 id）") + " 的定义没填齐：" + string.Join("、", bad.ToArray()));
                if (r.ById.ContainsKey(s.Id)) throw new System.ArgumentException("地点 id 重复：" + s.Id);
                r.ById[s.Id] = s;
                foreach (KeyValuePair<string, int> e in s.Loot.Prices) if (!r.Prices.ContainsKey(e.Key)) r.Prices[e.Key] = e.Value;
            }
            r.Themes = new ThemeBook(all);
            return r;
        }


        public static SiteDef[] All { get { return Now.All; } }


        internal static bool Replace(List<SiteDef> others)
        {
            var all = new List<SiteDef>(Own);
            all.AddRange(others);
            SiteDef[] now = Now.All;
            bool same = now.Length == all.Count;
            for (int i = 0; same && i < now.Length; i++) same = now[i] == all[i];
            if (!same) _now = Make(all.ToArray());
            return !same;
        }


        [System.ThreadStatic] private static SiteDef _trying;


        public static void Trying(SiteDef s, System.Action act)
        {
            SiteDef was = _trying;
            ThemeBook wasThemes = TryingThemes;
            _trying = s;
            TryingThemes = new ThemeBook(s);
            try { act(); }
            finally { _trying = was; TryingThemes = wasThemes; }
        }


        internal static ThemeBook Themes { get { return Now.Themes; } }

        [System.ThreadStatic] internal static ThemeBook TryingThemes;


        internal static int OtherPrice(string id)
        {
            int v;
            if (_trying != null && _trying.Loot.Prices.TryGetValue(id, out v)) return v;
            Roster now = _now;
            return now != null && now.Prices.TryGetValue(id, out v) ? v : -1;
        }


        public static SiteDef Find(string id)
        {
            SiteDef s = ById(id);
            if (s == null) throw new System.ArgumentException("没有这个地点: " + id);
            return s;
        }


        public static SiteDef ById(string id)
        {
            if (id == null) return null;
            if (_trying != null && _trying.Id == id) return _trying;
            SiteDef s;
            return Now.ById.TryGetValue(id, out s) ? s : null;
        }


        public static bool FromHoles(string id) { SiteDef s = ById(id); return s != null && s.ExtraFromHoles == true; }


        public static SiteZone ZoneById(string siteId, string zone)
        {
            SiteDef s = ById(siteId);
            if (s != null) foreach (SiteZone z in s.Zones) if (z.Id == zone) return z;
            return null;
        }


        public static SiteZone ZoneOf(string siteId, RouteNode n)
        {
            SiteDef s = ById(siteId);
            if (s == null || s.Zones.Length == 0 || n == null) return SiteZone.Whole;
            if (n.Zone == null && n.IsCorridor) return SiteZone.Whole;
            SiteZone found = ZoneById(siteId, n.Zone);
            if (found != null) return found;
            throw new System.InvalidOperationException(siteId + " 的 #" + n.Id + " 不在哪一块里：" + (n.Zone ?? "空"));
        }


        public static bool Calm(string id) { SiteDef s = ById(id); return s != null && s.CalmPeople == true; }


        public static bool IsTripItem(string itemId)
        {
            foreach (SiteDef s in All) if (System.Array.IndexOf(s.TripItems, itemId) >= 0) return true;
            return false;
        }


        public static Route Generate(string siteId, Rng rng, int alert, RulesConfig c = null)
        {
            return GenerateNet(Find(siteId), rng, alert, c);
        }

        public static Route Generate(SiteDef site, Rng rng, int alert, RulesConfig c = null) { return GenerateNet(site, rng, alert, c); }


        public static RouteMapDef MapOf(Route r)
        {
            SiteDef site = r != null && r.SiteId != null ? ById(r.SiteId) : null;
            if (site == null || site.Maps == null) return null;
            foreach (RouteMapDef m in site.Maps) if (m.Id == r.MapId) return m;
            return null;
        }


        public static string NowId(string id)
        {
            foreach (SiteDef s in All) if (s.Was == id) return s.Id;
            return id;
        }


        public static Route Build(SiteDef site, RouteMapDef m, Rng rng, int alert, RulesConfig c = null)
        {

            ulong tripSeed = rng.State;
            var r = new Route
            {
                SiteId = site.Id, MapId = m.Id, MapName = m.Name,
                ShortcutKey = site.SaveId + "." + m.Id + ".cleared",
                Seed = tripSeed
            };

            Rng bossRng = new Rng(tripSeed ^ 0xB0551B0551UL);
            List<StationDef> special = SpecialOf(m, tripSeed);
            foreach (StationDef st in m.Stations)
            {
                Rng pick = st.Boss ? bossRng : rng;
                StationOption o = st.Options.Length > 1 ? st.Options[pick.Next(st.Options.Length)] : st.Options[0];
                if (special.Contains(st)) o.Group = st.Special;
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
                n.Zone = st.Zone;
                n.Name = st.Name;
                n.CardText = st.CardText;
                n.VaultMark = st.Vault;
                n.NeverBlocks = st.NeverBlocks;
                n.Events = st.Events;
                n.People = st.People;

                if (st.Boss && Ledger.IsLedger(layout)) Ledger.Roll(layout.Map, pick, c ?? Placements.Default, out n.ShutterPhases, out n.LedgerSpawns);
            }

            foreach (LinkDef l in m.Links)
            {
                int a = l.A, b = l.B;
                if (b < 0) { int t = a; a = b; b = t; }
                r.LinkRef(a, b, l.Kind);
            }
            if (m.AlertOrder != null && m.AlertOrder.Length > 0)
                for (int i = 0; i < alert; i++)
                {
                    RouteNode more = r.Nodes[m.AlertOrder[i % m.AlertOrder.Length]];
                    if (site.ExtraFromHoles == true) more.Extra++; else more.TonightExtra++;
                }
            if (m.Net) SetUpNet(r, m, tripSeed);
            TripMoments.RouteBuilt.Run(new TripCtx(r, c));
            Placements.Assign(r, site.Id, tripSeed, c);
            LayoutParts.Assign(r, c);
            return r;
        }


        private static List<StationDef> SpecialOf(RouteMapDef m, ulong tripSeed)
        {
            var all = new List<StationDef>(System.Array.FindAll(m.Stations, st => st.Special != null));
            var rng = new Rng(tripSeed ^ 0x5BEC1A15BEC1AUL);
            while (all.Count > m.Specials) all.RemoveAt(rng.Next(all.Count));
            return all;
        }






        public static Route GenerateNet(SiteDef site, Rng rng, int alert, RulesConfig c = null)
        {
            if (site.Maps == null || site.Maps.Length == 0) throw new System.ArgumentException("地点 " + site.Id + " 没有路网图");
            RouteMapDef m = site.Maps[rng.Next(site.Maps.Length)];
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
            r.EntryExit = m.EntryExit;
            r.GoalIs = m.Goal;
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
