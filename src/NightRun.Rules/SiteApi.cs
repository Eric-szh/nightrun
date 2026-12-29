using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace NightRun.Rules
{






    public static class SiteApi
    {
        private static readonly Dictionary<string, object> Services = new Dictionary<string, object>(StringComparer.Ordinal)
        {
            { "register_site", new Action<string, Dictionary<string, object>>(Register) },
            { "site_fields", new Func<Dictionary<string, string>>(SiteFields.Help) },
            { "register_site_moment", new Action<string, string, string, string, Dictionary<string, object>, Action<Dictionary<string, object>>>(Moment) },
            { "register_event", new Action<string, Dictionary<string, object>>(RegisterEvent) },
            { "event_fields", new Func<Dictionary<string, string>>(SiteFields.EventHelp) },
            { "register_person", new Action<string, Dictionary<string, object>>(RegisterPerson) },
            { "register_job", new Action<string, Dictionary<string, object>>(RegisterJob) },
            { "job_fields", new Func<Dictionary<string, string>>(SiteFields.JobHelp) },
            { "person_fields", new Func<Dictionary<string, string>>(SiteFields.PersonHelp) },
            { "register_enemy", new Action<string, Dictionary<string, object>>(RegisterEnemy) },
            { "register_card", new Action<string, Dictionary<string, object>>(RegisterCard) },
            { "card_fields", new Func<Dictionary<string, string>>(CardFields.Help) },
            { "enemy_fields", new Func<Dictionary<string, string>>(FoeFields.Help) },
            { "site_moment_fields", new Func<string, Dictionary<string, string>>(TripPorts.Help) },
        };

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


        private sealed class Result
        {
            public string Key;
            public SiteDef Def;
            public List<string> Bad = new List<string>(), Notes = new List<string>();

            public SiteStep[] Steps = SiteSteps.None;
            public readonly Dictionary<string, string> Failed = new Dictionary<string, string>(StringComparer.Ordinal);
        }


        private sealed class StepEntry { public SiteStep Step; public bool Fresh; }

        private static readonly Dictionary<string, Entry> _entries = new Dictionary<string, Entry>(StringComparer.Ordinal);
        private static Dictionary<string, Result> _results = new Dictionary<string, Result>(StringComparer.Ordinal);

        private static readonly Dictionary<string, Entry> _foes = new Dictionary<string, Entry>(StringComparer.Ordinal);
        private static readonly Dictionary<string, Entry> _cards = new Dictionary<string, Entry>(StringComparer.Ordinal);
        private static Dictionary<string, string> _cardSaid = new Dictionary<string, string>(StringComparer.Ordinal);

        private static readonly Dictionary<string, Entry> _events = new Dictionary<string, Entry>(StringComparer.Ordinal);
        private static Dictionary<string, string> _eventSaid = new Dictionary<string, string>(StringComparer.Ordinal);

        private static readonly Dictionary<string, Entry> _people = new Dictionary<string, Entry>(StringComparer.Ordinal);
        private static Dictionary<string, string> _personSaid = new Dictionary<string, string>(StringComparer.Ordinal);

        private static readonly Dictionary<string, Entry> _jobs = new Dictionary<string, Entry>(StringComparer.Ordinal);
        private static Dictionary<string, string> _jobSaid = new Dictionary<string, string>(StringComparer.Ordinal);
        private sealed class FoeResult { public string Print; public AuthorFoe Foe; public bool Ok; }
        private static Dictionary<string, FoeResult> _foeResults = new Dictionary<string, FoeResult>(StringComparer.Ordinal);
        private static readonly List<StepEntry> _steps = new List<StepEntry>();
        private static int _order;
        private static bool _dirty;
        private static IEnumerator<string> _job;
        private static bool _pumping;

        private static void Say(string line) { Action<string> log = Log; if (log != null) log(line); }




        public static void Register(string id, Dictionary<string, object> fields) { Take(_entries, "[地点登记] ", id, fields); }


        public static void RegisterEnemy(string id, Dictionary<string, object> fields) { Take(_foes, "[敌人登记] ", id, fields); }


        public static void RegisterCard(string id, Dictionary<string, object> fields) { Take(_cards, "[意图卡登记] ", id, fields); }


        public static void RegisterEvent(string id, Dictionary<string, object> fields) { Take(_events, "[事件登记] ", id, fields); }


        public static void RegisterPerson(string id, Dictionary<string, object> fields) { Take(_people, "[站上的人登记] ", id, fields); }


        public static void RegisterJob(string id, Dictionary<string, object> fields) { Take(_jobs, "[委托登记] ", id, fields); }

        private static void Take(Dictionary<string, Entry> entries, string tag, string id, Dictionary<string, object> fields)
        {
            object v;
            string source = fields != null && fields.TryGetValue("source", out v) ? v as string : null;
            string why = AuthorCalls.Inside ? "正在跑你的函数，这时不收" : fields == null ? "没给栏目表" : WrongId(id, source);
            if (why != null) { Say("!! " + tag + (id ?? "（没有 id）") + " 没收：" + why); return; }
            Entry e;
            if (!entries.TryGetValue(id, out e)) entries[id] = e = new Entry { Id = id, Source = source, Order = _order++ };
            e.Fields = (Dictionary<string, object>)SiteFields.Copy(fields);
            var sb = new StringBuilder();
            SiteFields.Print(sb, e.Fields);
            string print = sb.ToString();
            if (print != e.Print) _dirty = true;
            e.Print = print;
            e.Fresh = true;
        }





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
            Drop(_entries, "[地点登记] ");
            Drop(_foes, "[敌人登记] ");
            Drop(_cards, "[意图卡登记] ");
            Drop(_events, "[事件登记] ");
            Drop(_people, "[站上的人登记] ");
            Drop(_jobs, "[委托登记] ");
            _steps.RemoveAll(e => !e.Fresh && e.Step.Source != GunRegistry.BuiltInSource);
            foreach (StepEntry e in _steps) e.Fresh = false;
            _dirty = true;
            _job = null;
        }

        private static void Drop(Dictionary<string, Entry> entries, string tag)
        {
            var gone = new List<string>();
            foreach (Entry e in entries.Values) { if (!e.Fresh && e.Source != GunRegistry.BuiltInSource) gone.Add(e.Id); e.Fresh = false; }
            foreach (string id in gone) { entries.Remove(id); Say(tag + id + " 这次进店没再登，拿掉"); }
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

        private static List<Entry> InOrder(Dictionary<string, Entry> entries)
        {
            var order = new List<Entry>(entries.Values);
            order.Sort((a, b) => { int k = string.CompareOrdinal(a.Source, b.Source); return k != 0 ? k : a.Order.CompareTo(b.Order); });
            return order;
        }

        private delegate T Reader<T>(string id, Dictionary<string, object> row, List<string> bad, List<string> notes);


        private static List<T> CloseSimple<T>(Dictionary<string, Entry> entries, string tag, Reader<T> read, ref Dictionary<string, string> was) where T : class
        {
            var kept = new List<T>();
            var said = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (Entry e in InOrder(entries))
            {
                var bad = new List<string>();
                var notes = new List<string>();
                T c = null;
                try
                {
                    if (ModName(e.Source) == null) bad.Add("source：没有启用叫 " + e.Source + " 的模组");
                    else c = read(e.Id, e.Fields, bad, notes);
                }
                catch (Exception x) { bad.Add(Broke(x)); }
                if (c != null) kept.Add(c);
                notes.Add(c != null ? "收下" : "没收：" + string.Join("；", bad.ToArray()));
                string text = e.Print + "\n" + string.Join("\n", notes.ToArray()), old;
                said[e.Id] = text;
                if (was.TryGetValue(e.Id, out old) && old == text) continue;
                foreach (string n in notes) Say((c == null && n == notes[notes.Count - 1] ? "!! " : "") + tag + e.Id + " " + n);
            }
            was = said;
            return kept;
        }


        private static IEnumerable<string> CloseFoes(RulesConfig cfg)
        {
            ModCards.Replace(CloseSimple<ModCard>(_cards, "[意图卡登记] ", CardFields.Read, ref _cardSaid));
            var results = new Dictionary<string, FoeResult>(StringComparer.Ordinal);
            var kept = new List<AuthorFoe>();
            foreach (Entry e in InOrder(_foes))
            {
                var bad = new List<string>();
                var notes = new List<string>();
                AuthorFoe foe = null;
                try
                {
                    if (ModName(e.Source) == null) bad.Add("source：没有启用叫 " + e.Source + " 的模组");
                    else foe = FoeFields.Read(e.Id, e.Fields, ItemExists, cfg, bad, notes);
                }
                catch (Exception x) { bad.Add(Broke(x)); }
                var r = new FoeResult { Foe = foe, Print = (foe != null ? foe.Print : "") + "\n" + string.Join("\n", notes.ToArray()) + "\n" + string.Join("\n", bad.ToArray()) };
                FoeResult old;
                if (_foeResults.TryGetValue(e.Id, out old) && old.Print == r.Print) r = old;
                else
                {
                    if (foe != null) foreach (string step in Caught(FoeTrial.Run(foe, cfg, bad), bad)) yield return e.Id + " " + step;
                    r.Ok = bad.Count == 0;
                    foreach (string n in notes) Say("[敌人登记] " + e.Id + " " + n);
                    Say(r.Ok ? "[敌人登记] 收下 " + e.Id + "（照 " + foe.Like.Name + "）" : "!! [敌人登记] " + e.Id + " 没收：" + string.Join("；", bad.ToArray()));
                }
                results[e.Id] = r;
                if (r.Ok) kept.Add(r.Foe);
            }
            _foeResults = results;
            ModFoes.Replace(kept);
            List<SitePerson> people = CloseSimple<SitePerson>(_people, "[站上的人登记] ", SiteFields.ReadPerson, ref _personSaid);
            foreach (SitePerson p in people) kept.Add(p.Foe);
            ModFoes.Replace(kept);
            StandingPeople.Replace(people);
            SiteJobs.Replace(CloseSimple<SiteJob>(_jobs, "[委托登记] ", SiteFields.ReadJob, ref _jobSaid));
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
            List<Entry> order = InOrder(_entries);
            Func<RulesConfig> now = Config;
            RulesConfig cfg = (now != null ? now() : null) ?? Placements.Default;
            foreach (string step in CloseFoes(cfg)) yield return step;
            SiteEvents.Replace(CloseSimple<SiteEvent>(_events, "[事件登记] ", SiteFields.ReadEvent, ref _eventSaid));
            var results = new Dictionary<string, Result>(StringComparer.Ordinal);
            var kept = new List<SiteDef>();
            var keys = new Dictionary<string, string>(StringComparer.Ordinal);
            SiteStep[] all = _steps.ConvertAll(x => x.Step).ToArray();
            Dictionary<string, SiteStep[]> live = OwnLive();
            foreach (SiteDef s in Sites.Own) foreach (string k in SaveKeys(s)) keys[k] = s.Id;
            foreach (Entry e in order)
            {
                var r = new Result();
                string mod = null;
                try
                {
                    mod = ModName(e.Source);
                    if (mod == null) r.Bad.Add("source：没有启用叫 " + e.Source + " 的模组");
                    else r.Def = SiteFields.Read(e.Id, e.Fields, ItemExists, r.Bad, r.Notes);
                }
                catch (Exception x) { r.Bad.Add(Broke(x)); }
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
                    foreach (string n in r.Notes) Say("[地点登记] " + e.Id + " " + n);
                    foreach (KeyValuePair<string, string> f in r.Failed) Say("!! [地点登记] " + e.Id + " 的函数 " + f.Key + " 不接：" + f.Value);
                }
                results[e.Id] = r;
                List<string> bad = r.Bad;
                if (bad.Count == 0)
                {
                    foreach (string k in SaveKeys(r.Def))
                    {
                        string who;
                        if (!keys.TryGetValue(k, out who)) continue;
                        bad = new List<string> { "存档键 " + k + " 和 " + who + " 的撞了，换个 id" };
                        break;
                    }
                    if (bad.Count == 0) { foreach (string k in SaveKeys(r.Def)) keys[k] = e.Id; kept.Add(r.Def); live[e.Id] = Array.FindAll(r.Steps, x => !r.Failed.ContainsKey(x.Id)); }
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
            foreach (Dictionary<string, Entry> all in new[] { _entries, _foes, _cards, _events, _people, _jobs })
                foreach (Entry e in new List<Entry>(all.Values)) if (e.Source != GunRegistry.BuiltInSource) all.Remove(e.Id);
            _steps.RemoveAll(e => e.Step.Source != GunRegistry.BuiltInSource);
            GiveUp();
            _dirty = _entries.Count + _foes.Count + _cards.Count + _events.Count + _people.Count + _jobs.Count + _steps.Count > 0;
        }

#if !NR_RELEASE

        public static void DevAsOwn(Action register, Action go)
        {
            var had = new List<StepEntry>(_steps);
            var foes = new Dictionary<string, Entry>(_foes);
            try { GunRegistry.DevOwnTurn(register); go(); }
            finally
            {
                _steps.RemoveAll(e => !had.Contains(e));
                foreach (string id in new List<string>(_foes.Keys)) if (!foes.ContainsKey(id)) _foes.Remove(id);
                Reset();
            }
        }
#endif


        public static void GiveUp()
        {
            _results.Clear();
            _foeResults.Clear();
            _cardSaid.Clear();
            _eventSaid.Clear();
            _personSaid.Clear();
            _jobSaid.Clear();
            ModCards.Replace(new List<ModCard>());
            _job = null;
            _dirty = false;
            Sites.Replace(new List<SiteDef>());
            ModFoes.Replace(new List<AuthorFoe>());
            SiteEvents.Replace(new List<SiteEvent>());
            StandingPeople.Replace(new List<SitePerson>());
            SiteJobs.Replace(new List<SiteJob>());
            SiteSteps.Replace(OwnLive());
        }
    }
}
