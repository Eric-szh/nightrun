using System;
using System.Collections.Generic;
using System.Text;

namespace NightRun.Rules
{

    public sealed class SiteTrip : TripState
    {
        private readonly string _id;
        private readonly SortedDictionary<string, int> _vars = new SortedDictionary<string, int>(StringComparer.Ordinal);

        private readonly SortedSet<string> _stopped = new SortedSet<string>(StringComparer.Ordinal);

        internal SiteTrip(string siteId) { _id = siteId; }
        public override string Id { get { return _id; } }

        public int Get(string name) { int v; return name != null && _vars.TryGetValue(name, out v) ? v : 0; }
        internal void Set(string name, int v) { _vars[name] = v; }
        internal bool IsStopped(string step) { return _stopped.Contains(step); }
        internal void Stop(string step) { _stopped.Add(step); }

        internal SiteTrip Copy()
        {
            var t = new SiteTrip(_id);
            foreach (KeyValuePair<string, int> kv in _vars) t._vars[kv.Key] = kv.Value;
            foreach (string s in _stopped) t._stopped.Add(s);
            return t;
        }

        public override void Visit(RecVisitor v)
        {
            var sb = new StringBuilder();
            foreach (KeyValuePair<string, int> kv in _vars) sb.Append(sb.Length > 0 ? "," : "").Append(kv.Key).Append('=').Append(kv.Value);
            v.S("Vars", sb.ToString());
            v.S("Stopped", string.Join(",", _stopped));
        }
    }


    internal sealed class SiteStep
    {
        internal const string Depart = "depart", RoomSetup = "room_setup", TripEnd = "trip_end";

        internal static readonly string[] Moments = { Depart, RoomSetup, TripEnd };

        internal readonly string Source, Name, SiteId, Moment;
        internal readonly Action<Dictionary<string, object>> Act;

        internal string Id { get { return Source + ":" + Name + "@" + Moment; } }
        internal string What { get { return SiteId + " 的 " + Id; } }

        internal SiteStep(string source, string name, string siteId, string moment, Action<Dictionary<string, object>> act)
        {
            Source = source; Name = name; SiteId = siteId; Moment = moment; Act = act;
        }


        internal bool SameSlot(SiteStep o) { return o != null && Id == o.Id && SiteId == o.SiteId; }
        internal bool Same(SiteStep o) { return SameSlot(o) && Act.Equals(o.Act); }

        internal static bool Same(SiteStep[] a, SiteStep[] b)
        {
            if (a.Length != b.Length) return false;
            for (int i = 0; i < a.Length; i++) if (!a[i].Same(b[i])) return false;
            return true;
        }
    }


    internal static class SiteSteps
    {
        internal static readonly SiteStep[] None = new SiteStep[0];
        private static volatile Dictionary<string, SiteStep[]> _live = new Dictionary<string, SiteStep[]>(StringComparer.Ordinal);


        [ThreadStatic] private static SiteStep[] _trying;
        [ThreadStatic] private static string _tryingSite;
        [ThreadStatic] private static Dictionary<string, string> _failed;

        internal static SiteStep[] Of(string siteId)
        {
            if (siteId == null) return None;
            if (_trying != null && _tryingSite == siteId) return _trying;
            SiteStep[] l;
            return _live.TryGetValue(siteId, out l) ? l : None;
        }


        internal static bool Replace(Dictionary<string, SiteStep[]> live)
        {
            Dictionary<string, SiteStep[]> now = _live;
            bool same = now.Count == live.Count;
            foreach (KeyValuePair<string, SiteStep[]> kv in live)
            {
                SiteStep[] was;
                same &= now.TryGetValue(kv.Key, out was) && SiteStep.Same(was, kv.Value);
            }
            _live = live;
            return !same;
        }


        internal static void Trying(string siteId, SiteStep[] steps, Dictionary<string, string> failed, Action act)
        {
            SiteStep[] was = _trying;
            string site = _tryingSite;
            Dictionary<string, string> f = _failed;
            _trying = steps; _tryingSite = siteId; _failed = failed;
            try { act(); }
            finally { _trying = was; _tryingSite = site; _failed = f; }
        }

