using System;
using System.Collections;
using System.Collections.Concurrent;
using System.Collections.Generic;

namespace NightRun.Rules
{
    using Row = Dictionary<string, object>;


    public sealed class LockLayer
    {
        public int Least, Most;

        public readonly int[] Goods = new int[5];

        public string[] Items = new string[0];
    }


    public sealed class LockedBoxKind
    {

        public const int MostLayers = 2;

        public const string PlainPicture = "nr_crate_target";

        public readonly string Id, Source, Label;
        public string Name { get; internal set; }
        public string Picture { get; internal set; }
        public LockLayer[] Layers { get; internal set; }

        public int PerAp { get; internal set; }

        public string Screwdriver { get; internal set; }
        public string Cutter { get; internal set; }

        public int WrongRuin { get; internal set; }
        public int PryRuin { get; internal set; }

        public int PryAp { get; internal set; }
        public int PryChance { get; internal set; }

        public int Noise { get; internal set; }
        internal Action<Row> OnStep, OnOpen, OnWrong, OnPry, OnTake;

        internal string What { get { return Source + " 的 " + Label; } }

        internal LockedBoxKind(string source, string label)
        {
            Id = source + ":" + label; Source = source; Label = label;
            Picture = PlainPicture; PerAp = 2; Screwdriver = "screwdriver"; Cutter = Alarms.WireCutterId;
            WrongRuin = PryRuin = PryChance = 50; PryAp = 2; Noise = 6;
        }


        internal LockBoard Board(ulong seed, int layer)
        {
            LockLayer l = Layers[layer];
            return _boards.GetOrAdd(Placements.Mix(seed, (ulong)layer + 1), s => LockBoard.Make(s, layer < Layers.Length - 1, Layers.Length > 1, l.Least, l.Most));
        }

        private readonly ConcurrentDictionary<ulong, LockBoard> _boards = new ConcurrentDictionary<ulong, LockBoard>();
    }


    internal static class LockedBoxFields
    {
        private const int MostGoods = 20;
        private static readonly string[] Tiers = { "any", "common", "good", "hot", "jackpot" };

        private sealed class Field
        {
            internal string Name, Zh, En;
            internal bool Must;

            internal Func<LockedBoxKind, object, string> Read;
        }

