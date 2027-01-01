using System;
using System.Collections.Generic;

namespace NightRun.Rules
{
    using static NightRun.Rules.FieldRows<NightRun.Rules.FireModeDef>;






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

        internal object Ap;

        internal int RoundsOn(WeaponSpec w) { return w.Shotgun || w.Grenade || Mode == FireMode.Grenade ? 1 : Rounds; }

        public bool CostsAsSingle;

        public bool Suppresses = true;

        public bool Ground;

        public bool ClassRecoil;

        public bool OnePull, OnePullIfOne;

        public bool PartCalibrates;

        public string AutoMode;

        internal object MinSpread;

        public bool OncePerRound, NeedsWalk;

        public StrikeCamera? Camera;

        public bool ListsTargets;

        public bool CloseBurst;

        public bool Default;

        public int StartOption = -1;


        public int ApOf(RulesConfig c) { return Ap == null ? -1 : Number(c, Ap); }

        public int MinSpreadOf(RulesConfig c) { return MinSpread == null ? 0 : Number(c, MinSpread); }
        private static int Number(RulesConfig c, object v) { return v is int ? (int)v : (int)ConfigKeys.Get(c, (string)v); }


        internal StatRow HitRow(int add) { return new StatRow { Id = "mode", Row = ModRow.Of(Source, NameKey, false), Value = add, Source = Source }; }

        internal ModStateDef StateOf(ModBook book, string name) { return book.StateOf(Source, name); }


        public static FireModeDef ById(string id) { return FireModes.ById(id); }


