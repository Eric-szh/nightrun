using System;
using System.Collections.Generic;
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
        private static readonly List<StepEntry> _steps = new List<StepEntry>();
        private static int _order;
        private static bool _dirty;
        private static IEnumerator<string> _job;
        private static bool _pumping;

        private static void Say(string line) { Action<string> log = Log; if (log != null) log(line); }




        public static void Register(string id, Dictionary<string, object> fields)
        {
            object v;
            string source = fields != null && fields.TryGetValue("source", out v) ? v as string : null;
            string why = AuthorCalls.Inside ? "正在跑你的函数，这时不收" : fields == null ? "没给栏目表" : WrongId(id, source);
            if (why != null) { Say("!! [地点登记] " + (id ?? "（没有 id）") + " 没收：" + why); return; }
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
            if (source == "nightrun") return "source 是长夜自己的名字";
            if (string.IsNullOrEmpty(id)) return "没有 id";
            if (id.StartsWith("nightrun.", StringComparison.Ordinal)) return "nightrun. 开头的是长夜自己的";
            if (!id.StartsWith(source + ".", StringComparison.Ordinal) || !SiteFields.Plain(id.Substring(source.Length + 1), true))
                return "id 要写成 \"" + source + ".名字\"，名字只用小写字母、数字、_、-";
            return null;
        }







        public static void Enter(bool asked = true)
        {
            if (!asked) { _dirty = true; _job = null; return; }
            var gone = new List<string>();
            foreach (Entry e in _entries.Values) { if (!e.Fresh) gone.Add(e.Id); e.Fresh = false; }
            foreach (string id in gone) { _entries.Remove(id); Say("[地点登记] " + id + " 这次进店没再登，拿掉"); }
            _steps.RemoveAll(e => !e.Fresh);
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

        private static IEnumerable<string> Close()
        {
            var order = new List<Entry>(_entries.Values);
            order.Sort((a, b) => { int k = string.CompareOrdinal(a.Source, b.Source); return k != 0 ? k : a.Order.CompareTo(b.Order); });
            Func<RulesConfig> now = Config;
            RulesConfig cfg = (now != null ? now() : null) ?? Placements.Default;
            var results = new Dictionary<string, Result>(StringComparer.Ordinal);
            var kept = new List<SiteDef>();
            var keys = new Dictionary<string, string>(StringComparer.Ordinal);
            SiteStep[] all = _steps.ConvertAll(x => x.Step).ToArray();
            var live = new Dictionary<string, SiteStep[]>(StringComparer.Ordinal);
            foreach (SiteDef s in Sites.Own) foreach (string k in SaveKeys(s)) keys[k] = s.Id;
            foreach (Entry e in order)
            {
                var r = new Result();
                string mod = ModName(e.Source);
                if (mod == null) r.Bad.Add("source：没有启用叫 " + e.Source + " 的模组");
                else r.Def = SiteFields.Read(e.Id, e.Fields, ItemExists, r.Bad, r.Notes);
                r.Key = e.Print + "\n" + mod + "\n" + string.Join("\n", r.Notes.ToArray()) + "\n" + string.Join("\n", r.Bad.ToArray());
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
                        foreach (string step in SiteTrial.Run(r.Def, cfg, r.Bad, r.Steps, r.Failed)) yield return e.Id + " " + step;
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
            _entries.Clear();
            _results.Clear();
            _steps.Clear();
            _job = null;
            _dirty = false;
            Sites.Replace(new List<SiteDef>());
            SiteSteps.Replace(new Dictionary<string, SiteStep[]>(StringComparer.Ordinal));
        }
    }
}
