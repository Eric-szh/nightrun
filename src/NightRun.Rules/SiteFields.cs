using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;

namespace NightRun.Rules
{

    public sealed class SiteField
    {
        public string Name, Zh, En;
        public bool Must;

        public string To;
        internal Action<SiteDraft, object, string> Read;
    }


    public sealed class SiteSection
    {
        public string Name, Zh, En;
        public SiteField[] Fields;

        public SiteField Of(string name) { foreach (SiteField f in Fields) if (f.Name == name) return f; return null; }


        internal void Read(SiteDraft d, Dictionary<string, object> row, string path)
        {
            foreach (KeyValuePair<string, object> kv in row)
                if (Of(kv.Key) == null) d.Note(path + kv.Key + "：没有这一栏，不管它");
            foreach (SiteField f in Fields)
            {
                object v;
                if (row.TryGetValue(f.Name, out v) && v != null) f.Read(d, v, path + f.Name);
                else if (f.Must) d.Fail(path + f.Name + "：必填，没写");
            }
        }
    }


    public sealed class SiteFixed
    {

        public string To, Value, Why;

        internal Action<SiteDef> Set;
    }


    internal sealed class SiteDraft
    {
        public readonly SiteDef Def = new SiteDef();
        public readonly List<string> Bad = new List<string>(), Notes = new List<string>();
        public Func<string, bool> ItemExists;
        public string Source;

        public readonly Dictionary<char, char> Legend = new Dictionary<char, char>();

        public char Wrote(char c) { foreach (KeyValuePair<char, char> kv in Legend) if (kv.Value == c) return kv.Key; return c; }


        public readonly List<RouteMapDef> Maps = new List<RouteMapDef>();
        public readonly Dictionary<string, List<RoomLayout>> Rooms = new Dictionary<string, List<RoomLayout>>(StringComparer.Ordinal);
        public readonly List<string> RoomOrder = new List<string>();
        public bool HasBoss;
        public string HpPath;

        public int JunkOdds, CommonOdds = 6000;


        public RouteMapDef Map;
        public readonly List<StationDef> Stations = new List<StationDef>();
        public RoomKind? Kind;
        public int Danger;
        public string Group;
        public StationDef Station;
        public int LinkA, LinkB;
        public LinkDef Link;
        public ExitDef Exit;
        public string[] LayoutMap;
        public int LayoutHoles;
        public int[][] LayoutPatrols;
        public bool LayoutPrivate;


        public readonly object[][] Tiers = new object[4][];
        public object[] Junk = new object[0];
        public readonly Dictionary<string, string> ClassKey = new Dictionary<string, string>(StringComparer.Ordinal);
        public string ClassName;
        public HashSet<string> ClassItems;

        public void Fail(string line) { Bad.Add(line); }
        public void Note(string line) { Notes.Add(line); }
    }






    public static class SiteFields
    {

        public const string NoPicture = "nr_card_none";




        public sealed class MapChar
        {
            public char Ch;
            public string Zh, En;
            public bool Open, Person, BossOnly;
        }


        public static readonly MapChar[] MapChars = Chars();

        private static MapChar[] Chars()
        {
            var l = new List<MapChar>
            {
                Tile('.', "空地", "Floor"), Tile('h', "半身掩体", "Half cover"), Tile('#', "全身掩体、墙", "Full cover, wall"), Tile(' ', "房间外面", "Outside the room"),
                Tile('P', "你进来的地方，正好一个", "Where you come in, exactly one"),
                Tile('E', "另一头的出口：增援从这里来，敌人往这里跑；最多一个，潜行房必须有", "Exit on the other side: reinforcements arrive here and enemies flee here; at most one, required in sneak rooms"),
                Tile('D', "门", "Door"), Tile('L', "锁着的门", "Locked door"), Tile('o', "鼠洞", "Rat hole"),
                Tile('C', "普通箱", "Container"), Tile('M', "目标箱", "Target container"),
            };
            foreach (MapFoe f in MapFoes.Own) l.Add(new MapChar { Ch = f.Ch, Zh = f.Zh, En = f.En, Open = f.Open, Person = true, BossOnly = f.BossOnly });
            l.AddRange(new[]
            {
                Shut('d', "刷卡门，要配门禁卡"), Shut('1', "制药机器，要配节奏"), Shut('2', "制药机器，要配节奏"), Shut('3', "制药机器，要配节奏"), Shut('Z', "卷帘门，要配开关"), Shut('S', "卷帘门的开关"),
                Shut('X', "后门"), Shut('&', "队长头奖箱"), Shut('F', "货架"),
            });
            return l.ToArray();
        }

        private static MapChar Tile(char c, string zh, string en) { return new MapChar { Ch = c, Zh = zh, En = en, Open = true }; }
        private static MapChar Shut(char c, string zh) { return new MapChar { Ch = c, Zh = zh }; }
        public static MapChar CharOf(char c)
        {
            foreach (MapChar m in MapChars) if (m.Ch == c) return m;
            AuthorFoe f = ModFoes.At(c);
            return f != null ? new MapChar { Ch = c, Zh = f.Id, En = f.Id, Open = true, Person = true } : null;
        }




        internal static readonly string[] FactionIds = { Factions.Lower, Factions.Upper, Factions.Security, Factions.BlackMarket, Factions.Revolution };

        public static readonly SiteSection Station = Sec("stations", "一站", "One station",
            Must("col", "StationDef.Col", "画在第几列，从 0 起，最大 20", "Column on the map, from 0, at most 20", (d, v, at) => Int(d, v, at, 0, MostGrid, x => d.Station.Col = x)),
            Must("row", "StationDef.Row", "画在第几行，从 0 起，最大 20", "Row on the map, from 0, at most 20", (d, v, at) => Int(d, v, at, 0, MostGrid, x => d.Station.Row = x)),
            Must("kind", "StationDef.Options", "clear 清场、fetch 取货、rest 休整、sneak 潜行、trade 交易", "clear, fetch, rest, sneak or trade", (d, v, at) => Pick<RoomKind>(d, v, at, x => d.Kind = x, "clear", "fetch", "rest", "sneak", "trade")),
            Opt("danger", "StationDef.Options", "危险度 1 到 4，只是路线图上给玩家看的，不改敌人；休整不用写，别的必填", "Danger, 1 to 4; only shown to the player on the route map, it does not change enemies; required except for rest", (d, v, at) => Int(d, v, at, 1, 4, x => d.Danger = x)),
            Opt("rooms", "StationDef.Options", "从哪一组抽布局，休整不写，别的必填", "Which room group to draw the layout from; required except for rest", (d, v, at) => Text(d, v, at, x => d.Group = x)),
            Opt("core", "StationDef.Core", "是不是核心房：保底的目标箱放在这里，拉警报来的增援按核心房的数；不写是假", "Core room: holds the guaranteed target container and uses the core-room alarm reinforcements; default false", (d, v, at) => Bool(d, v, at, x => d.Station.Core = x)),
            Opt("side", "StationDef.Side", "是不是旁支，不写是假", "Side branch, default false", (d, v, at) => Bool(d, v, at, x => d.Station.Side = x)),
            Opt("boss", "StationDef.Boss", "是不是难关房，不写是假；一张图最多一间，要写成 clear，自动算旁支", "Boss room, default false; at most one per map, must be clear, always a side branch", (d, v, at) => Bool(d, v, at, x => d.Station.Boss = x)));

