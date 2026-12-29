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
        internal void Set(string name, int v) { _trips.Site(_site).Set(name, v); }

        internal TripNumbers Scratch() { return new TripNumbers(_trips.Scratch(), _site, Facts); }
    }

    internal abstract partial class AuthorCalls
    {

        internal Dictionary<string, object> TripGetAct(Dictionary<string, object> a) { return One("value", TripNumber(SiteTrip.NameIn(a, "trip_get", Say))); }
        protected virtual int TripNumber(string name) { return B.Running.Trip != null ? B.Running.Trip.Get(name) : 0; }
    }

    internal abstract partial class UnitCalls
    {
        private Dictionary<string, object> _ctx;
        private Deals _deals;
        protected override SiteTrip Sheet { get { return Trip.Sheet; } }
        internal override Deals Deals { get { return _deals ?? (_deals = new BattleDeals(this)); } }
        protected override Dictionary<string, object> JobCtx { get { return _ctx; } }
        protected override void NumberSet() { RoomRulesState.Reread(B); }


        protected void FillTrip(Dictionary<string, object> ctx, bool goods)
        {
            _ctx = ctx;
            foreach (TripPort p in TripPorts.Ports)
                if (p.InFight != null && (goods || !p.Goods)) ctx[p.Name] = p.Asks || p.Shows ? Act(p.InFight(this)) : Does(p.InFight(this));
            ctx["steal"] = Does(a =>
            {
                bool seen = B.TheftWitnesses().Count > 0;
                ((IActionHost)B).CaughtStealing(B.Player);
                Dictionary<string, object> r = Ok(true);
                r["seen"] = seen;
                return r;
            });
            if (goods) ctx["use_item"] = Does(Deals.Take);
        }


        private TripNumbers Trip { get { return B.Running.Trip ?? (B.Running.Trip = new TripNumbers(new TripStateBag(), null, null)); } }
    }
}
