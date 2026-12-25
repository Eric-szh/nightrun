using System;
using System.Collections.Generic;

namespace NightRun.Rules
{





    public sealed class FireModeDef
    {

        public string Id;
        public string Source;

        public FireMode Mode;

        internal Action<Dictionary<string, object>> Fire;


        public int ButtonFrom = 1;
        public string LabelKey, NameKey, TipKey, Icon;

        public string OneNameKey, ShellNameKey;

        public string[] TipArgs = new string[0];

        public string ClassNoteKey;

        public string PanelNoteKey;

        public int MinShots;

        public int FixedShots;

        public int Rounds = 1;

        private object _ap;

        internal int RoundsOn(WeaponSpec w) { return w.Shotgun || w.Grenade || Mode == FireMode.Grenade ? 1 : Rounds; }

        public bool CostsAsSingle;

        public bool Suppresses = true;

        public bool Ground;

        public bool ClassRecoil;

        public bool OnePull, OnePullIfOne;

        public bool PartCalibrates;

        public string AutoMode;

        private object _minSpread;

        public bool OncePerRound, NeedsWalk;

        public bool ListsTargets;

        public bool Default;

        public int StartOption = -1;


        public int ApOf(RulesConfig c) { return _ap == null ? -1 : Number(c, _ap); }

        public int MinSpreadOf(RulesConfig c) { return _minSpread == null ? 0 : Number(c, _minSpread); }
        private static int Number(RulesConfig c, object v) { return v is int ? (int)v : (int)ConfigKeys.Get(c, (string)v); }


        internal StatRow HitRow(int add) { return new StatRow { Id = "mode", Row = ModRow.Of(Source, NameKey, false), Value = add, Source = Source }; }

        internal ModStateDef StateOf(ModBook book, string name) { return book.StateOf(Source, name); }


        public static FireModeDef ById(string id) { return FireModes.ById(id); }


        public static FireModeDef Of(FireMode m) { return FireModes.Of(m); }


        internal void Set(string field, object v)
        {
            switch (field)
            {
                case "name_key": NameKey = (string)v; break;
                case "label_key": LabelKey = (string)v; break;
                case "tip_key": TipKey = (string)v; break;
                case "tip_args": TipArgs = (string[])v; break;
                case "icon": Icon = (string)v; break;
                case "one_name_key": OneNameKey = (string)v; break;
                case "shell_name_key": ShellNameKey = (string)v; break;
                case "class_note_key": ClassNoteKey = (string)v; break;
                case "panel_note_key": PanelNoteKey = (string)v; break;
                case "button_from": ButtonFrom = (int)v; break;
                case "min_shots": MinShots = (int)v; break;
                case "fixed_shots": FixedShots = (int)v; break;
                case "rounds": Rounds = (int)v; break;
                case "ap": _ap = v; break;
                case "costs_as_single": CostsAsSingle = (bool)v; break;
                case "suppresses": Suppresses = (bool)v; break;
                case "ground": Ground = (bool)v; break;
                case "class_recoil": ClassRecoil = (bool)v; break;
                case "one_pull": OnePull = (bool)v; break;
                case "one_pull_if_one": OnePullIfOne = (bool)v; break;
                case "part_calibrates": PartCalibrates = (bool)v; break;
                case "auto_mode": AutoMode = (string)v; break;
                case "min_spread": _minSpread = v; break;
                case "once_per_round": OncePerRound = (bool)v; break;
                case "needs_walk": NeedsWalk = (bool)v; break;
                case "lists_targets": ListsTargets = (bool)v; break;
                case "default": Default = (bool)v; break;
                case "start_option": StartOption = (int)v; break;
                default: throw new ArgumentException("没有这一栏：" + field);
            }
        }
    }




    public static class FireModes
    {