        public static FireModeDef Of(FireMode m) { return FireModes.Of(m); }
    }




    public static class FireModes
    {

        internal static readonly FieldTable<FireModeDef> Table = new FieldTable<FireModeDef>(
            F("name_key", "必填：名字，字表里的一个键", "Required: localization key of the name", GunFields.Text, (d, v) => d.NameKey = (string)v),
            F("label_key", "模式按钮上的字，字表里的一个键", "Localization key of the button label", GunFields.Text, (d, v) => d.LabelKey = (string)v),
            F("tip_key", "模式按钮的讲解，字表里的一个键", "Localization key of the button tooltip", GunFields.Text, (d, v) => d.TipKey = (string)v),
            F("tip_args", "讲解里 {0}、{1} 依次是什么：next、ap、ap_now、barrel_follow_ap、min_spread、burst_recoil_pct、band_shots、all_barrels_stamina", "What {0}, {1}... stand for in the tooltip", Words, (d, v) => d.TipArgs = (string[])v),
            F("icon", "按钮图标", "Button icon", GunFields.Text, (d, v) => d.Icon = (string)v),
            F("one_name_key", "一次只打一发的枪上叫什么", "Name on guns that fire one round per action", GunFields.Text, (d, v) => d.OneNameKey = (string)v),
            F("shell_name_key", "霰弹枪、榴弹发射器上叫什么", "Name on shotguns and grenade launchers", GunFields.Text, (d, v) => d.ShellNameKey = (string)v),
            F("class_note_key", "类别说明里多一句", "Extra line in the class description", GunFields.Text, (d, v) => d.ClassNoteKey = (string)v),
            F("panel_note_key", "枪械面板“火力”那一行多一句", "Extra note on the firepower row of the gun panel", GunFields.Text, (d, v) => d.PanelNoteKey = (string)v),
            F("button_from", "枪一次能打几发起出模式按钮，0 是不为它出按钮，缺省 1", "Shots per burst from which the mode button shows, 0 = never, default 1", GunFields.Int(0, GunFields.MaxShots), (d, v) => d.ButtonFrom = (int)v),
            F("min_shots", "枪一次能打几发起才有这一档", "Shots per burst needed to have this mode", GunFields.Int(0, GunFields.MaxShots), (d, v) => d.MinShots = (int)v),
            F("fixed_shots", "固定打几发；不写照枪一次几发", "Fixed number of shots; defaults to the gun's shots per burst", GunFields.Int(1, GunFields.MaxShots), (d, v) => d.FixedShots = (int)v),
            F("rounds", "每发扣几颗，缺省 1", "Rounds spent per shot, default 1", GunFields.Int(1, GunFields.MaxShots), (d, v) => d.Rounds = (int)v),
            F("ap", "一下花几点行动点：至少 1 的整数，或一个配置名；不写照枪", "AP per action: an integer from 1, or a config name; defaults to the gun's", NumberOrConfig(1, GunFields.MaxAp), (d, v) => d.Ap = v),
            F("costs_as_single", "照枪的单发花行动点", "Costs the gun's single shot AP", GunFields.Bool, (d, v) => d.CostsAsSingle = (bool)v),
            F("suppresses", "打中、擦过记不记压制，缺省记", "Whether it suppresses, default true", GunFields.Bool, (d, v) => d.Suppresses = (bool)v),
            F("ground", "点地上一段，不点人", "Aims at a line on the ground instead of a person", GunFields.Bool, (d, v) => d.Ground = (bool)v),
            F("class_recoil", "后坐力乘类别的连发后坐力", "Recoil is scaled by the class burst recoil", GunFields.Bool, (d, v) => d.ClassRecoil = (bool)v),
            F("one_pull", "算一次单发，能触发“校准”", "Counts as one shot per pull for Calibrated", GunFields.Bool, (d, v) => d.OnePull = (bool)v),
            F("one_pull_if_one", "一次只打一发的枪上算一扣一发", "Counts as one shot per pull on guns that fire one round per action", GunFields.Bool, (d, v) => d.OnePullIfOne = (bool)v),
            F("part_calibrates", "装着追风时也能触发“校准”", "Calibrated also applies with the Tailwind part", GunFields.Bool, (d, v) => d.PartCalibrates = (bool)v),
            F("auto_mode", "监视、齐射、抵近替你开枪时换成哪一档，写模式 id", "Mode id used when watch, volley or close combat fires for you", GunFields.Text, (d, v) => d.AutoMode = (string)v),
            F("min_spread", "散布每边不低于几度：整数或一个配置名", "Least spread per side in degrees: an integer or a config name", NumberOrConfig(0, 90), (d, v) => d.MinSpread = v),
            F("once_per_round", "一回合只能开一次", "Once per turn", GunFields.Bool, (d, v) => d.OncePerRound = (bool)v),
            F("needs_walk", "这回合走过才能开", "Only after walking this turn", GunFields.Bool, (d, v) => d.NeedsWalk = (bool)v),
            F("lists_targets", "命中牌子上列出每发打谁", "The hit card lists who each shot goes to", GunFields.Bool, (d, v) => d.ListsTargets = (bool)v),
            Opt("camera", "点第一下切到哪种镜头：" + StrikeCameras.Zh + "。不写：一颗颗打的是 shoulder；点地上的、霰弹枪、榴弹一律不切", "Camera after the first click: " + StrikeCameras.En + ". Default: shoulder for guns firing single bullets; modes aimed at the ground, shotguns and grenades never switch",
                (d, v, at) => { string why = StrikeCameras.Read(v, c => d.Camera = c); if (why != null) Say(d.Id, at + "：" + why + "，不收"); }),
            Ours("close_burst", "装着 F18 枪托时，近处多打几发", "Fires extra rounds up close with the close_burst part", GunFields.Bool, (d, v) => d.CloseBurst = (bool)v),
            Ours("default", "切不到别的档时用它", "Fallback mode", GunFields.Bool, (d, v) => d.Default = (bool)v),
            Ours("start_option", "设置里新枪默认档的第几项", "Index in the starting mode setting", GunFields.Int(0, 99), (d, v) => d.StartOption = (int)v));


        public static readonly string[] TipWords = { "next", "ap", "ap_now", "barrel_follow_ap", "min_spread", "burst_recoil_pct", "band_shots", "all_barrels_stamina" };

        private sealed class Book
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
        private static volatile Book _table;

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
            Book now = Now;
            return m >= 0 && (int)m < now.Own.Length ? now.Own[(int)m] : null;
        }


        internal static FireModeDef OneOf(string source, FireMode m)
        {
            Dictionary<string, FireModeDef> mine;
            FireModeDef d = null;
            string id = IdOf(m);
            lock (Gate) if (id != null && Others.TryGetValue(source, out mine)) mine.TryGetValue(id, out d);
            return d ?? OwnOf(m);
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

        private static Book Now { get { return _table ?? Build(); } }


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

        private static Book Build()
        {
            GunRegistry.OwnReady();
            lock (Gate)
            {
                if (_table != null) return _table;
                var t = new Book();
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
            Table.Read(d, fields, FieldLog.Self(source, why => Say(id, why), (at, x) => "没有 " + at + " 这一栏，不收"));
            if (d.NameKey == null) { Say(id, "没有 name_key，不收"); return; }
            if (d.Ground && (d.OncePerRound || d.NeedsWalk)) { Say(id, "点地的档不能写 once_per_round、needs_walk，这两栏不收"); d.OncePerRound = d.NeedsWalk = false; }
            if (d.Ground && d.Camera != null) { Say(id, "点地的档不切镜头，camera 不收"); d.Camera = null; }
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

        private static AuthorField<FireModeDef> F(string name, string zh, string en, Func<object, Action<string>, object> read, Action<FireModeDef, object> put)
        {
            return Told(name, zh, en, read, (d, v, why) => Say(d.Id, name + "：" + why), put);
        }


        private static AuthorField<FireModeDef> Ours(string name, string zh, string en, Func<object, Action<string>, object> read, Action<FireModeDef, object> put)
        {
            AuthorField<FireModeDef> f = F(name, zh, en, read, put);
            Func<FireModeDef, object, string, string> any = f.Read;
            f.Read = (d, v, at) =>
            {
                if (d.Source == GunRegistry.BuiltInSource) return any(d, v, at);
                Say(d.Id, name + " 只有长夜自己的档用，不收");
                return null;
            };
            return Untold(f);
        }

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
