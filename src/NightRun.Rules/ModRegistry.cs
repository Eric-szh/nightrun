using System;
using System.Collections.Generic;

namespace NightRun.Rules
{




    public sealed class ModBook
    {
        public StatLines Lines { get; private set; }
        public readonly BattleMoments Moments;

        public bool IsBasic { get; private set; }

        internal bool HasLines { get; private set; }

        internal readonly Commander[] Commanders;

        internal readonly TargetRule[] TargetRules;

        internal readonly TargetRule[] HoldRules;
        private readonly Dictionary<string, ModStateDef> _states = new Dictionary<string, ModStateDef>(StringComparer.Ordinal);

        private readonly Dictionary<string, AllyDef> _allies = new Dictionary<string, AllyDef>(StringComparer.Ordinal);

        private readonly Dictionary<string, AllyItemDef> _allyItems;

        public bool HasAllyItems { get { return _allyItems.Count > 0; } }

        public AllyItemDef AllyItemOf(string id) { AllyItemDef d; return id != null && _allyItems.TryGetValue(id, out d) ? d : null; }

        internal readonly TurretPartDef[] TurretParts;
        private readonly Dictionary<string, TurretPartDef> _turretParts;

        internal TurretPartDef TurretPartOf(string id) { TurretPartDef d; return id != null && _turretParts.TryGetValue(id, out d) ? d : null; }

        internal readonly BoardPiece[] BoardPieces;

        private readonly Dictionary<string, UpgradeTreeDef> _trees;
        internal readonly UpgradeDef[] Upgrades;

        public UpgradeTreeDef TreeOf(string item) { UpgradeTreeDef d; return item != null && _trees.TryGetValue(item, out d) ? d : null; }

        public UpgradeDef[] UpgradesOf(string item) { UpgradeTreeDef t = TreeOf(item); return t == null ? new UpgradeDef[0] : Array.FindAll(Upgrades, u => u.Tree == t.Id); }

        internal readonly bool HasMinds;

        internal readonly ActDef[] Acts;

        private readonly GroundKind[] _grounds;
        private readonly MarkKind[] _marks;

        private readonly LockedBoxKind[] _boxes;

        public readonly TraitDef[] Traits;
        public TraitDef TraitOf(string id) { foreach (TraitDef t in Traits) if (t.Id == id) return t; return null; }


        private readonly List<object> _numbered = new List<object>();
        private readonly List<KeyValuePair<string, string>> _names = new List<KeyValuePair<string, string>>();
        private void Number<T>(IEnumerable<T> all, Func<T, string> source, Func<T, string> name)
        {
            foreach (T x in all) { _numbered.Add(x); _names.Add(new KeyValuePair<string, string>(source(x), name(x))); }
        }


