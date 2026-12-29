using System;
using System.Collections.Generic;

namespace NightRun.Rules
{


    public enum RoomKind { Clear, Fetch, Rest, Sneak, Trade, Stop }

    public static class RoomKinds
    {

        public static bool Fights(RoomKind k) { return k != RoomKind.Rest && k != RoomKind.Stop; }
    }


    public sealed class RoomLayout
    {
        public readonly string[] Map;


        internal static string[] Flipped(string[] map)
        {
            var rows = (string[])map.Clone();
            Array.Reverse(rows);
            return rows;
        }


        internal static string[] Rewrite(string[] map, Func<char, Pos, char> to)
        {
            var res = new string[map.Length];
            for (int y = 0; y < map.Length; y++)
            {
                char[] row = map[y].ToCharArray();
                for (int x = 0; x < row.Length; x++) row[x] = to(row[x], new Pos(x, y));
                res[y] = new string(row);
            }
            return res;
        }

        public readonly int Reinforcements;

        public readonly int[][] Patrols;




        public bool Private;

        public string SendHome;




        public string[] BoxKinds;

        public LayoutBox[] LockedBoxes;

        public bool Dummies;

        public bool Corridor;

        public bool GateDoor;

        public int[] GateCarrier;

        public int[] GateCaptain;

        public RoomLayout Origin;




        public PersonSlots[] People;




        public ChainBatch[] Chains;




        public int[][] Switches;

        public GroundSpot[] Ground;

        public PeopleSpots[] PeopleAt;

        public int[] GuardAt;

        public string Locals = "";

        public bool Fold;




        public BudgetSlot[] Slots;


        internal RoomLayout Budget(params BudgetSlot[] extra)
        {
            Slots = RoomBudget.SlotsOf(this, extra);
            return this;
        }


        internal RoomLayout WithBoxKinds(params string[] kinds)
        {
            BoxKinds = kinds;
            return this;
        }


        internal RoomLayout With(params PersonSlots[] people)
        {
            People = people;
            foreach (PersonSlots p in people)
            {
                PersonSpot o = p.Spots[0];
                if (Patrols != null)
                    foreach (int[] r in Patrols)
                        if (r[0] == o.Pos.X && r[1] == o.Pos.Y) o.Patrol = r;
                if (o.Patrol == null) o.Can &= ~TraitMask.Patrol;
            }
            return this;
        }


        internal RoomLayout WithChains(params ChainBatch[] batches)
        {
            Chains = batches;
            return this;
        }

        public RoomLayout(int reinforcements, params string[] map)
        {
            Map = map;
            Reinforcements = reinforcements;
        }

        public RoomLayout(int reinforcements, int[][] patrols, params string[] map)
        {
            Map = map;
            Reinforcements = reinforcements;
            Patrols = patrols;
        }


        public static RoomObjective ObjectiveOf(RoomKind kind)
        {
            switch (kind)
            {
                case RoomKind.Fetch: return RoomObjective.Fetch;
                case RoomKind.Sneak: return RoomObjective.Sneak;
                case RoomKind.Trade: return RoomObjective.Trade;
                default: return RoomObjective.Clear;
            }
        }
    }

    public sealed class RouteNode
    {
        public int Id;
        public int Layer;
        public float Row;
        public RoomKind Kind;

        public bool NoTrade;
        public RoomKind ShownKind { get { return NoTrade ? RoomKind.Sneak : Kind; } }
        public int Danger;
        public bool Core;

        public bool? VaultMark;

        public bool Vault { get { return VaultMark ?? Core; } }

        public string Zone;

        public string Name;

        public string CardText;

        public bool Unknown { get { return Kind == RoomKind.Stop && (Events || Name == null) && !Entered; } }
        public bool Side;

        public bool Boss;

        public string Theme;




        public int[] EliteAffixes;
        public bool Done;

        public bool NeverBlocks;

        public bool Events;

        public PeopleAsk[] People;

        public bool Walkable { get { return Done || NeverBlocks && (Visited || Memory != null); } }

        public bool Familiar { get { return Walkable || Kind == RoomKind.Stop && Visited; } }

