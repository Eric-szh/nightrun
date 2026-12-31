using System;
using System.Collections;
using System.Collections.Generic;

namespace NightRun.Rules
{
    using Row = Dictionary<string, object>;
    using static NightRun.Rules.FieldRead;


    public sealed class UpgradeTreeDef
    {
        internal readonly string Source, Name;
        public string Id { get { return Source + ":" + Name; } }
        internal string What { get { return Source + " 的升级树 " + Name; } }
        internal string Item;

        public string Title;
        internal UpgradeTreeDef(string source, string name) { Source = source; Name = name; }

        private static readonly FieldTable<UpgradeTreeDef> Table = new FieldTable<UpgradeTreeDef>(
            FieldRows<UpgradeTreeDef>.Must("item", "哪件物品，写物品 id", "The item, by item id", (d, v) => Text(v, s => d.Item = s)),
            FieldRows<UpgradeTreeDef>.Must("title", "窗口的名字，字表键", "Window title, a localization key", (d, v) => Text(v, s => d.Title = s)));

        internal static Dictionary<string, string> Help() { return Table.Help(); }

        internal static UpgradeTreeDef Read(string source, string name, Row row)
        {
            var d = new UpgradeTreeDef(source, name);
            return Table.Read(d, row ?? new Row(), FieldLog.Say(source, d.What)) ? d : null;
        }
    }


    public sealed class UpgradeDef
    {
        public readonly string Source, Name;
        public string Id { get { return Source + ":" + Name; } }
        internal string What { get { return Source + " 的升级 " + Name; } }

        internal string Tree;

        public string Text;
        public AllyText Desc;

        private string _item = UpgradeCost.Common;
        private UpgradeNeed[] _list;

        public int Need = 1, Levels = 1;

        public UpgradeNeed[] Cost { get { return _list ?? new[] { new UpgradeNeed(_item, Need) }; } }
        public int Total { get { return UpgradeCost.Sum(Cost) * Levels; } }

        internal readonly List<List<Before>> After = new List<List<Before>>();

        public string Fork;

        internal string ForkText;
        public int Col;
        public float Row;

        public BoardKind Board;
        internal Action<Row> OnUpgrade;


        internal struct Before { internal string Id; internal int Level; }


        public bool Follows(UpgradeDef u) { return After.Exists(any => any.Exists(b => b.Id == u.Id)); }

        internal UpgradeDef(string source, string name) { Source = source; Name = name; }

