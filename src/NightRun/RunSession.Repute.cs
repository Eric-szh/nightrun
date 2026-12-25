#if !NR_RELEASE

using System.Collections.Generic;
using NightRun.Rules;

namespace NightRun
{
    internal static partial class RunSession
    {

        internal static bool DevSpotted { get { return TripSpotted; } }

        internal static int DevTheftRep { get { return _trip.TheftRep; } }

        internal static long DevHomeStolen { get { return _end.HomeStolen; } }

        internal static HomeKind DevSendKeepsake(GameItem it) { string where; return new EndHost().Send(HomeRoutes.Keepsake, it, null, out where); }

        internal static int DevRepAppliedFor(string faction)
        {
            int v;
            return _trip.RepApplied != null && faction != null && _trip.RepApplied.TryGetValue(faction, out v) ? v : 0;
        }

        internal static int DevRepWon(string faction) { int v; return _trip.RepTrip != null && _trip.RepTrip.Final.TryGetValue(faction, out v) ? v : 0; }

        internal static string DevOwner { get { return _location != null ? _location.Owner : null; } }





        internal static GameItem DevTakeStolen(string id, out string why)
        {
            why = "";
            if (!Active || _battle == null) { why = "不在房间里"; return null; }
            GameItem item = GameBridge.DevSpawnFound(id);
            if (item == null) { why = id + " 生成不了或地面放不下"; return null; }
            OnBoxTaken(item);
            return item;
        }
    }
}
#endif
