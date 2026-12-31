using System;
using System.Collections.Generic;
using NightRunBuiltIn;

namespace NightRun.Rules
{
    using Row = Dictionary<string, object>;
    using static NightRun.Rules.FieldRows<NightRun.Rules.TurretPartDef>;
    using static NightRun.Rules.FieldRead;


    public sealed class TurretNode
    {

        public readonly string Text;
        public readonly int Max;

        public readonly int Step;

        public readonly UpgradeNeed[] Cost;
        internal TurretNode(string text, int max, int step, UpgradeNeed[] cost) { Text = text; Max = max; Step = step; Cost = cost; }
    }





    public sealed class TurretPartDef
    {
        public readonly string Source, Id;
        internal string What { get { return Source + " 的炮塔零件 " + Id; } }


        public int W { get; internal set; }
        public int H { get; internal set; }


        public string Arm { get; internal set; }

        public int Ap { get; internal set; }

        internal int Presses;
        internal Row Button;

        internal readonly List<ActDef> Buttons = new List<ActDef>();
        internal Func<Row, object> Act, Numbers, Ahead, Line;

        public AllyText BoostLine { get; internal set; }


        public int Prot { get; internal set; }
        public int Eff { get; internal set; }
        public int Dur { get; internal set; }
        public int Temp { get; internal set; }


        internal Row Gives;
        internal Func<Row, object> GivesAt;

        public int NextAp { get; internal set; }
        public int NextBoost { get; internal set; }


        public int MaxLevel { get; internal set; }
        public int DurPerLevel { get; internal set; }

        public AllyText LevelLine { get; internal set; }
        internal Func<Row, object> Lines;


        public TurretNode[] Nodes { get; internal set; }


        public int Price { get; internal set; }
        public string[] Types { get; internal set; }
        internal Func<Row, object> Desc;

        internal TurretPartDef(string source, string id) { Source = source; Id = id; }


        public string Sprite { get { return Id.Replace('.', '_'); } }
        public string Text { get { return "nightrun.item." + Id.Substring("nightrun.".Length); } }

        public bool IsOwn { get { return Source == GunRegistry.BuiltInSource; } }
        public bool IsWeapon { get { return Button != null; } }
        public bool IsArmor { get { return Dur > 0; } }
        public int DurAt(int level) { return Dur + DurPerLevel * Math.Max(0, Math.Min(MaxLevel, level)); }


        public string ArmName { get { return (string)Button["name"]; } }

        internal string Key { get { return Arm ?? Id; } }

        internal int FitsBase { get { return W > 1 && H > 1 ? TurretParts.GridW / W * (TurretParts.GridH / H) : TurretParts.GridW * TurretParts.GridH / (W * H); } }
        internal int Fits { get { return TurretParts.MostCells / (W * H); } }




        private object Ask(string field, Func<Row, object> f, Row facts)
        {
            AuthorCalls.Enter();
            try { return SiteFields.Copy(f(facts)); }
            catch (Exception e) { if (ModRegistry.First(What + field)) ModRegistry.Say(What, field + " 出错，当没写：" + e.GetType().Name + " " + e.Message); return null; }
            finally { AuthorCalls.Leave(); }
        }


        internal Dictionary<string, int> GivesOf(int level)
        {
            Row r = GivesAt != null ? ModRegistry.Table(Ask("gives", GivesAt, new Row { { "level", level } })) : Gives;
            var d = new Dictionary<string, int>(StringComparer.Ordinal);
            string bad = r != null ? TurretPartFields.Ints(r, TurretPartFields.Given, (k, n) => d[k] = n) : null;
            if (bad != null && ModRegistry.First(What + "gives 读")) ModRegistry.Say(What, "gives 交回的" + bad);
            return d;
        }


        internal int[] Data(TurretArm a, RulesConfig c)
        {
            var levels = new int[4];
            var gains = new int[4];
            for (int i = 0; i < 4; i++) { levels[i] = a.Part.NodeLevel(i); gains[i] = a.Part.Gain(i); }
            var l = new List<int> { a.Ap };
            object got = Numbers == null ? new int[0] : Ask("data", Numbers, new Row
            {
                { "ap", a.Ap }, { "level", a.Part.Level }, { "boosts", a.Boosts }, { "levels", levels }, { "gains", gains },
                { "caliber", (Func<Row, Row>)(x => Caliber(AuthorCalls.Num(x, "caliber", 0), c)) },
            });
            var more = got as int[];
            if (more != null) l.AddRange(more);
            if (more != null && (Presses == 0 || Presses < l.Count && l[Presses] > 0)) return l.ToArray();
            if (got != null && ModRegistry.First(What + "data 读")) ModRegistry.Say(What, more == null ? "data 要交回 int[]，这一件没有按钮" : "presses 指的那个数没有，或者不到 1，这一件没有按钮");
            return null;
        }


