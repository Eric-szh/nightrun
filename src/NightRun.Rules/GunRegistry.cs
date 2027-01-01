using System;
using System.Collections.Generic;
using System.Text;

namespace NightRun.Rules
{
    using static NightRun.Rules.FieldRows<NightRun.Rules.GunRow>;


    public static class GunFields
    {
        public const int MaxPct = 10000, MaxAp = 99, MaxShots = 999;

        internal static readonly FieldTable<GunRow> Table = new FieldTable<GunRow>(
            Opt("source", "必填：你的模组 ID", "Required: your mod ID", (r, v, at) => { }),
            Of("layer", "main（缺省），或 fallback：排在物品标签后面", "main (default) or fallback: read after item tags", Layer, (r, x) => r.Low = (bool)x),
            Of("source_name", "属性面板里来源写什么，不写就是模组 ID", "Source name in the gun panel, defaults to the mod ID", Text, (r, x) => r.SourceName = (string)x),
            Of("show_source", "属性面板写不写来自哪个模组", "Show the source in the gun panel", Bool, (r, x) => r.ShowSource = (bool)x),
            F("gun_class", "类别：" + string.Join("、", GunClassDef.Names), "Class: " + string.Join(", ", GunClassDef.Names), OneOf(GunClassDef.Names)),
            F("one_hand", "true 单手拿，false 要两只手；裸枪长 7 格以上的长枪写 true 没有用", "true = one-handed, false = two-handed; true does nothing on a gun whose bare length is 7 or more", Bool),
            F("cells", "弹匣是能量电池", "The magazine is an energy cell", Bool),
            F("cell_per_shot", "每发耗几格电，至少 1", "Energy per shot, 1 or more", Int(1, MaxPct)),
            F("damage_pct", "每发伤害的百分数，100 是不变；霰弹枪是每颗，榴弹发射器是爆炸", "Damage per round in percent, 100 = unchanged; per pellet for shotguns, blast damage for grenade launchers", Int(0, MaxPct)),
            F("damage_pct_shells", "12 号独头弹和贴身开枪算不算 damage_pct，缺省算", "Whether damage_pct also covers 12 gauge slugs and point-blank shots, default true", Bool),
            F("pierce", "打中人后穿到身后：表，people 最多几个人（0 不限，不写 1）、cells 每次再飞几格、hit_loss 每多一个人命中减几、damage_pct 每多一个人伤害乘百分之几；霰弹枪、榴弹发射器不收",
                "Hits go through to people behind: a table with people (0 = no limit, default 1), cells, hit_loss and damage_pct per person; not for shotguns or grenade launchers", PierceRule.Read),
            F("care_pct", "保养损耗的百分数，0 是不脏", "Fouling per shot in percent, 0 = none", Int(0, MaxPct)),
            F("modes", "射击模式，按按钮轮换的顺序：Single、Sweep、Triple、Band，或者 register_fire_mode 登过的 id；连发总有", "Fire modes in button order: Single, Sweep, Triple, Band, or an id from register_fire_mode; Burst is always there", Modes),
            F("shot_ap", "连发一次花几点行动点，至少 1", "AP per burst, 1 or more", Int(1, MaxAp)),
            F("single_ap", "单发一次花几点行动点，至少 1", "AP per single shot, 1 or more", Int(1, MaxAp)),
            F("shots_base", "火力 0 时一次几发，火力换来的发数再往上加；霰弹枪、榴弹发射器不收", "Shots per burst at firepower 0, firepower adds on top; not for shotguns or grenade launchers", Int(1, MaxShots)),
            F("shot_cap", "一次最多几发", "Most shots per burst", Int(1, MaxShots)),
            F("suppresses", "连发打中、擦过记不记压制", "Whether bursts suppress", Bool),
            F("overflow_pct", "命中率超过 100 的部分叫命中溢出；每溢出 1 点加百分之几伤害", "Hit chance above 100 is overflow; damage percent added per point of it", Int(0, MaxPct)),
            F("overflow_unaimed", "不瞄准，命中溢出也加伤害", "Overflow adds damage even without aiming", Bool),
            F("bolt_ap", "拉一次栓花几点行动点，0 是半自动", "AP to work the bolt, 0 = semi-automatic", Int(0, MaxAp)),
            F("magazine", "没装弹匣配件时装几发；装了弹匣配件的，和配件的发数取大的", "Rounds without a magazine attachment; with one, the larger of the two", Int(1, MaxShots)),
            F("reload_ap", "换弹固定花几点行动点", "Fixed AP to reload", Int(0, MaxAp)),
            Of("pool_base", "敌人拿的这把枪的基础属性，敌人按配件组合抽它：表，caliber 口径（只收长夜认识的口径）、stats 六项（顺序是火力、精准度、后坐力控制、可靠性、人机工效、风格，和 InitGun 的参数顺序不同）、slots 开哪些槽、parts 只收哪些配件、fits_as 配件照哪把枪装",
                "Base stats so enemies can carry it with attachments: a table with caliber (only calibers The Long Night knows), stats (firepower, accuracy, recoil control, reliability, ergonomics, style; not the InitGun argument order), slots, parts, fits_as", Base, (r, x) => { ((VanillaGun)x).Id = r.Id; r.Set("pool_base", x); }),
            F("enemy_pool", "哪些敌人抽得到：all、cartel、cartel_mercs、none", "Which enemies can carry it: all, cartel, cartel_mercs, none", OneOf("all", "cartel", "cartel_mercs", "none")),
            F("name_key", "敌人拿着时叫什么：字表里的一个键", "Localization key for its name in enemy hands", Text),
            F("look", "照这一件现在的样子换手里画的图：函数，收 id、no、loaded、mode、states，交回你模组里的图名；占的格不变", "Picture drawn in hand for this one gun: a function given id, no, loaded, mode and states, returning a picture name from your mod; the cells it takes do not change", Look),
            FieldRows<GunRow>.Gated("gun.hold", F("hold", "拿在手里握哪几处：一张表，grip 握把、fore 托手、butt 枪尾、muzzle 枪口，都是物品图上的 [x, y]，从左上角量；length 画多长，8 到 48。只写要改的，会动的人用",
                "Where it is held: a table with grip, fore, butt and muzzle, each [x, y] on the item picture from its top left corner, and length, how long it is drawn, 8 to 48. Only what differs; used by animated figures", HoldPoints.Read)));