        internal ModBook(List<RegShelf> mods, ActDef[] people, bool basic)
        {
            Traits = RegShelf.All(mods, RegKinds.Traits).ToArray();
            _boxes = RegShelf.All(mods, RegKinds.Boxes).ToArray();
            _grounds = RegShelf.All(mods, RegKinds.Grounds).ToArray();
            _marks = RegShelf.All(mods, RegKinds.SceneMarks).ToArray();
            TargetRules = Sorted(RegShelf.All(mods, RegKinds.Targets));
            HoldRules = Sorted(RegShelf.All(mods, RegKinds.Holds));
            Commanders = RegShelf.All(mods, RegKinds.Commanders).ToArray();
            List<ActDef> acts = RegShelf.All(mods, RegKinds.Acts);
            acts.AddRange(people);
            Acts = acts.ToArray();
            _allyItems = ByItem(RegShelf.All(mods, RegKinds.AllyItems), d => d.Item, d => d.Source, d => d.What);
            _turretParts = ByItem(RegShelf.All(mods, RegKinds.TurretParts), d => d.Id, d => d.Source, d => d.What);
            TurretParts = new List<TurretPartDef>(_turretParts.Values).ToArray();
            BoardPieces = RegShelf.All(mods, RegKinds.BoardPieces).ToArray();
            _trees = ByItem(RegShelf.All(mods, RegKinds.Trees), d => d.Item, d => d.Source, d => d.What);
            Upgrades = RegShelf.All(mods, RegKinds.Upgrades).ToArray();
            foreach (UpgradeTreeDef t in _trees.Values)
                foreach (UpgradeDef u in Upgrades)
                    if (u.Tree == t.Id && u.Board != null && u.Board.Item != t.Item) { ModRegistry.Say(u.What, t.Item + " 没有 " + u.Board.Id + " 这种格子盘，board 不看"); u.Board = null; }
            UpgradeDef.Settle(Upgrades);
            foreach (AllyDef d in RegShelf.All(mods, RegKinds.Allies)) { _allies[d.Id] = d; HasMinds |= d.Brain != null || d.Plan != null; }
            foreach (ModStateDef d in RegShelf.All(mods, RegKinds.Marks)) _states[d.Id] = d;
            foreach (TraitDef t in Traits) { ModStateDef d = ModStateDef.OfTrait(t); _states[d.Id] = d; }
            ModStateDef turret = TurretButton.Widen(StateOf(GunRegistry.BuiltInSource, TurretBuild.StateName), TurretParts);
            _states[turret.Id] = turret;
            IsBasic = basic;
            List<StatLine> lines = RegShelf.All(mods, RegKinds.Lines, RegKinds.FnLines);
            HasLines = lines.Exists(l => l.Source != GunRegistry.BuiltInSource);
            if (lines.Count == 0) Lines = StatLines.Own;
            else { lines.InsertRange(0, StatLines.Own.All); Lines = new StatLines(lines.ToArray()); }
            List<ModStep> steps = RegShelf.All(mods, RegKinds.Steps);
            Moments = steps.Count == 0 ? BattleMoments.Own : new BattleMoments(steps);
            Number(steps, x => x.Source, x => x.Name);
            Number(Acts, x => x.Source, x => x.Name);
            Number(_grounds, x => x.Source, x => x.Label);
            Number(_boxes, x => x.Source, x => x.Label);
        }


        private static Dictionary<string, T> ByItem<T>(List<T> all, Func<T, string> item, Func<T, string> source, Func<T, string> what)
        {
            var by = new Dictionary<string, T>(StringComparer.Ordinal);
            foreach (T d in all)
            {
                if (by.ContainsKey(item(d))) ModRegistry.Say(what(d), source(by[item(d)]) + " 先登过这件物品，照先登的");
                else by[item(d)] = d;
            }
            return by;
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

        public ModBook DevWith(StatLines lines) { var o = (ModBook)MemberwiseClone(); o.Lines = lines; o.HasLines = true; o.IsBasic = false; return o; }
#endif


        public AllyDef AllyOf(string id) { AllyDef d; return id != null && _allies.TryGetValue(id, out d) ? d : null; }


        internal bool AllyTakes(Unit u, string state) { AllyDef d = u.IsAlly && u.Id != Battle.HeroId ? AllyOf(u.Kind) : null; return d == null || d.Takes(state); }



        public MarkKind MarkOf(string id) { foreach (MarkKind k in _marks) if (k.Id == id) return k; return null; }
        internal GroundKind GroundOf(string id) { foreach (GroundKind k in _grounds) if (k.Id == id) return k; return null; }


        public LockedBoxKind LockedBoxOf(string id) { return Array.Find(_boxes, k => k.Id == id); }


        public ActDef ActOf(string id) { foreach (ActDef d in Acts) if (d.Id == id) return d; return null; }


        internal ActionQuote CheckAct(Battle b, Unit u, BattleAction a) { return ActRules.Check(b, u, a, true); }


        internal ModStateDef StateOf(string source, string name) { ModStateDef d; return name != null && _states.TryGetValue(ModStateDef.Key(source, name), out d) ? d : null; }

        public ModStateDef DefOf(BattleState s) { ModStateDef d; return s is ModState && _states.TryGetValue(s.Id, out d) ? d : null; }


        internal int NoOf(object it) { return _numbered.IndexOf(it) + 1; }

        public bool StepOf(int no, out string source, out string name)
        {
            bool ok = no >= 1 && no <= _names.Count;
            source = ok ? _names[no - 1].Key : null;
            name = ok ? _names[no - 1].Value : null;
            return ok;
        }
    }





    public static class ModRegistry
    {
        private static readonly object Gate = new object();
        private static readonly RegShelf Own = new RegShelf();
        private static readonly SortedDictionary<string, RegShelf> Others = new SortedDictionary<string, RegShelf>(StringComparer.Ordinal);
        private static string _off = "";
        private static volatile ModBook _now, _basic;