        public bool Counts { get { return Done && !Routed && !NeverBlocks && Kind != RoomKind.Stop; } }

        public bool Visited;

        public bool Absent;

        public bool Entered { get { return Done || Visited || Memory != null; } }
        public RoomLayout Layout;

        public bool IsCorridor { get { return Layout != null && Layout.Corridor; } }
        public int Extra;
        public RoomMemory Memory;




        public RoomPlacement Placement;

        public ulong PlaceSeed;




        public RoomLayout HandLayout;

        public string[] BudgetGuns;

        public BudgetRoll Budget;

        public int[] MachinePhases;

        public int[] ShutterPhases, LedgerSpawns;




        public string Goods;




        public RoomAlarm Alarm;

        public int AlarmExtra;

        public bool AlarmExtraGiven;

        public bool CartelReported;



        public bool PrizeJudged;

        public bool Routed;




        public List<List<BoxItem>> Boxes;

        public int[] NoBoxes;


        public int TonightExtra, TonightFewer, TonightToGun, TonightToPipe, TonightReturners;

        public int TonightExtraGoods;

        public string MoreFoes = "";

        public int TonightRats;

        public int ChallengeArmored;


        public bool Fought;

        public int LoudShots;

        public bool AlarmHere;

        public int LeaveAlert;
    }


    public sealed class RouteExit
    {
        public int Index;
        public int Col, Row;
        public int Room;
        public string Goods;

        public bool Closed;

        public bool Passed;

        public bool Blocked { get { return Closed && !Passed; } }




        public int Entry = -1;
        public bool FromEntry { get { return Entry >= 0; } }
    }


    public sealed class BoxItem
    {
        public string Id;
        public int Units;
        public int Tier;

        public bool Seen;





        public object Kept;

        public bool Filler;



        public int ChallengeKind;



        public bool Foreign;




        public int Condition;

        public int Purity;

        public bool Fixed;
        public BoxItem Clone() { return (BoxItem)MemberwiseClone(); }
    }







    public static partial class BoxLoot
    {

        public static List<bool> Marks(RoomLayout layout)
        {
            var list = new List<bool>();
            if (layout == null || layout.Map == null) return list;
            foreach (string row in layout.Map)
                foreach (char ch in row)
                    if (ch == 'C') list.Add(false);
                    else if (ch == 'M') list.Add(true);
            return list;
        }




        public static void CheckKinds(RouteNode n)
        {
            string[] kinds = n.Layout != null ? n.Layout.BoxKinds : null;
            if (n.Theme != null) RoomThemes.Get(n.Theme);
            if (kinds == null) return;
            if (n.Theme == null) throw new ArgumentException("房间 #" + n.Id + " 的布局写了箱子种类，但这间房没有主题");
            int count = Marks(n.Layout).Count;
            if (kinds.Length != count) throw new ArgumentException("房间 #" + n.Id + " 的布局有 " + count + " 只箱子，却写了 " + kinds.Length + " 个种类");
            foreach (string k in kinds) RoomThemes.Kind(k);
        }


        public static bool BoxShown(RouteNode n, int i)
        {
            if (n == null || n.Layout == null || n.Layout.BoxKinds == null || n.Boxes == null || i < 0 || i >= n.Boxes.Count) return true;
            if (i < n.Layout.BoxKinds.Length && RoomThemes.Standing(n.Layout.BoxKinds[i])) return true;
            List<bool> marks = Marks(n.Layout);
            if (i < marks.Count && marks[i]) return true;
            return n.Boxes[i].Count > 0;
        }





        public static void MarkNoBoxes(RouteNode n)
        {
            n.NoBoxes = null;
            if (n.Boxes == null) return;
            var no = new List<int>();
            for (int i = 0; i < n.Boxes.Count; i++) if (!BoxShown(n, i)) no.Add(i);
            if (no.Count > 0) n.NoBoxes = no.ToArray();
        }





