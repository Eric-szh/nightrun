using NightRun.Rules;

namespace NightRun
{




    internal static partial class RunSession
    {

        internal static string Shatter(int hand)
        {
            if (_battle == null || _carried == null) return null;
            GameItem item = GearWindow.ItemIn(hand);
            if (item == null) { ProbeLog.Line("!! [易碎] " + (hand == 0 ? "左手" : "右手") + "那件碎了，装备窗口那一格是空的"); return null; }
            string name = item.name, id = item.identifier;
            if (!LetGo(hand, item)) ProbeLog.Line("!! [易碎] " + id + " 从格子里拿不出来，直接销毁");
            RecMark("武器碎了");
            BookOut(item, BookRules.TrashIn);
            RecFlush();
            NoMore(item);
            item.Destroy();
            ProbeLog.Line("[易碎] " + (hand == 0 ? "左手" : "右手") + "的 " + id + "（" + name + "）碎了");
            return name;
        }




        private static bool LetGo(int hand, GameItem item)
        {
            if (hand == 0) _carried.Left = -1; else _carried.Right = -1;
            _carried.ApplyHands(_state);
            return GearWindow.TakeFromHand(hand, item);
        }


        private static void NoMore(GameItem item)
        {
            _loot.Forget(item);
            _trip.Pulled.Remove(item);
            if (_carried != null) _carried.Forget(item);
        }
    }
}