        private static AuthorField<GunRow> F(string name, string zh, string en, Func<object, Action<string>, object> read) { return Of(name, zh, en, read, (r, x) => r.Set(name, x)); }

        private static AuthorField<GunRow> Of(string name, string zh, string en, Func<object, Action<string>, object> read, Action<GunRow, object> put)
        {
            return Told(name, zh, en, read, (r, v, why) => GunRegistry.Warn(r.Id, name, Got(v) + why), put);
        }

        internal static string Got(object v) { return "给的是 " + (v == null ? "null" : v is string ? "\"" + v + "\"" : Convert.ToString(v, System.Globalization.CultureInfo.InvariantCulture)) + "，"; }

        private static object Layer(object v, Action<string> why)
        {
            string s = v as string;
            if (s != "fallback" && s != "main") why("只收 main、fallback，照 main 算");
            return s == "fallback";
        }

        private static object Look(object v, Action<string> why)
        {
            if (v is Func<Dictionary<string, object>, string>) return v;
            why("要 Func<Dictionary<string, object>, string>");
            return null;
        }

        internal static object Bool(object v, Action<string> why)
        {
            if (v is bool) return v;
            why("要 true 或 false");
            return null;
        }


        internal static Func<object, Action<string>, object> Int(int min, int max)
        {
            return (v, why) =>
            {
                if (!(v is int) && !(v is long)) { why("要整数"); return null; }
                long n = v is int ? (int)v : (long)v;
                if (n < min) { why("至少 " + min); return null; }
                if (n > max) { why("最多 " + max + "，照 " + max + " 算"); n = max; }
                return (int)n;
            };
        }