        public static readonly SiteSection Link = Sec("links", "一条线", "One link",
            Must("a", "RouteMapDef.Links", "一头：第几站（从 0 起的数），或 \"E0\" 第几个入口、\"X1\" 第几个撤离点", "One end: a station number from 0, or \"E0\" for an entry, \"X1\" for an exit", (d, v, at) => End(d, v, at, x => d.LinkA = x)),
            Must("b", "RouteMapDef.Links", "另一头，写法一样", "The other end, same format", (d, v, at) => End(d, v, at, x => d.LinkB = x)),
            Opt("kind", "RouteMapDef.Links", "normal 普通（不写就是）、rubble 塌方、shortcut 检修通道（打通核心房以后才开）；连入口、撤离点的线只能是 normal", "normal (default), rubble, or shortcut (opens after the core room is beaten); links to an entry or exit must be normal", (d, v, at) => Pick<EdgeKind>(d, v, at, x => d.Link.Kind = x, new[] { "normal", "rubble", "shortcut" }, new[] { EdgeKind.Normal, EdgeKind.Rubble, EdgeKind.Known })),
            Opt("path", "RouteMapDef.Links", "从 a 到 b 怎么拐：hv 先横后竖（不写就是）、vh 先竖后横、hvh、vhv", "How the line bends from a to b: hv (default), vh, hvh, vhv", (d, v, at) => Pick<LinkPath>(d, v, at, x => d.Link.Path = x, "hv", "vh", "hvh", "vhv")),
            Opt("mid", "RouteMapDef.Links", "hvh、vhv 中间那段在哪，按半格数：5 就是第 2.5 列（行）；不写是 0", "Where the middle part of hvh or vhv runs, in half tiles: 5 means column (row) 2.5; default 0", (d, v, at) => Int(d, v, at, 0, MostGrid * 2, x => d.Link.Mid = x / 2f)));

        public static readonly SiteSection Exit = Sec("exits", "一个撤离点", "One exit",
            Must("col", "RouteMapDef.Exits", "画在第几列，最大 20", "Column on the map, at most 20", (d, v, at) => Int(d, v, at, 0, MostGrid, x => d.Exit.Col = x)),
            Must("row", "RouteMapDef.Exits", "画在第几行，最大 20", "Row on the map, at most 20", (d, v, at) => Int(d, v, at, 0, MostGrid, x => d.Exit.Row = x)),
            Must("goods", "RouteMapDef.Exits", "挂哪一类货，填 loot.classes 的键", "Which class of goods it gives: a key of loot.classes", (d, v, at) => Text(d, v, at, x => d.Exit.Goods = x)));

        public static readonly SiteSection Map = Sec("maps", "一张路线图", "One route map",
            Must("id", "RouteMapDef.Id", "图的名字，同一个地点里不重复，只用小写字母、数字、_；进检修通道的存档键，发出去以后别改", "Map name, unique within the site, lowercase letters, digits and _ only; it is part of a save key, so never change it after release", (d, v, at) => Text(d, v, at, x => { if (Plain(x, false)) d.Map.Id = x; else d.Fail(at + "：只用小写字母、数字、_，给的是 " + Show(x)); })),
            Must("stations", "RouteMapDef.Stations", "站，一站一个字典", "Stations, one dictionary each", ReadStations),
            Must("links", "RouteMapDef.Links", "线，一条一个字典", "Links, one dictionary each", ReadLinks),
            Must("entries", "RouteMapDef.Entries", "入口画在哪：[列, 行] 一串，1 到 10 个；列、行最大 20", "Entry positions: a list of [column, row], 1 to 10; column and row at most 20", (d, v, at) => Ints(d, v, at, 2, a =>
            {
                d.Map.Entries = Array.ConvertAll(a, p => new NetPoint(p[0], p[1]));
                if (a.Length < 1 || a.Length > RouteNet.EntryBase - RouteNet.ExitBase) d.Fail(at + "：要 1 到 10 个，给了 " + a.Length + " 个");
                foreach (int[] p in a) if (p[0] < 0 || p[1] < 0) d.Fail(at + "：列、行不能是负数");
            })),
            Must("exits", "RouteMapDef.Exits", "撤离点，一个一个字典", "Exits, one dictionary each", (d, v, at) =>
            {
                var list = new List<ExitDef>();
                foreach (KeyValuePair<string, Dictionary<string, object>> r in Rows(d, v, at)) { d.Exit = new ExitDef(); Exit.Read(d, r.Value, r.Key + "."); list.Add(d.Exit); }
                if (list.Count == 0) d.Fail(at + "：至少一个撤离点");
                d.Map.Exits = list.ToArray();
            }));

        public static readonly SiteSection Layout = Sec("rooms", "一张布局", "One room layout",
            Must("map", "RoomLayout.Map", "一行一个字符串，每行一样长；能写的字见下面；最多 40 行、一行 40 个字", "One string per row, all the same length; see the character list; at most 40 rows of 40 characters", (d, v, at) => Texts(d, v, at, x => d.LayoutMap = Translate(d, x, at))),
            Opt("private", "RoomLayout.Private", "别人的家：翻箱子算盗窃，不写是假；要扣声望还得在 board 里写 owner", "Someone's home: opening containers counts as theft, default false; reputation only drops if board has an owner", (d, v, at) => Bool(d, v, at, x => d.LayoutPrivate = x)),
            Opt("holes", "RoomLayout.Reinforcements", "鼠洞里还有几只老鼠，不写是 0；最多 50。布局里要画了鼠洞 o 才有用", "Rats still waiting in the holes, default 0; at most 50. Only matters if the layout has a hole (o)", (d, v, at) => Int(d, v, at, 0, MostItems, x => d.LayoutHoles = x)),
            Opt("patrols", "RoomLayout.Patrols", "巡逻：[x1, y1, x2, y2] 一串，起点上要有人", "Patrols: a list of [x1, y1, x2, y2]; someone must stand at the start", (d, v, at) => Ints(d, v, at, 4, x => d.LayoutPatrols = x)));

        public static readonly SiteSection GoodsClass = Sec("loot.classes", "一类货", "One class of goods",
            Must("name", "SiteLootDef.Classes", "这一类叫什么，字表键", "Name of the class, a localization key", (d, v, at) => Text(d, v, at, x => d.ClassName = x)),
            Must("items", "SiteLootDef.Classes", "有哪些东西，物品 id", "Item ids in it", (d, v, at) => Texts(d, v, at, x => d.ClassItems = new HashSet<string>(x))));

