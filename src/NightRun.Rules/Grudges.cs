using System.Collections.Generic;

namespace NightRun.Rules
{




    public static class Grudges
    {
        public static bool Haunts(string siteId) { SiteDef s = Sites.ById(siteId); return s != null && s.Grudge != SiteGrudge.None; }





        public static int Pick(Route r, string siteId)
        {
            if (r == null || !Haunts(siteId)) return -1;
            var doors = new HashSet<int>();
            foreach (RouteEdge e in r.Edges)
            {
                if (RouteNet.IsEntry(e.A)) doors.Add(e.B);
                if (RouteNet.IsEntry(e.B)) doors.Add(e.A);
            }
            int best = -1;
            ulong key = 0;
            foreach (bool nearToo in new[] { false, true })
            {
                foreach (RouteNode n in r.Nodes)
                {
                    if (n.Boss || n.Core || !Alarms.Eligible(n) || !nearToo && doors.Contains(n.Id)) continue;
                    ulong k = Placements.Mix(n.PlaceSeed ^ 0x4752554447UL, (ulong)(n.Id + 1));
                    if (best < 0 || k < key) { best = n.Id; key = k; }
                }
                if (best >= 0) break;
            }
            return best;
        }
    }
}
