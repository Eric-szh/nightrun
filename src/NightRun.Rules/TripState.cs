using System;
using System.Collections.Generic;

namespace NightRun.Rules
{





    public abstract class TripState
    {

        public abstract string Id { get; }

        public abstract void Visit(RecVisitor v);
    }


    public static class TripStates
    {
        public sealed class Def
        {
            public readonly string Id, Owner;
            public readonly Type Type;
            public readonly Func<TripState> Make;
            public Def(string id, string owner, Type type, Func<TripState> make) { Id = id; Owner = owner; Type = type; Make = make; }
        }

        public static readonly Def[] All =
        {
            new Def("rat.remains", RatRules.Site, typeof(RemainsTrip), () => new RemainsTrip()),
            new Def("cartel.trip", CartelRules.Site, typeof(CartelTrip), () => new CartelTrip()),
            new Def("upper.gates", UpperRules.Site, typeof(GateTrip), () => new GateTrip()),
        };


        internal static Def Of(Type t)
        {
            foreach (Def d in All) if (d.Type == t) return d;
            throw new InvalidOperationException("一趟状态没登记：" + t.Name);
        }
    }


    public sealed class TripStateBag
    {
        private readonly Dictionary<string, TripState> _all = new Dictionary<string, TripState>();





        public T Get<T>(string siteId) where T : TripState
        {
            TripStates.Def d = TripStates.Of(typeof(T));
            if (d.Owner != siteId) return null;
            TripState s;
            if (!_all.TryGetValue(d.Id, out s)) _all[d.Id] = s = d.Make();
            return (T)s;
        }

        private SiteTrip _site;

        internal SiteTrip Site(string siteId) { return _site ?? (_site = new SiteTrip(siteId)); }

        internal SiteTrip SiteIfAny { get { return _site; } }

        internal TripStateBag Scratch() { return new TripStateBag { _site = _site != null ? _site.Copy() : null }; }


        public void Forget<T>() where T : TripState { _all.Remove(TripStates.Of(typeof(T)).Id); }
    }
}