        private static Func<object, Action<string>, object> OneOf(params string[] names)
        {
            return (v, why) =>
            {
                string s = v as string;
                s = s != null ? s.Trim().ToLowerInvariant() : null;
                if (s != null && Array.IndexOf(names, s) >= 0) return s;
                why("只收 " + string.Join("、", names));
                return null;
            };
        }

        internal static object Text(object v, Action<string> why)
        {
            string s = v as string;
            if (!string.IsNullOrEmpty(s)) return s;
            why("要一个不空的字符串");
            return null;
        }


        private static object Base(object v, Action<string> why)
        {
            var d = v as Dictionary<string, object>;
            if (d == null) { why("要一张表（Dictionary<string, object>）"); return null; }
            object x;
            int[] stats = d.TryGetValue("stats", out x) ? x as int[] : null;
            if (!d.TryGetValue("caliber", out x) || !(x is int) || stats == null || stats.Length != 6) { why("要 caliber（整数）和 stats（6 个整数）"); return null; }
            if (!Calibers.IsBuiltin((int)x)) { why("不认识的口径 " + x + "，这把枪没有底子"); return null; }
            var g = new VanillaGun { Caliber = (int)x, Base = (int[])stats.Clone(), Slots = GunMods.AllSlots };
            if (d.TryGetValue("slots", out x) && x != null)
            {
                var l = new List<ModSlot>();
                if (!(x is string[])) why("slots 要字符串数组，当没写");
                else
                {
                    foreach (string s in (string[])x)
                    {
                        int at = Array.IndexOf(Enum.GetNames(typeof(ModSlot)), s);
                        if (at < 0) why("不认识的槽 " + s + "，丢掉"); else if (!l.Contains((ModSlot)at)) l.Add((ModSlot)at);
                    }
                    g.Slots = l.ToArray();
                }
            }
            if (d.TryGetValue("parts", out x) && x != null)
            {
                var l = new List<string>();
                if (!(x is string[])) why("parts 要字符串数组，当没写");
                else
                {
                    foreach (string s in (string[])x) if (GunMods.Find(s) == null) why("不认识的配件 " + s + "，丢掉"); else l.Add(s);
                    g.Allowed = l.ToArray();
                }
            }
            if (d.TryGetValue("fits_as", out x) && x != null)
            {
                g.FitsAs = x as string;
                if (g.FitsAs == null) why("fits_as 要字符串，当没写");
            }
            return g;
        }

        private static readonly string[] ModeNames = { "Burst", "Single", "Sweep", "Triple", "Band" };
        private static object Modes(object v, Action<string> why)
        {
            var a = v as string[];
            if (a == null) { why("要字符串数组"); return null; }
            var l = new List<string>();
            foreach (string m in a)
            {
                if (string.IsNullOrEmpty(m) || (Array.IndexOf(ModeNames, m) < 0 && FireModes.IsOwn(m))) { why("modes 里不收 " + (m ?? "null") + "，丢掉"); continue; }
                if (l.Contains(m)) { why("模式 " + m + " 写了两次，只留第一个"); continue; }
                l.Add(m);
            }
            if (!l.Contains("Burst")) l.Add("Burst");
            return l.ToArray();
        }


        public static string Print(object v)
        {
            if (v == null) return "-";
            var g = v as VanillaGun;
            if (g != null) return "g" + g.Caliber + ":" + string.Join(",", g.Base) + ":" + string.Join(",", g.Slots) + ":" + Print(g.Allowed) + ":" + Print(g.FitsAs);
            var p = v as PierceRule;
            if (p != null) return p.Print();
            var a = v as string[];
            if (a == null) return v is bool ? ((bool)v ? "t" : "f") : v is int ? "i" + v : "s" + ((string)v).Length + ":" + v;
            var sb = new StringBuilder("a").Append(a.Length);
            foreach (string s in a) sb.Append(',').Append(s.Length).Append(':').Append(s);
            return sb.ToString();
        }
    }


    public sealed class GunRow
    {
        public string Id, Source;
        public bool ShowSource = true;

        internal bool Low;

        public string SourceName;

        internal readonly Dictionary<string, string> From = new Dictionary<string, string>(StringComparer.Ordinal);