        public static int[] NoBoxesNow(RouteNode n)
        {
            if (n == null || n.NoBoxes == null || n.Boxes == null) return null;
            var no = new List<int>();
            foreach (int i in n.NoBoxes) if (i < n.Boxes.Count && n.Boxes[i].Count == 0) no.Add(i);
            n.NoBoxes = no.Count > 0 ? no.ToArray() : null;
            return n.NoBoxes;
        }


        public static int RoomTierPct(RouteNode n, string siteId, RulesConfig c)
        {
            return n == null || n.Vault || n.Boss ? 100 : c.LootNormalTierPct(siteId);
        }


        public static int[] SpreadHot(int hot, int boxes)
        {
            var a = new int[Math.Max(0, boxes)];
            for (int i = 0; i < hot && boxes > 0; i++) a[i % boxes]++;
            return a;
        }








        public const string ScavScannerId = "metal_scanner";


        public static readonly string[] DenBossChips = { "crypto_module_cmd", "crypto_module_sec", "crypto_module_med", "crypto_module_eng", "crypto_module_ser" };

        public static readonly string[] DenBossKeycards = { "cmd_keycard", "sec_keycard", "med_keycard", "eng_keycard", "ser_keycard" };





        public static string[] BossGunMods(string siteId)
        {
            SiteDef site = Sites.ById(siteId);
            return site != null && site.Boss.GunMods.Length > 0 ? site.Boss.GunMods : null;
        }

        public static readonly string[] RatBossMods = { "rds_makeshift", "silencer_makeshift", "laser_toy", "mag_22_high", "internal_springs_improved" };

        public static readonly string[] ScavBossMods = { "rds", "match_barrel", "pistol_switch", "mag_22_ext", "laser" };

        public static readonly string[] DenBossMods = { "silencer", "compensator", "trigger_group", "mag_10mm_high", "mag_10mm_ext" };

        public static readonly string[] CartelBossMods = { "silencer2", "laser2", "ammo_display", "grip_gel", "internal_springs" };


        public static List<BoxItem> Of(RouteNode n, int i)
        {
            return n != null && n.Boxes != null && i >= 0 && i < n.Boxes.Count ? n.Boxes[i] : new List<BoxItem>();
        }
    }







    public static class RoomGoods
    {

        public static void Assign(Route route, Func<RouteNode, string[]> tablesFor, Rng rng)
        {
            foreach (RouteNode n in route.Nodes)
            {
                n.Goods = null;
                if (n.Layout == null || !HasContainers(n.Layout)) continue;
                string[] t = tablesFor(n);
                if (t == null || t.Length == 0) continue;
                n.Goods = t[rng.Next(t.Length)];
            }
        }

        public static bool HasContainers(RoomLayout layout)
        {
            if (layout == null || layout.Map == null) return false;
            foreach (string row in layout.Map)
                if (row.IndexOf('C') >= 0 || row.IndexOf('M') >= 0) return true;
            return false;
        }






        public static string Name(string table)
        {
            if (SiteLoot.For(table) != null) return null;
            switch (table)
            {
                case "materialTable": return Loc.T("nightrun.term.goods_material");
                case "householdTable": return Loc.T("nightrun.term.goods_household");
                case "junkTable": return Loc.T("nightrun.term.goods_junk");
                case "packedFoodTable": return Loc.T("nightrun.term.goods_food");
                case "medicalTable": return Loc.T("nightrun.term.goods_medical");
                case "toolTable": return Loc.T("nightrun.term.goods_tool");
                default: return Loc.T("nightrun.term.goods_misc");
            }
        }
    }


    public enum EdgeKind
    {
        Normal,
        Rubble,
        Known
    }


    public sealed class RouteEdge
    {
        public int A, B;
        public EdgeKind Kind;
        public bool Cleared;
    }












    public sealed class Route
    {
        public readonly List<RouteNode> Nodes = new List<RouteNode>();
        public readonly List<RouteEdge> Edges = new List<RouteEdge>();
        public int Layers;
        public int Current = -1;

        public bool ShortcutOpen;

        public bool AlarmRaised;

        public TonightKind Tonight;




        public readonly List<string> Challenge = new List<string>();

        public bool ChallengeWary;
        public int ChallengeHpPct = 100, ChallengeDamagePct = 100;

