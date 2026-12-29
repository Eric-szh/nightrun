using System;
using System.Collections.Generic;

namespace NightRun.Rules
{




    public sealed class ModBook
    {
        public readonly StatLines Lines;
        public readonly BattleMoments Moments;

        public readonly bool IsBasic;

        internal readonly bool HasLines;

        internal readonly Commander[] Commanders;

        internal readonly TargetRule[] TargetRules;

        internal readonly TargetRule[] HoldRules;
        private readonly Dictionary<string, ModStateDef> _states = new Dictionary<string, ModStateDef>(StringComparer.Ordinal);

        private readonly Dictionary<string, AllyDef> _allies;

        private readonly Dictionary<string, AllyItemDef> _allyItems;

        public bool HasAllyItems { get { return _allyItems != null; } }

        public AllyItemDef AllyItemOf(string id) { AllyItemDef d; return _allyItems != null && id != null && _allyItems.TryGetValue(id, out d) ? d : null; }

        public readonly bool HasAllies;

        internal readonly bool HasMinds;

        internal readonly ActDef[] Acts;
        private readonly List<ModStep> _steps = new List<ModStep>();

        private readonly GroundKind[] _grounds;

        private readonly LockedBoxKind[] _boxes;

        public readonly TraitDef[] Traits;
        public TraitDef TraitOf(string id) { foreach (TraitDef t in Traits) if (t.Id == id) return t; return null; }

        internal ModBook(IEnumerable<ModStateDef> states, List<StatLine> lines, List<ModStep> steps, List<Commander> commanders, List<TargetRule> targets, List<TargetRule> holds, List<AllyDef> allies, List<AllyItemDef> allyItems, List<ActDef> acts, List<GroundKind> grounds, List<TraitDef> traits, List<LockedBoxKind> boxes, bool basic)
        {
            Traits = traits.ToArray();
            _boxes = boxes.ToArray();
            _grounds = grounds.ToArray();
            if (allyItems.Count > 0) _allyItems = new Dictionary<string, AllyItemDef>(StringComparer.Ordinal);
            foreach (AllyItemDef d in allyItems)
            {
                if (_allyItems.ContainsKey(d.Item)) ModRegistry.Say(d.What, _allyItems[d.Item].Source + " 先登过这件物品，照先登的");
                else _allyItems[d.Item] = d;
            }
            TargetRules = Sorted(targets);
            HoldRules = Sorted(holds);
            Acts = acts.ToArray();
            Commanders = commanders.ToArray();
            HasAllies = allies.Count > 0;
            HasMinds = allies.Exists(d => d.Brain != null || d.Plan != null);
            if (allies.Count > 0) _allies = new Dictionary<string, AllyDef>(StringComparer.Ordinal);
            foreach (AllyDef d in allies) _allies[d.Id] = d;
            foreach (ModStateDef d in states) _states[d.Id] = d;
            _steps = steps;
            IsBasic = basic;
            HasLines = lines.Exists(l => l.Source != GunRegistry.BuiltInSource);
            if (lines.Count == 0) Lines = StatLines.Own;
            else
            {
                var all = new List<StatLine>(StatLines.Own.All);
                all.AddRange(lines);
                Lines = new StatLines(all.ToArray());
            }
            Moments = steps.Count == 0 ? BattleMoments.Own : new BattleMoments(steps);
        }

        private static TargetRule[] Sorted(List<TargetRule> all)
        {
            var order = new SortedDictionary<int, List<TargetRule>>();
            foreach (TargetRule r in all) { List<TargetRule> l; if (!order.TryGetValue(r.Order, out l)) order[r.Order] = l = new List<TargetRule>(); l.Add(r); }
            var rules = new List<TargetRule>();
            foreach (List<TargetRule> l in order.Values) rules.AddRange(l);
            return rules.ToArray();
        }

#if !NR_RELEASE

        public ModBook DevWith(StatLines lines) { return new ModBook(this, lines); }
        private ModBook(ModBook o, StatLines lines) { Traits = o.Traits; _grounds = o._grounds; _boxes = o._boxes; _states = o._states; _allies = o._allies; _allyItems = o._allyItems; HasMinds = o.HasMinds; Acts = o.Acts; _steps = o._steps; Commanders = o.Commanders; TargetRules = o.TargetRules; HoldRules = o.HoldRules; IsBasic = false; HasLines = true; Moments = o.Moments; Lines = lines; }
#endif