        public string KeySource { get { string s; return From.TryGetValue("name_key", out s) ? s : null; } }
        private readonly Dictionary<string, object> _v = new Dictionary<string, object>(StringComparer.Ordinal);

        public IEnumerable<KeyValuePair<string, object>> Values { get { return _v; } }
        internal void Set(string field, object value) { if (value == null) _v.Remove(field); else _v[field] = value; }
        public object Get(string field) { object v; return _v.TryGetValue(field, out v) ? v : null; }
        public string Text(string field) { return Get(field) as string; }
        public string[] List(string field) { return Get(field) as string[]; }
        public bool? Flag(string field) { object v = Get(field); return v is bool ? (bool)v : (bool?)null; }
        public int? Number(string field) { object v = Get(field); return v is int ? (int)v : (int?)null; }


        private static object Pick(GunRow reg, GunRow low, string field) { object v = reg != null ? reg.Get(field) : null; return v ?? (low != null ? low.Get(field) : null); }
        public static bool? Flag(GunRow reg, GunRow low, string field) { object v = Pick(reg, low, field); return v is bool ? (bool)v : (bool?)null; }
        public static int? Number(GunRow reg, GunRow low, string field) { object v = Pick(reg, low, field); return v is int ? (int)v : (int?)null; }


        internal static void CheckModes(WeaponSpec w)
        {
            if (w.ModeIds == null) return;
            foreach (string id in w.ModeIds)
            {
                FireModeDef d = FireModeDef.ById(id);
                if (d == null) GunRegistry.Warn(w.Id, "modes", "没有登过射击模式 " + id + "，这把枪上没有这一档");
                else if (w.Grenade && !w.Has(d.Mode)) GunRegistry.Warn(w.Id, "modes", "榴弹发射器只发榴弹，不认登的射击模式 " + id + "，这把枪上没有这一档");
                else if (d.Rounds > 1 && d.Rounds > w.Magazine) GunRegistry.Warn(w.Id, "modes", id + " 每发扣 " + d.Rounds + " 颗，弹匣只有 " + w.Magazine + "，这把枪上没有这一档");
            }
        }


        internal static void Fill(WeaponSpec w, GunRow reg, GunRow low)
        {
            if (reg == null && low == null) return;
            w.CellPerShot = Number(reg, low, "cell_per_shot") ?? 0;
            int? care = Number(reg, low, "care_pct"), over = Number(reg, low, "overflow_pct");
            w.CarePctSet = care != null ? care.Value + 1 : 0;
            w.OverflowPctSet = over != null ? over.Value + 1 : 0;
            w.ModeIds = Pick(reg, low, "modes") as string[];
            w.ShotApSet = Number(reg, low, "shot_ap") ?? 0;
            w.SingleApSet = Number(reg, low, "single_ap") ?? 0;
            bool? sup = Flag(reg, low, "suppresses"), un = Flag(reg, low, "overflow_unaimed");
            w.SuppressSet = sup == null ? 0 : sup.Value ? 1 : 2;
            w.OverflowUnaimedSet = un == null ? 0 : un.Value ? 1 : 2;
            int? shots = Number(reg, low, "shots_base");
            if (shots != null && (w.Shotgun || w.Grenade)) GunRegistry.Warn(w.Id, "shots_base", "霰弹枪、榴弹发射器一次一枪，不收");
            else w.BaseShotsSet = shots ?? 0;
            w.ShotCap = Number(reg, low, "shot_cap") ?? 0;
            var pierce = Pick(reg, low, "pierce") as PierceRule;
            if (pierce != null && (w.Shotgun || w.Grenade)) GunRegistry.Warn(w.Id, "pierce", "霰弹枪、榴弹发射器不收");
            else w.GunPierce = pierce;
        }
    }


    public sealed class GunTable
    {
        internal readonly Dictionary<string, GunRow> MainRows = new Dictionary<string, GunRow>(StringComparer.Ordinal), FallbackRows = new Dictionary<string, GunRow>(StringComparer.Ordinal);

        public readonly List<string> Order = new List<string>();