        public static readonly SiteSection Loot = Sec("loot", "货", "Loot",
            Must("common", "Loot.Table", "常货：物品 id → 份额；一档的份额加起来最多 20000，下面几档一样", "Common tier: item id to weight; weights in one tier add up to at most 20000, same for the tiers below", (d, v, at) => Tier(d, v, at, 0)),
            Must("good", "Loot.Table", "好货", "Good tier", (d, v, at) => Tier(d, v, at, 1)),
            Must("hot", "Loot.Table", "抢手货", "Hot tier", (d, v, at) => Tier(d, v, at, 2)),
            Must("jackpot", "Loot.Table", "头彩", "Jackpot tier", (d, v, at) => Tier(d, v, at, 3)),
            Opt("junk", "Loot.Table", "垃圾档，不写没有", "Junk, default none", (d, v, at) => d.Junk = Weights(d, v, at)),
            Opt("junk_pct", "Loot.Junk", "抽到垃圾档的百分比，从常货的几率里扣，不能比它大；不写是 0。要同时写 junk", "Percent chance of junk, taken out of the common tier's odds and never larger than them; default 0. Needs junk as well", (d, v, at) => Int(d, v, at, 0, 100, x => { d.JunkOdds = x * 100; d.Def.Loot.Junk = x * 100; })),
            Opt("tier_basis", "Loot.TierBasis", "四档的几率，四个数加起来 10000，不写是 6000、3000、900、100", "Odds of the four tiers, four numbers adding up to 10000, default 6000, 3000, 900, 100", (d, v, at) => Numbers(d, v, at, 4, x =>
            {
                long sum = 0;
                foreach (int n in x) sum += n;
                if (sum != 10000) d.Fail(at + "：四个数加起来要是 10000，现在是 " + sum); else { d.CommonOdds = x[0]; d.Def.Loot.TierBasis = x; }
            })),
            Opt("per_box", "Loot.PerBox", "普通箱、目标箱、核心房目标箱各出几件，不写是 3、4、4；每样最多 50", "Items per container, per target container, per target container in the core room, default 3, 4, 4; each at most 50", (d, v, at) => Numbers(d, v, at, 3, x => { if (Math.Max(x[0], Math.Max(x[1], x[2])) > MostItems) d.Fail(at + "：每样最多 " + MostItems); else d.Def.Loot.PerBox = x; })),
            Opt("core_hot", "Loot.CoreHot", "核心房保底几件抢手货，不写是 1；最多 50", "Guaranteed hot items in the core room, default 1; at most 50", (d, v, at) => Int(d, v, at, 0, MostItems, x => d.Def.Loot.CoreHot = x)),
            Opt("boss_hot", "Loot.BossHot", "难关房保底几件抢手货，不写是 1；最多 50", "Guaranteed hot items in the boss room, default 1; at most 50", (d, v, at) => Int(d, v, at, 0, MostItems, x => d.Def.Loot.BossHot = x)),
            Opt("normal_tier_pct", "Loot.NormalTierPct", "普通房好货的几率打几折，百分数，不写是 75；最多 100", "Odds of better tiers in ordinary rooms, in percent, default 75; at most 100", (d, v, at) => Int(d, v, at, 0, 100, x => d.Def.Loot.NormalTierPct = x)),
            Opt("boss_box_less", "Loot.BossBoxLess", "难关房每箱少几件，不写是 0；最多 50", "Items fewer per container in the boss room, default 0; at most 50", (d, v, at) => Int(d, v, at, 0, MostItems, x => d.Def.Loot.BossBoxLess = x)),
            Must("classes", "Loot.Classes", "撤离点挂的货类：名字 → 字典，至少一类", "Classes of goods for the exits: name to dictionary, at least one", ReadClasses),
            Opt("prices", "Loot.Prices", "物品 id → 基础价；长夜价目表里有的不用写，写了也不听", "Item id to base price; items The Long Night already prices are ignored", (d, v, at) => Counts(d, v, at, 0, (id, n) => { if (!SiteLoot.Prices.ContainsKey(id)) d.Def.Loot.Prices[id] = n; })));

        public static readonly SiteSection Boss = Sec("boss", "难关房", "Boss room",
            Opt("hp_expert", "Boss.HpExpert", "专家难度头目加多少血，不写是 0；只有 R、B 认", "Extra boss HP on expert, default 0; only R and B use it", (d, v, at) => Int(d, v, at, 0, x => { d.Def.Boss.HpExpert = x; if (x > 0) d.HpPath = at; })),
            Opt("hp_master", "Boss.HpMaster", "大师难度头目加多少血，不写是 0；只有 R、B 认", "Extra boss HP on master, default 0; only R and B use it", (d, v, at) => Int(d, v, at, 0, x => { d.Def.Boss.HpMaster = x; if (x > 0) d.HpPath = at; })),
            Opt("extras", "Boss.Extras", "必出的东西：物品 id → 几件；每样最多 50", "Guaranteed items: item id to count; at most 50 each", (d, v, at) =>
            {
                var list = new List<BossDrop>();
                Counts(d, v, at, 1, (id, n) => { if (Known(d, id, at)) list.Add(BossDrop.Fixed(id, n)); if (n > MostItems) d.Fail(at + "." + id + "：最多 " + MostItems + " 件"); });
                d.Def.Boss.Extras = list.ToArray();
            }),
            Opt("gun_mods", "Boss.GunMods", "必出一件的枪械配件名单", "One gun attachment from this list always drops", (d, v, at) => Texts(d, v, at, x =>
            {
                var list = new List<string>();
                foreach (string id in x) if (Known(d, id, at)) list.Add(id);
                d.Def.Boss.GunMods = list.ToArray();
            })),
            Opt("why", "Boss.WhyKey", "路线图卡片多写的一行，字表键", "One more line on the route map card, a localization key", (d, v, at) => Text(d, v, at, x => d.Def.Boss.WhyKey = x)));

