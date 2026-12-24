using System.Collections.Generic;
using NightRun.Rules;

namespace NightRun
{







    internal static partial class RunSession
    {

        internal static readonly List<string> DevCratesSpawned = new List<string>();

        private static void AddDroppedCrates(Battle b, List<GameItem> items)
        {
            DevCratesSpawned.Clear();
            if (b == null) return;
            foreach (DroppedCrate c in b.DroppedCrates)
            {
                GameItem it = GameBridge.SpawnPlain(c.Id);
                if (it == null) { ProbeLog.Line("!! [缴获] 封箱 " + c.Id + "（#" + c.UnitId + " 扛的）生成不了"); continue; }
                items.Add(it);
                Made(it);
                DevCratesSpawned.Add(c.Id);
                ProbeLog.Line("[缴获] 封箱 " + c.Id + "（生成出来 identifier " + it.identifier + "，#" + c.UnitId + " 扛的，留在 " + c.Cell + "）放进缴获窗口");
            }
        }
    }
}