        internal readonly Dictionary<string, object> Reads = new Dictionary<string, object>(StringComparer.Ordinal);
        internal readonly Dictionary<string, string> Prints = new Dictionary<string, string>(StringComparer.Ordinal), SpecPrints = new Dictionary<string, string>(StringComparer.Ordinal);


        public bool IsBasic { get { return Prints.Count == 0; } }

        public string Key { get; private set; }


        public GunRow Main(string id) { GunRow r; return id != null && MainRows.TryGetValue(id, out r) ? r : null; }

        public GunRow Fallback(string id) { GunRow r; return id != null && FallbackRows.TryGetValue(id, out r) ? r : null; }

        public string RowKey(string id) { string s; return id != null && SpecPrints.TryGetValue(id, out s) ? s : ""; }


        private GunRow Holder(string id, string field)
        {
            GunRow r = Main(id);
            if (r != null && r.Get(field) != null) return r;
            r = Fallback(id);
            return r != null && r.Get(field) != null ? r : null;
        }
        private object Pick(string id, string field)
        {
            GunRow r = Holder(id, field);
            return r != null ? r.Get(field) : null;
        }

        public VanillaGun BaseOf(string id) { return Pick(id, "pool_base") as VanillaGun; }

        public string EnemyPoolOf(string id) { return Pick(id, "enemy_pool") as string; }

        public string NameKeyOf(string id) { return Pick(id, "name_key") as string; }


        public string KeySourceOf(string id)
        {
            GunRow r = Holder(id, "name_key");
            return r != null ? r.KeySource : null;
        }

        public string SourceOf(string id)
        {
            foreach (GunRow r in new[] { Main(id), Fallback(id) }) if (r != null && r.ShowSource) return r.SourceName ?? r.Source;
            return null;
        }


        internal Func<Dictionary<string, object>, string> LookOf(string id, out string source)
        {
            source = null;
            GunRow r = Holder(id, "look");
            if (r == null) return null;
            r.From.TryGetValue("look", out source);
            return r.Get("look") as Func<Dictionary<string, object>, string>;
        }


        internal HoldPoints HoldOf(string id) { return Pick(id, "hold") as HoldPoints; }


        public int DamagePct(string id) { object v = Pick(id, "damage_pct"); return v is int ? (int)v : 100; }

        public int ShellPct(string id)
        {
            GunRow r = Main(id);
            object v = r != null && r.Get("damage_pct") != null ? r.Get("damage_pct_shells") : Pick(id, "damage_pct_shells");
            return v is bool && !(bool)v ? 100 : DamagePct(id);
        }


        public bool Known(string id) { return BaseOf(id) != null || EnemyPoolOf(id) == "none"; }


        public string KnownKey
        {
            get
            {
                var l = new List<string>();
                foreach (string id in Order) if (Known(id)) l.Add(id);
                l.Sort(StringComparer.Ordinal);
                return string.Join(";", l.ToArray());
            }
        }

        public string ScanKey
        {
            get
            {
                var sb = new StringBuilder(KnownKey);
                foreach (string id in Order) if (!Known(id) && RowKey(id) != "") sb.Append('\n').Append(id).Append(RowKey(id));
                return sb.ToString();
            }
        }

        internal bool Fits(RulesConfig c)
        {
            foreach (KeyValuePair<string, object> kv in Reads) if (!Equals(Told(ConfigKeys.Get(c, kv.Key)), kv.Value)) return false;
            return true;
        }


        internal static object Told(object v) { var a = v as int[]; return a != null ? string.Join(",", Array.ConvertAll(a, n => n.ToString())) : v; }