        private static Row Caliber(int caliber, RulesConfig c)
        {
            CaliberStats s;
            return Calibers.Builtin(caliber, c, out s) ? new Row { { "damage", s.Damage }, { "recoil", Weapons.RecoilWaterFor(c, caliber) } } : new Row();
        }


        public AllyText LineOf(int[] data) { return Line != null ? AllyFields.Line(Ask("line", Line, new Row { { "data", data.Clone() } })) : null; }


        public List<AllyText> LinesOf(int level)
        {
            var l = new List<AllyText>();
            var many = Lines != null ? Ask("lines", Lines, new Row { { "level", level } }) as System.Collections.IEnumerable : null;
            if (many != null) foreach (object o in many) { AllyText t = AllyFields.Line(o); if (t != null) l.Add(t); }
            return l;
        }


        public AllyText DescOf(TurretPart p) { return Desc != null ? AllyFields.Line(Ask("desc", Desc, new Row { { "levels", p.Nodes.Clone() } })) : null; }


        internal IEnumerable<Row> AheadOf(Row at)
        {
            var many = Ask("ahead", Ahead, at) as System.Collections.IEnumerable;
            if (many != null) foreach (object o in many) { Row r = ModRegistry.Table(o); if (r != null) yield return r; }
        }
    }


    internal static class TurretPartFields
    {

        internal const string Gain = "gain", Most = "most", Save = "save_pct", Move = "move";
        internal static readonly string[] Given = { Gain, Most, Save, Move };
        private const string Ask = "Func<Dictionary<string, object>, object>";

        private static readonly FieldTable<TurretPartDef> Table = new FieldTable<TurretPartDef>(
            Must("size", "横着放占几格：{ w, h }，和物品的形状一样", "Cells it takes lying flat: { w, h }, same as the item's shape", (d, v) =>
                Ints(v, new[] { "w", "h" }, (k, n) => { if (k == "w") d.W = n; else d.H = n; }) ?? (d.W < 1 || d.H < 1 || d.W > TurretParts.GridW || d.H > TurretParts.GridH ? "w、h 各要 1 到 " + TurretParts.GridW : null)),
            Ours(Opt("arm", "按钮、状态变量用的短名", "Short name", (d, v) => Text(v, s => d.Arm = s))),
            Key("ap", "武器零件用一次几点电，不写是 1；同一件一回合每再用一次多 1 点", "AP per use of a weapon part, 1 by default; each further use in the same turn costs 1 more", (d, v) => Int(v, 1, 99, n => d.Ap = n)),
            Key("button", "写了就是武器零件，还要写 act。它的按钮：栏同 register_action，who、ap、state 不用写。写成函数的栏多收一项 part：no 第几件、data 它那串数、used 这回合用过几次",
                "Makes it a weapon part; needs act too. Its button: same fields as register_action, without who, ap and state. Functions also get part: no, data (its numbers), used (uses this turn)",
                (d, v) => (d.Button = ModRegistry.Table(v)) == null ? "要一张按钮的栏目表" : null),
            Key("act", "按下去做什么：一个函数，收的同 register_action 的函数，多一项 part（同 button）。交回 false 或叫了 refuse 是没做成，退点、不算用过",
                "What the button does: a function given the same ctx as register_action plus part (as in button). Return false, or call refuse, if nothing happened: the AP is refunded", (d, v) => (d.Act = v as Func<Row, object>) == null ? "要一个 " + Ask : null),
            Fn<Func<Row, object>>("data", "武器零件的一串数：一个函数，收 ap、boosts 挨着几件增效件、level 升到几级、levels 和 gains 升级图四格各几级和各加了多少、caliber（函数，写 caliber = 口径，交回 damage、recoil），交回 int[]。用的时候在 part 的 data 里，排在“几点电”后面",
                "The numbers of a weapon part: a function given ap, boosts (adjacent boosters), level, levels and gains (upgrade nodes) and caliber (a function: caliber = number, returns damage and recoil); return int[]. They follow the AP cost in part's data",
                Ask, (d, f) => d.Numbers = f),
            Opt("presses", "data 里第几个数是“按几下算用一次”，不写是按一下算一次", "Index in data of how many presses count as one use; by default every press counts", (d, v) => Int(v, 1, 99, n => d.Presses = n)),
            Fn<Func<Row, object>>("ahead", "还没放下、指着一格时画从那一格够得到哪里：一个函数，收 cell、part、line（同按钮的函数），交回一串 {x, y, soft}", "Cells it could reach from the cell being pointed at while placing: a function given cell, part and line; return a list of {x, y, soft}", Ask, (d, f) => d.Ahead = f),
            Fn<Func<Row, object>>("line", "提示框里它的一行：一个函数，收 data，交回 [字表键, 数…]", "Its tooltip line: a function given data; return [key, numbers...]", Ask, (d, f) => d.Line = f),
            Opt("boost_line", "挨着增效件时强在哪，写在增效件的提示框里：字表键，或 [字表键, 数…]", "What an adjacent booster adds, shown on the booster: a localization key, or [key, numbers...]", (d, v) => (d.BoostLine = AllyFields.Line(v)) == null ? "要字表键，或 [字表键, 数…]" : null),
            Opt("armor", "装甲零件：{ prot 防护, eff 效率百分之几, dur 满耐久, temp 临时生命 }", "An armor part: { prot, eff (percent), dur, temp }", (d, v) =>
                Ints(v, new[] { "prot", "eff", "dur", "temp" }, (k, n) => { if (k == "prot") d.Prot = n; else if (k == "eff") d.Eff = n; else if (k == "dur") d.Dur = n; else d.Temp = n; })),
            Opt("gives", "给炮塔加多少：{ gain 每回合多抽几点, most 多攒几点, save_pct 抽电省百分之几, move 1 点电走几格（几件里取最大的） }，或一个函数，收 level，交回这样一张表", "What it adds to the turret: { gain, most, save_pct, move (cells per AP; the highest part counts) }, or a function given level that returns such a table", (d, v) =>
                (d.GivesAt = v as Func<Row, object>) != null ? null : Ints(v, Given, (k, n) => (d.Gives = d.Gives ?? new Row())[k] = n)),
            Opt("next", "给挨着的每件武器零件：{ ap 少花几点（最少花 1 点）, boost 算几件增效件 }。升过一级的斜着也算挨着", "What it gives each adjacent weapon part: { ap (AP saved, at least 1 is paid), boost (counts as this many boosters) }. Diagonals count once it is upgraded", (d, v) =>
                Ints(v, new[] { "ap", "boost" }, (k, n) => { if (k == "ap") d.NextAp = n; else d.NextBoost = n; })),
            Opt("levels", "拖普通电子元件上去最多升几级，不写不能升", "Highest level reached by dragging common electronics onto it; none by default", (d, v) => Int(v, 1, 9, n => d.MaxLevel = n)),
            Opt("level_dur", "装甲零件每级多几点耐久", "Durability an armor part gains per level", (d, v) => Int(v, 0, 999, n => d.DurPerLevel = n)),
            Opt("level_line", "升一级多什么，提示框里那一行：字表键，或 [字表键, 数…]", "Tooltip line for what a level adds: a localization key, or [key, numbers...]", (d, v) => (d.LevelLine = AllyFields.Line(v)) == null ? "要字表键，或 [字表键, 数…]" : null),
            Fn<Func<Row, object>>("lines", "提示框里别的几行：一个函数，收 level，交回一串 [字表键, 数…]", "Further tooltip lines: a function given level; return a list of [key, numbers...]", Ask, (d, f) => d.Lines = f),
            Ours(Opt("nodes", "升级图四格：[字表键, 最多几级, 每级加多少, 每级要的料]", "The four upgrade nodes", Nodes)),
            Ours(Opt("price", "价钱", "Price", (d, v) => Int(v, 1, 99999, n => d.Price = n))),
            Ours(Opt("types", "原版的物品类别", "Vanilla item types", (d, v) => Texts(v, l => d.Types = l))),
            Ours(Fn<Func<Row, object>>("desc", "说明跟着升级换：收 levels，交回 [字表键, 数…]", "Description that changes with upgrades", Ask, (d, f) => d.Desc = f)));


