using System.Collections.Generic;
using NightRun.Rules;

namespace NightRun
{
    internal static partial class RunSession
    {

        internal const int CartelGroundJunk = 3;


        private static readonly HashSet<RouteNode> _junkLaid = new HashSet<RouteNode>();


        internal static readonly List<string> DevJunkLaid = new List<string>();






        private static void LayCartelJunk(RouteNode n)
        {
            if (_route == null || _route.SiteId != Sites.CartelId || n == null || n.Done || n.Kind == RoomKind.Rest || _junkLaid.Contains(n)) return;
            _junkLaid.Add(n);
            var ids = new List<string>();
            for (int i = 0; i < CartelGroundJunk; i++) ids.Add(Abilities.JunkIds[_rng.Next(Abilities.JunkIds.Length)]);
            int lost;
            List<GameItem> got = GameBridge.SpawnLootIds(ids, "nightrun.cartel_junk", out lost);
            DevJunkLaid.Clear(); foreach (string id in ids) DevJunkLaid.Add(id);
            ProbeLog.Line("[卡特尔] #" + n.Id + " 地上撒了小垃圾 " + got.Count + " 件（" + string.Join("、", ids.ToArray()) + "）" + (lost > 0 ? "，地面放不下 " + lost + " 件" : ""));
        }
    }
}
