using System;
using System.Collections.Generic;
using NightRun.Rules;

namespace NightRun
{





    internal static partial class RunSession
    {
        internal const string RemainsKey = "nightrun.remains_taken";

        private static int _firstRoom = -1;
        private static bool _remainsOpened;
        internal static int RemainsArt = 1;

#if !NR_RELEASE

        public static bool DevRemains;
#endif


        private static bool RemainsLive()
        {
#if !NR_RELEASE
            if (DevRemains) return true;
#endif
            return !(_devRoute || DevInspect.Running || DevAutoTest.Active);
        }


        private static void ResetRemainsTrip()
        {
            _firstRoom = -1;
            _remainsOpened = false;
        }


        private static void SetupRemains(RouteNode n, RoomSetup setup)
        {
            setup.HasRemains = false;
            if (_route == null || n == null || n.Layout == null || n.Layout.Corridor) return;
            if (_firstRoom < 0) _firstRoom = n.Id;
            if (n.Id != _firstRoom || _route.SiteId != Sites.RatId || !RemainsLive()) return;
            int boxes = BoxLoot.Marks(n.Layout).Count;
            bool added = n.Boxes != null && n.Boxes.Count > boxes;
            if (!added)
            {
                int taken = 0;
                ProbeLog.Try("读前辈遗骸记录", () => taken = ModHelper.GetModDataInt(NightRunMod.Id, RemainsKey, 0));
                if (taken > 0) { ProbeLog.Line("[遗骸] 开过的那一具已经带回过店里，之后还没倒下过：这一趟没有"); return; }
            }
            Pos cell;
            if (!PredecessorRemains.PickCell(n.Layout, Cfg, setup.Alarm != null ? (Pos?)setup.Alarm.Cell : null, out cell))
            {
                ProbeLog.Line("!! [遗骸] #" + n.Id + " 这张布局挑不出放遗骸的格子");
                return;
            }
            if (!added)
            {
                if (n.Boxes == null) n.Boxes = new List<List<BoxItem>>();
                while (n.Boxes.Count < boxes) n.Boxes.Add(new List<BoxItem>());
                n.Boxes.Add(PredecessorRemains.Contents(Cfg));
                RemainsArt = UnityEngine.Random.Range(1, 4);
            }
            setup.HasRemains = true;
            setup.RemainsAt = cell;
            ProbeLog.Line("[遗骸] #" + n.Id + " 有一具前辈遗骸，在 " + cell + (added ? "（这一趟摆过，剩 " + n.Boxes[boxes].Count + " 件）" : ""));
        }


        private static void SettleRemains(bool down)
        {
            bool opened = _remainsOpened;
            ResetRemainsTrip();
            if (!RemainsLive()) return;
            if (!down && (_abandonedRun || !opened)) return;
            int taken = down ? 0 : 1;
            ProbeLog.Try("记前辈遗骸", () =>
            {
                ModHelper.SetModDataInt(NightRunMod.Id, RemainsKey, taken);
                ProbeLog.Line("[遗骸] " + (down ? "倒下了：下次去鼠患有一具" : "开过遗骸、撤离回店：没有了，直到下次倒下"));
            });
        }
    }
}
