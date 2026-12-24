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
        private readonly Dictionary<string, ModStateDef> _states = new Dictionary<string, ModStateDef>(StringComparer.Ordinal);
        private readonly List<ModStep> _steps = new List<ModStep>();

        internal ModBook(IEnumerable<ModStateDef> states, List<StatLine> lines, List<ModStep> steps, bool basic)
        {
            foreach (ModStateDef d in states) _states[d.Id] = d;
            _steps = steps;
            IsBasic = basic;
            HasLines = lines.Count > 0;
            if (lines.Count == 0) Lines = StatLines.Own;
            else
            {
                var all = new List<StatLine>(StatLines.Own.All);
                all.AddRange(lines);
                Lines = new StatLines(all.ToArray());
            }
            Moments = steps.Count == 0 ? BattleMoments.Own : new BattleMoments(steps);
        }

#if !NR_RELEASE

        public ModBook DevWith(StatLines lines) { return new ModBook(this, lines); }
        private ModBook(ModBook o, StatLines lines) { _states = o._states; _steps = o._steps; IsBasic = false; HasLines = true; Moments = o.Moments; Lines = lines; }
#endif


        internal ModStateDef StateOf(string source, string name) { ModStateDef d; return name != null && _states.TryGetValue(ModStateDef.Key(source, name), out d) ? d : null; }

        public ModStateDef DefOf(BattleState s) { ModStateDef d; return s is ModState && _states.TryGetValue(s.Id, out d) ? d : null; }
        internal IEnumerable<ModStateDef> StatesOf(string source) { foreach (ModStateDef d in _states.Values) if (d.Source == source) yield return d; }


        internal int NoOf(ModStep s) { return _steps.IndexOf(s) + 1; }

        public bool StepOf(int no, out string source, out string name)
        {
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


            internal int Count { get { return Lines.Count + FnLines.Count + Steps.Count; } }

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


        internal static void Moment(string source, string name, string moment, Dictionary<string, object> options, Action<Dictionary<string, object>> act)
        {
            Module m = Door(source, name);
            ModStep s = m == null ? null : ModStep.Make(source, name, moment, options, act);
            if (s == null) return;
            lock (Gate) { Module.Put(m.Steps, s.Moment + " " + name, s); _now = _basic = null; }
        }

        private static readonly string[] EndNames = { "turn_end", "acted", "round", "room", "trip" };

        private static ModStateDef ReadState(string source, string name, Dictionary<string, object> options)
        {
            string id = source + " 的 " + name;
            Ends? ends = null;
            bool room = false;
            string badge = null;
            var vars = new SortedDictionary<string, int>(StringComparer.Ordinal);
            foreach (KeyValuePair<string, object> kv in options ?? new Dictionary<string, object>())
            {
                var s = kv.Value as string;
                switch (kv.Key)
                {
                    case "on":
                        if (s != "unit" && s != "room") { Say(id, "on 只收 unit、room，不收"); return null; }
                        room = s == "room";
                        break;
                    case "ends":
                        int at = Array.IndexOf(EndNames, s);
                        if (at >= 0) ends = (Ends)at;
                        break;
                    case "badge": badge = GunFields.Text(kv.Value, why => Say(id, "badge " + why)) as string; break;
                    case "fields":
                        if (!Vars(kv.Value, vars)) { Say(id, "fields 要一张“名字 → 整数”的表，不收"); return null; }
                        break;
                    default: Say(id, "没有 " + kv.Key + " 这一项，不看它"); break;
                }
            }
            if (ends == null) { Say(id, "ends 必填，只收 " + string.Join("、", EndNames) + "，不收"); return null; }
            if (room && (ends == Ends.Acted || ends == Ends.Trip)) { Say(id, "房间的状态没有 acted、trip，不收"); return null; }
            return new ModStateDef(source, name, ends.Value, room, badge, vars);
        }

        private static bool Vars(object v, SortedDictionary<string, int> into)
        {
            Dictionary<string, object> any = Table(v);
            if (any == null) return false;
            foreach (KeyValuePair<string, object> kv in any)
            {
                int? n = Whole(kv.Value);
                if (n == null) return false;
                into[kv.Key] = n.Value;
            }
            return true;
        }


        public static void Remove(string source) { lock (Gate) { if (Others.Remove(source)) _now = null; } }


        internal static void Refresh(Func<string, bool> stopped)
        {
            lock (Gate)
            {
                string off = "\n";
                foreach (string s in Others.Keys) if (stopped(s)) off += s + "\n";
                if (off == _off) return;
                _off = off;
                _now = null;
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
                if (!basic) foreach (KeyValuePair<string, Module> kv in Others) if (_off.IndexOf("\n" + kv.Key + "\n", StringComparison.Ordinal) < 0) mods.Add(kv.Value);
                if (!basic && !mods.Exists(m => m != Own && m.Count + m.Kinds.Count > 0)) return _now = Build(true);
                var states = new List<ModStateDef>();
                var lines = new List<StatLine>();
                var steps = new List<ModStep>();
                bool same = true;
                foreach (Module m in mods)
                {
                    foreach (KeyValuePair<string, ModStateDef> x in m.Kinds) states.Add(x.Value);
                    foreach (KeyValuePair<string, StatLine> x in m.Lines) lines.Add(x.Value);
                    foreach (KeyValuePair<string, StatLine> x in m.FnLines) lines.Add(x.Value);
                    foreach (KeyValuePair<string, ModStep> x in m.Steps) steps.Add(x.Value);
                    if (m != Own && m.Count > 0) same = false;
                }
                var made = new ModBook(states, lines, steps, same);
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
            var lo = at as Loadout;
            if (b != null) bag = d.Room ? b.States : b.Player.States;
            else if (lo != null && !d.Room) bag = lo.States;
            if (bag == null) Say(what, at == null ? "不在夜行里，put_state、drop_state 不收" : "房间的状态进了房间才放得了，不收");
            return bag != null ? d : null;
        }
    }
}