        public static readonly SiteSection Site = Sec("", "地点", "The site",
            Must("source", "Source", "你的模组 id，照 manifest.xml 里的原样写", "Your mod id, exactly as in manifest.xml", (d, v, at) => { }),
            Must("name", "NameKey", "地点名，字表键", "Site name, a localization key", (d, v, at) => Text(d, v, at, x => d.Def.NameKey = x)),
            Must("who", "Board.WhoKey", "目标板上“人员”那一行，字表键", "The Occupants line on the objective board, a localization key", (d, v, at) => Text(d, v, at, x => d.Def.Board.WhoKey = x)),
            Must("dangers", "Board.DangersKey", "目标板上“威胁”那一行，字表键", "The Threats line, a localization key", (d, v, at) => Text(d, v, at, x => d.Def.Board.DangersKey = x)),
            Must("loot_text", "Board.LootKey", "目标板上“战利品”那一行，字表键", "The Loot line, a localization key", (d, v, at) => Text(d, v, at, x => d.Def.Board.LootKey = x)),
            Must("story", "Board.StoryKey", "地点名下面那一段，字表键", "The paragraph under the name, a localization key", (d, v, at) => Text(d, v, at, x => d.Def.Board.StoryKey = x)),
            Must("tier", "Tier", "危险等级 0 到 3", "Danger tier, 0 to 3", (d, v, at) => Int(d, v, at, 0, 3, x => d.Def.Tier = x)),
            Must("people", "People Locals", "增援、多摆的人是哪一种：scavengers、thieves、cartel、mercs；或者一种敌人（长夜敌人的名字，就是登记敌人时 like 能写的那些，或你登记的敌人 id），或一串敌人，随机挑，写两遍就多一倍几率；照老鼠抄的、只许放在难关房的不行", "Who reinforcements and extra people are: scavengers, thieves, cartel or mercs; or one enemy (the name of one of The Long Night's enemies, the same names like takes when you register an enemy, or the id of an enemy you registered), or a list of enemies picked at random, repeat one to make it more likely; not rats or boss-room-only enemies", ReadPeople),
            Opt("legend", "RoomLayout.Map", "对照表：布局里的一个字 → 哪种敌人（长夜敌人的名字，就是登记敌人时 like 能写的那些，或你登记的敌人 id）。字随便用，汉字、符号都行；和下面那张字表撞了，这个地点里听你的。不写就只用下面那张字表", "Legend: one character in your layouts to an enemy (the name of one of The Long Night's enemies, the same names like takes when you register an enemy, or the id of an enemy you registered). Any character works; if it clashes with the character list, yours wins in this site. Leave out to use only the character list", ReadLegend),
            Must("maps", "Maps", "一张或几张路线图", "One or more route maps", ReadMaps),
            Must("rooms", "Groups", "房间组：组名 → 这一组的布局", "Room groups: group name to its layouts", ReadRooms),
            Must("loot", "Loot.Table", "货", "Loot", (d, v, at) => { Dictionary<string, object> r = Row(d, v, at); if (r != null) Loot.Read(d, r, at + "."); }),
            Opt("source_name", "SourceName", "显示用的模组名，不写用你模组自己的名字", "Mod name to show, defaults to your mod's own name", (d, v, at) => Text(d, v, at, x => d.Def.SourceName = x)),
            Opt("picture", "Board.Picture", "卡片图，写成 \"模组 id:图名\"，放在你模组的 Textures/Items 里；不写画占位的色块", "Card picture as \"mod_id:picture\", from Textures/Items in your mod; a plain block if left out", (d, v, at) => Text(d, v, at, x => d.Def.Board.Picture = x)),
            Opt("deck", "Board.Deck", "画在空间站哪一层：lower（不写就是）、upper", "Which deck it is drawn on: lower (default) or upper", (d, v, at) => Pick<SiteDeck>(d, v, at, x => d.Def.Board.Deck = x, "lower", "upper")),
            Opt("sweep", "Board.Sweep", "真是清剿（坏人和害虫），假是潜入（有主的人），不写是假", "true = sweep (criminals and pests), false = infiltration (default)", (d, v, at) => Bool(d, v, at, x => d.Def.Board.Sweep = x)),
            Opt("owner", "Board.Owner", "失主是哪一派：lower、upper、security、black_market、revolution，不写没有失主", "Which faction owns the goods: lower, upper, security, black_market, revolution; none if left out", (d, v, at) => Word(d, v, at, x => d.Def.Board.Owner = x, FactionIds)),
            Opt("look", "Look", "用哪套美术：common（不写就是）、den（换掩体和箱子）、cartel（换地板、墙、掩体和箱子）", "Art set: common (default), den (different cover and containers) or cartel (different floor, walls, cover and containers)", (d, v, at) => Pick<SiteLook>(d, v, at, x => d.Def.Look = x, "common", "den", "cartel")),
            Opt("ambience", "Ambience", "原版环境音名，不写没有", "Name of a vanilla ambience track, none if left out", (d, v, at) => Text(d, v, at, x => d.Def.Ambience = x)),
            Opt("alarm_pct", "AlarmChance", "能装警报的房装警报的百分比，不写是 0；最多 100", "Percent of eligible rooms with an alarm, default 0; at most 100", (d, v, at) => Int(d, v, at, 0, 100, x => d.Def.AlarmChance = x)),
            Opt("ground_junk", "GroundJunk", "地上撒几件小垃圾，不写是 0；最多 50", "Pieces of junk on the floor, default 0; at most 50", (d, v, at) => Int(d, v, at, 0, MostItems, x => d.Def.GroundJunk = x)),
            Opt("boss", "Boss.HpExpert", "难关房，不写没有加血和必出的东西；写了就要有一站 boss 为真", "Boss room settings; if present, some station must have boss = true", (d, v, at) =>
            {
                Dictionary<string, object> r = Row(d, v, at);
                if (r == null) return;
                d.HasBoss = true;
                Boss.Read(d, r, at + ".");
            }));


        public static readonly SiteSection[] Sections = { Site, Map, Station, Link, Exit, Layout, Loot, GoodsClass, Boss };



        public static readonly SiteFixed[] Fixed =
        {
            Fix("Id", "登记时给的 id", "登记函数的第一个参数", null),
            Fix("ArmedSwap", "空", "全副武装换人，没人要", s => s.ArmedSwap = ""),
            Fix("TonightDescs", "空表", "没人要", s => s.TonightDescs = new Dictionary<TonightKind, string>()),
            Fix("Grunts.Come Grunts.HpGun Grunts.HpMelee Grunts.Guns", "不来", "发布版还不出莽夫（RulesConfig.EnemyTiers）：以后开", s => s.Grunts = SiteGrunts.None()),
            Fix("Loot.Themed", "假", "按房间主题出货：以后开", s => s.Loot.Themed = false),
            Fix("Loot.TargetRoom", "核心房", "保底箱在核心房", s => s.Loot.TargetRoom = LootTargetRoom.Core),
            Fix("Grudge", "不来", "没人要", s => s.Grudge = SiteGrudge.None),
            Fix("NormalFewer ChallengeExtraPct", "0", "没人要", s => { s.NormalFewer = 0; s.ChallengeExtraPct = 0; }),
            Fix("Ref Ref.From Ref.To Ref.TargetPct", "照营地", "没人要", s => s.Ref = new SiteRefDays { From = SiteCfg.Cfg(c => c.RefDayScavFrom), To = SiteCfg.Cfg(c => c.RefDayScavTo), TargetPct = SiteCfg.Cfg(c => c.TargetScavPct) }),
            Fix("BoxTakenKey", "通用那一句", "没人要", s => s.BoxTakenKey = "nightrun.log.box_taken_tonight"),
            Fix("Board.Rooms", "照图算", "照图上从入口到撤离点最远的那条路算", null),
            Fix("Board.FocusXPct Board.FocusYPct", "50、50", "没人要", s => { s.Board.FocusXPct = 50; s.Board.FocusYPct = 50; }),
            Fix("Board.Unlock Board.UnlockId Board.UnlockKey", "没有门槛", "没人要", s => { s.Board.Unlock = SiteUnlock.None; s.Board.UnlockId = ""; s.Board.UnlockKey = ""; }),
            Fix("Ambush Ambush.Rooms Ambush.Sneak Ambush.Fight Ambush.Question Ambush.Pass Ambush.FightMin Ambush.FightMax Ambush.FightIsAmbush Ambush.ShowAs Ambush.TextKey", "不截击", "过道房要另写一种布局：以后开", s => s.Ambush = SiteAmbush.None()),
            Fix("Challenges", "空", "只在这个地点出的挑战：以后开", s => s.Challenges = new string[0]),
            Fix("Tonights", "空", "只在这个地点出的今晚情况：以后开", s => s.Tonights = new TonightKind[0]),
            Fix("Boss.Head", "照布局填", "难关房布局里有 R 或 B 就是它", null),
            Fix("Boss.Prize", "没有", "头奖要登一件长夜认得的装备", s => s.Boss.Prize = ""),
            Fix("Boss.PrizeKey Boss.ClearedKey", "照地点 id 填", "作者自己写键，会和别的记录撞上", s => { s.Boss.PrizeKey = "nightrun.prize_" + s.Id; s.Boss.ClearedKey = "nightrun.boss_cleared_" + s.Id; }),
            Fix("Board.DayOne", "假", "第 1 天必开的只有长夜自己的", s => s.Board.DayOne = false),
            Fix("Loot.BackpackPct", "0", "没人要", s => s.Loot.BackpackPct = 0),
            Fix("Loot.Purity Loot.RatMeat", "假", "没人要", s => { s.Loot.Purity = false; s.Loot.RatMeat = false; }),
            Fix("ExtraFromHoles", "假", "鼠洞没开给作者", s => s.ExtraFromHoles = false),
            Fix("CalmPeople", "假", "没人要", s => s.CalmPeople = false),
            Fix("ErraticPct", "0", "没人要", s => s.ErraticPct = 0),
            Fix("RepWaiver", "假", "只管卡特尔的那个模组设置", s => s.RepWaiver = false),
            Fix("Bring HouseRule", "没有", "没人要", s => { s.Bring = SiteBring.None(); s.HouseRule = SiteHouseRule.None(); }),
            Fix("TripItems", "空", "一趟专用的物品：以后开", s => s.TripItems = new string[0]),
            Fix("Zones", "整张图一块", "分块：以后开", s => s.Zones = new SiteZone[0]),
            Fix("Budget", "照手摆", "按预算摆人要另写名单：以后开", s => s.Budget = SiteBudget.Off()),

            Fix("RouteMapDef.AlertOrder", "空", "戒备升了不加人，和卡特尔散货点一样", null),
            Fix("RouteMapDef.Name", "图的 id", "只给日志看", null),
            Fix("RouteMapDef.Net", "真", "都是路网图", null),
            Fix("StationDef.Theme", "空", "主题房：以后开", null),
            Fix("StationDef.Zone StationDef.Vault", "空", "分块、另标最值钱的一间：以后开", null),
            Fix("LayoutGroup.Key LayoutGroup.Name LayoutGroup.Slug", "组名", "开发目录、截图用", null),
            Fix("LayoutGroup.Kind LayoutGroup.Danger LayoutGroup.Core LayoutGroup.Boss LayoutGroup.Layouts", "照用到它的第一站", "开发目录用", null),
            Fix("RoomLayout.BoxKinds RoomLayout.Dummies RoomLayout.Corridor RoomLayout.GateDoor RoomLayout.GateCarrier RoomLayout.GateCaptain RoomLayout.Origin RoomLayout.People RoomLayout.Chains RoomLayout.Switches RoomLayout.Fold RoomLayout.Slots", "空", "随机站位、按预算摆人、机关，没人要", null),
        };

