using System;
using System.Collections.Generic;
using NightRun.Rules;

namespace NightRun
{





    internal static partial class RunSession
    {
        internal const string RemainsKey = "nightrun.remains_taken";


        internal static int RemainsArt { get { RemainsTrip t = RemainsTrip.Of(_route); return t != null ? t.Art : 1; } }

#if !NR_RELEASE

        public static bool DevRemains;


        internal static void DevRemainsArt(int art) { RemainsTrip.Of(_route).Art = art; }
#endif


        private static bool RemainsLive()
        {
#if !NR_RELEASE
            if (DevRemains) return true;
#endif
            return !(_devRoute || DevInspect.Running || DevAutoTest.Active);
        }






        private static void SetupRemains(TripCtx c)
        {
            RouteNode n = c.Node;
            RoomSetup setup = c.Setup;
            RemainsTrip t = RemainsTrip.Of(c.Route);
            if (c.Preview || n == null || n.Layout == null || n.IsCorridor) return;
            if (t.FirstRoom < 0) t.FirstRoom = n.Id;
            if (n.Id != t.FirstRoom || !RemainsLive()) return;
            int boxes = BoxLoot.Marks(n.Layout).Count;
            bool added = t.Placed;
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
                t.Art = UnityEngine.Random.Range(1, 4);
                t.Placed = true;
            }
            setup.HasRemains = true;
            setup.RemainsAt = cell;
            ProbeLog.Line("[遗骸] #" + n.Id + " 有一具前辈遗骸，在 " + cell + (added ? "（这一趟摆过，剩 " + n.Boxes[boxes].Count + " 件）" : ""));
        }


        private static void SettleRemains(TripCtx c)
        {
            RemainsTrip t = RemainsTrip.Of(c.Route);
            bool opened = t != null && t.Opened;
            RemainsMark mark = RemainsTrip.After(c.Way, opened);
            bool again = mark == RemainsMark.Again;
            RemainsWould(again ? "有一具" : mark == RemainsMark.Gone ? "没有了" : "不改", again ? "倒下" : c.Way == EndWay.Abandon ? "放弃" : opened ? "开过" : "没开过");
            if (mark == RemainsMark.Leave || !RemainsLive()) return;
            ModHelper.SetModDataInt(NightRunMod.Id, RemainsKey, again ? 0 : 1);
            c.Log("[遗骸] " + (again ? "倒下了：下次去鼠患有一具" : "开过遗骸、撤离回店：没有了，直到下次倒下"));
        }
    }
}