        private static readonly Dictionary<string, ModBook> _ones = new Dictionary<string, ModBook>(StringComparer.Ordinal);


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




        private static RegShelf Door(string source, string name)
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
            RegShelf m;
            lock (Gate) if (!Others.TryGetValue(source, out m)) Others[source] = m = new RegShelf();
            return m;
        }

        private static void Forget() { _version++; _now = _basic = null; _keepers = null; _ones.Clear(); }


        private static void Take<T>(string source, string name, RegKind<T> kind, Func<T> read, Func<T, string> key = null) where T : class
        {
            RegShelf m = Door(source, name);
            T v = m == null ? null : read();
            if (v == null) return;
            lock (Gate) { m.Put(kind, key != null ? key(v) : name, v); Forget(); }
        }


        internal static void StatLine(string source, string name, string stat, Dictionary<string, object> options, object value)
        {
            Take(source, name, value is Delegate ? RegKinds.FnLines : RegKinds.Lines, () => ModStats.Make(source, name, stat, options, value), l => l.Stat + " " + name);
        }


        internal static void State(string source, string name, Dictionary<string, object> options) { Take(source, name, RegKinds.Marks, () => ReadState(source, name, options)); }


        internal static void Ground(string source, string name, Dictionary<string, object> options) { Take(source, name, RegKinds.Grounds, () => GroundFields.Read(source, name, options)); }


        internal static void Mark(string source, string name, Dictionary<string, object> options) { Take(source, name, RegKinds.SceneMarks, () => MarkKind.Read(source, name, options)); }


        internal static void Solid(string source, string picture, Dictionary<string, object> options)
        {
            if (picture != null && picture.StartsWith(source + ":", StringComparison.Ordinal)) picture = picture.Substring(source.Length + 1);
            Take(source, picture, RegKinds.Solids, () => SolidDef.Read(source, picture, options));
        }


        internal static void LockedBox(string source, string name, Dictionary<string, object> options) { Take(source, name, RegKinds.Boxes, () => LockedBoxFields.Read(source, name, options)); }


        internal static void Moment(string source, string name, string moment, Dictionary<string, object> options, Action<Dictionary<string, object>> act) { Take(source, name, RegKinds.Steps, () => ModStep.Make(source, name, moment, options, act), s => s.Moment + " " + name); }


        internal static void Commander(string source, string name, Dictionary<string, object> options, Func<Dictionary<string, object>, object> act) { Take(source, name, RegKinds.Commanders, () => Rules.Commander.Make(source, name, options, act)); }


        internal static void TargetRule(string source, string name, Dictionary<string, object> options, Func<Dictionary<string, object>, object> pick) { Take(source, name, RegKinds.Targets, () => Rules.TargetRule.Make(source, name, options, pick)); }


        internal static void HoldRule(string source, string name, Dictionary<string, object> options, Func<Dictionary<string, object>, object> pick) { Take(source, name, RegKinds.Holds, () => Rules.TargetRule.Make(source, name, options, pick)); }


        internal static void Ally(string source, string name, Dictionary<string, object> row) { Take(source, name, RegKinds.Allies, () => AllyFields.Read(source, name, row)); }


        internal static void AllyItem(string source, string item, Dictionary<string, object> row) { Take(source, item, RegKinds.AllyItems, () => AllyItemFields.Read(source, item, row)); }


        internal static void TurretPart(string source, string item, Dictionary<string, object> row)
        {
            TurretPartDef part = null;
            Take(source, item, RegKinds.TurretParts, () => part = TurretPartFields.Read(source, item, row));
            if (part != null) foreach (ActDef d in part.Buttons) Take(source, d.Name, RegKinds.Acts, () => d);
        }


        internal static void BoardPiece(string source, string name, Dictionary<string, object> row) { Take(source, name, RegKinds.BoardPieces, () => Rules.BoardPiece.Read(source, name, row)); }


        internal static void UpgradeTree(string source, string name, Dictionary<string, object> row) { Take(source, name, RegKinds.Trees, () => UpgradeTreeDef.Read(source, name, row)); }


        internal static void Upgrade(string source, string tree, string name, Dictionary<string, object> row) { Take(source, name, RegKinds.Upgrades, () => UpgradeDef.Read(source, tree, name, row)); }


        internal static void Trait(string source, string name, Dictionary<string, object> row) { Take(source, name, RegKinds.Traits, () => TraitFields.Read(source, name, row)); }