        internal static void Depart(TripCtx c) { Run(SiteStep.Depart, c); }
        internal static void RoomSetup(TripCtx c) { Run(SiteStep.RoomSetup, c); }
        internal static void TripEnd(TripCtx c) { Run(SiteStep.TripEnd, c); }

        private static void Run(string moment, TripCtx c)
        {
            foreach (SiteStep s in Of(c.Route.SiteId))
            {
                if (s.Moment != moment || c.Site.IsStopped(s.Id) || (_failed != null && _failed.ContainsKey(s.Id))) continue;
                c.Rng = TripMoments.RngFor(c.Route, s.Id, c.Node);
                Exception e = new SiteCalls(s, c).Run();
                if (e == null) continue;
                c.Site.Stop(s.Id);
                if (_failed != null) _failed[s.Id] = moment + " 抛了 " + e.GetType().Name + "：" + e.Message;
                else ModRegistry.Say(s.What, "抛了异常，这一趟不再叫它：" + e);
            }
        }
    }


    internal sealed class TripValue
    {
        internal string Name, Zh, En;
        internal string[] At;
        internal Func<TripCtx, object> Get;
    }


    internal sealed class TripPort
    {
        internal string Name, Args, Returns, Zh, En;
        internal string[] At;
        internal Func<SiteCalls, Func<Dictionary<string, object>, Dictionary<string, object>>> Make;
    }





    internal static class TripPorts
    {
        private static readonly string[] All = SiteStep.Moments, Depart = { SiteStep.Depart }, Room = { SiteStep.RoomSetup }, End = { SiteStep.TripEnd };

        internal static readonly TripValue[] Values =
        {
            V("site", All, "地点 id", "Site id", c => c.Route.SiteId),
            V("moment", All, "时机的名字", "Name of this moment", null),
            V("preview", All, "真 = 预先看（踩点、试生成），这时别弹窗、别写存档", "true = a preview (scouting or validation); do not open windows or write saves", c => c.Preview),
            V("day", All, "第几天，出发那天", "Day number when the trip started", c => c.Facts.Day),
            V("difficulty", All, "normal、expert、master", "normal, expert or master", c => ModStats.Snake(c.Route.Difficulty.ToString())),
            V("standing", Depart, "各派系的声望：派系 → 数", "Standing by faction: faction to number", c => Standing(c.Facts)),
            V("boss_cleared", Depart, "这个地点的难关房以前打通过没有", "Whether the boss room here was ever beaten", c => c.Facts.BossCleared),
            V("rooms", Depart, "这一趟的房间，每间一个字典：id、kind、rooms、danger、core、side、boss", "Rooms of this trip, one dictionary each: id, kind, rooms, danger, core, side, boss", c => Rooms(c.Route)),
            V("room", Room, "现在是哪一间，和 rooms 里的一个一样", "The room being set up, same as one entry of rooms", c => RoomOf(c.Route, c.Node)),
            V("first", Room, "这一趟头一次进这间", "First time in this room on this trip", c => c.Node != null && c.Node.Memory == null),
            V("way", End, "left 走出去、shed 金蝉脱壳、down 倒下、gave_up 放弃（一间没进就走也算）", "left, shed (dropped the bag), down, or gave_up (also when no room was entered)", c => WayOf(c.Way)),
            V("done", End, "做完的房间 id", "Ids of the rooms that were completed", c => Done(c.Route)),
        };

        internal static readonly TripPort[] Ports =
        {
            P("roll", All, "chance", "yes", "掷一次，chance 是千分率 0 到 1000", "Roll once; chance is per mille, 0 to 1000", x => x.RollAct),
            P("pick", All, "n", "at", "从 n 样里挑一样，at 是 0 到 n-1", "Pick one of n; at is 0 to n-1", x => x.Pick),
            P("trip_get", All, "name", "value", "读这一趟记的数，没写过是 0", "Read a number kept for this trip; 0 if never written", x => x.TripGet),
            P("trip_set", All, "name value", "", "写这一趟记的数，整数", "Write a number kept for this trip; whole numbers only", x => x.TripSet),
            P("extra_people", Depart, "room n", "", "这间房多 n 个人，1 到 20；休整房不行", "Put n more people in this room, 1 to 20; not in rest rooms", x => x.ExtraPeople),
            P("wary", Room, "", "", "里面的人一开局就提防你", "The people inside are hostile from the start", x => x.Wary),
            P("dark", Room, "", "", "这间房停电", "The power is out in this room", x => x.Dark),
            P("add_rep", End, "faction n name", "added", "这一趟再加减 n 点声望，照样封顶；name 是结算窗口那一行的字表键。added 是真加了几点", "Add n standing (negative to take away), caps still apply; name is the localization key shown in the summary. added is what really changed", x => x.AddRep),
            P("log", All, "text", "", "写一行日志", "Write a line to the log", x => x.LogAct),
        };