        public AllyDef AllyOf(string id) { AllyDef d; return _allies != null && id != null && _allies.TryGetValue(id, out d) ? d : null; }


        internal bool AllyTakes(Unit u, string state) { AllyDef d = u.IsAlly && u.Id != Battle.HeroId ? AllyOf(u.Kind) : null; return d == null || d.Takes(state); }


        internal GroundKind GroundOf(string id) { foreach (GroundKind k in _grounds) if (k.Id == id) return k; return null; }

        internal int NoOf(GroundKind k) { return _steps.Count + Acts.Length + Array.IndexOf(_grounds, k) + 1; }


        public LockedBoxKind LockedBoxOf(string id) { return Array.Find(_boxes, k => k.Id == id); }

        internal int NoOf(LockedBoxKind k) { return _steps.Count + Acts.Length + _grounds.Length + Array.IndexOf(_boxes, k) + 1; }


        public ActDef ActOf(string id) { foreach (ActDef d in Acts) if (d.Id == id) return d; return null; }


        internal ActionQuote CheckAct(Battle b, Unit u, BattleAction a) { return ActRules.Check(b, u, a, true); }


        internal ModStateDef StateOf(string source, string name) { ModStateDef d; return name != null && _states.TryGetValue(ModStateDef.Key(source, name), out d) ? d : null; }

        public ModStateDef DefOf(BattleState s) { ModStateDef d; return s is ModState && _states.TryGetValue(s.Id, out d) ? d : null; }


        internal int NoOf(ModStep s) { return _steps.IndexOf(s) + 1; }

        internal int NoOf(ActDef d) { return _steps.Count + Array.IndexOf(Acts, d) + 1; }

        public bool StepOf(int no, out string source, out string name)
        {
            ActDef d = no > _steps.Count && no <= _steps.Count + Acts.Length ? Acts[no - _steps.Count - 1] : null;
            if (d != null) { source = d.Source; name = d.Name; return true; }
            int g = no - _steps.Count - Acts.Length - 1;
            if (g >= 0 && g < _grounds.Length) { source = _grounds[g].Source; name = _grounds[g].Label; return true; }
            if (g >= _grounds.Length && g - _grounds.Length < _boxes.Length) { source = _boxes[g - _grounds.Length].Source; name = _boxes[g - _grounds.Length].Label; return true; }
            bool ok = no >= 1 && no <= _steps.Count;
            source = ok ? _steps[no - 1].Source : null;
            name = ok ? _steps[no - 1].Name : null;
            return ok;
        }
    }





    public static class ModRegistry
    {

        private sealed class Module
        {

            internal readonly List<KeyValuePair<string, StatLine>> Lines = new List<KeyValuePair<string, StatLine>>(), FnLines = new List<KeyValuePair<string, StatLine>>();
            internal readonly List<KeyValuePair<string, ModStep>> Steps = new List<KeyValuePair<string, ModStep>>();
            internal readonly List<KeyValuePair<string, ModStateDef>> Kinds = new List<KeyValuePair<string, ModStateDef>>();
            internal readonly List<KeyValuePair<string, Commander>> Commanders = new List<KeyValuePair<string, Commander>>();
            internal readonly List<KeyValuePair<string, TargetRule>> Targets = new List<KeyValuePair<string, TargetRule>>(), Holds = new List<KeyValuePair<string, TargetRule>>();
            internal readonly List<KeyValuePair<string, AllyDef>> Allies = new List<KeyValuePair<string, AllyDef>>();
            internal readonly List<KeyValuePair<string, AllyItemDef>> AllyItems = new List<KeyValuePair<string, AllyItemDef>>();
            internal readonly List<KeyValuePair<string, ActDef>> Acts = new List<KeyValuePair<string, ActDef>>();
            internal readonly List<KeyValuePair<string, GroundKind>> Grounds = new List<KeyValuePair<string, GroundKind>>();
            internal readonly List<KeyValuePair<string, LockedBoxKind>> Boxes = new List<KeyValuePair<string, LockedBoxKind>>();
            internal readonly List<KeyValuePair<string, TraitDef>> Traits = new List<KeyValuePair<string, TraitDef>>();


            internal readonly List<KeyValuePair<string, Func<object, bool>>> Keepers = new List<KeyValuePair<string, Func<object, bool>>>();


            internal int Count { get { return Lines.Count + FnLines.Count + Steps.Count + Commanders.Count + Targets.Count + Holds.Count + Allies.Count + AllyItems.Count + Acts.Count + Grounds.Count + Traits.Count + Boxes.Count; } }