        private static readonly FieldTable<UpgradeDef> Table = new FieldTable<UpgradeDef>(
            FieldRows<UpgradeDef>.Must("name", "名字，字表键", "Name, a localization key", (d, v) => Text(v, s => d.Text = s)),
            FieldRows<UpgradeDef>.Opt("desc", "说明，字表键，或 [字表键, 数…]", "Description: a localization key, or [key, numbers...]", (d, v) => (d.Desc = AllyFields.Line(v)) == null ? "要字表键，或 [字表键, 数…]" : null),
            FieldRows<UpgradeDef>.Opt("material", "用什么料：common 普通电子元件（不写是它）、rare 稀有、hypertech 超科技，或任何物品 id；要两样的写成一串 [[物品, 几个], …]，写了一串就不看 need",
                "What it takes: common electronics (default), rare, hypertech, or any item id; for two materials write [[item, count], ...], which replaces need", ReadMaterial),
            FieldRows<UpgradeDef>.Opt("need", "每级几个，1 到 20，不写是 1", "How many per level, 1 to 20, default 1", (d, v) => Int(v, 1, 20, n => d.Need = n)),
            FieldRows<UpgradeDef>.Opt("levels", "几级，1 到 20，不写是 1", "How many levels, 1 to 20, default 1", (d, v) => Int(v, 1, 20, n => d.Levels = n)),
            FieldRows<UpgradeDef>.Key("after", "接在哪几格后面，都够了才能升：一串格名，要升满；只要几级的写 { upgrade, level }；几格里有一格够就行的，把那几格再写成一串。别的模组的格写 \"模组id:格名\"；不写是一开始就能升",
                "What it comes after; all are required: a list of upgrade names, each at its top level. Write { upgrade, level } to ask for fewer levels, and a nested list where any one of several is enough. Other mods' upgrades are \"mod_id:name\"; without this it is open from the start", ReadAfter),
            FieldRows<UpgradeDef>.Opt("fork", "岔口名：写一样的几格只有一格起作用，店里能换。接别的模组的岔口写 \"模组id:岔口名\"", "Fork name: of the upgrades sharing it only one works, and it can be changed in the shop. Another mod's fork is \"mod_id:name\"", (d, v) => Text(v, s => d.Fork = AllyDef.Full(d.Source, s))),
            FieldRows<UpgradeDef>.Opt("fork_name", "写在岔口框上的字，字表键；同一个岔口里一格写了就行，不写是“仅一项生效”", "Text on the fork's frame, a localization key; one of its upgrades is enough, default \"Only one active\"", (d, v) => Text(v, s => d.ForkText = s)),
            FieldRows<UpgradeDef>.Opt("col", "画在第几列，0 到 5，不写是 0", "Column it is drawn in, 0 to 5, default 0", (d, v) => Int(v, 0, 5, n => d.Col = n)),
            FieldRows<UpgradeDef>.Opt("row", "画在第几行，0 到 5，能写半行，不写是 0；那里已经有一格的往下挪", "Row it is drawn in, 0 to 5, halves allowed, default 0; moved down if the place is taken", (d, v) =>
            {
                double? n = v is float ? (float)v : v is double ? (double?)(double)v : ModRegistry.Whole(v);
                if (n == null || !(n >= 0 && n <= 5)) return "要 0 到 5 的数";
                d.Row = (float)Math.Round(n.Value * 2) / 2;
                return null;
            }),
            FieldRows<UpgradeDef>.Opt("board", "写 turret：这一格给炮塔的零件盘接扩展，每级一块，形状和位置由玩家挑", "turret: this upgrade extends the turret's part board, one extension per level; the player picks the shape and the place", (d, v) => (d.Board = BoardKind.Of(v as string)) == null ? "没有这种盘，只有 turret" : null),
            FieldRows<UpgradeDef>.Fn<Action<Row>>("on_upgrade", "升完一级叫一次的函数，收 item（那件物品）、level 升到了几级", "Function called after each level with item (the game item) and level", "Action<Dictionary<string, object>>", (d, f) => d.OnUpgrade = f));

        private static string ReadMaterial(UpgradeDef d, object v)
        {
            var one = v as string;
            if (!string.IsNullOrEmpty(one)) { d._item = UpgradeCost.Id(one); return null; }
            d._list = UpgradeCost.Read(v);
            return d._list != null ? null : "要 common、rare、hypertech、物品 id，或一两样 [物品, 几个]（1 到 20 个，不重复）";
        }

        private static string ReadAfter(UpgradeDef d, object v)
        {
            const string bad = "要一串格名；一格写成 \"格名\" 或 { upgrade, level }，几格选一的写成一串";
            var all = v is string || v is IDictionary ? new[] { v } : v as IEnumerable;
            if (all == null) return bad;
            foreach (object one in all)
            {
                var any = one is string || one is IDictionary ? new[] { one } : one as IEnumerable;
                if (any == null) return bad;
                var l = new List<Before>();
                foreach (object x in any)
                {
                    Row r = ModRegistry.Table(x);
                    object name = x, level = null;
                    if (r != null) { r.TryGetValue("upgrade", out name); r.TryGetValue("level", out level); }
                    int? n = level != null ? ModRegistry.Whole(level) : 0;
                    if (string.IsNullOrEmpty(name as string) || n == null || n < 0) return bad;
                    l.Add(new Before { Id = AllyDef.Full(d.Source, (string)name), Level = n.Value });
                }
                if (l.Count == 0) return bad;
                d.After.Add(l);
            }
            return null;
        }