        internal static void Action(string source, string name, Dictionary<string, object> row, Action<Dictionary<string, object>> act) { Take(source, name, RegKinds.Acts, () => ActFields.Read(source, name, row, act)); }


        public static void Keepsake(string source, string name, Func<object, bool> keep)
        {
            Take(source, name, RegKinds.Keepers, () => { if (keep == null) Say(source + " 的 " + name, "register_keepsake 缺函数，不收"); return keep; });
        }


        public static void CarriedGrid(string source, string name, Func<object[]> grids)
        {
            Take(source, name, RegKinds.CarriedGrids, () => { if (grids == null) Say(source + " 的 " + name, "register_carried_grid 缺函数，不收"); return grids; });
        }


        internal static void Ponder(string source, string name, Dictionary<string, object> row) { Take(source, name, RegKinds.Ponders, () => PonderFields.Read(source, name, row)); }


        internal static void Body(string source, string name, Dictionary<string, object> row) { Take(source, name, RegKinds.Bodies, () => BodyFields.Read(source, name, row)); }
        internal static void Motion(string source, string name, Dictionary<string, object> row) { Take(source, name, RegKinds.Motions, () => MotionFields.Read(source, name, row)); }
        internal static void Skeleton(string source, string name, Dictionary<string, object> row) { Take(source, name, RegKinds.Skeletons, () => SkeletonFields.Read(source, name, row)); }
        internal static void Look(string source, string name, Dictionary<string, object> row) { Take(source, name, RegKinds.Looks, () => LookFields.Read(source, name, row)); }

        internal static void TonightRow(string source, string name, Dictionary<string, object> row) { Take(source, name, RegKinds.Tonights, () => TonightDef.Read(source, name, row)); }

        internal static void ChallengeRow(string source, string name, Dictionary<string, object> row) { Take(source, name, RegKinds.Challenges, () => ChallengeDef.Read(source, name, row)); }

        internal static void SlotItem(string source, string itemId, Dictionary<string, object> row) { Take(source, itemId, RegKinds.SlotItems, () => UtilityDef.Read(source, itemId, row)); }

        internal static void Affix(string source, string name, Dictionary<string, object> row) { Take(source, name, RegKinds.Affixes, () => EliteAffixDef.Read(source, name, row)); }

        internal static void ChallengeButton(string source, string name, Dictionary<string, object> row, Action<Dictionary<string, object>> clicked) { Take(source, name, RegKinds.ChallengeButtons, () => Rules.ChallengeButtons.Read(source, name, row, clicked)); }

        private static ActDef[] _people = new ActDef[0];

        internal static void People(ActDef[] talks) { if (_people.Length + talks.Length > 0) lock (Gate) { _people = talks; Forget(); } }


        private static readonly List<RegShelf> _guests = new List<RegShelf>();
#if !NR_RELEASE

        public static void DevAsOwn(string source, Action go)
        {
            RegShelf m;
            lock (Gate)
            {
                if (!Others.TryGetValue(source, out m)) throw new InvalidOperationException("没登记过：" + source);
                Others.Remove(source); _guests.Add(m); Forget();
            }
            try { go(); }
            finally { lock (Gate) { _guests.Remove(m); Others[source] = m; Forget(); } }
        }
#endif

        public static List<KeyValuePair<string, object>> Grids()
        {
            var all = new List<KeyValuePair<string, object>>();
            foreach (KeyValuePair<string, Func<object[]>> f in Named(RegKinds.CarriedGrids, ":"))
                foreach (object grid in Answer(f.Key, f.Value, "交格子的函数出错，当作没有") ?? new object[0])
                    if (grid != null) all.Add(new KeyValuePair<string, object>(f.Key, grid));
            return all;
        }


        private static T Answer<T>(string who, Func<T> ask, string broke)
        {
            AuthorCalls.Enter();
            try { return ask(); }
            catch (Exception e) { Say(who, broke + "：" + e.GetType().Name + ": " + e.Message); return default(T); }
            finally { AuthorCalls.Leave(); }
        }


        private static List<KeyValuePair<string, T>> Named<T>(RegKind<T> kind, string between)
        {
            lock (Gate)
            {
                var l = new List<KeyValuePair<string, T>>();
                foreach (KeyValuePair<string, RegShelf> m in Live())
                    foreach (KeyValuePair<string, T> k in m.Value.Of(kind)) l.Add(new KeyValuePair<string, T>(m.Key + between + k.Key, k.Value));
                return l;
            }
        }