        public int ChallengeHitBonus;

        public int ChallengeHealPct = 100, ChallengeMoveBonus;
        public bool ChallengeEnemyFirst;

        public bool PerkNoPain;
        public bool PerkNightBlind;
        public bool PerkGunShy;
        public bool PerkShed;
        public int GrudgeNode = -1;

        public int ChallengeCap = int.MaxValue;

        public RunDifficulty Difficulty;

        public int ChallengeFirepower;


        public string SiteId, MapId, MapName;




        public string ShortcutKey;





        public bool Net;
        public int Entry = -1;
        public readonly List<NetPoint> Entries = new List<NetPoint>();
        public readonly List<RouteExit> Exits = new List<RouteExit>();


        public ulong Seed;

        public T State<T>() where T : TripState { return States.Get<T>(SiteId); }
        internal readonly TripStateBag States = new TripStateBag();

        public SiteTrip SiteTrip { get { return States.Site(SiteId); } }

        public TripFacts Facts = new TripFacts();

        internal readonly MomentRuns MomentsRunning = new MomentRuns();

        public readonly RouteRep Rep = new RouteRep();

        public bool Spotted { get { return _spotted || Caught; } set { _spotted = value; } }
        public bool Seen { get { return _seen || Caught; } set { _seen = value; } }
        public bool Recognized;
        private bool _spotted, _seen;

        private bool Caught { get { return States.SiteIfAny != null && States.SiteIfAny.TheftSeen; } }

        internal Rng AmbushRngCache;




        public readonly Dictionary<long, CorridorVisit> CorridorVisits = new Dictionary<long, CorridorVisit>();




        public bool AtEntry;

        public int CameFrom = -1;

        public int? CorridorFar;




        public bool ByEntryDoor(int from) { return CorridorFar.HasValue ? from != CorridorFar.Value : from >= 0 && from == CameFrom; }






        public void SetEntry(int entry)
        {
            Entry = entry;
            Exits.RemoveAll(x => x.FromEntry);
            for (int i = 0; i < Entries.Count; i++)
            {
                if (i == entry && !EntryExit) continue;
                int er = RouteNet.EntryRef(i), room = -1;
                foreach (RouteEdge e in Edges)
                {
                    if (e.A == er && e.B >= 0) { room = e.B; break; }
                    if (e.B == er && e.A >= 0) { room = e.A; break; }
                }
                if (room < 0 || room >= Nodes.Count) continue;
                Exits.Add(new RouteExit { Index = Exits.Count, Col = Entries[i].Col, Row = Entries[i].Row, Room = room, Goods = null, Entry = i });
            }
        }


        public int MapExitCount { get { int n = 0; foreach (RouteExit x in Exits) if (!x.FromEntry) n++; return n; } }

        public RouteNode Core
        {
            get { foreach (RouteNode n in Nodes) if (n.Core) return n; return null; }
        }


        public bool EntryExit;
        public MapGoal GoalIs;


        public bool Finished { get { return Nodes.Exists(n => n.Done && RouteMapDef.IsGoal(GoalIs, n.Core, n.Boss)); } }


        public bool NoAmbush;


        public int RatMeatDry;


        public bool Usable(RouteEdge e)
        {
            return !Gone(e) && (e.Kind == EdgeKind.Normal || e.Kind == EdgeKind.Rubble || (e.Kind == EdgeKind.Known && ShortcutOpen));
        }


        public bool Gone(RouteEdge e) { return e.A >= 0 && Nodes[e.A].Absent || e.B >= 0 && Nodes[e.B].Absent; }




        public RouteEdge RubbleGate(RouteNode n)
        {
            if (n.Familiar || !CanEnter(n)) return null;
            RouteEdge gate = null;
            foreach (RouteEdge e in Edges)
            {
                if (!Usable(e)) continue;
                bool touches = (e.A == n.Id && Reached(e.B)) || (e.B == n.Id && Reached(e.A));
                if (!touches) continue;
                if (e.Kind == EdgeKind.Rubble && !e.Cleared) gate = e;
                else return null;
            }
            return gate;
        }