        internal void Add(GunRow row, bool fallback)
        {
            Dictionary<string, GunRow> rows = fallback ? FallbackRows : MainRows;
            if (!Order.Contains(row.Id)) Order.Add(row.Id);
            GunRow old;
            var now = new GunRow { Id = row.Id, Source = row.Source, ShowSource = row.ShowSource, SourceName = row.SourceName };
            if (rows.TryGetValue(row.Id, out old))
            {
                foreach (KeyValuePair<string, object> kv in old.Values) now.Set(kv.Key, kv.Value);
                foreach (KeyValuePair<string, string> kv in old.From) now.From[kv.Key] = kv.Value;
                if (!row.ShowSource && old.ShowSource) { now.Source = old.Source; now.SourceName = old.SourceName; now.ShowSource = true; }
            }

            if (row.Get("damage_pct") != null) { now.Set("damage_pct_shells", null); now.From.Remove("damage_pct_shells"); }
            foreach (KeyValuePair<string, object> kv in row.Values)
            {
                string by;
                if (now.From.TryGetValue(kv.Key, out by) && by != row.Source) GunRegistry.Warn(row.Id, kv.Key, row.Source + " 盖掉了 " + by + " 登的");
                now.Set(kv.Key, kv.Value);
                now.From[kv.Key] = row.Source;
            }
            rows[row.Id] = now;
        }


        internal void Seal(GunTable basic)
        {
            if (basic != null)
                foreach (string id in Order)
                {

                    string d = Diff("", Main(id), basic.Main(id), true) + Diff("~", Fallback(id), basic.Fallback(id), true);
                    if (d == "") continue;
                    Prints[id] = d;
                    d = Diff("", Main(id), basic.Main(id), false) + Diff("~", Fallback(id), basic.Fallback(id), false);
                    if (d != "") SpecPrints[id] = d;
                }
            var sb = new StringBuilder();
            var keys = new List<string>(Reads.Keys);
            keys.Sort(StringComparer.Ordinal);
            foreach (string k in keys) sb.Append(k).Append('=').Append(Reads[k]).Append(';');
            keys = new List<string>(Prints.Keys);
            keys.Sort(StringComparer.Ordinal);
            foreach (string k in keys) sb.Append('\n').Append(k).Append(Prints[k]);
            Key = sb.ToString();
        }

        private static string Diff(string layer, GunRow mine, GunRow basic, bool who)
        {
            if (mine == null) return "";
            var sb = new StringBuilder();
            foreach (AuthorField f in GunFields.Table.Fields)
            {
                if (f.Name == "name_key" || f.Name == "look" || f.Name == "hold" || (f.Name == "enemy_pool" && !who)) continue;
                string a = GunFields.Print(mine.Get(f.Name));
                if (a != GunFields.Print(basic != null ? basic.Get(f.Name) : null)) sb.Append('|').Append(layer).Append(f.Name).Append('=').Append(a);
            }
            return sb.ToString();
        }
    }






    public static class GunRegistry
    {
        public const string BuiltInSource = "nightrun";

        private sealed class Rows
        {
            public readonly List<string> Ids = new List<string>();
            private readonly Dictionary<string, GunRow> _main = new Dictionary<string, GunRow>(StringComparer.Ordinal), _low = new Dictionary<string, GunRow>(StringComparer.Ordinal);

            public void Take(GunRow r) { (r.Low ? _low : _main)[r.Id] = r; if (!Ids.Contains(r.Id)) Ids.Add(r.Id); }
            public void AddTo(GunTable t)
            {
                foreach (string id in Ids)
                {
                    GunRow r;
                    if (_main.TryGetValue(id, out r)) t.Add(r, false);
                    if (_low.TryGetValue(id, out r)) t.Add(r, true);
                }
            }
        }

        private sealed class Module
        {
            public string Source;
            public readonly Rows Direct = new Rows();
            public Action<Func<string, object>, Action<string, Dictionary<string, object>>> WithConfig;
        }

        private static readonly object Gate = new object();
        private static readonly SortedDictionary<string, Module> Others = new SortedDictionary<string, Module>(StringComparer.Ordinal);
        private static Module _builtIn;
        private static bool _sealed, _own;

        private const int Keep = 4;
        private static volatile GunTable[] _tables = new GunTable[0], _basics = new GunTable[0];


        public static Action<string> Log;

        public static readonly List<string> Messages = new List<string>();

        public static Func<bool> Busy;


        public static Func<string, bool> Stopped;
        private static string _off = "";