        internal void Upgraded(object item, int level)
        {
            if (OnUpgrade == null) return;
            AuthorCalls.Enter();
            try { OnUpgrade(new Row(2) { { "item", item }, { "level", level } }); }
            catch (Exception e) { ModRegistry.Say(What, "on_upgrade 出错：" + e.GetType().Name + ": " + e.Message); }
            finally { AuthorCalls.Leave(); }
        }

        internal static Dictionary<string, string> Help() { return Table.Help(); }


        internal static void Settle(UpgradeDef[] all)
        {
            for (int i = 0; i < all.Length; i++)
            {
                UpgradeDef u = all[i];
                UpgradeDef[] before = Array.FindAll(all, x => x.Tree == u.Tree && Array.IndexOf(all, x) < i);
                if (!Array.Exists(before, x => x.Near(u))) continue;
                UpgradeDef[] mine = Array.FindAll(before, x => u.Fork != null && x.Fork == u.Fork && x.Col == u.Col);
                if (mine.Length > 0)
                {
                    u.Row = Bottom(mine) + 1;
                    if (Array.Exists(before, x => x.Near(u)))
                        foreach (UpgradeDef x in Array.FindAll(before, x => (x.Fork == null || x.Fork != u.Fork) && Bottom(Array.FindAll(before, y => y == x || x.Fork != null && y.Fork == x.Fork)) > u.Row - 1)) x.Row++;
                }
                while (Array.Exists(before, x => x.Near(u))) u.Row++;
                ModRegistry.Say(u.What, "那个位置已经有一格了，往下挪");
            }
        }
        private bool Near(UpgradeDef o) { return Col == o.Col && Math.Abs(Row - o.Row) < 1; }
        private static float Bottom(UpgradeDef[] some) { float row = 0; foreach (UpgradeDef x in some) row = Math.Max(row, x.Row); return row; }

        internal static UpgradeDef Read(string source, string tree, string name, Row row)
        {
            var d = new UpgradeDef(source, name);
            if (string.IsNullOrEmpty(tree)) { ModRegistry.Say(d.What, "没写接在哪棵树上，不收"); return null; }
            d.Tree = AllyDef.Full(source, tree);
            return Table.Read(d, row ?? new Row(), FieldLog.Say(source, d.What)) ? d : null;
        }
    }





    public sealed class UpgradeMarks
    {
        private readonly SortedDictionary<string, int> _level = new SortedDictionary<string, int>(StringComparer.Ordinal);
        private readonly SortedDictionary<string, int[]> _have = new SortedDictionary<string, int[]>(StringComparer.Ordinal);
        private readonly SortedDictionary<string, string> _pick = new SortedDictionary<string, string>(StringComparer.Ordinal);


        public static UpgradeMarks Parse(string text)
        {
            var m = new UpgradeMarks();
            foreach (string one in (text ?? "").Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries))
            {
                string[] p = one.Split('=');
                int n;
                if (p.Length != 3) continue;
                string id = Uri.UnescapeDataString(p[1]);
                if (p[0] == "f") m._pick[id] = Uri.UnescapeDataString(p[2]);
                else if (p[0] == "l") { if (int.TryParse(p[2], out n) && n > 0) m._level[id] = n; }
                else m._have[id] = Array.ConvertAll(p[2].Split(','), x => int.TryParse(x, out n) && n > 0 ? n : 0);
            }
            return m;
        }

        public override string ToString()
        {
            var l = new List<string>();
            foreach (KeyValuePair<string, int> kv in _level) l.Add("l=" + Uri.EscapeDataString(kv.Key) + "=" + kv.Value);
            foreach (KeyValuePair<string, int[]> kv in _have) l.Add("h=" + Uri.EscapeDataString(kv.Key) + "=" + string.Join(",", Array.ConvertAll(kv.Value, x => x.ToString())));
            foreach (KeyValuePair<string, string> kv in _pick) l.Add("f=" + Uri.EscapeDataString(kv.Key) + "=" + Uri.EscapeDataString(kv.Value));
            return string.Join(";", l.ToArray());
        }

