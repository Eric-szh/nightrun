using System;
using System.Collections.Generic;
using System.Text;

namespace NightRun.Rules
{

    public sealed class TripCtx : IMomentCtx
    {
        public readonly Route Route;
        public readonly RulesConfig Cfg;

        public Rng Rng;

        public Rng MainRng;

        public bool Preview;

        public TripFacts Facts { get { return Route.Facts; } }
        public RouteNode Node;

        public bool Masked;

        public bool Completed;

        public bool Redraw;

        public bool Corridor;
        public RoomSetup Setup;

        public EventVisit Event;
        public Battle Battle;

        public int Stay = -1;

        public readonly List<string> Notes = new List<string>();
        public EndWay Way;

        public RepTrip Rep;

        public Func<string, string> FactionName = f => f;

        private SiteTrip _site;

        internal SiteTrip Site { get { return _site ?? (_site = Preview && Setup != null ? Route.SiteTrip.Copy() : Route.SiteTrip); } }


        public bool AddPeople(RouteNode n, int count)
        {
            if (n == null || n.Layout == null || n.IsCorridor || !RoomKinds.Fights(n.Kind)) return false;
            n.TonightExtra += count;
            return true;
        }


        public ITripHost Host;

        public readonly List<TripTalk> Talks = new List<TripTalk>();


        public Action<string> LogTo;

        public Action<string, Action> TryIt;

        public Action<string> MarkTo;

        public TripCtx(Route route, RulesConfig cfg) { Route = route; Cfg = cfg ?? Placements.Default; }

        public void Log(string line) { if (LogTo != null) LogTo(line); }

        public bool Stop { get; set; }
        public long Key { get { return 0; } }

        public MomentRuns Running { get { return Route.MomentsRunning; } }
        public void Try(string id, Action act) { if (TryIt != null) TryIt(id, act); else act(); }
    }







    public static class TripMoments
    {

        public static readonly Moment<TripCtx> RouteBuilt = M("RouteBuilt", false,
            Step("upper.security_room", UpperRules.Site, c => UpperSecurity.Place(c.Route)));


        public static readonly Moment<TripCtx> Depart = M("Depart", true,
            Step("mods.job_book", null, SiteJobs.Read),
            Step("mods.depart", null, SiteSteps.Depart),
            Step("mods.events", null, SiteEvents.Depart),
            Step("mods.people", null, StandingPeople.Depart),
            Step("mods.jobs", null, SiteJobs.Depart));


        public static readonly Moment<TripCtx> Arrive = M("Arrive", true,
            Step("mods.arrive", null, SiteSteps.Arrive),
            Step("mods.event", null, SiteEvents.Arrive));


        public static readonly Moment<TripCtx> RoomSetup = M("RoomSetup", true,
            Step("cartel.gifts", CartelRules.Site, CartelRules.Gifts, "卡特尔还收几次"),
            Step("cartel.report", CartelRules.Site, CartelRules.Report, "卡特尔报信"),
            Step("upper.chase_in", UpperRules.Site, UpperRules.ChaseIn, "追兵"),
            Game("remains.place", RatRules.Site, "前辈遗骸"),
            Step("mods.room_setup", null, SiteSteps.RoomSetup));


        public static readonly Moment<TripCtx> RoomBuilt = M("RoomBuilt", true,
            Game("upper.chase_hooks", UpperRules.Site, "接追兵"),
            Game("upper.cabinet", UpperRules.Site, "安保柜"),
            Game("upper.security_toast", UpperRules.Site, "安保室提示条"),
            Game("upper.swipe_toast", UpperRules.Site, "刷卡房提示条"));


        public static readonly Moment<TripCtx> RoomEnd = M("RoomEnd", true,
            Step("upper.chase_out", UpperRules.Site, UpperRules.ChaseOut, "追兵结账"),
            Step("cartel.gifts_count", CartelRules.Site, CartelRules.CountGifts, "卡特尔收了几次"),
            Step("cartel.ledger", CartelRules.Site, CartelRules.LedgerCleared, "打通账房"));


        public static readonly Moment<TripCtx> RoomDone = M("RoomDone", true,
            Step("rat.rout", RatRules.Site, RatRules.KingDown, "鼠王逃散"),
            Step("mods.room_done", null, SiteSteps.RoomDone));


        public static readonly Moment<TripCtx> TripEnd = M("TripEnd", true,
            Step("cartel.gloat", CartelRules.Site, CartelRules.Gloat, "乐见卡特尔倒霉"),
            Game("remains.settle", null, "记前辈遗骸"),
            Step("mods.trip_end", null, SiteSteps.TripEnd));


        public static readonly Moment<TripCtx>[] All = { RouteBuilt, Depart, Arrive, RoomSetup, RoomBuilt, RoomEnd, RoomDone, TripEnd };

        private static bool _ran;

        private static MomentStep<TripCtx> Step(string id, string owner, Action<TripCtx> act, string name = null) { return new MomentStep<TripCtx>(id, act, owner, name: name); }


        private static MomentStep<TripCtx> Game(string id, string owner, string name) { return new MomentStep<TripCtx>(id, null, owner, name: name); }

        private static Moment<TripCtx> M(string id, bool guard, params MomentStep<TripCtx>[] steps)
        {
            return new Moment<TripCtx>(id, guard, steps)
            {
                Want = (c, s) => s.Owner == null || s.Owner == c.Route.SiteId,
                Before = (c, s) => { _ran = true; c.Rng = RngFor(c.Route, s.Id, c.Node); },

                After = (c, s) => { if (s.Name != null && c.MarkTo != null) c.MarkTo(s.Name); },
            };
        }


        public static Rng RngFor(Route r, string id, RouteNode n)
        {
            return new Rng(Placements.Mix(Placements.Mix(r.Seed, Fnv(id)), (ulong)((n != null ? n.Id : -1) + 1L)));
        }


        internal static ulong Fnv(string s)
        {
            ulong h = 14695981039346656037UL;
            foreach (char ch in s) { h ^= ch; h *= 1099511628211UL; }
            return h;
        }


        public static void Bind(string id, Action<TripCtx> act)
        {
            if (_ran) throw new InvalidOperationException("时机已经叫过了，不能再接：" + id);
            foreach (Moment<TripCtx> m in All)
            {
                MomentStep<TripCtx> s = m.Find(id);
                if (s == null) continue;
                s.Bind(act);
                return;
            }
            throw new InvalidOperationException("时机清单里没有这一条：" + id);
        }


        public static List<string> Unbound()
        {
            var list = new List<string>();
            foreach (Moment<TripCtx> m in All) foreach (MomentStep<TripCtx> s in m.Steps) if (s.Do == null) list.Add(s.Id);
            return list;
        }


        public static List<string> Names(Moment<TripCtx> m)
        {
            var list = new List<string>();
            foreach (MomentStep<TripCtx> s in m.Steps) if (s.Name != null) list.Add(s.Name);
            return list;
        }


        public static string Listing(string siteId = null)
        {
            var sb = new StringBuilder();
            foreach (Moment<TripCtx> m in All)
                for (int i = 0; i < m.Steps.Length; i++)
                {
                    MomentStep<TripCtx> s = m.Steps[i];
                    if (siteId != null && s.Owner != null && s.Owner != siteId) continue;
                    sb.Append("一趟 ").Append(m.Id).Append(' ').Append(i + 1).Append(' ').Append(s.Id).Append(" 归 ").Append(s.Owner ?? "每个地点")
                        .Append(" 名字 ").Append(s.Name ?? "-").Append(s.FromGame ? " 游戏侧" : " 规则层").Append('\n');
                }
            return sb.ToString();
        }
    }
}