        private static TripValue V(string name, string[] at, string zh, string en, Func<TripCtx, object> get) { return new TripValue { Name = name, At = at, Zh = zh, En = en, Get = get }; }

        private static TripPort P(string name, string[] at, string args, string returns, string zh, string en, Func<SiteCalls, Func<Dictionary<string, object>, Dictionary<string, object>>> make)
        {
            return new TripPort { Name = name, At = at, Args = args, Returns = returns, Zh = zh, En = en, Make = make };
        }

        internal static bool Has(string[] at, string moment) { return Array.IndexOf(at, moment) >= 0; }


        internal static Dictionary<string, string> Help(string moment)
        {
            var d = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (TripValue v in Values) if (Has(v.At, moment)) d[v.Name] = v.Zh + " | " + v.En;
            foreach (TripPort p in Ports)
                if (Has(p.At, moment)) d[p.Name + "(" + p.Args.Replace(" ", ", ") + ")" + (p.Returns.Length > 0 ? " → " + p.Returns : "")] = p.Zh + " | " + p.En;
            return d;
        }



        private static Dictionary<string, object> Standing(TripFacts f)
        {
            var d = new Dictionary<string, object>();
            foreach (string k in SiteFields.FactionIds) d[k] = f.RepOf(k);
            return d;
        }

        private static Dictionary<string, object>[] Rooms(Route r)
        {
            var l = new List<Dictionary<string, object>>();
            foreach (RouteNode n in r.Nodes) if (!n.IsCorridor && !n.Absent) l.Add(RoomOf(r, n));
            return l.ToArray();
        }

        private static Dictionary<string, object> RoomOf(Route r, RouteNode n)
        {
            var d = new Dictionary<string, object>(8);
            if (n == null) return d;
            d["id"] = n.Id;
            d["kind"] = ModStats.Snake(n.Kind.ToString());
            d["rooms"] = GroupOf(r.SiteId, n.HandLayout ?? n.Layout);
            d["danger"] = n.Danger;
            d["core"] = n.Core;
            d["side"] = n.Side;
            d["boss"] = n.Boss;
            return d;
        }

        private static string GroupOf(string siteId, RoomLayout l)
        {
            SiteDef s = Sites.ById(siteId);
            if (s != null && l != null) foreach (LayoutGroup g in s.Groups) if (Array.IndexOf(g.Layouts, l) >= 0) return g.Key;
            return "";
        }

        private static string WayOf(EndWay w)
        {
            switch (w)
            {
                case EndWay.Out: return "left";
                case EndWay.Shed: return "shed";
                case EndWay.DownInsured: case EndWay.DownBare: return "down";
                default: return "gave_up";
            }
        }

        private static int[] Done(Route r)
        {
            var l = new List<int>();
            foreach (RouteNode n in r.Nodes) if (n.Done && !n.IsCorridor) l.Add(n.Id);
            return l.ToArray();
        }
    }


    internal sealed class SiteCalls : AuthorCalls
    {

        private const int MostActs = 500;
        internal const int MostPeople = 20;
        private const int MostRep = 1000;

        private readonly SiteStep _s;
        private readonly TripCtx _c;

        internal SiteCalls(SiteStep s, TripCtx c) : base(null, MostActs) { _s = s; _c = c; }

        protected override void Say(string why) { ModRegistry.Say(_s.What, why); }
        protected override string What { get { return "跑 " + _s.What + " "; } }