        private static readonly Field[] All =
        {
            Must("name", "名字，字表键；拆解盘窗口的标题也是它", "Name, a localization key; also the title of the panel window", (k, v) => Text(v, s => k.Name = s)),
            Must("layers", "几层锁，从外到里，1 或 2 层，一层一个字典：steps 是 [最少, 最多] 步，2 到 10；goods 是开了抽几件：any 照普通箱子的几率、common 常货、good 好货、hot 抢手货、jackpot 头彩，货从这间房的货表抽；items 是一定有的东西，物品 id 的一串。goods、items 都能不写。两层时外面一层是螺丝压着的检修盖板，没有电；最里面一层是接着电池的红锁",
                "Layers of locks from outside in, 1 or 2, one dictionary each: steps is [fewest, most] steps, 2 to 10; goods says how many items it rolls when opened: any uses the odds of an ordinary container, common, good, hot and jackpot take that tier, all from the room's loot table; items is a list of item ids that are always there. goods and items can both be left out. With two layers the outer one is an access panel held by screws, without power; the innermost is the red lock wired to a battery", Layers),
            Opt("picture", "箱子的图，写一个图名，找图的办法同 register_ground 的 picture；不写是长夜的红箱子", "Picture of the box: one name, looked up the same way as picture in register_ground; the built-in red chest by default", (k, v) => Text(v, s => k.Picture = s)),
            Num("steps_per_ap", "1 点行动点能拆几下，1 到 6，不写是 2。没用完的只在这一回合里有效", "Steps you get for 1 AP, 1 to 6, default 2. Unused ones are lost at the end of the turn", 1, 6, (k, n) => k.PerAp = n),
            Opt("screwdriver", "拧螺丝、取下红锁要带着的东西，物品 id，不写是 screwdriver（要它时带零件整理器也算）；写 \"\" 是不用带", "Item you need for screws and for the red lock, default screwdriver (a parts organizer also counts for it); \"\" for none", (k, v) => Tool(v, s => k.Screwdriver = s)),
            Opt("wire_cutter", "剪线要带着的东西，物品 id，不写是 wire_cutter（要它时带绕线器也算）；写 \"\" 是不用带", "Item you need for wires, default wire_cutter (a wire spooler also counts for it); \"\" for none", (k, v) => Tool(v, s => k.Cutter = s)),
            Num("wrong_ruin", "拆错时这一层的货毁百分之几，单数往多毁，不写是 50", "Percent of this layer's items destroyed by a mistake, rounded up, default 50", 0, 100, (k, n) => k.WrongRuin = n),
            Num("pry_ruin", "撬开时这一层的货毁百分之几，单数往多毁，不写是 50", "Percent of this layer's items destroyed by prying it open, rounded up, default 50", 0, 100, (k, n) => k.PryRuin = n),
            Num("pry_ap", "撬棍撬一次几点行动点，1 到 9，不写是 2", "AP for one try with a crowbar, 1 to 9, default 2", 1, 9, (k, n) => k.PryAp = n),
            Num("pry_chance", "撬一次几成撬得开，百分数，不写是 50；写 0 是不能撬", "Percent chance that one try opens it, default 50; 0 means it cannot be pried", 0, 100, (k, n) => k.PryChance = n),
            Num("noise", "拆错、撬一次响几格，0 到 20，不写是 6：和撬棍撬锁一样，没发现你的人听见了警觉条涨一截；0 没声音", "Tiles a mistake or a try with the crowbar can be heard, 0 to 20, default 6: like prying a lock, people who have not noticed you raise the alertness bar; 0 is silent", 0, 20, (k, n) => k.Noise = n),
            Fn("on_step", "拆下来一块以后叫一次；ctx 里 part 是拆的什么：screw、wire、battery、lock、cover", "Called after each part comes off; part in ctx says which: screw, wire, battery, lock or cover", (k, f) => k.OnStep = f),
            Fn("on_open", "一层开了以后叫一次；ctx 里 how 是怎么开的：clean 拆开的、wrong 拆错弹开的、pry 撬开的", "Called after a layer opens; how in ctx is clean, wrong (sprung by a mistake) or pry", (k, f) => k.OnOpen = f),
            Fn("on_wrong", "拆错以后叫一次，在 on_open 前面", "Called after a mistake, before on_open", (k, f) => k.OnWrong = f),
            Fn("on_pry", "撬棍撬一次叫一次，撬没撬开都叫；ctx 里 opened 是撬没撬开", "Called after each try with the crowbar; opened in ctx says whether it worked", (k, f) => k.OnPry = f),
            Fn("on_take", "从箱子里拿走一件原来的货叫一次，叠到身上同样的东西上也叫；放回去再拿，再叫一次。ctx 里 item 是它的物品 id。这个函数里只有 look、trip_get、trip_set、route_note、get_state、set_state、drop_state、tell", "Called when one of its items is taken out, including when it is stacked onto one you carry, and again if it is put back and taken once more. item in ctx is the item id. This function only gets look, trip_get, trip_set, route_note, get_state, set_state, drop_state and tell", (k, f) => k.OnTake = f),
        };

        private static Field Must(string name, string zh, string en, Func<LockedBoxKind, object, string> read) { return new Field { Name = name, Zh = zh, En = en, Must = true, Read = read }; }
        private static Field Opt(string name, string zh, string en, Func<LockedBoxKind, object, string> read) { return new Field { Name = name, Zh = zh, En = en, Read = read }; }
        private static Field Num(string name, string zh, string en, int lo, int hi, Action<LockedBoxKind, int> put)
        {
            return Opt(name, zh, en, (k, v) =>
            {
                int? n = ModRegistry.Whole(v);
                if (n == null || n < lo || n > hi) return "要 " + lo + " 到 " + hi + " 的整数";
                put(k, n.Value);
                return null;
            });
        }
        private static Field Fn(string name, string zh, string en, Action<LockedBoxKind, Action<Row>> put)
        {
            return Opt(name, zh, en, (k, v) => { var f = v as Action<Row>; if (f == null) return "要一个 Action<Dictionary<string, object>>"; put(k, f); return null; });
        }

