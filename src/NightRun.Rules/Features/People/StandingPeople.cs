using System;
using System.Collections.Generic;

namespace NightRun.Rules
{

    public struct PeopleAsk { public string Group; public int N; }


    public sealed class PeopleSpots { public string Group; public Pos[] At; }


    internal static class StandingPeople
    {
        internal const int Most = 10;
        private static volatile SitePerson[] _live = new SitePerson[0];

        internal static void Replace(IEnumerable<SitePerson> live)
        {
            _live = new List<SitePerson>(live).ToArray();
            ModRegistry.People(Array.ConvertAll(_live, p => p.Talk));
        }

        internal static SitePerson Of(string id) { return Array.Find(_live, p => p.Id == id); }


        internal static void Depart(TripCtx c)
        {
            List<RouteNode> rooms = c.Route.Nodes.FindAll(n => n.People != null);
            if (rooms.Count == 0 || SiteSteps.InTrial) return;
            var able = new List<SitePerson>();
            foreach (SitePerson p in _live)
                if (p.At(c.Route.SiteId) && SiteSteps.Yes(new SiteStep(p.Source, p.Id + ".when", c.Route.SiteId, SiteStep.Depart, null), p.When, c)) able.Add(p);
            Rng rng = TripMoments.RngFor(c.Route, "mods.people", null);
            foreach (RouteNode n in rooms)
            {
                var here = new List<PlacedSitePerson>();
                foreach (PeopleAsk ask in n.People)
                {
                    PeopleSpots spots = Array.Find((n.HandLayout ?? n.Layout).PeopleAt, s => s.Group == ask.Group);
                    List<SitePerson> all = able.FindAll(p => p.Group == ask.Group), come = all.FindAll(p => p.Always);
                    all.RemoveAll(p => p.Always);
                    for (int i = 0; i < ask.N && all.Count > 0; i++) come.Add(Weighted.Take(all, p => p.Weight, rng));
                    if (come.Count > spots.At.Length) c.Log("[站上的人] #" + n.Id + " 的 " + ask.Group + " 只标了 " + spots.At.Length + " 格，来的 " + come.Count + " 个站不下");
                    for (int i = 0; i < come.Count && i < spots.At.Length; i++)
                    {
                        able.Remove(come[i]);
                        here.Add(new PlacedSitePerson { Id = come[i].Id, At = spots.At[i] });
                    }
                }
                if (here.Count > 0) c.Site.PeopleAt[n.Id] = here;
                c.Log("[站上的人] #" + n.Id + " " + (here.Count == 0 ? "没有人" : string.Join("，", here.ConvertAll(p => p.Id))));
            }
        }


        internal static void Place(Route r, RouteNode n, RoomSetup s)
        {
            List<PlacedSitePerson> here;
            if (n == null || r.States.SiteIfAny == null || !r.States.SiteIfAny.PeopleAt.TryGetValue(n.Id, out here)) return;
            s.Map = Written(s.Map, here.ConvertAll(p => p.At), i => Of(here[i].Id).Foe.Ch);
        }


        internal static string[] Walled(RoomLayout l)
        {
            if (l.PeopleAt == null) return l.Map;
            var all = new List<Pos>();
            foreach (PeopleSpots s in l.PeopleAt) all.AddRange(s.At);
            return Written(l.Map, all, i => 'h');
        }

        private static string[] Written(string[] map, List<Pos> at, Func<int, char> what)
        {
            char[][] rows = Array.ConvertAll(map, x => x.ToCharArray());
            for (int i = 0; i < at.Count; i++) rows[at[i].Y][at[i].X] = what(i);
            return Array.ConvertAll(rows, x => new string(x));
        }
    }


    internal struct PlacedSitePerson { internal string Id; internal Pos At; }


    internal static class Weighted
    {
        internal static T Take<T>(List<T> l, Func<T, int> weight, Rng rng)
        {
            int all = 0, at = 0;
            foreach (T x in l) all += weight(x);
            for (int roll = rng.Next(all); (roll -= weight(l[at])) >= 0; at++) { }
            T got = l[at];
            l.RemoveAt(at);
            return got;
        }
    }
}