        public static void Refresh()
        {
            Func<string, bool> stopped = Stopped;
            if (stopped == null) return;
            ModRegistry.Refresh(stopped);
            FireModes.Refresh(stopped);
            lock (Gate)
            {
                string off = "\n";
                foreach (string s in Others.Keys) if (stopped(s)) off += s + "\n";
                if (off == _off) return;
                _off = off;
                Forget();
            }
        }

        internal static void Say(string line)
        {
            lock (Messages)
            {
                if (Messages.Count >= 500 || Messages.Contains(line)) return;
                Messages.Add(line);
            }
            Action<string> log = Log;
            if (log != null) log(line);
        }
        internal static void Warn(string id, string field, string why) { Say("[登记枪] " + id + " 的 " + field + "：" + why); }




        public static void Register(string itemId, Dictionary<string, object> fields)
        {
            if (!string.IsNullOrEmpty(itemId) && fields != null && !fields.ContainsKey("source")) fields = Signed(itemId, fields);
            GunRow r = Read(itemId, fields, null);
            if (r == null || Closed(itemId)) return;
            lock (Gate)
            {
                OwnFirst();
                Module m = ModuleOf(r.Source);
                if (m == null) { Warn(itemId, "source", r.Source + " 是长夜自己的名字，不收"); return; }
                m.Direct.Take(r);
                Forget();
            }
        }


        public static Func<string> Caller;

        public const string UnsignedSource = "unsigned";


        private static Dictionary<string, object> Signed(string id, Dictionary<string, object> fields)
        {
            Func<string> caller = Caller;
            string from = caller != null ? caller() : null;
            var signed = new Dictionary<string, object>(fields);
            signed["source"] = from ?? UnsignedSource;
            if (from == null) signed["show_source"] = false;
            Warn(id, "source", "没写，照收，" + (from != null ? "记在 " + from + " 名下" : "认不出是哪个模组登的") + "；请作者补上");
            return signed;
        }


        public static void WithConfig(string source, Action<Func<string, object>, Action<string, Dictionary<string, object>>> callback)
        {
            if (string.IsNullOrEmpty(source) || callback == null) { Say("[登记枪] register_with_config 缺 source 或回调，不收"); return; }
            if (Closed(source)) return;
            lock (Gate)
            {
                OwnFirst();
                Module m = ModuleOf(source);
                if (m == null) { Warn("register_with_config", "source", source + " 是长夜自己的名字，不收"); return; }
                m.WithConfig = callback;
                Forget();
            }
        }

        [ThreadStatic] private static bool _building;

        private static bool Closed(string what)
        {
            if (_building) { Say("[登记枪] " + what + "：照配置登的回调里只能用传进来的那个登记函数，不收"); return true; }
            Func<bool> busy = Busy;
            if (!_own && busy != null && busy()) { Say("[登记枪] " + what + "：打着仗不能登记，不收"); return true; }
            return false;
        }


        internal static void OwnReady() { lock (Gate) OwnFirst(); }

        internal static void WithOwn(Action act) { lock (Gate) { OwnFirst(); act(); } }

        internal static bool OwnTurn { get { return _own; } }
        internal static bool Shut(string what) { return Closed(what); }


        private static void OwnFirst()
        {
            if (_sealed || _own) return;
            _own = true;
            try { NightRunBuiltIn.OwnRatPack.Extras = RatPackLink.Extras; NightRunBuiltIn.OwnTurret.Ahead = TurretButton.Ahead; NightRunBuiltIn.BuiltInMod.Register(n => SiteApi.Lookup(n) ?? GunApi.Lookup(n)); _sealed = true; }
            finally { _own = false; }
        }

#if !NR_RELEASE

        internal static void DevOwnTurn(Action go)
        {
            OwnReady();
            _own = true;
            try { go(); }
            finally { _own = false; }
        }
#endif

        private static Module ModuleOf(string source)
        {
            Module m;
            if (source == BuiltInSource)
            {
                if (!_own) return null;
                return _builtIn ?? (_builtIn = new Module { Source = source });
            }
            if (!Others.TryGetValue(source, out m)) Others[source] = m = new Module { Source = source };
            return m;
        }

