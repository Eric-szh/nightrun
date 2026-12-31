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


        internal static string NameIn(Dictionary<string, object> a, string act, Action<string> say)
        {
            object v;
            string name = a.TryGetValue("name", out v) ? v as string : null;
            if (string.IsNullOrEmpty(name)) say(act + " 要写 name，不做");
            return name;
        }


        internal void Write(Dictionary<string, object> a, Action<string> say)
        {
            string name = NameIn(a, "trip_set", say);
            object v;
            int? n = a.TryGetValue("value", out v) ? ModRegistry.Whole(v) : null;
            if (n == null) say("trip_set 的 value 要整数，不做");
            else if (!string.IsNullOrEmpty(name)) Set(name, n.Value);
        }


        internal string Numbers { get { return Join(_vars); } }

        internal static string Join(SortedDictionary<string, int> d)
        {
            var sb = new StringBuilder();
            foreach (KeyValuePair<string, int> kv in d) sb.Append(sb.Length > 0 ? "," : "").Append(kv.Key).Append('=').Append(kv.Value);
            return sb.ToString();
        }


        internal static void Split(string s, SortedDictionary<string, int> d)
        {
            d.Clear();
            foreach (string one in s.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries))
            {
                int cut = one.LastIndexOf('=');
                d[one.Substring(0, cut)] = int.Parse(one.Substring(cut + 1), System.Globalization.CultureInfo.InvariantCulture);
            }
        }


        public struct Note { public string Name, Text; public int N; }
        private readonly List<Note> _notes = new List<Note>();

        public IReadOnlyList<Note> Notes { get { return _notes; } }


        internal void WriteNote(Dictionary<string, object> a, Action<string> say)
        {
            string name = NameIn(a, "route_note", say);
            if (string.IsNullOrEmpty(name)) return;
            object v;
            string text = a.TryGetValue("text", out v) ? v as string : null;
            int at = _notes.FindIndex(x => x.Name == name);
            if (string.IsNullOrEmpty(text)) { if (at >= 0) _notes.RemoveAt(at); return; }
            var note = new Note { Name = name, Text = text, N = (a.TryGetValue("n", out v) ? ModRegistry.Whole(v) : null) ?? 0 };
            if (at >= 0) _notes[at] = note; else _notes.Add(note);
        }

        internal int Answers;

        public readonly List<string> EventsLeft = new List<string>();
        internal readonly SortedDictionary<int, string> EventAt = new SortedDictionary<int, string>();
        public string EventOf(int room) { string id; return EventAt.TryGetValue(room, out id) ? id : null; }


        internal readonly SortedDictionary<int, List<PlacedSitePerson>> PeopleAt = new SortedDictionary<int, List<PlacedSitePerson>>();


        public JobBook Jobs { get; internal set; }
        public readonly SortedDictionary<string, string> Offers = new SortedDictionary<string, string>(StringComparer.Ordinal);
        internal int? JobOffers;

        internal int JobsMost;
        internal bool JobsRest;

        internal bool TheftSeen;


        internal struct RepAsk { internal string Faction, Name; internal int N; }
        internal readonly List<RepAsk> RepLater = new List<RepAsk>();
        private const int MostRep = 1000;


        internal static RepAsk? ReadRep(Dictionary<string, object> a, Action<string> say)
        {
            object v;
            string f = a.TryGetValue("faction", out v) ? v as string : null, name = NameIn(a, "add_rep", say);
            int n = AuthorCalls.Num(a, "n", int.MaxValue);
            if (Array.IndexOf(SiteFields.FactionIds, f) < 0) { say("add_rep 不认识派系 " + (f ?? "null") + "，不做"); return null; }
            if (Math.Abs((long)n) > MostRep) { say("add_rep 的 n 要是 -" + MostRep + " 到 " + MostRep + "，不做"); return null; }
            if (string.IsNullOrEmpty(name)) return null;
            if (name.IndexOf(':') < 1) { say("add_rep 的 name 要写成 \"模组 id:键\"，不做"); return null; }
            return new RepAsk { Faction = f, Name = name, N = n };
        }


        internal sealed class Order { internal int Room; internal TripPort Port; internal Dictionary<string, object> Args; internal SiteStep By; }
        internal readonly List<Order> Orders = new List<Order>();

        internal bool IsStopped(string step) { return _stopped.Contains(step); }
        internal void Stop(string step) { _stopped.Add(step); }

        internal SiteTrip Copy()
        {
            var t = new SiteTrip(_id) { Answers = Answers, TheftSeen = TheftSeen, JobOffers = JobOffers, JobsMost = JobsMost, JobsRest = JobsRest, Jobs = Jobs != null ? Jobs.Copy() : null };
            foreach (KeyValuePair<string, string> kv in Offers) t.Offers[kv.Key] = kv.Value;
            t.RepLater.AddRange(RepLater);
            foreach (KeyValuePair<string, int> kv in _vars) t._vars[kv.Key] = kv.Value;
            foreach (string s in _stopped) t._stopped.Add(s);
            t._notes.AddRange(_notes);
            t.EventsLeft.AddRange(EventsLeft);
            foreach (KeyValuePair<int, string> kv in EventAt) t.EventAt[kv.Key] = kv.Value;
            t.Orders.AddRange(Orders);
            foreach (KeyValuePair<int, List<PlacedSitePerson>> kv in PeopleAt) t.PeopleAt[kv.Key] = kv.Value;
            return t;
        }

        public override void Visit(RecVisitor v)
        {
            v.S("Vars", Numbers);
            v.S("Stopped", string.Join(",", _stopped));
            if (TheftSeen) v.S("TheftSeen", "1");
            if (Answers > 0) v.S("Answers", Answers.ToString());
            if (_notes.Count > 0) v.S("Notes", string.Join(",", _notes.ConvertAll(x => x.Name + ":" + x.Text + ":" + x.N)));
            if (EventAt.Count > 0) v.S("Events", string.Join(",", EventAt) + "|" + string.Join(",", EventsLeft));
            foreach (KeyValuePair<int, List<PlacedSitePerson>> kv in PeopleAt) v.S("People" + kv.Key, string.Join(",", kv.Value.ConvertAll(p => p.Id + "@" + p.At)));
            if (Offers.Count > 0) v.S("Offers", string.Join(",", Offers));
            if (Jobs != null) v.S("Jobs", Jobs.Text());
            if (RepLater.Count > 0) v.S("RepLater", string.Join(",", RepLater.ConvertAll(x => x.Faction + ":" + x.N + ":" + x.Name)));
            if (Orders.Count > 0) v.S("Orders", string.Join(",", Orders.ConvertAll(x => x.Room + ":" + x.Port.Name)));
        }
    }


    internal sealed class SiteStep
    {
        internal const string Depart = "depart", RoomSetup = "room_setup", Arrive = "arrive", RoomDone = "room_done", TripEnd = "trip_end";

        internal static readonly string[] Moments = { Depart, RoomSetup, Arrive, RoomDone, TripEnd };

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


        internal static bool InTrial { get { return _trying != null; } }

        internal static void Depart(TripCtx c) { Run(SiteStep.Depart, c); }
        internal static void RoomSetup(TripCtx c)
        {
            SiteTrip had = c.Route.States.SiteIfAny;
            if (had != null && c.Node != null) foreach (SiteTrip.Order o in had.Orders)
                if (o.Room == c.Node.Id) o.Port.Make(new SiteCalls(o.By, c))(o.Args);
            Run(SiteStep.RoomSetup, c);
        }
        internal static void Arrive(TripCtx c) { if (!c.Node.Events) Run(SiteStep.Arrive, c); }

        internal static void RoomDone(TripCtx c) { if (c.Completed) Run(SiteStep.RoomDone, c); }
        internal static void TripEnd(TripCtx c)
        {
            SiteTrip had = c.Route.States.SiteIfAny;
            if (had != null) foreach (SiteTrip.RepAsk q in had.RepLater) SiteCalls.AddRep(c, q);
            Run(SiteStep.TripEnd, c);
        }

        private static void Run(string moment, TripCtx c)
        {
            foreach (SiteStep s in Of(c.Route.SiteId)) if (s.Moment == moment) Call(s, c, false);
        }


        internal static bool Call(SiteStep s, TripCtx c, bool ask)
        {
            if (c.Site.IsStopped(s.Id) || (_failed != null && _failed.ContainsKey(s.Id))) return false;
            c.Rng = TripMoments.RngFor(c.Route, s.Id, c.Node);
            Exception e = new SiteCalls(s, c).Run(ask);
            if (e == null) return true;
            c.Site.Stop(s.Id);
            if (_failed != null) _failed[s.Id] = s.Moment + " 抛了 " + e.GetType().Name + "：" + e.Message;
            else ModRegistry.Say(s.What, "抛了异常，这一趟不再叫它：" + e);
            return false;
        }


        internal static bool Yes(SiteStep s, Func<Dictionary<string, object>, bool> ask, TripCtx c)
        {
            bool yes = false;
            return ask == null || Call(new SiteStep(s.Source, s.Name, s.SiteId, s.Moment, x => yes = ask(x)), c, true) && yes;
        }


        internal static void Answer(TripTalk t, int i, TripCtx c)
        {
            Action<Dictionary<string, object>> act = t.Def.Acts[i];
            if (act == null) return;
            SiteStep s = t.Step;
            Call(new SiteStep(s.Source, s.Name + "#" + c.Site.Answers++, s.SiteId, s.Moment, act), c, false);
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

        internal bool Asks;

        internal bool Far { get { return At == TripPorts.RoomFar; } }
        internal string[] At;
        internal Func<SiteCalls, Func<Dictionary<string, object>, Dictionary<string, object>>> Make;

        internal Func<TripCalls, Func<Dictionary<string, object>, Dictionary<string, object>>> InFight;

        internal bool Shows;

        internal bool Goods;
    }






    internal static class TripPorts
    {
        private static readonly string[] All = SiteStep.Moments, Depart = { SiteStep.Depart }, Room = { SiteStep.RoomSetup }, OutThere = { SiteStep.Depart, SiteStep.Arrive }, End = { SiteStep.TripEnd },
            Stop = { SiteStep.Arrive }, InRoom = { SiteStep.RoomSetup, SiteStep.Arrive, SiteStep.RoomDone }, OnMap = { SiteStep.Arrive, SiteStep.RoomDone },
            Later = { SiteStep.RoomSetup, SiteStep.Arrive, SiteStep.RoomDone, SiteStep.TripEnd }, After = { SiteStep.Arrive, SiteStep.RoomDone, SiteStep.TripEnd }, BeforeEnd = { SiteStep.Depart, SiteStep.RoomSetup, SiteStep.Arrive, SiteStep.RoomDone };


        internal static readonly string[] RoomFar = { SiteStep.RoomSetup, SiteStep.Arrive };

        internal static readonly TripValue[] Values =
        {
            V("site", All, "地点 id", "Site id", c => c.Route.SiteId),
            V("map", All, "这一趟用的是哪一张路线图，和地点 maps 里写的 id 一样", "Id of the route map used on this trip, as written in the site's maps", c => c.Route.MapId),
            V("moment", All, "时机的名字", "Name of this moment", null),
            V("preview", All, "真 = 预先看（踩点、试生成），这时别弹窗、别写存档", "true = a preview (scouting or validation); do not open windows or write saves", c => c.Preview),
            V("day", All, "第几天，出发那天", "Day number when the trip started", c => c.Facts.Day),
            V("difficulty", All, "normal、expert、master", "normal, expert or master", c => ModStats.Snake(c.Route.Difficulty.ToString())),
            V("standing", Depart, "各派系的声望：派系 → 数", "Standing by faction: faction to number", c => Standing(c.Facts)),
            V("boss_cleared", Depart, "这个地点的难关房以前打通过没有", "Whether the boss room here was ever beaten", c => c.Facts.BossCleared),
            V("rooms", OutThere, "这一趟的房间，每间一个字典：id、kind、rooms、danger、core、side、boss、entered（这一趟进去过）", "Rooms of this trip, one dictionary each: id, kind, rooms, danger, core, side, boss, entered (visited on this trip)", c => Rooms(c.Route)),
            V("room", InRoom, "现在是哪一间，和 rooms 里的一个一样", "The current room, same as one entry of rooms", c => RoomOf(c.Route, c.Node)),
            V("first", Room, "这一趟头一次进这间", "First time in this room on this trip", c => c.Node != null && c.Node.Memory == null),
            V("spotted", Later, "这一趟被发现过没有；分了块的地点只算 spotted 为真的块。room_setup 里看的是进这间以前", "Whether you were spotted on this trip; on a site with zones, only zones with spotted = true count. In room_setup: before this room", c => c.Route.Spotted),
            V("masked", OnMap, "现在戴着头巾没有（磨光了不算）", "Whether a headscarf is worn now (a worn-out one does not count)", c => c.Masked),
            V("way", End, "left 走出去、shed 金蝉脱壳、down 倒下、gave_up 放弃（一间没进就走也算）", "left, shed (dropped the bag), down, or gave_up (also when no room was entered)", c => WayOf(c.Way)),
            V("done", End, "做完的房间 id；不打仗的一站（stop）不在里面", "Ids of the rooms that were completed; stop stations are not included", c => Done(c.Route)),
        };

        internal static readonly TripPort[] Ports =
        {
            Ask(P("roll", All, "chance", "yes", "掷一次，chance 是千分率 0 到 1000", "Roll once; chance is per mille, 0 to 1000", x => x.RollAct)),
            Ask(P("pick", All, "n", "at", "从 n 样里挑一样，at 是 0 到 n-1", "Pick one of n; at is 0 to n-1", x => x.Pick)),
            Ask(Both("trip_get", All, "name", "value", "读这一趟记的数，没写过是 0", "Read a number kept for this trip; 0 if never written", x => x.TripGetAct)),
            Both("trip_set", All, "name value", "", "写这一趟记的数，整数", "Write a number kept for this trip; whole numbers only", x => x.TripSet),
            P("extra_people", Depart, "room n", "", "这间房多 n 个人，1 到 20；休整房不行", "Put n more people in this room, 1 to 20; not in rest rooms", x => x.ExtraPeople),
            P("absent", Depart, "room", "ok", "这一趟没有这一站：不画、走不到。只能写不打仗的站（stop、rest）；少了它别的站或撤离点走不到的不行，ok 是假", "This station is missing on this trip: not drawn, not reachable. Only for stations without a fight (stop, rest); refused with ok = false if other stations or an exit would be cut off", x => x.Absent),
            P("set_people", Depart, "room group n", "", "这一站的 group 这一组来 n 个人，0 到 10，代替站上 people 写的数；固定在的不算在里面", "n people of group come to this station, 0 to 10, instead of the number in its people; people with always are not counted", x => x.SetPeople),
            P("complete", Stop, "", "", "把这一站标成已完成；不计入“已完成 N 间”，也不开随时撤离", "Mark this station as completed; it does not count toward the rooms completed and does not unlock extracting at any time", x => x.Complete),
            Show(Both("route_note", BeforeEnd, "name text n", "", "路线图右栏挂一行，一直挂到这一趟结束；text 是字表键，{0} 换成 n。同一个 name 再写就是改，不写 text 就是拿掉", "Keep one line in the route map's right column until the trip ends; text is a localization key, {0} becomes n. Writing the same name again changes it, leaving out text removes it", x => x.RouteNote)),
            P("wary", RoomFar, "", "", "里面的人一开局就提防你", "The people inside are hostile from the start", x => x.Wary),
            P("dark", RoomFar, "", "", "这间房停电", "The power is out in this room", x => x.Dark),
            P("no_challenge", RoomFar, "", "", "护地盘的人看见你不喝问，直接翻脸", "Territorial people turn hostile on sight instead of challenging you", x => x.NoChallenge),
            P("let_go", RoomFar, "name", "", "喝问换成放行，次数记在 trip_set 的 name 那个数里，放一次减 1，减到 0 照常。被看见照样算被发现；戴着头巾不放", "Challenges become letting you pass; how many times is kept in the trip_set number called name, minus 1 each time, back to normal at 0. Being seen still counts as spotted; not while a headscarf is worn", x => x.LetGo),
            P("calm", RoomFar, "", "", "这间房里护地盘的人不拿你当外人：不喝问、不翻脸，看见你、听见你都不算被发现。对他们动手、当着他们的面偷东西照旧", "Territorial people in this room treat you as a guest: no challenge, never hostile on sight, being seen or heard does not count as spotted. Attacking them or stealing in front of them still counts", x => x.Calm),
            P("people", RoomFar, "n foe", "", "这间房多 n 个人；写负数是少，至少留一个。foe 写多的是哪一种（长夜敌人的名字，或你登记的敌人 id），不写就是这里本来的那种。只在头一次进的时候算，-20 到 20", "n more people in this room; negative for fewer, at least one stays. foe says which kind the extra ones are (the name of a Long Night enemy or the id of one you registered); the usual kind here if left out. Only counts the first time you enter, -20 to 20", x => x.People),
            P("notice", RoomFar, "n", "", "里面的人察觉范围加 n 格，负数是减，最少剩 1 格；枪的距离不变。-10 到 10", "People here notice you from n tiles farther, or nearer if negative, at least 1 tile; gun ranges stay the same. -10 to 10", x => x.Notice),
            P("not_theft", RoomFar, "", "", "这间房翻箱子、拿东西不算盗窃（盖过布局的 private）", "Opening containers here is not theft (overrides private in the layout)", x => x.NotTheft),
            P("locked_box", Room, "kind x y not_theft hired", "ok", "在 x、y 那格摆一只上锁的箱子，kind 是 \"模组id:名字\"。那一格要是布局里的半掩体，或者摆上不挡路的空地。x、y 都不写，说的是对照表已经摆好的那一种，用来改 not_theft。not_theft 写 true：拆它、拿里面的不算偷，这间房别的箱子照旧。每次进房都叫，再进来时箱子还在原处、拆到哪还是哪，只听 not_theft、hired。hired 写 true：是主人请你来拆的，拆它不算偷，拿走里面的照旧算。摆不下 ok 是假", "Put a locked box on tile x, y; kind is \"modid:name\". The tile must be half cover in the layout, or open floor where it blocks no path. Leave out both x and y to mean the one of that kind your legend already placed, to change not_theft. not_theft true: taking it apart and taking what is inside is not theft; other containers in the room are unchanged. Call it every time you enter; when you come back the box is where it was, as far as you got, and only not_theft and hired are read. hired true: the owner asked you to open it, so taking it apart is not theft but taking what is inside still is. ok is false if it does not fit", x => x.LockedBox),
            P("send_home", RoomFar, "item", "", "这间房放一件搬不走、打不开的东西（盖过布局的 send_home）；做完这间房，撤离时送回店里。item 写空就是不放。放过一次不再放", "Put one item in this room that cannot be picked up or opened (overrides send_home in the layout); complete the room and it is sent to the store on extraction. An empty item means none. It is only placed once", x => x.SendHome),
            P("set_jobs", Depart, "n most rest", "", "今晚 n 个人开口托委托，0 到 50，代替地点的 jobs；extra 的不算在里面。写了 most 就在 n 到 most 之间抽。rest 写 true：昨晚开过口的人今晚不开口，今晚开口的照天数定、记进单子，当天再出门还是这几件", "n people offer jobs tonight, 0 to 50, instead of the site's jobs; extra jobs are not counted. With most, the number is drawn from n to most. rest = true: whoever offered last night stays quiet tonight; tonight's offers follow the day and are kept, so leaving again the same day offers the same", x => x.SetJobs),
            Ask(Both("job_info", All, "id", "taken done step goal who keep times", "一件委托现在怎样：taken 手上有没有、done 办完没有、step 和 goal、who 是谁托的、keep 是 job_keep 存的数、times 一共交过几次", "How a job stands: taken, done, step and goal, who gave it, keep holds the numbers from job_keep, times is how often it was handed in", x => x.JobInfo)),
            Both("job_step", After, "id n", "ok step done", "手上这件委托又办成 n 次，不写是 1；没接、已经办完的 ok 是假，什么都不做", "This job was done n more times, default 1; ok is false and nothing happens if it is not taken or already done", x => x.JobStep),
            Both("job_keep", After, "id name value", "ok", "跟着手上这件委托存一个整数，跨趟留着；交差、放弃就没了", "Keep a whole number with this job across trips, until it is handed in or given up", x => x.JobKeep),
            Both("job_drop", After, "id word", "ok", "手上这件委托砸了：没有报酬，也不叫 dropped，这一趟他不再托同一件。还没接的写了，今晚就不托了，ok 是假；word 留着，以后在他的 jobs.last_end 里读得到", "This job is ruined: no reward, dropped is not called and it is not offered again on this trip. If it was not taken yet, the offer is withdrawn and ok is false; word is kept and shows up later in his jobs.last_end", x => x.JobDrop),
            Both("theft_seen", OnMap, "", "ok", "记一次当面偷：这一趟算被发现过，盗窃扣的声望翻倍，和翻箱子被人看见一样", "Counts as stealing in plain sight: this trip counts as spotted and the standing lost for theft doubles, the same as being seen opening a container", x => x.TheftSeen),
            Both("add_rep", OnMap, "faction n name", "ok", "这一趟再加减 n 点声望，结算时一起加，照样封顶；name 是结算窗口那一行的字表键", "Add n standing (negative to take away) when the trip is settled, caps still apply; name is the localization key of its line in the results window", x => x.RepLater),
            P("add_rep", End, "faction n name", "added", "这一趟再加减 n 点声望，照样封顶；name 是结算窗口那一行的字表键。added 是真加了几点", "Add n standing (negative to take away), caps still apply; name is the localization key shown in the summary. added is what really changed", x => x.AddRep),
            Ask(Goods("cash", OnMap, "", "value", "玩家现在有多少信用点", "How many credits the player has", d => d.Cash)),
            Goods("pay", OnMap, "amount", "ok", "玩家付 amount 信用点；不够就一点都不付，ok 是假、why 是 cash", "The player pays amount credits; if short, nothing is paid, ok is false and why is cash", d => d.Pay),
            Goods("earn", OnMap, "amount stolen", "ok", "玩家收 amount 信用点。stolen 写 true：算偷来的，被发现过照价扣声望，倒下、放弃就没了", "The player receives amount credits. stolen = true: counts as stolen goods, costs standing if you were spotted, and is lost if you go down or give up", d => d.Earn),
            Ask(Goods("carried", OnMap, "", "items", "身上有哪几件，每件一个字典：no、id、count、uses、where、grid", "What the player carries, one dictionary each: no, id, count, uses, where, grid", d => d.Carried)),
            Goods("take_item", OnMap, "item count uses ground", "ok count uses", "从身上拿走东西。item 写物品 id 或 carried 里的 no；count 几件，或 uses 几次，不写是一件；ground 写 true，地面上的也拿。不够就一点都不拿。count、uses 交回还剩多少", "Take something the player carries. item is an item id or a no from carried; count pieces or uses charges, one piece if omitted; ground = true also takes from the ground. Takes nothing when short. Returns what is left in count and uses", d => d.Take),
            Goods("give_item", OnMap, "item count stolen", "ok", "给 count 件东西（1 到 10），先放地面，放不下的进缴获窗口。stolen 写 true：算偷来的，带热度", "Give count pieces (1 to 10); they go to the ground first, the rest to the loot window. stolen = true: counts as stolen and carries heat", d => d.GiveItem),
            Goods("draw_loot", OnMap, "tier challenge stolen", "ok", "照这个地点货表的某一档抽一件给玩家，tier 写 common、good、hot、jackpot；挑战、戒备照算，challenge 写 false 就不算挑战。stolen 写 true：算偷来的，带热度", "Draw one item from a tier of this site's loot table and give it; tier is common, good, hot or jackpot. Challenges and alert count; challenge = false ignores challenges. stolen = true: counts as stolen and carries heat", d => d.DrawLoot),
            Goods("show_dialog", OnMap, "who look lines choices", "ok", "弹一个对话框，写法见“对话框”", "Open a dialog; see Dialogs", d => d.ShowDialog),
            Goods("open_trade", OnMap, "name who look lines goods sell buy budget takes refuses stolen counts faction back table act", "ok", "开原版柜台做买卖，写法见“柜台”", "Open the store counter to trade; see Counter", d => d.OpenTrade),
            Goods("open_handover", OnMap, "who look lines wants takes worth worth_pct gives pays refuses stolen stolen_line counts faction back table act", "ok", "开原版柜台交指定的东西，写法见“柜台”", "Open the store counter to hand things over; see Counter", d => d.OpenHandover),
            Ask(P("log", All, "text", "", "写一行日志", "Write a line to the log", x => x.LogAct)),
        };

        private static TripValue V(string name, string[] at, string zh, string en, Func<TripCtx, object> get) { return new TripValue { Name = name, At = at, Zh = zh, En = en, Get = get }; }

        private static TripPort P(string name, string[] at, string args, string returns, string zh, string en, Func<SiteCalls, Func<Dictionary<string, object>, Dictionary<string, object>>> make)
        {
            return new TripPort { Name = name, At = at, Args = args, Returns = returns, Zh = zh, En = en, Make = make };
        }


        private static TripPort Both(string name, string[] at, string args, string returns, string zh, string en, Func<TripCalls, Func<Dictionary<string, object>, Dictionary<string, object>>> make)
        {
            TripPort p = P(name, at, args, returns, zh, en, x => make(x));
            p.InFight = make;
            return p;
        }

        private static TripPort Goods(string name, string[] at, string args, string returns, string zh, string en, Func<Deals, Func<Dictionary<string, object>, Dictionary<string, object>>> make)
        {
            TripPort p = Both(name, at, args, returns, zh, en, x => make(x.Deals));
            p.Goods = true;
            return p;
        }

        private static TripPort Ask(TripPort p) { p.Asks = true; return p; }
        private static TripPort Show(TripPort p) { p.Shows = true; return p; }

        internal static bool Has(string[] at, string moment) { return Array.IndexOf(at, moment) >= 0; }


        internal static Dictionary<string, string> Help(string moment)
        {
            var d = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (TripValue v in Values) if (Has(v.At, moment)) d[v.Name] = v.Zh + " | " + v.En;
            foreach (TripPort p in Ports)
                if (Has(p.At, moment))
                {
                    bool far = p.Far && moment == SiteStep.Arrive;
                    d[p.Name + "(" + (p.Args + (far ? " room" : "")).Trim().Replace(" ", ", ") + ")" + (p.Returns.Length > 0 ? " → " + p.Returns : "")] =
                        (far ? "room 那间，要没进过、要打仗的：" : "") + p.Zh + " | " + (far ? "For room, one with a fight that has not been entered yet: " : "") + p.En;
                }
            return d;
        }



        internal static Dictionary<string, object> Standing(TripFacts f)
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
            d["entered"] = n.Entered;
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
            foreach (RouteNode n in r.Nodes) if (n.Done && !n.IsCorridor && n.Kind != RoomKind.Stop) l.Add(n.Id);
            return l.ToArray();
        }
    }


    internal sealed class SiteCalls : TripCalls
    {

        private const int MostActs = 500;
        internal const int MostPeople = 20;
        private const int MostNotice = 10;

        private readonly SiteStep _s;
        private readonly TripCtx _c;

        private readonly Deals _deals;
        internal override Deals Deals { get { return _deals; } }


        private Dictionary<string, object> _now;
        protected override Dictionary<string, object> JobCtx { get { return _s.Moment == SiteStep.TripEnd ? null : _now; } }
        protected override SiteTrip Sheet { get { return _c.Site; } }
        protected override int TripNumber(string name) { return _c.Site.Get(name); }
        protected override void LineSet() { _c.Redraw = true; }

        internal SiteCalls(SiteStep s, TripCtx c) : base(null, MostActs) { _s = s; _c = c; _deals = new TripDeals(c, s, Say); }

        protected override void Say(string why) { ModRegistry.Say(_s.What, why); }
        protected override string What { get { return "跑 " + _s.What + " "; } }


        internal Exception Run(bool ask)
        {
            var ctx = new Dictionary<string, object>(24) { { "moment", _s.Moment } };
            _now = ctx;
            foreach (TripValue v in TripPorts.Values) if (TripPorts.Has(v.At, _s.Moment)) if (v.Get != null) ctx[v.Name] = v.Get(_c);
            foreach (TripPort p in TripPorts.Ports)
            {
                TripPort port = p;
                if (TripPorts.Has(p.At, _s.Moment) && (p.Asks || !ask)) ctx[p.Name] = Act(p.Far && _s.Moment == SiteStep.Arrive ? a => Order(port, a) : p.Make(this));
            }
            Exception thrown = Guard(() => _s.Act(ctx));
            if (!Stopped) return thrown;
            Say("动作调得太多，停在这里");
            return null;
        }

        private Dictionary<string, object> Order(TripPort p, Dictionary<string, object> a)
        {
            int id = Num(a, "room", -1);
            RouteNode at = _c.Route.Nodes.Find(x => x.Id == id);
            if (at == null || at.Absent || at.Layout == null || at.Entered) { Say(p.Name + " 的 room 要写一间没进过、要打仗的房间，不做"); return Nothing; }
            _c.Site.Orders.Add(new SiteTrip.Order { Room = id, Port = p, Args = new Dictionary<string, object>(a), By = _s });
            return Nothing;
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

        private string NameIn(Dictionary<string, object> a, string act) { return SiteTrip.NameIn(a, act, Say); }

        internal Dictionary<string, object> ExtraPeople(Dictionary<string, object> a)
        {
            int id = Num(a, "room", -1), n = Num(a, "n", 0);
            RouteNode at = _c.Route.Nodes.Find(x => x.Id == id);
            if (n < 1 || n > MostPeople) Say("extra_people 的 n 要 1 到 " + MostPeople + "，不做");
            else if (at == null || !_c.AddPeople(at, n)) Say("extra_people：没有这间房，或这间房里不打仗，不做");
            return Nothing;
        }

        internal Dictionary<string, object> Wary(Dictionary<string, object> a) { _c.Setup.OnGuard = true; return Nothing; }
        internal Dictionary<string, object> Dark(Dictionary<string, object> a) { _c.Setup.Dark = true; return Nothing; }

        internal Dictionary<string, object> Calm(Dictionary<string, object> a) { RoomRulesState.On(_c.Setup).Calm = true; return Nothing; }
        internal Dictionary<string, object> NoChallenge(Dictionary<string, object> a) { RoomRulesState.On(_c.Setup).NoChallenge = true; return Nothing; }
        internal Dictionary<string, object> NotTheft(Dictionary<string, object> a) { _c.Setup.Private = false; return Nothing; }
        internal Dictionary<string, object> LockedBox(Dictionary<string, object> a)
        {
            object v, x, y;
            string kind = a.TryGetValue("kind", out v) ? v as string : null;
            bool hasX = a.TryGetValue("x", out x), hasY = a.TryGetValue("y", out y);
            bool? free = a.TryGetValue("not_theft", out v) ? v as bool? : null, hired = a.TryGetValue("hired", out v) ? v as bool? : null;
            string why = hasX != hasY ? "cell" : LockedBoxes.Place(_c, kind, hasX ? new Pos(Num(a, "x", -1), Num(a, "y", -1)) : (Pos?)null, free, hired);
            if (why == "kind") Say("locked_box：没有登记过 " + (kind ?? "null") + " 这种上锁的箱子，不做");
            else if (why != null) Say("locked_box：这一格摆不下，或布局里没有这一种，不做");
            return One("ok", why == null);
        }

        internal Dictionary<string, object> SendHome(Dictionary<string, object> a)
        {
            object v;
            if (!a.TryGetValue("item", out v)) { Say("send_home 要写 item，不做"); return Nothing; }
            if (_c.Node != null && !_c.Node.IsCorridor) _c.Setup.SendHome = v as string;
            return Nothing;
        }

        internal Dictionary<string, object> LetGo(Dictionary<string, object> a)
        {
            string name = NameIn(a, "let_go");
            if (name != null && name.IndexOf(',') >= 0) { Say("let_go 的 name 里不能有逗号，不做"); return Nothing; }
            int times = string.IsNullOrEmpty(name) ? 0 : _c.Site.Get(name);
            if (times > 0) RoomRulesState.On(_c.Setup).LetGo(name, times);
            return Nothing;
        }

        internal Dictionary<string, object> Notice(Dictionary<string, object> a)
        {
            int n = Num(a, "n", 0);
            if (Math.Abs((long)n) > MostNotice) Say("notice 的 n 要 -" + MostNotice + " 到 " + MostNotice + "，不做");
            else if (n != 0) RoomRulesState.On(_c.Setup).Notice = n;
            return Nothing;
        }


        internal Dictionary<string, object> People(Dictionary<string, object> a)
        {
            int n = Num(a, "n", 0);
            RouteNode at = _c.Node;
            if (Math.Abs((long)n) > MostPeople) { Say("people 的 n 要 -" + MostPeople + " 到 " + MostPeople + "，不做"); return Nothing; }
            if (at == null || at.IsCorridor || at.Memory != null) return Nothing;
            object foe;
            if (n > 0 && a.TryGetValue("foe", out foe) && foe != null)
            {
                MapFoe kind = MapFoes.Written(foe as string);
                if (kind == null || kind.BossOnly) { Say("people 的 foe：没有叫 " + foe + " 的敌人，或者只许放在难关房，不做"); return Nothing; }
                string one = new string(kind.Ch, n);
                _c.Setup.MoreFoes += one;
                if (!_c.Preview) at.MoreFoes += one;
                return Nothing;
            }
            int more = Math.Max(0, n), fewer = Math.Min(Math.Max(0, -n), Math.Max(0, MapFoes.Heads(at.Layout) - 1 - _c.Setup.TonightFewer));
            _c.Setup.TonightExtra += more;
            _c.Setup.TonightFewer += fewer;
            if (_c.Preview) return Nothing;
            at.TonightExtra += more;
            at.TonightFewer += fewer;
            return Nothing;
        }

        internal Dictionary<string, object> Absent(Dictionary<string, object> a)
        {
            int id = Num(a, "room", -1);
            RouteNode at = _c.Route.Nodes.Find(x => x.Id == id);
            if (at == null || RoomKinds.Fights(at.Kind)) { Say("absent：没有这一站，或这一站要打仗，不做"); return One("ok", false); }
            if (RouteNet.TryAbsent(_c.Route, at)) return One("ok", true);
            Say("absent：少了第 " + id + " 站，别的站或撤离点就走不到了，不做");
            return One("ok", false);
        }

        internal Dictionary<string, object> SetPeople(Dictionary<string, object> a)
        {
            object v;
            string group = a.TryGetValue("group", out v) ? v as string : null;
            int id = Num(a, "room", -1), n = Num(a, "n", -1);
            RouteNode at = _c.Route.Nodes.Find(x => x.Id == id);
            int i = at == null || at.People == null ? -1 : Array.FindIndex(at.People, p => p.Group == group);
            if (n < 0 || n > StandingPeople.Most) Say("set_people 的 n 要 0 到 " + StandingPeople.Most + "，不做");
            else if (i < 0) Say("set_people：这一站的 people 里没有 " + (group ?? "null") + " 这一组，不做");
            else { at.People = (PeopleAsk[])at.People.Clone(); at.People[i].N = n; }
            return Nothing;
        }

        internal Dictionary<string, object> Complete(Dictionary<string, object> a) { _c.Node.Done = _c.Redraw = true; return Nothing; }

        internal Dictionary<string, object> AddRep(Dictionary<string, object> a)
        {
            SiteTrip.RepAsk? q = SiteTrip.ReadRep(a, Say);
            return One("added", q == null ? 0 : AddRep(_c, q.Value));
        }


        internal static int AddRep(TripCtx c, SiteTrip.RepAsk q)
        {
            if (c.Rep == null) return 0;
            int was, now;
            c.Rep.Final.TryGetValue(q.Faction, out was);
            c.Rep.AddAfterCap(q.Faction, q.N, q.Name, c.Cfg);
            c.Rep.Final.TryGetValue(q.Faction, out now);
            c.Log("[声望] " + q.Name + "：" + c.FactionName(q.Faction) + " " + (q.N > 0 ? "+" : "") + q.N + "，真加了 " + (now - was));
            return now - was;
        }

        internal Dictionary<string, object> SetJobs(Dictionary<string, object> a)
        {
            int n = Num(a, "n", -1);
            object v;
            if (n < 0 || n > SiteJobs.MostOffers) { Say("set_jobs 的 n 要 0 到 " + SiteJobs.MostOffers + "，不做"); return Nothing; }
            _c.Site.JobOffers = n;
            _c.Site.JobsMost = AuthorCalls.Clamp(Num(a, "most", n), n, SiteJobs.MostOffers);
            _c.Site.JobsRest = a.TryGetValue("rest", out v) && v is bool && (bool)v;
            return Nothing;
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