        internal static string Ints(object v, string[] names, Action<string, int> put)
        {
            Row r = ModRegistry.Table(v);
            if (r == null) return "要一张表，收 " + string.Join("、", names);
            foreach (KeyValuePair<string, object> kv in r)
            {
                int? n = ModRegistry.Whole(kv.Value);
                if (Array.IndexOf(names, kv.Key) < 0) return "没有 " + kv.Key + "，只收 " + string.Join("、", names);
                if (n == null || n < 0) return kv.Key + " 要 0 以上的整数";
                put(kv.Key, n.Value);
            }
            return null;
        }

        private static string Nodes(TurretPartDef d, object v)
        {
            d.Nodes = Array.ConvertAll((object[][])v, x => new TurretNode((string)x[0], (int)x[1], (int)x[2], UpgradeCost.Read(x[3])));
            return null;
        }


        internal static Dictionary<string, string> Help() { return Table.Help(); }


        internal static TurretPartDef Read(string source, string id, Row row)
        {
            var d = new TurretPartDef(source, id) { Ap = 1 };
            if (!Table.Read(d, row ?? new Row(), FieldLog.Say(source, d.What))) return null;
            if (!d.IsWeapon)
            {
                if (d.Act != null) ModRegistry.Say(d.What, "写了 act 没写 button，当不是武器零件收下");
                return d;
            }
            if (d.Act == null) { ModRegistry.Say(d.What, "写了 button 要写 act，整条不收"); return null; }
            return TurretButton.Make(d) ? d : null;
        }
    }
}