            internal static void Put<T>(List<KeyValuePair<string, T>> l, string key, T v)
            {
                int i = l.FindIndex(x => x.Key == key);
                if (i >= 0) l[i] = new KeyValuePair<string, T>(key, v); else l.Add(new KeyValuePair<string, T>(key, v));
            }
        }

        private static readonly object Gate = new object();
        private static readonly Module Own = new Module();
        private static readonly SortedDictionary<string, Module> Others = new SortedDictionary<string, Module>(StringComparer.Ordinal);
        private static string _off = "";
        private static volatile ModBook _now, _basic;


        public static Func<object> Where;

        internal static void Say(string what, string why) { GunRegistry.Say("[登记] " + what + "：" + why); }


        internal static int? Whole(object v)
        {
            if (v is int) return (int)v;
            return v is long ? (int)Math.Max(int.MinValue, Math.Min(int.MaxValue, (long)v)) : (int?)null;
        }

        private static readonly HashSet<string> _said = new HashSet<string>(StringComparer.Ordinal);

        internal static bool First(string kind) { lock (_said) return _said.Add(kind); }


        internal static Dictionary<string, object> Table(object v)
        {
            var ints = v as Dictionary<string, int>;
            if (ints == null) return v as Dictionary<string, object>;
            var d = new Dictionary<string, object>(ints.Count);
            foreach (KeyValuePair<string, int> kv in ints) d[kv.Key] = kv.Value;
            return d;
        }


        internal static int Keep(int n, int lo, int hi, string name, Action<string> say)
        {
            int kept = Math.Max(lo, Math.Min(hi, n));
            if (kept != n) say(name + " 超了，照 " + kept + " 算");
            return kept;
        }




        private static Module Door(string source, string name)
        {
            if (string.IsNullOrEmpty(source) || string.IsNullOrEmpty(name)) { Say((source ?? "null") + " 的 " + (name ?? "null"), "缺 source 或登记名，不收"); return null; }
            string what = source + " 的 " + name;
            foreach (string s in new[] { source, name }) if (s.IndexOfAny(new[] { ':', '|', '\n' }) >= 0) { Say(what, "名字里不能有冒号、竖线、换行，不收"); return null; }
            if (AuthorCalls.Inside) { Say(what, "正在跑登记的函数，不收"); return null; }
            if (GunRegistry.Shut(what)) return null;
            if (source == GunRegistry.BuiltInSource)
            {
                if (GunRegistry.OwnTurn) return Own;
                Say(what, source + " 是长夜自己的名字，不收");
                return null;
            }
            GunRegistry.OwnReady();
            Module m;
            lock (Gate) if (!Others.TryGetValue(source, out m)) Others[source] = m = new Module();
            return m;
        }


        internal static void StatLine(string source, string name, string stat, Dictionary<string, object> options, object value)
        {
            Module m = Door(source, name);
            StatLine l = m == null ? null : ModStats.Make(source, name, stat, options, value);
            if (l == null) return;
            string key = l.Stat + " " + name;
            bool fn = value is Delegate;
            lock (Gate) { (fn ? m.Lines : m.FnLines).RemoveAll(x => x.Key == key); Module.Put(fn ? m.FnLines : m.Lines, key, l); _now = _basic = null; }
        }


        internal static void State(string source, string name, Dictionary<string, object> options)
        {
            Module m = Door(source, name);
            ModStateDef d = m == null ? null : ReadState(source, name, options);
            if (d == null) return;
            lock (Gate) { Module.Put(m.Kinds, name, d); _now = _basic = null; }
        }


        internal static void Ground(string source, string name, Dictionary<string, object> options)
        {
            Module m = Door(source, name);
            if (m == null) return;
            if (Array.IndexOf(GroundKinds.Reserved, name) >= 0) { Say(source + " 的 " + name, name + " 是长夜占着的名字，不收"); return; }
            GroundKind k = GroundKind.Read(source, name, options);
            if (k == null) return;
            lock (Gate) { Module.Put(m.Grounds, name, k); _now = _basic = null; }
        }


        internal static void LockedBox(string source, string name, Dictionary<string, object> options)
        {
            Module m = Door(source, name);
            LockedBoxKind k = m == null ? null : LockedBoxFields.Read(source, name, options);
            if (k == null) return;
            lock (Gate) { Module.Put(m.Boxes, name, k); _now = _basic = null; }
        }