        public static readonly GunField[] Fields =
        {
            F("name_key", "必填：名字，字表里的一个键", "Required: localization key of the name", GunFields.Text),
            F("label_key", "模式按钮上的字，字表里的一个键", "Localization key of the button label", GunFields.Text),
            F("tip_key", "模式按钮的讲解，字表里的一个键", "Localization key of the button tooltip", GunFields.Text),
            F("tip_args", "讲解里 {0}、{1} 依次是什么：next、ap、ap_now、barrel_follow_ap、min_spread、burst_recoil_pct、band_shots、all_barrels_stamina", "What {0}, {1}... stand for in the tooltip", Words),
            F("icon", "按钮图标", "Button icon", GunFields.Text),
            F("one_name_key", "一次只打一发的枪上叫什么", "Name on guns that fire one round per action", GunFields.Text),
            F("shell_name_key", "霰弹枪、榴弹发射器上叫什么", "Name on shotguns and grenade launchers", GunFields.Text),
            F("class_note_key", "类别说明里多一句", "Extra line in the class description", GunFields.Text),
            F("panel_note_key", "枪械面板“火力”那一行多一句", "Extra note on the firepower row of the gun panel", GunFields.Text),
            F("button_from", "枪一次能打几发起出模式按钮，0 是不为它出按钮，缺省 1", "Shots per burst from which the mode button shows, 0 = never, default 1", GunFields.Int(0, GunFields.MaxShots)),
            F("min_shots", "枪一次能打几发起才有这一档", "Shots per burst needed to have this mode", GunFields.Int(0, GunFields.MaxShots)),
            F("fixed_shots", "固定打几发；不写照枪一次几发", "Fixed number of shots; defaults to the gun's shots per burst", GunFields.Int(1, GunFields.MaxShots)),
            F("rounds", "每发扣几颗，缺省 1", "Rounds spent per shot, default 1", GunFields.Int(1, GunFields.MaxShots)),
            F("ap", "一下花几点行动点：至少 1 的整数，或一个配置名；不写照枪", "AP per action: an integer from 1, or a config name; defaults to the gun's", NumberOrConfig(1, GunFields.MaxAp)),
            F("costs_as_single", "照枪的单发花行动点", "Costs the gun's single shot AP", GunFields.Bool),
            F("suppresses", "打中、擦过记不记压制，缺省记", "Whether it suppresses, default true", GunFields.Bool),
            F("ground", "点地上一段，不点人", "Aims at a line on the ground instead of a person", GunFields.Bool),
            F("class_recoil", "后坐力乘类别的连发后坐力", "Recoil is scaled by the class burst recoil", GunFields.Bool),
            F("one_pull", "算一次单发，能触发“校准”", "Counts as one shot per pull for Calibrated", GunFields.Bool),
            F("one_pull_if_one", "一次只打一发的枪上算一扣一发", "Counts as one shot per pull on guns that fire one round per action", GunFields.Bool),
            F("part_calibrates", "装着追风时也能触发“校准”", "Calibrated also applies with the Tailwind part", GunFields.Bool),
            F("auto_mode", "监视、齐射、抵近替你开枪时换成哪一档，写模式 id", "Mode id used when watch, volley or close combat fires for you", GunFields.Text),
            F("min_spread", "散布每边不低于几度：整数或一个配置名", "Least spread per side in degrees: an integer or a config name", NumberOrConfig(0, 90)),
            F("once_per_round", "一回合只能开一次", "Once per turn", GunFields.Bool),
            F("needs_walk", "这回合走过才能开", "Only after walking this turn", GunFields.Bool),
            F("lists_targets", "命中牌子上列出每发打谁", "The hit card lists who each shot goes to", GunFields.Bool),
            F("default", "切不到别的档时用它", "Fallback mode", GunFields.Bool),
            F("start_option", "设置里新枪默认档的第几项", "Index in the starting mode setting", GunFields.Int(0, 99)),
        };


        internal static readonly string[] OwnFields = { "default", "start_option" };


        public static readonly string[] TipWords = { "next", "ap", "ap_now", "barrel_follow_ap", "min_spread", "burst_recoil_pct", "band_shots", "all_barrels_stamina" };

        private sealed class Table
        {
            internal readonly Dictionary<string, FireModeDef> ById = new Dictionary<string, FireModeDef>(StringComparer.Ordinal);
            internal FireModeDef[] ByMode;
            internal readonly FireModeDef[] Own = new FireModeDef[Names.Length];
            internal FireModeDef Default;
            internal int MaxRounds = 1;
            internal bool IsBasic;
        }

        private static readonly string[] Names = Enum.GetNames(typeof(FireMode));
        private static readonly object Gate = new object();
        private static readonly Dictionary<string, FireModeDef> Own = Switches();
        private static readonly SortedDictionary<string, Dictionary<string, FireModeDef>> Others = new SortedDictionary<string, Dictionary<string, FireModeDef>>(StringComparer.Ordinal);

