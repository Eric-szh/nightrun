using System;
using System.Collections.Generic;

namespace NightRun.Rules
{





    public sealed class TripNumbers
    {
        private readonly TripStateBag _trips;
        private readonly string _site;


        internal readonly TripFacts Facts;

        internal TripNumbers(TripStateBag trips, string site, TripFacts facts) { _trips = trips; _site = site; Facts = facts; }

        internal SiteTrip Sheet { get { return _trips.Site(_site); } }
        internal int Get(string name) { SiteTrip t = _trips.SiteIfAny; return t != null ? t.Get(name) : 0; }
        internal void Set(Dictionary<string, object> a, Action<string> say) { _trips.Site(_site).Write(a, say); }
        internal void Set(string name, int v) { _trips.Site(_site).Set(name, v); }
        internal void Note(Dictionary<string, object> a, Action<string> say) { _trips.Site(_site).WriteNote(a, say); }

        internal TripNumbers Scratch() { return new TripNumbers(_trips.Scratch(), _site, Facts); }
    }

    internal abstract partial class AuthorCalls
    {

        protected Dictionary<string, object> TripGetAct(Dictionary<string, object> a)
        {
            string name = SiteTrip.NameIn(a, "trip_get", Say);
            return One("value", B.Running.Trip != null ? B.Running.Trip.Get(name) : 0);
        }
    }

    internal abstract partial class UnitCalls
    {

        protected void FillTrip(Dictionary<string, object> ctx)
        {
            ctx["trip_get"] = Act(TripGetAct);
            ctx["trip_set"] = Does(a => { Trip.Set(a, Say); RoomRulesState.Reread(B); return new Dictionary<string, object>(); });
            ctx["route_note"] = Act(a => { Trip.Note(a, Say); return new Dictionary<string, object>(); });
            ctx["job_info"] = Act(a => SiteJobs.Info(Trip.Sheet, a, Say));
            ctx["job_step"] = Does(a => SiteJobs.Step(Trip.Sheet, a, ctx, Say));
            ctx["job_keep"] = Does(a => SiteJobs.Keep(Trip.Sheet, a, Say));
            ctx["job_drop"] = Does(a => SiteJobs.Fail(Trip.Sheet, a, Say));
            ctx["theft_seen"] = Does(a => { Trip.Sheet.TheftSeen = true; return Ok(true); });
            ctx["steal"] = Does(a =>
            {
                bool seen = B.TheftWitnesses().Count > 0;
                ((IActionHost)B).CaughtStealing(B.Player);
                Dictionary<string, object> r = Ok(true);
                r["seen"] = seen;
                return r;
            });
            ctx["add_rep"] = Does(a => { SiteTrip.RepAsk? q = SiteTrip.ReadRep(a, Say); if (q != null) Trip.Sheet.RepLater.Add(q.Value); return Ok(q != null); });
        }


        private TripNumbers Trip { get { return B.Running.Trip ?? (B.Running.Trip = new TripNumbers(new TripStateBag(), null, null)); } }
    }
}