        internal static void Moment(string source, string name, string moment, Dictionary<string, object> options, Action<Dictionary<string, object>> act)
        {
            Module m = Door(source, name);
            ModStep s = m == null ? null : ModStep.Make(source, name, moment, options, act);
            if (s == null) return;
            lock (Gate) { Module.Put(m.Steps, s.Moment + " " + name, s); _now = _basic = null; }
        }


        internal static void Commander(string source, string name, Dictionary<string, object> options, Func<Dictionary<string, object>, object> act)
        {
            Module m = Door(source, name);
            Commander c = m == null ? null : Rules.Commander.Make(source, name, options, act);
            if (c == null) return;
            lock (Gate) { Module.Put(m.Commanders, name, c); _now = _basic = null; }
        }


        internal static void TargetRule(string source, string name, Dictionary<string, object> options, Func<Dictionary<string, object>, object> pick)
        {
            Module m = Door(source, name);
            TargetRule r = m == null ? null : Rules.TargetRule.Make(source, name, options, pick);
            if (r == null) return;
            lock (Gate) { Module.Put(m.Targets, name, r); _now = _basic = null; }
        }


        internal static void HoldRule(string source, string name, Dictionary<string, object> options, Func<Dictionary<string, object>, object> pick)
        {
            Module m = Door(source, name);
            TargetRule r = m == null ? null : Rules.TargetRule.Make(source, name, options, pick);
            if (r == null) return;
            lock (Gate) { Module.Put(m.Holds, name, r); _now = _basic = null; }
        }


        internal static void Ally(string source, string name, Dictionary<string, object> row)
        {
            Module m = Door(source, name);
            AllyDef d = m == null ? null : AllyFields.Read(source, name, row);
            if (d == null) return;
            lock (Gate) { Module.Put(m.Allies, name, d); _now = _basic = null; }
        }


        internal static void AllyItem(string source, string item, Dictionary<string, object> row)
        {
            Module m = Door(source, item);
            AllyItemDef d = m == null ? null : AllyItemFields.Read(source, item, row);
            if (d == null) return;
            lock (Gate) { Module.Put(m.AllyItems, item, d); _now = _basic = null; }
        }


        internal static void Trait(string source, string name, Dictionary<string, object> row)
        {
            Module m = Door(source, name);
            TraitDef d = m == null ? null : TraitFields.Read(source, name, row);
            if (d == null) return;
            lock (Gate) { Module.Put(m.Traits, name, d); _now = _basic = null; }
        }


        internal static void Action(string source, string name, Dictionary<string, object> row, Action<Dictionary<string, object>> act)
        {
            Module m = Door(source, name);
            ActDef d = m == null ? null : ActFields.Read(source, name, row, act);
            if (d == null) return;
            lock (Gate) { Module.Put(m.Acts, name, d); _now = _basic = null; }
        }

        private static ActDef[] _people = new ActDef[0];

        internal static void People(ActDef[] talks) { if (_people.Length + talks.Length > 0) lock (Gate) { _people = talks; _now = _basic = null; } }


        private static readonly List<Module> _guests = new List<Module>();
#if !NR_RELEASE

        public static void DevAsOwn(string source, Action go)
        {
            Module m;
            lock (Gate)
            {
                if (!Others.TryGetValue(source, out m)) throw new InvalidOperationException("没登记过：" + source);
                Others.Remove(source); _guests.Add(m); _now = _basic = null;
            }
            try { go(); }
            finally { lock (Gate) { _guests.Remove(m); Others[source] = m; _now = _basic = null; } }
        }
#endif

        public static void Keepsake(string source, string name, Func<object, bool> keep)
        {
            Module m = Door(source, name);
            if (m == null) return;
            if (keep == null) { Say(source + " 的 " + name, "register_keepsake 缺函数，不收"); return; }
            lock (Gate) { Module.Put(m.Keepers, name, keep); _keepers = null; }
        }


        private static volatile KeyValuePair<string, Func<object, bool>>[] _keepers;


        public static bool Keeps(object item)
        {
            foreach (KeyValuePair<string, Func<object, bool>> k in _keepers ?? AllKeepers())
            {
                bool yes = false;
                AuthorCalls.Enter();
                try { yes = k.Value(item); }
                catch (Exception e) { Say(k.Key, "倒下不丢的函数出错，这件当作不留：" + e.GetType().Name + ": " + e.Message); }
                finally { AuthorCalls.Leave(); }
                if (yes) return true;
            }
            return false;
        }