        private static int Of(SortedDictionary<string, int> d, string id) { int n; return d.TryGetValue(id, out n) ? n : 0; }


        public int Level(UpgradeDef u) { return Math.Min(u.Levels, Of(_level, u.Id)); }

        public int[] Have(UpgradeDef u)
        {
            int[] stored;
            return Level(u) < u.Levels && _have.TryGetValue(u.Id, out stored) ? UpgradeCost.Spread(u.Cost, stored) : new int[u.Cost.Length];
        }
        public int Got(UpgradeDef u, int i) { return Level(u) * u.Cost[i].Count + Have(u)[i]; }
        public int Got(UpgradeDef u) { int n = 0; for (int i = 0; i < u.Cost.Length; i++) n += Got(u, i); return n; }
        public bool Full(UpgradeDef u) { return Level(u) >= u.Levels; }


        public bool Open(UpgradeDef u) { return Missing(u) == null; }


        public bool Passed(UpgradeDef u)
        {
            UpgradeDef[] next = Array.FindAll(ModRegistry.Now.Upgrades, x => x.Follows(u));
            return next.Length > 0 && Array.TrueForAll(next, x => x.After.TrueForAll(any => any.TrueForAll(b => b.Id != u.Id || Enough(u, b))));
        }

        private bool Enough(UpgradeDef d, UpgradeDef.Before b) { return Level(d) >= (b.Level == 0 ? d.Levels : Math.Min(b.Level, d.Levels)); }


        public List<UpgradeDef> Missing(UpgradeDef u)
        {
            foreach (List<UpgradeDef.Before> any in u.After)
            {
                var l = new List<UpgradeDef>();
                bool ok = false;
                foreach (UpgradeDef.Before b in any)
                {
                    UpgradeDef d = Array.Find(ModRegistry.Now.Upgrades, x => x.Id == b.Id);
                    if (d == null) continue;
                    l.Add(d);
                    ok |= Enough(d, b);
                }
                if (!ok && l.Count > 0) return l;
            }
            return null;
        }


        public bool Works(UpgradeDef u) { return Works(ModRegistry.Now, u); }
        private bool Works(ModBook book, UpgradeDef u)
        {
            if (Level(u) == 0) return false;
            if (u.Fork == null) return true;
            string pick;
            _pick.TryGetValue(u.Fork, out pick);
            UpgradeDef[] on = Array.FindAll(book.Upgrades, x => x.Fork == u.Fork && x.Tree == u.Tree && Level(x) > 0);
            return (Array.Find(on, x => x.Id == pick) ?? on[0]) == u;
        }


        public bool Put(UpgradeDef u, params int[] add)
        {
            bool full;
            int[] have = UpgradeCost.Put(u.Cost, Have(u), add, out full);
            if (full) Raise(u);
            else Keep(u, have);
            return full;
        }


        public void Keep(UpgradeDef u, int[] have)
        {
            if (Array.Exists(have, x => x > 0)) _have[u.Id] = (int[])have.Clone();
            else _have.Remove(u.Id);
        }


        public void Raise(UpgradeDef u)
        {
            _have.Remove(u.Id);
            _level[u.Id] = Level(u) + 1;
            if (u.Fork != null && !_pick.ContainsKey(u.Fork)) _pick[u.Fork] = u.Id;
        }


        public void Choose(UpgradeDef u) { _pick[u.Fork] = u.Id; }


        internal Row Tell(ModBook book, string source, string item)
        {
            var r = new Row();
            foreach (UpgradeDef u in book.UpgradesOf(item)) r[u.Source == source ? u.Name : u.Id] = Works(book, u) ? Level(u) : 0;
            return r;
        }
    }
}