        private static SiteFixed Fix(string to, string value, string why, Action<SiteDef> set) { return new SiteFixed { To = to, Value = value, Why = why, Set = set }; }







        public static SiteDef Read(string id, Dictionary<string, object> row, Func<string, bool> itemExists, List<string> bad, List<string> notes)
        {
            var d = new SiteDraft { ItemExists = itemExists };
            SiteDef s = d.Def;
            s.Id = id;
            object src;
            d.Source = s.Source = row.TryGetValue("source", out src) ? src as string : null;
            s.SourceName = "";
            s.Locals = "";
            s.AlarmChance = 0;
            s.GroundJunk = 0;
            s.Ambience = "";
            s.Look = SiteLookDefault;
            s.Board = new SiteBoard { Deck = SiteDeck.Lower, Sweep = false, Owner = "", Picture = NoPicture };
            s.Loot = new SiteLootDef
            {
                TierBasis = new[] { 6000, 3000, 900, 100 }, PerBox = new[] { 3, 4, 4 }, Junk = 0, CoreHot = 1, BossHot = 1, NormalTierPct = 75, BossBoxLess = 0,
                Classes = new Dictionary<string, HashSet<string>>(), Prices = new Dictionary<string, int>()
            };
            s.Boss = new SiteBoss { Head = "", HpExpert = 0, HpMaster = 0, Extras = new BossDrop[0], GunMods = new string[0], WhyKey = "" };
            foreach (SiteFixed f in Fixed) if (f.Set != null) f.Set(s);
            Site.Read(d, row, "");
            Finish(d);
            notes.AddRange(d.Notes);
            bad.AddRange(d.Bad);
            return d.Bad.Count == 0 ? s : null;
        }


        private static readonly SiteLook SiteLookDefault = (SiteLook)Enum.Parse(typeof(SiteLook), "Common");


        private static void Finish(SiteDraft d)
        {
            SiteDef s = d.Def;
            var used = new Dictionary<string, LayoutGroup>(StringComparer.Ordinal);
            var groups = new List<LayoutGroup>();
            var bossOnly = new Dictionary<string, bool>(StringComparer.Ordinal);
            bool boss = false;
            for (int m = 0; m < d.Maps.Count; m++)
            {
                RouteMapDef map = d.Maps[m];
                string at = "maps[" + m + "]";
                for (int k = 0; k < m; k++) if (map.Id != null && d.Maps[k].Id == map.Id) d.Fail(at + ".id：和 maps[" + k + "] 重名");
                int bosses = 0;
                for (int i = 0; map.Stations != null && i < map.Stations.Length; i++)
                {
                    StationDef st = map.Stations[i];
                    StationOption o = st.Options[0];
                    if (st.Boss) { boss = true; if (++bosses == 2) d.Fail(at + ".stations[" + i + "].boss：一张图最多一间难关房"); }
                    if (o.Group == null) continue;
                    List<RoomLayout> layouts;
                    if (!d.Rooms.TryGetValue(o.Group, out layouts)) { d.Fail(at + ".stations[" + i + "].rooms：没有叫 " + Show(o.Group) + " 的房间组"); continue; }
                    LayoutGroup g;
                    if (!used.TryGetValue(o.Group, out g))
                    {
                        used[o.Group] = g = new LayoutGroup { Key = o.Group, Name = o.Group, Slug = (s.Id + "-" + o.Group).Replace('.', '-'), Kind = o.Kind, Danger = o.Danger, Core = st.Core, Boss = st.Boss, Layouts = layouts.ToArray() };
                        groups.Add(g);
                        bossOnly[o.Group] = true;
                    }
                    bossOnly[o.Group] &= st.Boss;
                }
                for (int j = 0; map.Exits != null && j < map.Exits.Length; j++)
                {
                    string goods = map.Exits[j].Goods, key;
                    if (goods == null) continue;
                    if (d.ClassKey.TryGetValue(goods, out key)) map.Exits[j].Goods = key;
                    else d.Fail(at + ".exits[" + j + "].goods：loot.classes 里没有 " + Show(goods));
                }
            }
            foreach (string key in d.RoomOrder) if (!used.ContainsKey(key)) d.Note("rooms." + key + "：没有一站用它，没收这一组");
            s.Maps = d.Maps.ToArray();
            s.Groups = groups.ToArray();

            foreach (LayoutGroup g in groups)
                for (int i = 0; i < g.Layouts.Length; i++)
                {
                    int heads = 0;
                    foreach (string line in g.Layouts[i].Map)
                        foreach (char c in line)
                        {
                            MapChar mc = CharOf(c);
                            if (mc == null || !mc.BossOnly) continue;
                            if (!bossOnly[g.Key]) { d.Fail("rooms." + g.Key + "[" + i + "]：" + Show(d.Wrote(c).ToString()) + "（" + mc.Zh + "）"); break; }
                            if (c == 'b') continue;
                            heads++;
                            if (s.Boss.Head == "") s.Boss.Head = c.ToString();
                            else if (s.Boss.Head != c.ToString()) d.Fail("rooms." + g.Key + "[" + i + "]：一个地点的难关房头目只能是一种，R、B 都有");
                        }
                    if (heads > 1) d.Fail("rooms." + g.Key + "[" + i + "]：一间难关房里 R、B 合起来最多一个");
                }
            if (d.HasBoss && !boss) d.Fail("boss：没有一站写了 boss = true");
            if (d.JunkOdds > d.CommonOdds) d.Fail("loot.junk_pct：垃圾从常货的几率里扣，最多 " + d.CommonOdds / 100 + "（tier_basis 的第一个数除以 100）");
            if (d.HpPath != null && s.Boss.Head == "") d.Fail(d.HpPath + "：难关房的布局里没有 R、B，加的血没有人认");

            s.Loot.Table = null;
            bool full = true;
            string[] names = { "common", "good", "hot", "jackpot" };
            for (int k = 0; k < 4; k++)
            {
                if (d.Tiers[k] == null) { full = false; continue; }
                if (d.Tiers[k].Length == 0) { full = false; d.Fail("loot." + names[k] + "：一样都不剩，每档至少一样"); }
            }
            if (full) s.Loot.Table = new SiteLootTable(s.Id, d.Tiers[0], d.Tiers[1], d.Tiers[2], d.Tiers[3], d.Junk);
            var ids = new List<string>();
            foreach (object[] t in d.Tiers) if (t != null) for (int i = 0; i < t.Length; i += 2) ids.Add((string)t[i]);
            for (int i = 0; i < d.Junk.Length; i += 2) ids.Add((string)d.Junk[i]);
            var said = new HashSet<string>();
            foreach (string id in ids)
                if (said.Add(id) && !SiteLoot.Prices.ContainsKey(id) && !s.Loot.Prices.ContainsKey(id)) d.Fail("loot.prices：" + id + " 没有价，长夜的价目表里也没有");

            if (d.Bad.Count == 0) s.Board.Rooms = Depth(s.Maps);
        }


