using System;
using System.Collections.Generic;

namespace NightRun.Rules
{
    using Row = Dictionary<string, object>;





    internal abstract class TripCalls : AuthorCalls
    {
        protected TripCalls(Battle b, int most) : base(b, most) { }


        protected abstract SiteTrip Sheet { get; }
        internal abstract Deals Deals { get; }

        protected abstract Row JobCtx { get; }

        protected virtual void NumberSet() { }
        protected virtual void LineSet() { }

        internal Row TripSet(Row a) { Sheet.Write(a, Say); NumberSet(); return new Row(); }
        internal Row RouteNote(Row a) { Sheet.WriteNote(a, Say); LineSet(); return new Row(); }
        internal Row JobInfo(Row a) { return SiteJobs.Info(Sheet, a, Say); }
        internal Row JobStep(Row a) { Row r = SiteJobs.Step(Sheet, a, JobCtx, Say); LineSet(); return r; }
        internal Row JobKeep(Row a) { return SiteJobs.Keep(Sheet, a, Say); }
        internal Row JobDrop(Row a) { Row r = SiteJobs.Fail(Sheet, a, Say); LineSet(); return r; }
        internal Row TheftSeen(Row a) { Sheet.TheftSeen = true; return One("ok", true); }
        internal Row RepLater(Row a)
        {
            SiteTrip.RepAsk? q = SiteTrip.ReadRep(a, Say);
            if (q != null) Sheet.RepLater.Add(q.Value);
            return One("ok", q != null);
        }
    }
}
