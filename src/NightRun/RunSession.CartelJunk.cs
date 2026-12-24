using System.Collections.Generic;
using NightRun.Rules;

namespace NightRun
{
    internal static partial class RunSession
    {

        internal static int GroundJunkAt(string siteId)
        {
            SiteDef site = Sites.ById(siteId);
            return site != null ? site.GroundJunk.Value : 0;
        }


        private static readonly HashSet<RouteNode> _junkLaid = new HashSet<RouteNode>();


        internal static readonly List<string> DevJunkLaid = new List<string>();






        private static void LayCartelJunk(RouteNode n)
        {
            int junk = _route != null ? GroundJunkAt(_route.SiteId) : 0;
            if (junk <= 0 || n == null || n.Done || !RoomKinds.Fights(n.Kind) || _junkLaid.Contains(n)) return;
            _junkLaid.Add(n);
            var ids = new List<string>();
            string[] kinds = LootGone.Keep(Abilities.JunkIds);
            for (int i = 0; i < junk && kinds.Length > 0; i++) ids.Add(kinds[_rng.Next(kinds.Length)]);
            int lost;
            List<GameItem> got = GameBridge.SpawnLootIds(ids, "nightrun.cartel_junk", out lost);
            DevJunkLaid.Clear(); foreach (string id in ids) DevJunkLaid.Add(id);
            ProbeLog.Line("[卡特尔] #" + n.Id + " 地上撒了小垃圾 " + got.Count + " 件（" + string.Join("、", ids.ToArray()) + "）" + (lost > 0 ? "，地面放不下 " + lost + " 件" : ""));
        }
    }
}