        private static readonly List<string> Given = new List<string>();
        private static volatile Table _table;

        private static string _off = "\n";


        internal static void Refresh(Func<string, bool> stopped)
        {
            lock (Gate)
            {
                string off = "\n";
                foreach (string s in Others.Keys) if (stopped(s)) off += s + "\n";
                if (off == _off) return;
                _off = off;
                _table = null;
            }
        }


        internal static FireMode NumberOf(string id)
        {
            int n = Array.IndexOf(Names, id);
            if (n >= 0) return (FireMode)n;
            lock (Given)
            {
                n = Given.IndexOf(id);
                if (n < 0) { n = Given.Count; Given.Add(id); }
                return (FireMode)(Names.Length + n);
            }
        }


        public static string IdOf(FireMode m)
        {
            int n = (int)m;
            if (n < 0) return null;
            if (n < Names.Length) return Names[n];
            lock (Given) return n - Names.Length < Given.Count ? Given[n - Names.Length] : null;
        }


        internal static bool IsOwn(FireMode m) { return (int)m < Names.Length; }
        internal static bool IsOwn(string id) { return Array.IndexOf(Names, id) >= 0; }


        internal static FireModeDef OwnOf(FireMode m)
        {
            Table now = Now;
            return m >= 0 && (int)m < now.Own.Length ? now.Own[(int)m] : null;
        }


        internal static bool IsBasic { get { return Now.IsBasic; } }


        private static Dictionary<string, FireModeDef> Switches()
        {
            var d = new Dictionary<string, FireModeDef>(StringComparer.Ordinal);
            foreach (FireModeDef m in new[]
            {
                new FireModeDef { Id = "Stun", LabelKey = "nightrun.battle.mode_label_stun", NameKey = "nightrun.battle.mode_stun", TipKey = "nightrun.battle.mode_tip_stun", TipArgs = new[] { "next" } },
                new FireModeDef { Id = "Harm", LabelKey = "nightrun.battle.mode_label_harm", NameKey = "nightrun.battle.mode_harm", TipKey = "nightrun.battle.mode_tip_harm", TipArgs = new[] { "next" } },
            })
            {
                m.Source = GunRegistry.BuiltInSource;
                m.Mode = (FireMode)Array.IndexOf(Names, m.Id);
                d[m.Id] = m;
            }
            return d;
        }

        private static Table Now { get { return _table ?? Build(); } }


        public static FireModeDef ById(string id) { FireModeDef d; return id != null && Now.ById.TryGetValue(id, out d) ? d : null; }


        public static FireModeDef Of(FireMode m) { FireModeDef[] all = Now.ByMode; return m >= 0 && (int)m < all.Length ? all[(int)m] : null; }


        public static FireModeDef Default { get { return Now.Default; } }


        internal static int MaxRounds { get { return Now.MaxRounds; } }


        public static FireModeDef StartOf(int option)
        {
            foreach (FireModeDef d in Now.Own) if (d != null && d.StartOption == option) return Of(d.Mode);
            return Default;
        }


        internal static bool CanFireOnce(HeldItem held, FireModeDef d, int rounds = 0)
        {
            if (d.Mode == FireMode.Grenade) return held.Weapon.UnderLoaded > 0;
            return held.BlockFor(rounds > 0 ? rounds : d.RoundsOn(held.Weapon)) == null;
        }


        internal static bool Stands(FireModeDef d) { return d.Fire != null && !d.Ground && d.Mode != FireMode.Grenade; }

