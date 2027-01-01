using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace NightRun.Rules
{






    public static class SiteApi
    {

        private static readonly Shelf[] Shelves =
        {
            new Simple<ModCard>("card", "意图卡", CardFields.Help, CardFields.Read, ModCards.Replace),
            new Shelf("enemy", "敌人", FoeFields.Help, CloseFoes, () => { _foeResults.Clear(); ModFoes.Replace(new List<AuthorFoe>()); }),
            new Simple<SitePerson>("person", "站上的人", SiteFields.PersonHelp, SiteFields.ReadPerson, people => { ModFoes.Replace(Foes().Concat(people.Select(p => p.Foe))); StandingPeople.Replace(people); }),
            new Simple<SiteJob>("job", "委托", SiteFields.JobHelp, SiteFields.ReadJob, SiteJobs.Replace),
            new Simple<SiteEvent>("event", "事件", SiteFields.EventHelp, SiteFields.ReadEvent, SiteEvents.Replace),
            new Simple<CampOrder>("camp_order", "营地订货单", SiteFields.CampOrderHelp, SiteFields.ReadCampOrder, CampOrders.Replace),
            new Shelf("site", "地点", SiteFields.Help, CloseSites, () => { _results.Clear(); Sites.Replace(new List<SiteDef>()); }),
        };

        private static readonly Dictionary<string, object> Services = Named();
        private static Dictionary<string, object> Named()
        {
            var d = new Dictionary<string, object>(StringComparer.Ordinal)
            {
                { "register_site_moment", new Action<string, string, string, string, Dictionary<string, object>, Action<Dictionary<string, object>>>(Moment) },
                { "site_moment_fields", new Func<string, Dictionary<string, string>>(TripPorts.Help) },
                { "camp_orders", new Func<Dictionary<string, object>[]>(CampOrders.List) },
            };
            foreach (Shelf s in Shelves)
            {
                d["register_" + s.Name] = new Action<string, Dictionary<string, object>>(s.Take);
                d[s.Name + "_fields"] = s.Help;
            }
            return d;
        }

        public static IEnumerable<string> Names { get { return Services.Keys; } }
        public static object Lookup(string name) { object v; return name != null && Services.TryGetValue(name, out v) ? v : null; }


        public static Action<string> Log;

        public static Func<string, string> ModName = id => id;

        public static Func<string, bool> ItemExists;

        public static Func<bool> Busy;
        public static Func<RulesConfig> Config;

        public static Action Changed;

        private sealed class Entry
        {
            public string Id, Source, Print;
            public Dictionary<string, object> Fields;
            public int Order;
            public bool Fresh;
        }





        private class Shelf
        {
            internal readonly string Name, Tag;
            internal readonly Func<Dictionary<string, string>> Help;
            private readonly Func<Shelf, RulesConfig, IEnumerable<string>> _close;
            private readonly Action _clear;
            private readonly Dictionary<string, Entry> _entries = new Dictionary<string, Entry>(StringComparer.Ordinal);

            internal Shelf(string name, string zh, Func<Dictionary<string, string>> help, Func<Shelf, RulesConfig, IEnumerable<string>> close, Action clear) { Name = name; Tag = "[" + zh + "登记] "; Help = help; _close = close; _clear = clear; }

            internal int Count { get { return _entries.Count; } }

            internal bool Own(string id) { Entry e; return id != null && _entries.TryGetValue(id, out e) && e.Source == GunRegistry.BuiltInSource; }

            internal void Take(string id, Dictionary<string, object> fields)
            {
                object v;
                string source = fields != null && fields.TryGetValue("source", out v) ? v as string : null;
                string why = AuthorCalls.Inside ? "正在跑你的函数，这时不收" : fields == null ? "没给栏目表" : WrongId(id, source);
                if (why != null) { Say("!! " + Tag + (id ?? "（没有 id）") + " 没收：" + why); return; }
                Entry e;
                if (!_entries.TryGetValue(id, out e)) _entries[id] = e = new Entry { Id = id, Source = source, Order = _order++ };
                e.Fields = (Dictionary<string, object>)SiteFields.Copy(fields);
                var sb = new StringBuilder();
                SiteFields.Print(sb, e.Fields);
                string print = sb.ToString();
                if (print != e.Print) _dirty = true;
                e.Print = print;
                e.Fresh = true;
            }


            internal List<string> Drop(Predicate<Entry> keep)
            {
                var gone = new List<string>();
                foreach (Entry e in _entries.Values) if (e.Source != GunRegistry.BuiltInSource && !keep(e)) gone.Add(e.Id);
                foreach (string id in gone) _entries.Remove(id);
                return gone;
            }


            internal void Enter()
            {
                foreach (string id in Drop(e => e.Fresh)) Say(Tag + id + " 这次进店没再登，拿掉");
                foreach (Entry e in _entries.Values) e.Fresh = false;
            }

            internal List<Entry> InOrder()
            {
                var order = new List<Entry>(_entries.Values);
                order.Sort((a, b) => { int k = string.CompareOrdinal(a.Source, b.Source); return k != 0 ? k : a.Order.CompareTo(b.Order); });
                return order;
            }


            internal IEnumerable<string> Close(RulesConfig cfg) { return _close(this, cfg); }

            internal void Clear() { _clear(); }

#if !NR_RELEASE

            internal Action DevKeep() { var had = new HashSet<string>(_entries.Keys); return () => { foreach (string id in new List<string>(_entries.Keys)) if (!had.Contains(id)) _entries.Remove(id); }; }
#endif
        }

        private delegate T Reader<T>(string id, Dictionary<string, object> row, List<string> bad, List<string> notes);


        private sealed class Simple<T> : Shelf where T : class
        {
            internal Simple(string name, string zh, Func<Dictionary<string, string>> help, Reader<T> read, Action<List<T>> replace) : this(name, zh, help, read, replace, new Dictionary<string, string>(StringComparer.Ordinal)) { }

            private Simple(string name, string zh, Func<Dictionary<string, string>> help, Reader<T> read, Action<List<T>> replace, Dictionary<string, string> said)
                : base(name, zh, help, (me, cfg) => { replace(Read(me, read, said)); return new string[0]; }, () => { said.Clear(); replace(new List<T>()); }) { }


            private static List<T> Read(Shelf me, Reader<T> read, Dictionary<string, string> said)
            {
                var kept = new List<T>();
                var was = new Dictionary<string, string>(said, StringComparer.Ordinal);
                said.Clear();
                foreach (Entry e in me.InOrder())
                {
                    var bad = new List<string>();
                    var notes = new List<string>();
                    T c = ReadOne(e, bad, mod => read(e.Id, e.Fields, bad, notes));
                    if (c != null) kept.Add(c);
                    notes.Add(c != null ? "收下" : "没收：" + string.Join("；", bad.ToArray()));
                    string text = e.Print + "\n" + string.Join("\n", notes.ToArray()), old;
                    said[e.Id] = text;
                    if (was.TryGetValue(e.Id, out old) && old == text) continue;
                    foreach (string n in notes) Say((c == null && n == notes[notes.Count - 1] ? "!! " : "") + me.Tag + e.Id + " " + n);
                }
                return kept;
            }
        }


        private static T ReadOne<T>(Entry e, List<string> bad, Func<string, T> read) where T : class
        {
            try
            {
                string mod = ModName(e.Source);
                if (mod != null) return read(mod);
                bad.Add("source：没有启用叫 " + e.Source + " 的模组");
            }
            catch (Exception x) { bad.Add(Broke(x)); }
            return null;
        }


        private sealed class Result
        {
            public string Key;
            public SiteDef Def;
            public List<string> Bad = new List<string>(), Notes = new List<string>();

            public SiteStep[] Steps = SiteSteps.None;
            public readonly Dictionary<string, string> Failed = new Dictionary<string, string>(StringComparer.Ordinal);
        }


        private sealed class StepEntry { public SiteStep Step; public bool Fresh; }

        private static Dictionary<string, Result> _results = new Dictionary<string, Result>(StringComparer.Ordinal);
        private sealed class FoeResult { public string Print; public AuthorFoe Foe; public bool Ok; }
        private static Dictionary<string, FoeResult> _foeResults = new Dictionary<string, FoeResult>(StringComparer.Ordinal);

        private static IEnumerable<AuthorFoe> Foes() { return _foeResults.Values.Where(r => r.Ok).Select(r => r.Foe); }
        private static readonly List<StepEntry> _steps = new List<StepEntry>();
        private static int _order;
        private static bool _dirty;
        private static IEnumerator<string> _job;
        private static bool _pumping;

        private static void Say(string line) { Action<string> log = Log; if (log != null) log(line); }







        public static void Moment(string source, string name, string siteId, string moment, Dictionary<string, object> options, Action<Dictionary<string, object>> act)
        {
            string why = AuthorCalls.Inside ? "正在跑你的函数，这时不收"
                : string.IsNullOrEmpty(name) ? "登记名要写"
                : act == null ? "没给函数"
                : Array.IndexOf(SiteStep.Moments, moment) < 0 ? "没有 " + (moment ?? "null") + " 这个时机，只有 " + string.Join("、", SiteStep.Moments)
                : WrongId(siteId, source);
            string what = (source ?? "（没有 source）") + " 的 " + (name ?? "（没有名字）");
            if (why != null) { Say("!! [地点登记] 函数 " + what + " 没收：" + why); return; }
            if (options != null) foreach (string k in options.Keys) Say("[地点登记] 函数 " + what + "：没有 " + k + " 这一项，不看它");
            var s = new SiteStep(source, name, siteId, moment, act);
            StepEntry e = _steps.Find(x => s.SameSlot(x.Step));
            if (e == null) _steps.Add(e = new StepEntry());
            if (!s.Same(e.Step)) _dirty = true;
            e.Step = s;
            e.Fresh = true;
        }


        private static string WrongId(string id, string source)
        {
            if (string.IsNullOrEmpty(source)) return "source 要写你的模组 id";
            bool own = source == GunRegistry.BuiltInSource;
            if (own && !GunRegistry.OwnTurn) return "source 是长夜自己的名字";
            if (string.IsNullOrEmpty(id)) return "没有 id";
            if (!own && id.StartsWith("nightrun.", StringComparison.Ordinal)) return "nightrun. 开头的是长夜自己的";
            if (!id.StartsWith(source + ".", StringComparison.Ordinal) || !SiteFields.Plain(id.Substring(source.Length + 1), true))
                return "id 要写成 \"" + source + ".名字\"，名字只用小写字母、数字、_、-";
            return null;
        }







        public static void Enter(bool asked = true)
        {
            if (!asked) { _dirty = true; _job = null; return; }
            foreach (Shelf s in Shelves) s.Enter();
            _steps.RemoveAll(e => !e.Fresh && e.Step.Source != GunRegistry.BuiltInSource);
            foreach (StepEntry e in _steps) e.Fresh = false;
            _dirty = true;
            _job = null;
        }


        public static bool Pending { get { return _dirty || _job != null; } }


        public static bool Pump()
        {
            Func<bool> busy = Busy;
            if (_pumping || !Pending || (busy != null && busy())) return false;
            _pumping = true;
            try
            {
                if (_job == null) { _dirty = false; _job = Close().GetEnumerator(); }
                if (_job.MoveNext()) return true;
                _job = null;
                return _dirty;
            }
            finally { _pumping = false; }
        }


        public static void Finish() { while (Pump()) { } }


        private static IEnumerable<string> CloseFoes(Shelf me, RulesConfig cfg)
        {
            var results = new Dictionary<string, FoeResult>(StringComparer.Ordinal);
            foreach (Entry e in me.InOrder())
            {
                var bad = new List<string>();
                var notes = new List<string>();
                AuthorFoe foe = ReadOne(e, bad, mod => FoeFields.Read(e.Id, e.Fields, ItemExists, cfg, bad, notes));
                var r = new FoeResult { Foe = foe, Print = (foe != null ? foe.Print : "") + "\n" + string.Join("\n", notes.ToArray()) + "\n" + string.Join("\n", bad.ToArray()) };
                FoeResult old;
                if (_foeResults.TryGetValue(e.Id, out old) && old.Print == r.Print) r = old;
                else
                {
                    if (foe != null) foreach (string step in Caught(FoeTrial.Run(foe, cfg, bad), bad)) yield return e.Id + " " + step;
                    r.Ok = bad.Count == 0;
                    foreach (string n in notes) Say(me.Tag + e.Id + " " + n);
                    Say(r.Ok ? me.Tag + "收下 " + e.Id + "（照 " + foe.Like.Name + "）" : "!! " + me.Tag + e.Id + " 没收：" + string.Join("；", bad.ToArray()));
                }
                results[e.Id] = r;
            }
            _foeResults = results;
            ModFoes.Replace(Foes());
        }

        private static string Broke(Exception x) { return "收的时候出错：" + x.GetType().Name + " " + x.Message; }





        private static IEnumerable<string> Caught(IEnumerable<string> work, List<string> bad)
        {
            using (IEnumerator<string> it = work.GetEnumerator())
                while (true)
                {
                    try { if (!it.MoveNext()) yield break; }
                    catch (Exception x) { bad.Add(Broke(x)); yield break; }
                    yield return it.Current;
                }
        }

        private static IEnumerable<string> Close()
        {
            GunRegistry.OwnReady();
            RulesConfig cfg = Cfg;
            foreach (Shelf s in Shelves) foreach (string step in s.Close(cfg)) yield return step;
        }


        internal static List<SiteDef> OwnSites()
        {
            var list = new List<SiteDef>();
            foreach (Entry e in ShelfOf("site").InOrder().Where(x => x.Source == GunRegistry.BuiltInSource))
            {
                var bad = new List<string>();
                var notes = new List<string>();
                SiteDef s = SiteFields.Read(e.Id, e.Fields, null, bad, notes);
                bad.AddRange(notes);
                if (bad.Count > 0) throw new ArgumentException("长夜自己的地点 " + e.Id + " 写错了：" + string.Join("；", bad.ToArray()));
                list.Add(s);
            }
            return list;
        }


        internal static bool OwnEnemy(string id) { return ShelfOf("enemy").Own(id); }
        private static Shelf ShelfOf(string name) { return Array.Find(Shelves, s => s.Name == name); }


        internal static RulesConfig Cfg { get { Func<RulesConfig> now = Config; return (now != null ? now() : null) ?? Placements.Default; } }


        private static IEnumerable<string> CloseSites(Shelf me, RulesConfig cfg)
        {
            var results = new Dictionary<string, Result>(StringComparer.Ordinal);
            var kept = new List<SiteDef>();
            var keys = new Dictionary<string, string>(StringComparer.Ordinal);
            SiteStep[] all = _steps.ConvertAll(x => x.Step).ToArray();
            Dictionary<string, SiteStep[]> live = OwnLive();
            foreach (SiteDef s in Sites.Own) foreach (string k in Claims(s)) keys[k] = s.Id;
            foreach (Entry e in me.InOrder().Where(x => x.Source != GunRegistry.BuiltInSource))
            {
                var r = new Result();
                string mod = null;
                r.Def = ReadOne(e, r.Bad, m => { mod = m; return SiteFields.Read(e.Id, e.Fields, ItemExists, r.Bad, r.Notes); });
                r.Key = e.Print + "\n" + mod + "\n" + string.Join("\n", r.Notes.ToArray()) + "\n" + string.Join("\n", r.Bad.ToArray());
                if (r.Def != null) foreach (AuthorFoe foe in SiteFields.FoesIn(r.Def)) r.Key += "\n" + foe.Id + " " + foe.Print;
                Result old;
                r.Steps = Array.FindAll(all, x => x.SiteId == e.Id);
                bool same = _results.TryGetValue(e.Id, out old) && old.Key == r.Key && SiteStep.Same(old.Steps, r.Steps);
                if (same) r = old;
                else
                {
                    if (r.Def != null)
                    {
                        if (r.Def.SourceName.Length == 0) r.Def.SourceName = mod;
                        Challenge.ForgetTables();
                        foreach (string step in Caught(SiteTrial.Run(r.Def, cfg, r.Bad, r.Steps, r.Failed), r.Bad)) yield return e.Id + " " + step;
                    }
                    foreach (string n in r.Notes) Say(me.Tag + e.Id + " " + n);
                    foreach (KeyValuePair<string, string> f in r.Failed) Say("!! " + me.Tag + e.Id + " 的函数 " + f.Key + " 不接：" + f.Value);
                }
                results[e.Id] = r;
                List<string> bad = r.Bad;
                if (bad.Count == 0)
                {
                    foreach (string k in Claims(r.Def))
                    {
                        string who;
                        if (!keys.TryGetValue(k, out who)) continue;
                        bad = new List<string> { k + " 和 " + who + " 的撞了，换个 id" };
                        break;
                    }
                    if (bad.Count == 0) { foreach (string k in Claims(r.Def)) keys[k] = e.Id; kept.Add(r.Def); live[e.Id] = Array.FindAll(r.Steps, x => !r.Failed.ContainsKey(x.Id)); }
                }
                if (!same || bad.Count > 0) Say(Word(e, r, bad));
            }
            _results = results;
            Challenge.ForgetTables();
            SiteLoot.ForgetClassTables();
            foreach (SiteStep s in all) if (!live.ContainsKey(s.SiteId)) Say("[地点登记] 函数 " + s.Id + "：没有收下 " + s.SiteId + " 这个地点，不接");
            bool moved = Sites.Replace(kept);
            if (!SiteSteps.Replace(live) && !moved) yield break;
            Action changed = Changed;
            if (changed != null) changed();
        }


        private static Dictionary<string, SiteStep[]> OwnLive()
        {
            var live = new Dictionary<string, SiteStep[]>(StringComparer.Ordinal);
            foreach (IGrouping<string, StepEntry> g in _steps.Where(x => x.Step.Source == GunRegistry.BuiltInSource).GroupBy(x => x.Step.SiteId))
                live[g.Key] = g.Select(x => x.Step).ToArray();
            return live;
        }

        private static string Word(Entry e, Result r, List<string> bad)
        {
            if (bad.Count == 0) return "[地点登记] 收下 " + e.Id + "（来自 " + r.Def.SourceName + "）：" + r.Def.Maps.Length + " 张图、" + r.Def.Groups.Length + " 组布局、" + (r.Steps.Length - r.Failed.Count) + " 个函数";
            var sb = new StringBuilder("!! [地点登记] ").Append(e.Id).Append(" 没收（来自 ").Append(e.Source).Append("）：");
            foreach (string s in bad) sb.Append("\n   ").Append(s);
            return sb.ToString();
        }


        private static IEnumerable<string> Claims(SiteDef s)
        {
            return SaveKeys(s).Select(k => "存档键 " + k).Concat(s.Themes.Select(t => "themes 的 " + t.Id)).Concat(s.BoxKinds.Select(k => "box_kinds 的 " + k.Id));
        }


        public static List<string> SaveKeys(SiteDef s)
        {
            string k = s.Boss.ClearedKey;
            return new List<string>
            {
                k, ChallengePick.ClearedKey(k, RunDifficulty.Expert), ChallengePick.ClearedKey(k, RunDifficulty.Master), ChallengePick.CapKey(k), s.Boss.PrizeKey
            };
        }


        public static string PrintOf(string id)
        {
            Result r;
            if (id == null || !_results.TryGetValue(id, out r) || r.Def == null || Sites.ById(id) != r.Def) return null;
            ulong h = 14695981039346656037UL;
            var sb = new StringBuilder(r.Key);
            foreach (SiteStep s in SiteSteps.Of(id)) sb.Append('\n').Append(s.Id);
            for (int i = 0; i < sb.Length; i++) { h ^= sb[i]; h *= 1099511628211UL; }
            return h.ToString("x16");
        }


        public static void Reset()
        {
            foreach (Shelf s in Shelves) s.Drop(e => false);
            _steps.RemoveAll(e => e.Step.Source != GunRegistry.BuiltInSource);
            GiveUp();
            _dirty = _steps.Count > 0 || Array.Exists(Shelves, s => s.Count > 0);
        }

#if !NR_RELEASE

        public static void DevAsOwn(Action register, Action go)
        {
            var had = new List<StepEntry>(_steps);
            Action[] back = Array.ConvertAll(Shelves, s => s.DevKeep());
            try { GunRegistry.DevOwnTurn(register); go(); }
            finally
            {
                _steps.RemoveAll(e => !had.Contains(e));
                foreach (Action undo in back) undo();
                Reset();
            }
        }
#endif


        public static void GiveUp()
        {
            foreach (Shelf s in Shelves) s.Clear();
            _job = null;
            _dirty = false;
            SiteSteps.Replace(OwnLive());
        }
    }
}