        private static int Depth(RouteMapDef[] maps)
        {
            int best = 1;
            foreach (RouteMapDef m in maps)
                for (int e = 0; e < m.Entries.Length; e++)
                {
                    Dictionary<int, int> far = SiteTrial.Walk(m, RouteNet.EntryRef(e));
                    foreach (KeyValuePair<int, int> kv in far) if (RouteNet.IsExit(kv.Key)) best = Math.Max(best, kv.Value - 1);
                }
            return best;
        }


        private static MapFoe FoeOf(SiteDraft d, object v, string at)
        {
            var s = v as string;
            MapFoe f = MapFoes.Named(s);
            if (f != null) return f;
            AuthorFoe theirs = ModFoes.Of(s);
            if (theirs != null) return theirs.Map;
            d.Fail(at + "：" + (s == null ? "要敌人的名字，给的是 " + Show(v) : s.IndexOf('.') >= 0 ? "没有收下 " + s + " 这个敌人" : "没有叫 " + s + " 的敌人；能写的是 " + string.Join("、", MapFoes.Names()) + "，或你登记的敌人 id"));
            return null;
        }

        private static void ReadLegend(SiteDraft d, object v, string at)
        {
            Dictionary<string, object> rows = Row(d, v, at);
            if (rows == null) return;
            foreach (KeyValuePair<string, object> kv in rows)
            {
                string where = at + "." + kv.Key;
                if (kv.Key.Length != 1 || char.IsSurrogate(kv.Key[0]) || char.IsControl(kv.Key[0]) || ModFoes.IsFoeChar(kv.Key[0])) { d.Fail(where + "：左边要正好一个字；表情符号在程序里占两个字，不行"); continue; }
                MapFoe f = FoeOf(d, kv.Value, where);
                if (f != null) d.Legend[kv.Key[0]] = f.Ch;
            }
        }


        private static string[] Translate(SiteDraft d, string[] map, string at)
        {
            var res = new string[map.Length];
            for (int y = 0; y < map.Length; y++)
            {
                char[] row = map[y].ToCharArray();
                for (int x = 0; x < row.Length; x++)
                {
                    char to;
                    if (d.Legend.TryGetValue(row[x], out to)) row[x] = to;
                    else if (ModFoes.IsFoeChar(row[x])) { d.Fail(at + "：第 " + y + " 行第 " + x + " 个字不认识（U+" + ((int)row[x]).ToString("X4") + "）"); return null; }
                }
                res[y] = new string(row);
            }
            return res;
        }

        private static void ReadPeople(SiteDraft d, object v, string at)
        {
            string[] words = { "scavengers", "thieves", "cartel", "mercs" };
            if (v is string && Array.IndexOf(words, (string)v) >= 0) { d.Def.People = (SitePeople)Enum.Parse(typeof(SitePeople), (string)v, true); return; }
            var all = v is string ? new object[] { v } : v is IDictionary ? null : v as IEnumerable;
            if (all == null) { d.Fail(at + "：要 " + string.Join("、", words) + "，或敌人的名字，给的是 " + Show(v)); return; }
            var sb = new StringBuilder();
            foreach (object o in all)
            {
                MapFoe f = FoeOf(d, o, at);
                if (f == null) continue;
                if (f.BossOnly || f.Def.Pest) { d.Fail(at + "：" + o + (f.BossOnly ? " 只许放在难关房" : " 照老鼠抄的，不能当增援")); continue; }
                sb.Append(f.Ch);
            }
            if (sb.Length == 0) { d.Fail(at + "：一个敌人都没有"); return; }
            d.Def.NameLocals(sb.ToString());
        }


        internal static List<AuthorFoe> FoesIn(SiteDef s)
        {
            var set = new SortedDictionary<char, AuthorFoe>();
            Action<string> look = row => { foreach (char ch in row) { AuthorFoe f = ModFoes.At(ch); if (f != null) set[ch] = f; } };
            look(s.Locals);
            foreach (LayoutGroup g in s.Groups) foreach (RoomLayout l in g.Layouts) foreach (string row in l.Map) look(row);
            return new List<AuthorFoe>(set.Values);
        }

        private static void ReadMaps(SiteDraft d, object v, string at)
        {
            foreach (KeyValuePair<string, Dictionary<string, object>> r in Rows(d, v, at))
            {
                d.Map = new RouteMapDef { Net = true, AlertOrder = new int[0] };
                Map.Read(d, r.Value, r.Key + ".");
                d.Map.Name = d.Map.Id;
                d.Maps.Add(d.Map);
            }
            if (d.Maps.Count == 0) d.Fail(at + "：至少一张图");
        }

        private static void ReadStations(SiteDraft d, object v, string at)
        {
            var list = new List<StationDef>();
            foreach (KeyValuePair<string, Dictionary<string, object>> r in Rows(d, v, at))
            {
                d.Station = new StationDef();
                d.Kind = null; d.Danger = 0; d.Group = null;
                Station.Read(d, r.Value, r.Key + ".");
                bool rest = d.Kind == RoomKind.Rest;
                if (rest && d.Group != null) d.Fail(r.Key + ".rooms：休整房没有布局，不写这一栏");
                if (rest && (d.Station.Core || d.Station.Boss)) d.Fail(r.Key + ".kind：核心房、难关房不能是休整房");
                if (d.Kind != null && !rest)
                {
                    if (d.Group == null && !r.Value.ContainsKey("rooms")) d.Fail(r.Key + ".rooms：必填，没写");
                    if (d.Danger == 0 && !r.Value.ContainsKey("danger")) d.Fail(r.Key + ".danger：必填，没写");
                }
                if (d.Station.Boss)
                {
                    if (d.Kind != null && d.Kind != RoomKind.Clear) d.Fail(r.Key + ".kind：难关房要写 clear");
                    if (d.Station.Core) d.Fail(r.Key + ".boss：不能又是核心房又是难关房");
                    d.Station.Side = true;
                }
                d.Station.Options = new[] { new StationOption(d.Kind ?? RoomKind.Clear, d.Danger, d.Group) };
                list.Add(d.Station);
            }
            if (list.Count == 0) d.Fail(at + "：至少一站");
            d.Map.Stations = list.ToArray();
        }