        public bool Reached(int id)
        {
            if (id == -1) return true;
            if (id < 0) return Net && RouteNet.IsEntry(id) && RouteNet.EntryIndex(id) == Entry;
            return Nodes[id].Walkable;
        }





        public bool CanEnter(RouteNode n)
        {
            if (n.Walkable) return true;
            foreach (RouteEdge e in Edges)
            {
                if (!Usable(e)) continue;
                if (e.A == n.Id && Reached(e.B)) return true;
                if (e.B == n.Id && Reached(e.A)) return true;
            }
            return false;
        }


        public List<RouteNode> Choices()
        {
            var list = new List<RouteNode>();
            foreach (RouteNode n in Nodes) if (!n.Walkable && CanEnter(n)) list.Add(n);
            return list;
        }

        public void Enter(RouteNode node) { Current = node.Id; AtEntry = false; }





        public void DevNet()
        {
            if (Net) return;
            Net = true;
            Entry = 0;
            float lo = float.MaxValue, hi = float.MinValue;
            foreach (RouteEdge e in Edges) if (e.A == -1 && e.B >= 0 && e.B < Nodes.Count) { lo = Math.Min(lo, Nodes[e.B].Row); hi = Math.Max(hi, Nodes[e.B].Row); }
            float row = lo <= hi ? (lo + hi) / 2f : 1f;
            Entries.Add(new NetPoint(0, (int)Math.Round(row)));
            foreach (RouteNode n in Nodes) n.Layer += 1;
            Layers += 1;
            foreach (RouteEdge e in Edges) if (e.A == -1) e.A = RouteNet.EntryRef(0);
        }

        internal RouteNode Add(int layer, float row, RoomKind kind, int danger, RoomLayout layout)
        {
            var n = new RouteNode { Id = Nodes.Count, Layer = layer, Row = row, Kind = kind, Danger = danger, Layout = layout };
            Nodes.Add(n);
            if (layer + 1 > Layers) Layers = layer + 1;
            return n;
        }


        internal void Link(RouteNode a, RouteNode b, EdgeKind kind = EdgeKind.Normal)
        {
            Edges.Add(new RouteEdge { A = a == null ? -1 : a.Id, B = b.Id, Kind = kind });
        }


        internal void LinkRef(int a, int b, EdgeKind kind = EdgeKind.Normal)
        {
            Edges.Add(new RouteEdge { A = a, B = b, Kind = kind });
        }
    }















    public static class RatStorage
    {

        internal static readonly RoomLayout[] ClearEasy =
        {
            new RoomLayout(1,
                "........",
                "..h...o.",
                "P....C.r",
                "..h.....",
                ".....r.."),
            new RoomLayout(1,
                ".......",
                ".h...o.",
                "P.....r",
                "....C..",
                ".h.....",
                "....r.."),

            new RoomLayout(1,
                "  .......",
                " ..h...o.",
                "P.......r",
                "...C.....",
                "..h...r..",
                "........."),
        };


        internal static readonly RoomLayout[] ClearMid =
        {
            new RoomLayout(3,
                "......C..",
                "..h....o.",
                "P...#...r",
                "....#.C..",
                "..h....o.",
                "......r.."),
            new RoomLayout(3,
                "..........",
                "..h...C..o",
                "P....#...r",
                "..h..C...o",
                ".......r.."),

            new RoomLayout(2,
                ".....#...",
                "..h..#.o.",
                "P....D..r",
                ".....#.C.",
                "..h..#.o.",
                ".....#r.."),

            new RoomLayout(3,
                "...........",
                "..h..#..o..",
                "P.......r..",
                "..#.....C..",
                "..h..#..o..",
                "......r...."),

            new RoomLayout(4,
                "......................",
                "..h.....#.......o.....",
                "........#.............",
                "P.......#.....h....r..",
                ".............C........",
                "...h..........#.......",
                "..............#....r..",
                ".....o........#.......",
                "..C...........h.......",
                "...........o.........."),
        };