        internal Exception Run()
        {
            var ctx = new Dictionary<string, object>(24) { { "moment", _s.Moment } };
            foreach (TripValue v in TripPorts.Values) if (TripPorts.Has(v.At, _s.Moment)) if (v.Get != null) ctx[v.Name] = v.Get(_c);
            foreach (TripPort p in TripPorts.Ports) if (TripPorts.Has(p.At, _s.Moment)) ctx[p.Name] = Act(p.Make(this));
            Exception thrown = Guard(() => _s.Act(ctx));
            if (!Stopped) return thrown;
            Say("动作调得太多，停在这里");
            return null;
        }

        private static Dictionary<string, object> Nothing { get { return new Dictionary<string, object>(); } }

        protected override bool Chance(int permille) { return _c.Rng.Next(1000) < permille; }

        protected override void Sound(Pos at, int noise) { }

        internal Dictionary<string, object> RollAct(Dictionary<string, object> a) { return Roll(a); }

        internal Dictionary<string, object> Pick(Dictionary<string, object> a)
        {
            int n = Num(a, "n", 0);
            if (n < 1) { Say("pick 的 n 至少 1，照 0 算"); return One("at", 0); }
            return One("at", _c.Rng.Next(n));
        }

        private string NameIn(Dictionary<string, object> a, string act)
        {
            object v;
            string name = a.TryGetValue("name", out v) ? v as string : null;
            if (string.IsNullOrEmpty(name)) Say(act + " 要写 name，不做");
            return name;
        }

        internal Dictionary<string, object> TripGet(Dictionary<string, object> a) { return One("value", _c.Site.Get(NameIn(a, "trip_get"))); }

        internal Dictionary<string, object> TripSet(Dictionary<string, object> a)
        {
            string name = NameIn(a, "trip_set");
            object v;
            int? n = a.TryGetValue("value", out v) ? ModRegistry.Whole(v) : null;
            if (n == null) Say("trip_set 的 value 要整数，不做");
            else if (!string.IsNullOrEmpty(name)) _c.Site.Set(name, n.Value);
            return Nothing;
        }

        internal Dictionary<string, object> ExtraPeople(Dictionary<string, object> a)
        {
            int id = Num(a, "room", -1), n = Num(a, "n", 0);
            RouteNode at = _c.Route.Nodes.Find(x => x.Id == id);
            if (n < 1 || n > MostPeople) Say("extra_people 的 n 要 1 到 " + MostPeople + "，不做");
            else if (at == null || !_c.AddPeople(at, n)) Say("extra_people：没有这间房，或这间房里不打仗，不做");
            return Nothing;
        }

        internal Dictionary<string, object> Wary(Dictionary<string, object> a) { _c.Setup.Wary = true; return Nothing; }
        internal Dictionary<string, object> Dark(Dictionary<string, object> a) { _c.Setup.Dark = true; return Nothing; }

        internal Dictionary<string, object> AddRep(Dictionary<string, object> a)
        {
            object v;
            string f = a.TryGetValue("faction", out v) ? v as string : null, name = NameIn(a, "add_rep");
            int n = Num(a, "n", 0);
            if (Array.IndexOf(SiteFields.FactionIds, f) < 0) { Say("add_rep 不认识派系 " + (f ?? "null") + "，不做"); return One("added", 0); }
            if (n == 0 || Math.Abs((long)n) > MostRep) { Say("add_rep 的 n 要是 1 到 " + MostRep + " 或 -1 到 -" + MostRep + "，不做"); return One("added", 0); }
            if (string.IsNullOrEmpty(name) || _c.Rep == null) return One("added", 0);
            if (name.IndexOf(':') < 1) { Say("add_rep 的 name 要写成 \"模组 id:键\"，不做"); return One("added", 0); }
            int was, now;
            _c.Rep.Final.TryGetValue(f, out was);
            _c.Rep.AddAfterCap(f, n, name, _c.Cfg);
            _c.Rep.Final.TryGetValue(f, out now);
            _c.Log("[声望] " + _s.What + "：" + _c.FactionName(f) + " " + (n > 0 ? "+" : "") + n + "，真加了 " + (now - was));
            return One("added", now - was);
        }

        internal Dictionary<string, object> LogAct(Dictionary<string, object> a)
        {
            object v;
            a.TryGetValue("text", out v);
            _c.Log("[" + _s.SiteId + "] " + (_c.Preview ? "（预先看）" : "") + (v ?? ""));
            return Nothing;
        }
    }
}