        private static void ReadLinks(SiteDraft d, object v, string at)
        {
            var list = new List<LinkDef>();
            foreach (KeyValuePair<string, Dictionary<string, object>> r in Rows(d, v, at))
            {
                d.LinkA = d.LinkB = 0;
                d.Link = new LinkDef(0, 0, EdgeKind.Normal);
                Link.Read(d, r.Value, r.Key + ".");
                int a = d.LinkA, b = d.LinkB;
                if (a < 0 && b < 0) d.Fail(r.Key + "：两头至少一头是房间");
                else if (a == b) d.Fail(r.Key + "：两头是同一站");
                LinkPath path = d.Link.Path;
                if (b < 0)
                {
                    int t = a; a = b; b = t;
                    path = path == LinkPath.VH ? LinkPath.HV : path == LinkPath.HV || path == LinkPath.Auto ? LinkPath.VH : path;
                }
                list.Add(new LinkDef(a, b, d.Link.Kind, path, d.Link.Mid));
            }
            if (list.Count == 0) d.Fail(at + "：至少一条线");
            d.Map.Links = list.ToArray();
        }

        private static void ReadRooms(SiteDraft d, object v, string at)
        {
            Dictionary<string, object> groups = Row(d, v, at);
            if (groups == null) return;
            if (groups.Count == 0) d.Fail(at + "：至少一组");
            foreach (KeyValuePair<string, object> g in groups)
            {
                if (g.Key.Length == 0) { d.Fail(at + "：组名不能是空的"); continue; }
                var list = new List<RoomLayout>();
                foreach (KeyValuePair<string, Dictionary<string, object>> r in Rows(d, g.Value, at + "." + g.Key))
                {
                    d.LayoutMap = null; d.LayoutHoles = 0; d.LayoutPatrols = null; d.LayoutPrivate = false;
                    Layout.Read(d, r.Value, r.Key + ".");
                    if (d.LayoutMap == null) continue;
                    if (d.LayoutMap.Length == 0 || d.LayoutMap[0].Length == 0) { d.Fail(r.Key + ".map：是空的"); continue; }
                    list.Add(new RoomLayout(d.LayoutHoles, d.LayoutPatrols, d.LayoutMap) { Private = d.LayoutPrivate });
                }
                if (list.Count == 0) d.Fail(at + "." + g.Key + "：至少一张布局");
                d.Rooms[g.Key] = list;
                d.RoomOrder.Add(g.Key);
            }
        }

        private static void ReadClasses(SiteDraft d, object v, string at)
        {
            Dictionary<string, object> rows = Row(d, v, at);
            if (rows == null) return;
            if (rows.Count == 0) d.Fail(at + "：至少一类");
            foreach (KeyValuePair<string, object> kv in rows)
            {
                Dictionary<string, object> r = Row(d, kv.Value, at + "." + kv.Key);
                if (r == null) { d.ClassKey[kv.Key] = kv.Key; continue; }
                d.ClassName = null; d.ClassItems = null;
                GoodsClass.Read(d, r, at + "." + kv.Key + ".");
                d.ClassKey[kv.Key] = d.ClassName ?? kv.Key;
                if (d.ClassName == null || d.ClassItems == null) continue;
                if (d.Def.Loot.Classes.ContainsKey(d.ClassName)) { d.Fail(at + "." + kv.Key + ".name：和另一类用了同一个名字 " + d.ClassName); continue; }
                d.ClassItems.RemoveWhere(id => !Known(d, id, at + "." + kv.Key + ".items"));
                if (d.ClassItems.Count == 0) d.Fail(at + "." + kv.Key + ".items：一样都不剩");
                d.Def.Loot.Classes[d.ClassName] = d.ClassItems;
            }
        }




        private static bool Known(SiteDraft d, string id, string at)
        {
            if (string.IsNullOrEmpty(id)) { d.Fail(at + "：物品 id 是空的"); return false; }
            if (d.ItemExists == null || d.ItemExists(id)) return true;
            d.Note(at + "：没有 " + id + " 这样东西，划掉");
            return false;
        }


        private const int MostWeight = 20000, MostItems = 50;

        internal const int MostGrid = 20, MostCells = 40;

        private static void Tier(SiteDraft d, object v, string at, int tier) { d.Tiers[tier] = Weights(d, v, at); }


        private static object[] Weights(SiteDraft d, object v, string at)
        {
            var list = new List<object>();
            long sum = 0;
            Counts(d, v, at, 1, (id, n) => { sum += n; if (Known(d, id, at)) { list.Add(id); list.Add(n); } });

            if (sum > MostWeight) d.Fail(at + "：份额加起来最多 " + MostWeight + "，现在是 " + sum);
            return list.ToArray();
        }

        private static void Counts(SiteDraft d, object v, string at, int min, Action<string, int> put)
        {
            var rows = v as IDictionary;
            if (rows == null) { d.Fail(at + "：要一张表（物品 id → 整数），给的是 " + Show(v)); return; }
            long sum = 0;
            foreach (DictionaryEntry e in rows)
            {
                string id = e.Key as string;
                if (string.IsNullOrEmpty(id)) { d.Fail(at + "：键要是物品 id，给的是 " + Show(e.Key)); continue; }
                Int(d, e.Value, at + "." + id, min, n => { sum += n; put(id, n); });
            }
            if (sum > int.MaxValue / 1024) d.Fail(at + "：加起来太大（" + sum + "）");
        }

        private static Dictionary<string, object> Row(SiteDraft d, object v, string at)
        {
            var r = v as Dictionary<string, object>;
            if (r == null) d.Fail(at + "：要一张表（Dictionary<string, object>），给的是 " + Show(v));
            return r;
        }


        private static List<KeyValuePair<string, Dictionary<string, object>>> Rows(SiteDraft d, object v, string at)
        {
            var list = new List<KeyValuePair<string, Dictionary<string, object>>>();
            var all = v is string || v is IDictionary ? null : v as IEnumerable;
            if (all == null) { d.Fail(at + "：要一串字典，给的是 " + Show(v)); return list; }
            int i = 0;
            foreach (object o in all)
            {
                string name = at + "[" + i++ + "]";
                Dictionary<string, object> r = Row(d, o, name);
                if (r != null) list.Add(new KeyValuePair<string, Dictionary<string, object>>(name, r));
            }
            return list;
        }

        private static void Text(SiteDraft d, object v, string at, Action<string> put)
        {
            var s = v as string;
            if (s == null) d.Fail(at + "：要字符串，给的是 " + Show(v));
            else if (s.Trim().Length == 0) d.Fail(at + "：是空的");
            else put(s);
        }