        private static KeyValuePair<string, Func<object, bool>>[] AllKeepers()
        {
            lock (Gate)
            {
                var l = new List<KeyValuePair<string, Func<object, bool>>>();
                foreach (KeyValuePair<string, Module> m in Others)
                {
                    if (_off.IndexOf("\n" + m.Key + "\n", StringComparison.Ordinal) >= 0) continue;
                    foreach (KeyValuePair<string, Func<object, bool>> k in m.Value.Keepers) l.Add(new KeyValuePair<string, Func<object, bool>>(m.Key + " 的 " + k.Key, k.Value));
                }
                return _keepers = l.ToArray();
            }
        }

        private static readonly string[] EndNames = { "turn_end", "acted", "round", "room", "trip" };
        private static readonly string[] OnNames = { "unit", "room", "gun" };

        private static ModStateDef ReadState(string source, string name, Dictionary<string, object> options)
        {
            string id = source + " 的 " + name;
            Ends? ends = null;
            StateOn on = StateOn.Unit;
            string badge = null;
            var vars = new SortedDictionary<string, int>(StringComparer.Ordinal);
            var lists = new SortedDictionary<string, int[]>(StringComparer.Ordinal);
            foreach (KeyValuePair<string, object> kv in options ?? new Dictionary<string, object>())
            {
                var s = kv.Value as string;
                switch (kv.Key)
                {
                    case "on":
                        int place = Array.IndexOf(OnNames, s);
                        if (place < 0) { Say(id, "on 只收 " + string.Join("、", OnNames) + "，不收"); return null; }
                        on = (StateOn)place;
                        break;
                    case "ends":
                        int at = Array.IndexOf(EndNames, s);
                        if (at >= 0) ends = (Ends)at;
                        break;
                    case "badge": badge = GunFields.Text(kv.Value, why => Say(id, "badge " + why)) as string; break;
                    case "fields":
                        if (!Vars(kv.Value, vars, lists)) { Say(id, "fields 要一张“名字 → 整数”的表，不收"); return null; }
                        break;
                    default: Say(id, "没有 " + kv.Key + " 这一项，不看它"); break;
                }
            }
            if (ends == null) { Say(id, "ends 必填，只收 " + string.Join("、", EndNames) + "，不收"); return null; }
            if (on == StateOn.Room && (ends == Ends.Acted || ends == Ends.Trip)) { Say(id, "房间的状态没有 acted、trip，不收"); return null; }
            return new ModStateDef(source, name, ends.Value, on, badge, vars, lists);
        }

        private static bool Vars(object v, SortedDictionary<string, int> into, SortedDictionary<string, int[]> lists)
        {
            Dictionary<string, object> any = Table(v);
            if (any == null) return false;
            foreach (KeyValuePair<string, object> kv in any)
            {
                var many = kv.Value as int[];
                if (many != null) { lists[kv.Key] = (int[])many.Clone(); continue; }
                int? n = Whole(kv.Value);
                if (n == null) return false;
                into[kv.Key] = n.Value;
            }
            return true;
        }


        public static void Remove(string source) { lock (Gate) { if (Others.Remove(source)) { _now = null; _keepers = null; } } }


        internal static void Refresh(Func<string, bool> stopped)
        {
            lock (Gate)
            {
                string off = "\n";
                foreach (string s in Others.Keys) if (stopped(s)) off += s + "\n";
                if (off == _off) return;
                _off = off;
                _now = null;
                _keepers = null;
            }
        }




        public static ModBook Now { get { return _now ?? Build(false); } }

        public static ModBook Basic { get { return _basic ?? Build(true); } }