        internal static readonly RoomLayout[] FetchMid =
        {
            new RoomLayout(1,
                "....    ",
                ".h..    ",
                "P.......",
                "....#.r.",
                ".h....oM",
                "...C..r."),
            new RoomLayout(1,
                "...........",
                "P..h..#..rM",
                "...h..C.o..",
                ".......r..."),

            new RoomLayout(1,
                "P....#.....",
                "..h..#..r..",
                ".....#.....",
                "..C.....#.M",
                "........#o.",
                "   ...r...."),
        };


        internal static readonly RoomLayout[] FetchCore =
        {
            new RoomLayout(4,
                "..........",
                "..h....o.C",
                "....#....r",
                "P...#...M.",
                "....#....r",
                "..h....o.C",
                ".........."),
            new RoomLayout(4,
                "  .....  ",
                " ..h.o.C ",
                "....#...r",
                "P...#.M..",
                "....#...r",
                " ..h.o.C ",
                "  .....  "),

            new RoomLayout(4,
                "..........",
                "..h...####",
                "......#.C.",
                "P.....D.MC",
                "......#...",
                "..h.o.####",
                "....r....."),

            new RoomLayout(4,
                "   ######   ",
                "   #.C.M#   ",
                "   #....#   ",
                "...##D###...",
                "..h.......o.",
                "P....r......",
                "..h.....#...",
                "....o...#.r."),
        };







        internal static readonly RoomLayout[] Boss =
        {

            new RoomLayout(12,
                "....r.......",
                ".o.h....hh..",
                "..r........C",
                "P....R......",
                "..r....R...o",
                ".o.hh.......",
                "....r.....C.",
                "..........C."),

            new RoomLayout(12,
                "  ....r.....",
                " .o.hh..hh..",
                "...r.......C",
                "P...R.......",
                "..h...R..C..",
                "...r........",
                ".o..hh..hh.o",
                "....r.....C."),
        };
    }


    public sealed class LayoutEntry
    {
        public string Site;
        public string Name;
        public string Slug;
        public RoomKind Kind;
        public int Danger;
        public bool Core;

        public bool Boss;
        public RoomLayout Layout;
    }




    public static partial class LayoutCatalog
    {

        public static LayoutEntry BySlug(string slug)
        {
            foreach (LayoutEntry e in All()) if (e.Slug == slug) return e;
#if !NR_RELEASE
            foreach (LayoutEntry e in Dev()) if (e.Slug == slug) return e;
#endif
            return null;
        }

        public static List<LayoutEntry> All()
        {
            var list = new List<LayoutEntry>();
            foreach (SiteDef site in Sites.All)
                foreach (LayoutGroup g in site.Groups)
                    for (int i = 0; i < g.Layouts.Length; i++)
                        list.Add(new LayoutEntry
                        {
                            Site = site.Id, Name = site.Name + " · " + g.Name + " " + (i + 1), Slug = g.Slug + "-" + (i + 1),
                            Kind = g.Kind, Danger = g.Danger, Core = g.Core, Boss = g.Boss, Layout = g.Layouts[i]
                        });
            return list;
        }






        public static List<LayoutEntry> Corridors()
        {
            var list = new List<LayoutEntry>();
            foreach (SiteDef site in Sites.All)
            {
                CorridorDef[] defs = NightRun.Rules.Corridors.For(site.Id);
                if (defs == null) continue;
                AmbushKind kind = site.Ambush.ShowAs.Value;
                for (int i = 0; i < defs.Length; i++)
                    list.Add(new LayoutEntry
                    {
                        Site = site.Id, Name = site.Name + " · 过道（" + KindWord(kind) + "）" + (i + 1), Slug = defs[i].Slug,
                        Kind = RoomKind.Sneak, Danger = NightRun.Rules.Corridors.Danger(kind),
                        Layout = NightRun.Rules.Corridors.Build(site.Id, i, kind, 3).Layout
                    });
            }
            return list;
        }


        public static string KindWord(AmbushKind k)
        {
            switch (k)
            {
                case AmbushKind.Sneak: return "潜行";
                case AmbushKind.Fight: return "开打";
                case AmbushKind.Question: return "盘问";
                default: return "过路";
            }
        }
    }
}