        private static Table Build()
        {
            GunRegistry.OwnReady();
            lock (Gate)
            {
                if (_table != null) return _table;
                var t = new Table();
                foreach (FireModeDef d in Own.Values) { t.ById[d.Id] = d; t.Own[(int)d.Mode] = d; }
                t.IsBasic = true;
                foreach (KeyValuePair<string, Dictionary<string, FireModeDef>> mod in Others)
                    foreach (FireModeDef d in mod.Value.Values)
                    {
                        if (_off.IndexOf("\n" + mod.Key + "\n", StringComparison.Ordinal) >= 0) break;
                        t.IsBasic = false;
                        FireModeDef old;
                        if (t.ById.TryGetValue(d.Id, out old)) Say(d.Id, d.Source + " 盖掉了 " + old.Source + " 登的");
                        t.ById[d.Id] = d;
                    }
                int most = Names.Length;
                foreach (FireModeDef d in t.ById.Values) most = Math.Max(most, (int)d.Mode + 1);
                t.ByMode = new FireModeDef[most];
                foreach (FireModeDef d in t.ById.Values)
                {
                    t.ByMode[(int)d.Mode] = d;
                    if (t.Own.Length > (int)d.Mode && t.Own[(int)d.Mode] != null && t.Own[(int)d.Mode].Default) t.Default = d;
                    t.MaxRounds = Math.Max(t.MaxRounds, d.Rounds);
                }
                foreach (FireModeDef d in t.ById.Values)
                {
                    FireModeDef to;
                    if (d.AutoMode != null && (!t.ById.TryGetValue(d.AutoMode, out to) || !Stands(to))) Say(d.Id, "auto_mode " + d.AutoMode + " 没登过、是点地的或者是下挂那一档，不换");
                }
                return _table = t;
            }
        }


        internal static void Register(string source, string id, Dictionary<string, object> fields, Action<Dictionary<string, object>> fire)
        {
            if (string.IsNullOrEmpty(source) || string.IsNullOrEmpty(id) || fields == null || fire == null) { Say(id ?? "null", "缺 source、id、定义或开火函数，不收"); return; }
            if (GunRegistry.Shut(id)) return;
            bool own = source == GunRegistry.BuiltInSource;
            if (own && !GunRegistry.OwnTurn) { Say(id, source + " 是长夜自己的名字，不收"); return; }
            var d = new FireModeDef { Id = id, Source = source, Fire = fire, Mode = NumberOf(id) };
            foreach (KeyValuePair<string, object> kv in fields)
            {
                GunField f = Array.Find(Fields, x => x.Name == kv.Key);
                if (f == null) { Say(id, "没有 " + kv.Key + " 这一栏，不收"); continue; }
                if (!own && Array.IndexOf(OwnFields, kv.Key) >= 0) { Say(id, kv.Key + " 只有长夜自己的档用，不收"); continue; }
                object v = f.Read(kv.Value, why => Say(id, kv.Key + "：" + why));
                if (v != null) d.Set(f.Name, v);
            }
            if (d.NameKey == null) { Say(id, "没有 name_key，不收"); return; }
            if (d.Ground && (d.OncePerRound || d.NeedsWalk)) { Say(id, "点地的档不能写 once_per_round、needs_walk，这两栏不收"); d.OncePerRound = d.NeedsWalk = false; }
            lock (Gate)
            {
                Dictionary<string, FireModeDef> mine = Own;
                if (!own && !Others.TryGetValue(source, out mine)) Others[source] = mine = new Dictionary<string, FireModeDef>(StringComparer.Ordinal);
                mine[id] = d;
                _table = null;
            }
        }

#if !NR_RELEASE

        public static void DevRegister(string source, string id, Dictionary<string, object> def, Action<Dictionary<string, object>> fire) { Register(source, id, def, fire); }
        public static void DevRemove(string source) { lock (Gate) { if (Others.Remove(source)) _table = null; } }
#endif

        internal static void Say(string id, string why) { GunRegistry.Say("[登记模式] " + id + "：" + why); }

        private static GunField F(string name, string zh, string en, Func<object, Action<string>, object> read) { return new GunField { Name = name, Zh = zh, En = en, Read = read }; }

        private static Func<object, Action<string>, object> NumberOrConfig(int min, int max)
        {
            Func<object, Action<string>, object> number = GunFields.Int(min, max);
            return (v, why) =>
            {
                string key = v as string;
                if (key == null) return number(v, why);
                object now = ConfigKeys.Get(Placements.Default, key);
                if (now is int && (int)now >= min) return key;
                why(now is int ? key + " 现在是 " + now + "，至少要 " + min : "没有这个整数配置 " + key);
                return null;
            };
        }

        private static object Words(object v, Action<string> why)
        {
            var a = v as string[];
            if (a == null) { why("要字符串数组"); return null; }
            foreach (string s in a) if (Array.IndexOf(TipWords, s) < 0) { why("不认识的 " + (s ?? "null")); return null; }
            return a.Clone();
        }
    }
}
