using System;
using System.Collections.Generic;

namespace NightRun.Rules
{

    internal sealed class SiteEvent
    {
        internal string Id, Source;
        internal string[] Sites = new string[0];
        internal int Weight = 1;
        internal Func<Dictionary<string, object>, bool> When, Still;

        internal DialogDef Talk;


        internal bool At(string site) { return Sites.Length == 0 || Array.IndexOf(Sites, site) >= 0; }
    }


    internal static class SiteEvents
    {
        private static volatile SiteEvent[] _live = new SiteEvent[0];

        internal static void Replace(IEnumerable<SiteEvent> live) { _live = new List<SiteEvent>(live).ToArray(); }


        internal static void Depart(TripCtx c)
        {
            List<RouteNode> stops = c.Route.Nodes.FindAll(n => n.Events && !n.Absent);
            if (stops.Count == 0 || SiteSteps.InTrial) return;
            var able = new List<SiteEvent>();
            foreach (SiteEvent e in _live) if (e.At(c.Route.SiteId) && SiteSteps.Yes(Step(e, "when", SiteStep.Depart, c, null), e.When, c)) able.Add(e);
            Rng rng = TripMoments.RngFor(c.Route, "mods.events", null);
            List<string> left = c.Site.EventsLeft;
            while (able.Count > 0) left.Add(Weighted.Take(able, e => e.Weight, rng).Id);
            foreach (RouteNode n in stops)
                if (left.Count > 0) { c.Site.EventAt[n.Id] = left[0]; left.RemoveAt(0); }
                else RouteNet.TryAbsent(c.Route, n);
            c.Log("[路上的事] " + string.Join("，", stops.ConvertAll(n => "#" + n.Id + " " + (n.Absent ? "没有" : c.Site.EventOf(n.Id) ?? "空着"))) + "；排在后面 " + left.Count + " 件");
        }


        internal static void Arrive(TripCtx c)
        {
            RouteNode n = c.Node;
            if (!n.Events || n.Done || SiteSteps.InTrial) return;
            List<string> left = c.Site.EventsLeft;
            for (string id = c.Site.EventOf(n.Id); id != null; )
            {
                SiteEvent e = Array.Find(_live, x => x.Id == id);
                if (e != null && SiteSteps.Yes(Step(e, "still", SiteStep.Arrive, c, null), e.Still, c)) { c.Event = new EventVisit(e, c); return; }
                c.Log("[路上的事] #" + n.Id + " 的 " + id + " 不成立了，换下一件");
                id = left.Count > 0 ? left[0] : null;
                if (id == null) c.Site.EventAt.Remove(n.Id); else { c.Site.EventAt[n.Id] = id; left.RemoveAt(0); }
            }
            n.Done = c.Redraw = true;
            c.Notes.Add("nightrun.run.event_none");
        }

        internal static SiteStep Step(SiteEvent e, string what, string moment, TripCtx c, Action<Dictionary<string, object>> act)
        {
            return new SiteStep(e.Source, e.Id + "." + what, c.Route.SiteId, moment, act);
        }
    }




    public sealed class EventVisit
    {
        public string Id { get { return _e.Id; } }

        public readonly DialogDef Talk;

        private readonly SiteEvent _e;
        private readonly TripCtx _c;

        internal EventVisit(SiteEvent e, TripCtx c)
        {
            _e = e; _c = c;
            Talk = e.Talk.Asked((i, can) =>
            {
                string why = null;
                bool asked = SiteSteps.Call(SiteEvents.Step(e, "can" + i, SiteStep.Arrive, c, x => why = can(x)), c, true);
                return new DialogDef.AskedCan { Broken = !asked, Why = why };
            });
        }


        public bool Pick(int i)
        {
            DialogChoice x = Talk.Choices[i];
            if (_c.Node.Done || !x.Can || x.Ends) return false;
            _c.Node.Done = _c.Redraw = true;
            if (x.Act != null) SiteSteps.Call(SiteEvents.Step(_e, "act" + i, SiteStep.Arrive, _c, x.Act), _c, false);
            return true;
        }
    }
}