        private static ModBook Build(bool basic)
        {
            GunRegistry.OwnReady();
            lock (Gate)
            {
                ModBook had = basic ? _basic : _now;
                if (had != null) return had;
                var mods = new List<Module> { Own };
                mods.AddRange(_guests);
                int own = mods.Count;
                if (!basic) foreach (KeyValuePair<string, Module> kv in Others) if (_off.IndexOf("\n" + kv.Key + "\n", StringComparison.Ordinal) < 0) mods.Add(kv.Value);
                ActDef[] people = Array.FindAll(_people, d => d.Source == GunRegistry.BuiltInSource || !basic && _off.IndexOf("\n" + d.Source + "\n", StringComparison.Ordinal) < 0);
                bool guests = Array.Exists(people, d => d.Source != GunRegistry.BuiltInSource);
                if (!basic && !guests && mods.FindIndex(own, m => m.Count + m.Kinds.Count > 0) < 0) return _now = Build(true);
                var states = new List<ModStateDef>();
                var lines = new List<StatLine>();
                var steps = new List<ModStep>();
                var commanders = new List<Commander>();
                var targets = new List<TargetRule>();
                var holds = new List<TargetRule>();
                var allies = new List<AllyDef>();
                var allyItems = new List<AllyItemDef>();
                var acts = new List<ActDef>(); var grounds = new List<GroundKind>();
                var traits = new List<TraitDef>();
                var boxes = new List<LockedBoxKind>();
                bool same = !guests && mods.FindIndex(own, m => m.Count > 0) < 0;
                foreach (Module m in mods)
                {
                    foreach (KeyValuePair<string, ModStateDef> x in m.Kinds) states.Add(x.Value);
                    foreach (KeyValuePair<string, StatLine> x in m.Lines) lines.Add(x.Value);
                    foreach (KeyValuePair<string, StatLine> x in m.FnLines) lines.Add(x.Value);
                    foreach (KeyValuePair<string, ModStep> x in m.Steps) steps.Add(x.Value);
                    foreach (KeyValuePair<string, Commander> x in m.Commanders) commanders.Add(x.Value);
                    foreach (KeyValuePair<string, TargetRule> x in m.Targets) targets.Add(x.Value);
                    foreach (KeyValuePair<string, TargetRule> x in m.Holds) holds.Add(x.Value);
                    foreach (KeyValuePair<string, AllyDef> x in m.Allies) allies.Add(x.Value);
                    foreach (KeyValuePair<string, AllyItemDef> x in m.AllyItems) allyItems.Add(x.Value);
                    foreach (KeyValuePair<string, ActDef> x in m.Acts) acts.Add(x.Value);
                    foreach (KeyValuePair<string, GroundKind> x in m.Grounds) grounds.Add(x.Value);
                    foreach (KeyValuePair<string, LockedBoxKind> x in m.Boxes) boxes.Add(x.Value);
                    foreach (KeyValuePair<string, TraitDef> x in m.Traits) { traits.Add(x.Value); states.Add(ModStateDef.OfTrait(x.Value)); }
                }
                acts.AddRange(people);
                var made = new ModBook(states, lines, steps, commanders, targets, holds, allies, allyItems, acts, grounds, traits, boxes, same);
                foreach (ModStep s in steps) s.CheckNobody(made);
                foreach (ActDef a in acts)
                {
                    ModStateDef need = a.State.Name != null ? made.StateOf(a.Source, a.State.Name) : null;
                    if (need != null && need.On == StateOn.Gun) ModRegistry.Say(a.Id, "按钮的 state 不收挂在枪上的状态（" + a.State.Name + "），这个按钮永远不出现；写在 can 里，看 hero 的 guns");
                }
                if (basic) _basic = made; else _now = made;
                return made;
            }
        }




        internal static bool Put(string source, string name, Dictionary<string, object> vars)
        {
            StateBag bag;
            ModStateDef d = Yours(source, name, out bag);
            if (d == null) return false;
            ModState.Write(bag, d, vars);
            return true;
        }


        internal static bool Drop(string source, string name)
        {
            StateBag bag;
            ModStateDef d = Yours(source, name, out bag);
            return d != null && bag.Drop(d.Id);
        }

        private static ModStateDef Yours(string source, string name, out StateBag bag)
        {
            bag = null;
            string what = (source ?? "null") + " 的 " + (name ?? "null");
            object at = Where != null ? Where() : null;
            var b = at as Battle;
            ModStateDef d = (b != null ? b.Guns.Mods : Now).StateOf(source, name);
            if (d == null) { Say(what, "没登记过这种状态，不做"); return null; }
            if (AuthorCalls.Inside || (b != null && b.Guns.Busy)) { Say(what, "正在做动作，put_state、drop_state 不收；时机函数里用 ctx 的 set_state"); return null; }
            if (d.On == StateOn.Gun) { Say(what, "是挂在枪上的，put_state、drop_state 不收；在函数里用 ctx 的 set_state，写 gun"); return null; }
            var lo = at as Loadout;
            StateBag hero = b != null ? b.Hero.States : lo != null ? lo.States : null;
            bag = d.BagIn(b, hero, hero, 0);
            if (bag == null) Say(what, at == null ? "不在夜行里，put_state、drop_state 不收" : "房间的状态进了房间才放得了，不收");
            return bag != null ? d : null;
        }
    }
}
