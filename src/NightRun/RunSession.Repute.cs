#if !NR_RELEASE

using System.Collections.Generic;
using NightRun.Rules;

namespace NightRun
{
    internal static partial class RunSession
    {

        internal static bool DevSpotted { get { return _spotted; } }

        internal static int DevTheftRep { get { return _theftRep; } }

        internal static int DevRepAppliedFor(string faction)
        {
            int v;
            return _repApplied != null && faction != null && _repApplied.TryGetValue(faction, out v) ? v : 0;
        }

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