        private static void Forget() { _tables = new GunTable[0]; _basics = new GunTable[0]; }


        public static void Remove(string source) { lock (Gate) { if (Others.Remove(source)) Forget(); } }

        private static GunRow Read(string id, Dictionary<string, object> fields, string source)
        {
            if (string.IsNullOrEmpty(id) || fields == null) { Say("[登记枪] 缺物品 id 或栏目表，不收"); return null; }
            object v;
            string from = fields.TryGetValue("source", out v) ? v as string : source;
            if (string.IsNullOrEmpty(from) || (source != null && from != source)) { Warn(id, "source", "缺了或和登回调时的不一样，整行不收"); return null; }
            var r = new GunRow { Id = id, Source = from };
            GunFields.Table.Read(r, fields, FieldLog.Self(from, Say, (at, x) => "[登记枪] " + id + " 的 " + at + "：" + GunFields.Got(x) + "没有这一栏，不收"));
            string[] modes = r.List("modes");
            if (r.Flag("suppresses") == true && modes != null && Array.IndexOf(modes, "Single") < 0) Warn(id, "suppresses", "modes 里没有 Single，不能选单发的枪不算主动压制，这一栏不起作用");
            return r;
        }




        public static GunTable For(RulesConfig c) { return Find(c, false); }


        public static GunTable Basic(RulesConfig c) { return Find(c, true); }

        private static GunTable Find(RulesConfig c, bool basic)
        {
            if (c == null) c = Placements.Default;
            foreach (GunTable t in basic ? _basics : _tables) if (t.Fits(c)) return t;
            lock (Gate)
            {
                OwnFirst();
                foreach (GunTable t in basic ? _basics : _tables) if (t.Fits(c)) return t;
                if (_building && !basic)
                {
                    Say("[登记枪] 照配置登枪的回调里又来查枪，这一次照长夜自己登的给");
                    return Find(c, true);
                }
                if (!basic && Others.Count == 0) { GunTable b = Find(c, true); _tables = Push(_tables, b); return b; }
                GunTable made = Build(c, basic);
                if (basic) _basics = Push(_basics, made); else _tables = Push(_tables, made);
                return made;
            }
        }

        private static GunTable[] Push(GunTable[] old, GunTable t)
        {
            var a = new GunTable[Math.Min(Keep, old.Length + 1)];
            a[0] = t;
            Array.Copy(old, 0, a, 1, a.Length - 1);
            return a;
        }

        private static GunTable Build(RulesConfig c, bool basic)
        {
            var t = new GunTable();
            AddModule(t, _builtIn, c);
            if (!basic) foreach (Module m in Others.Values) if (_off.IndexOf("\n" + m.Source + "\n", StringComparison.Ordinal) < 0) AddModule(t, m, c);
            t.Seal(basic ? null : Find(c, true));
            return t;
        }

        private static void AddModule(GunTable t, Module m, RulesConfig c)
        {
            m.Direct.AddTo(t);
            if (m.WithConfig == null) return;
            var rows = new Rows();
            bool open = true, outer = _building;
            _building = true;
            try
            {
                m.WithConfig(key =>
                {
                    object v = ConfigKeys.Get(c, key);
                    if (v == null) Say("[登记枪] " + m.Source + " 读的配置 " + (key ?? "null") + " 没有");
                    if (key != null && open) t.Reads[key] = GunTable.Told(v);
                    return GunApi.Handed(v);
                }, (id, fields) =>
                {
                    if (!open) { Say("[登记枪] " + m.Source + " 的登记函数过期了，不收 " + id); return; }
                    GunRow r = Read(id, fields, m.Source);
                    if (r != null) rows.Take(r);
                });
            }
            catch (Exception e)
            {
                if (m == _builtIn) throw;
                Say("[登记枪] " + m.Source + " 照配置登枪的回调出错，它登的这几行不算：" + e.GetType().Name + " " + e.Message);
                rows = new Rows();
            }
            finally { open = false; _building = outer; }
            rows.AddTo(t);
        }
    }
}