        private static string Text(object v, Action<string> put)
        {
            var s = v as string;
            if (string.IsNullOrEmpty(s)) return "要一个不空的字符串";
            put(s);
            return null;
        }

        private static string Tool(object v, Action<string> put)
        {
            var s = v as string;
            if (s == null || s.IndexOf(',') >= 0) return "要一个物品 id";
            put(s);
            return null;
        }

        private static string Layers(LockedBoxKind k, object v)
        {
            var all = v is string || v is IDictionary ? null : v as IEnumerable;
            var l = new List<LockLayer>();
            if (all != null) foreach (object o in all)
            {
                Row r = ModRegistry.Table(o);
                LockLayer layer = r == null ? null : new LockLayer();
                string bad = layer == null ? "一层要一个字典" : Layer(layer, r);
                if (bad != null) return "第 " + (l.Count + 1) + " 层：" + bad;
                l.Add(layer);
            }
            if (l.Count < 1 || l.Count > LockedBoxKind.MostLayers) return "要 1 到 " + LockedBoxKind.MostLayers + " 层";
            k.Layers = l.ToArray();
            return null;
        }

        private static string Layer(LockLayer l, Row r)
        {
            foreach (string name in r.Keys) if (name != "steps" && name != "goods" && name != "items") return "没有 " + name + " 这一栏";
            object v;
            var steps = r.TryGetValue("steps", out v) ? v as int[] : null;
            if (steps == null || steps.Length != 2 || steps[0] < LockBoard.LeastSteps || steps[1] > LockBoard.MostSteps || steps[0] > steps[1])
                return "steps 要 [最少, 最多] 两个整数，" + LockBoard.LeastSteps + " 到 " + LockBoard.MostSteps;
            l.Least = steps[0]; l.Most = steps[1];
            if (r.TryGetValue("goods", out v))
            {
                Row goods = ModRegistry.Table(v);
                if (goods == null) return "goods 要一张表";
                int sum = 0;
                foreach (KeyValuePair<string, object> kv in goods)
                {
                    int at = Array.IndexOf(Tiers, kv.Key);
                    int? n = ModRegistry.Whole(kv.Value);
                    if (at < 0 || n == null || n < 0 || n > MostGoods) return "goods 只收 " + string.Join("、", Tiers) + "，每样 0 到 " + MostGoods;
                    sum += l.Goods[at] = n.Value;
                }
                if (sum > MostGoods) return "goods 加起来最多 " + MostGoods + " 件";
            }
            if (!r.TryGetValue("items", out v)) return null;
            var items = v as string[];
            if (items == null || items.Length > MostGoods || Array.Exists(items, string.IsNullOrEmpty)) return "items 要一串物品 id，最多 " + MostGoods + " 件";
            l.Items = (string[])items.Clone();
            return null;
        }


        internal static Dictionary<string, string> Help()
        {
            var d = new Dictionary<string, string>();
            foreach (Field f in All) d[f.Name] = (f.Must ? "（必填）" : "") + f.Zh + " | " + (f.Must ? "(required) " : "") + f.En;
            return d;
        }


        internal static LockedBoxKind Read(string source, string label, Row row)
        {
            var k = new LockedBoxKind(source, label);
            row = row ?? new Row();
            foreach (string name in row.Keys) if (Array.Find(All, f => f.Name == name) == null) ModRegistry.Say(k.What, "没有 " + name + " 这一栏，不看它");
            foreach (Field f in All)
            {
                object v;
                if (!row.TryGetValue(f.Name, out v) && !f.Must) continue;
                string bad = f.Read(k, v);
                if (bad == null) continue;
                ModRegistry.Say(k.What, f.Name + " " + bad + (f.Must ? "，整条不收" : "，当没写"));
                if (f.Must) return null;
            }
            return k;
        }
    }
}