        private static volatile KeyValuePair<string, Func<object, bool>>[] _keepers;


        public static bool Keeps(object item)
        {
            foreach (KeyValuePair<string, Func<object, bool>> k in _keepers ?? AllKeepers())
                if (Answer(k.Key, () => k.Value(item), "倒下不丢的函数出错，这件当作不留")) return true;
            return false;
        }


        private static List<KeyValuePair<string, RegShelf>> Live()
        {
            var l = new List<KeyValuePair<string, RegShelf>> { new KeyValuePair<string, RegShelf>(GunRegistry.BuiltInSource, Own) };
            foreach (KeyValuePair<string, RegShelf> m in Others) if (!Off(m.Key)) l.Add(m);
            return l;
        }
        private static bool Off(string source) { return _off.IndexOf("\n" + source + "\n", StringComparison.Ordinal) >= 0; }


        private static volatile int _version;


        internal static T[] Cached<T>(RegKind<T> kind)
        {
            Tuple<int, T[]> had = kind.Kept;
            if (had != null && had.Item1 == _version) return had.Item2;
            GunRegistry.OwnReady();
            int now = _version;
            List<T> rows = Listed(kind);
            if (kind.Last != null) { List<T> last = rows.FindAll(kind.Last); rows.RemoveAll(kind.Last); rows.AddRange(last); }
            T[] all = rows.ToArray();
            kind.Kept = Tuple.Create(now, all);
            return all;
        }


        internal static List<T> Listed<T>(RegKind<T> kind)
        {
            GunRegistry.OwnReady();
            lock (Gate) return RegShelf.All(Live().ConvertAll(m => m.Value), kind);
        }

        private static KeyValuePair<string, Func<object, bool>>[] AllKeepers()
        {
            lock (Gate) return _keepers = Named(RegKinds.Keepers, " 的 ").ToArray();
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


        public static void Remove(string source) { lock (Gate) { if (Others.Remove(source)) Forget(); } }


        internal static void Refresh(Func<string, bool> stopped)
        {
            lock (Gate)
            {
                string off = "\n";
                foreach (string s in Others.Keys) if (stopped(s)) off += s + "\n";
                if (off == _off) return;
                _off = off;
                Forget();
            }
        }




        public static ModBook Now { get { return _now ?? Build(false); } }

        public static ModBook Basic { get { return _basic ?? Build(true); } }


        internal static ModBook Beside(string source)
        {
            if (source == GunRegistry.BuiltInSource) return null;
            GunRegistry.OwnReady();
            lock (Gate)
            {
                ModBook had;
                return _ones.TryGetValue(source, out had) ? had : _ones[source] = Make(s => s == source);
            }
        }

        private static ModBook Build(bool basic)
        {
            GunRegistry.OwnReady();
            lock (Gate) return basic ? _basic ?? (_basic = Make(s => false)) : _now ?? (_now = Make(s => !Off(s)));
        }


        private static ModBook Make(Func<string, bool> theirs)
        {
            var mods = new List<RegShelf> { Own };
            mods.AddRange(_guests);
            int own = mods.Count;
            foreach (KeyValuePair<string, RegShelf> kv in Others) if (theirs(kv.Key)) mods.Add(kv.Value);
            ActDef[] people = Array.FindAll(_people, d => d.Source == GunRegistry.BuiltInSource || theirs(d.Source));
            bool guests = Array.Exists(people, d => d.Source != GunRegistry.BuiltInSource);
            bool basic = !guests && mods.FindIndex(own, m => m.Has(k => k.InBook)) < 0;
            if (basic && _basic != null) return _basic;
            var made = new ModBook(mods, people, !guests && mods.FindIndex(own, m => m.Has(k => k.Changes)) < 0);
            foreach (ModStep s in RegShelf.All(mods, RegKinds.Steps)) s.CheckNobody(made);
            foreach (ActDef a in made.Acts)
            {
                ModStateDef need = a.State.Name != null ? made.StateOf(a.Source, a.State.Name) : null;
                if (need != null && need.On == StateOn.Gun) Say(a.Id, "按钮的 state 不收挂在枪上的状态（" + a.State.Name + "），这个按钮永远不出现；写在 can 里，看 hero 的 guns");
            }
            return basic ? _basic = made : made;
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