        private static void Texts(SiteDraft d, object v, string at, Action<string[]> put)
        {
            var all = v is string ? null : v as IEnumerable;
            var list = new List<string>();
            if (all != null) foreach (object o in all) { if (!(o is string)) { all = null; break; } list.Add((string)o); }
            if (all == null) d.Fail(at + "：要一串字符串，给的是 " + Show(v));
            else put(list.ToArray());
        }

        private static void Bool(SiteDraft d, object v, string at, Action<bool> put)
        {
            if (v is bool) put((bool)v); else d.Fail(at + "：要 true 或 false，给的是 " + Show(v));
        }

        private static void Int(SiteDraft d, object v, string at, int min, Action<int> put) { Int(d, v, at, min, int.MaxValue, put); }


        private static void Int(SiteDraft d, object v, string at, int min, int max, Action<int> put)
        {
            if (!(v is int) && !(v is long)) { d.Fail(at + "：要整数，给的是 " + Show(v)); return; }
            long n = v is int ? (int)v : (long)v;
            if (n < min || n > max) d.Fail(at + "：" + (max == int.MaxValue ? n < min ? "至少 " + min : "太大" : "要 " + min + " 到 " + max) + "，给的是 " + n);
            else put((int)n);
        }

        private static void Numbers(SiteDraft d, object v, string at, int count, Action<int[]> put)
        {
            var a = v as int[];
            if (a == null || a.Length != count) { d.Fail(at + "：要 " + count + " 个整数（int[]），给的是 " + Show(v)); return; }
            foreach (int n in a) if (n < 0) { d.Fail(at + "：不能是负数"); return; }
            put((int[])a.Clone());
        }


        private static void Ints(SiteDraft d, object v, string at, int width, Action<int[][]> put)
        {
            var all = v is string || v is int[] ? null : v as IEnumerable;
            var list = new List<int[]>();
            if (all != null)
                foreach (object o in all)
                {
                    var a = o as int[];
                    if (a == null || a.Length != width) { all = null; break; }
                    list.Add((int[])a.Clone());
                }
            if (all == null) d.Fail(at + "：要一串 int[]，每个 " + width + " 个数，给的是 " + Show(v));
            else put(list.ToArray());
        }

        private static void Word(SiteDraft d, object v, string at, Action<string> put, params string[] names)
        {
            var s = v as string;
            if (s != null && Array.IndexOf(names, s) >= 0) put(s); else d.Fail(at + "：只收 " + string.Join("、", names) + "，给的是 " + Show(v));
        }


        private static void Pick<T>(SiteDraft d, object v, string at, Action<T> put, params string[] names)
        {
            Word(d, v, at, s => put((T)Enum.Parse(typeof(T), s, true)), names);
        }

        private static void Pick<T>(SiteDraft d, object v, string at, Action<T> put, string[] names, T[] values)
        {
            Word(d, v, at, s => put(values[Array.IndexOf(names, s)]), names);
        }


        private static void End(SiteDraft d, object v, string at, Action<int> put)
        {
            var s = v as string;
            int n;
            if (s == null) { Int(d, v, at, 0, put); return; }
            if (s.Length > 1 && (s[0] == 'E' || s[0] == 'X') && s.Length < 4 && Digits(s.Substring(1)) && int.TryParse(s.Substring(1), out n))
            {
                if (s[0] == 'E' && n >= RouteNet.EntryBase - RouteNet.ExitBase) d.Fail(at + "：最多 10 个入口，给的是 " + s);
                else put(s[0] == 'E' ? RouteNet.EntryRef(n) : RouteNet.ExitRef(n));
            }
            else d.Fail(at + "：要站号，或 \"E0\"、\"X1\" 这样的，给的是 " + Show(v));
        }

        private static bool Digits(string s) { foreach (char c in s) if (c < '0' || c > '9') return false; return s.Length > 0; }


        internal static bool Plain(string s, bool dash)
        {
            if (string.IsNullOrEmpty(s)) return false;
            foreach (char c in s) if (!(c >= 'a' && c <= 'z' || c >= '0' && c <= '9' || c == '_' || dash && c == '-')) return false;
            return true;
        }

        internal static string Show(object v)
        {
            if (v == null) return "null";
            if (v is string) return "\"" + v + "\"";
            if (v is IConvertible) return Convert.ToString(v, System.Globalization.CultureInfo.InvariantCulture) + "（" + v.GetType().Name + "）";
            return v.GetType().Name;
        }




        internal static object Copy(object v)
        {
            var row = v as Dictionary<string, object>;
            if (row != null)
            {
                var d = new Dictionary<string, object>(StringComparer.Ordinal);
                foreach (KeyValuePair<string, object> kv in row) d[kv.Key] = Copy(kv.Value);
                return d;
            }
            var a = v as Array;
            if (a != null && a.Rank == 1 && a.GetType().GetElementType().IsValueType) return a.Clone();
            if (v is string[]) return ((string[])v).Clone();
            var other = v as IDictionary;
            if (other != null)
            {
                var d = new Dictionary<string, object>(StringComparer.Ordinal);
                foreach (DictionaryEntry e in other)
                {
                    if (!(e.Key is string)) return v;
                    d[(string)e.Key] = Copy(e.Value);
                }
                return d;
            }
            if (v is string || !(v is IEnumerable)) return v;
            var list = new List<object>();
            foreach (object o in (IEnumerable)v) list.Add(Copy(o));
            return list;
        }


        internal static void Print(StringBuilder sb, object v)
        {
            if (v == null) { sb.Append('-'); return; }
            var s = v as string;
            if (s != null) { sb.Append(s.Length).Append(':').Append(s); return; }
            var row = v as Dictionary<string, object>;
            if (row != null)
            {
                var keys = new List<string>(row.Keys);
                keys.Sort(StringComparer.Ordinal);
                sb.Append('{');
                foreach (string k in keys) { Print(sb, k); sb.Append('='); Print(sb, row[k]); sb.Append(','); }
                sb.Append('}');
                return;
            }
            var all = v as IEnumerable;
            if (all != null)
            {
                sb.Append('[');
                foreach (object o in all) { Print(sb, o); sb.Append(','); }
                sb.Append(']');
                return;
            }
            sb.Append(v.GetType().Name[0]).Append(Convert.ToString(v, System.Globalization.CultureInfo.InvariantCulture));
        }

        private static SiteSection Sec(string name, string zh, string en, params SiteField[] fields) { return new SiteSection { Name = name, Zh = zh, En = en, Fields = fields }; }
        private static SiteField Must(string name, string to, string zh, string en, Action<SiteDraft, object, string> read) { return new SiteField { Name = name, To = to, Zh = zh, En = en, Must = true, Read = read }; }
        private static SiteField Opt(string name, string to, string zh, string en, Action<SiteDraft, object, string> read) { return new SiteField { Name = name, To = to, Zh = zh, En = en, Read = read }; }


        public static Dictionary<string, string> Help()
        {
            var d = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (SiteSection s in Sections)
            {
                string pre = PathOf(s);
                foreach (SiteField f in s.Fields) d[pre + f.Name] = (f.Must ? "必填：" : "") + f.Zh + " | " + (f.Must ? "Required: " : "") + f.En;
            }
            foreach (MapChar c in MapChars) if (c.Open) d["map_char:" + c.Ch] = c.Zh + " | " + c.En;
            return d;
        }


        public static string PathOf(SiteSection s)
        {
            if (s == Site) return "";
            return (s == Station || s == Link || s == Exit ? "maps." : "") + s.Name + ".";
        }
    }
}
