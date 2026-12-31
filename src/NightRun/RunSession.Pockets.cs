using System.Collections.Generic;
using NightRun.Rules;

namespace NightRun
{

    internal static partial class RunSession
    {

        internal static List<PocketThing> ReadPockets()
        {
            var l = new List<PocketThing>();
            if (!Active || _carried == null) return l;
            var look = new ItemPlaces.Look();
            foreach (GameItem it in ItemPlaces.List(PlaceRules.AuthorItems))
                if (!AllyGear.IsAway(it)) l.Add(GameBridge.PocketOf(_carried, it, Cfg, look));
            return l;
        }




        private static void PayPockets()
        {
            for (PocketCut cut; (cut = _battle.Guns.Pockets.Next()) != null;)
            {
                PayPocket(cut);
                WatchRoomTools();
                _battle.Guns.Pockets.Eye.Look();
            }
            int hot, due = _battle.Guns.Purse.Settle(out hot);
            if (hot > 0) StoleCash(hot);
            if (due != 0) BattleView.LogLine(MoveMoney(due));
        }


        private static void PayPocket(PocketCut cut)
        {
            cut.Done = true;
            var item = (GameItem)cut.Of.Thing;
            string what = item.identifier + "（uniqueId " + cut.Of.No + "）" + (cut.Uses > 0 ? cut.Uses + " 次" : "×" + cut.Count);
            PocketThing was = GameBridge.PocketOf(_carried, item, Cfg, new ItemPlaces.Look()), left = was.Copy();
            left.Take(cut);
            bool gone = left.Count == 0, cell = GameBridge.IsCellItem(item);
            SettleNow(item);
            RecMark("作者的函数用掉物品");
            if (was.Count > left.Count) _carried.Book.LeaveUnits(item, was.Count - left.Count, gone, BookRules.AuthorUsed);
            else _carried.Book.LeaveRounds(item, cut.Uses, BookRules.AuthorUsed);
            if (gone)
            {
                int hand = _carried.HandHolding(item);
                if (hand >= 0 && !LetGo(hand, item)) ProbeLog.Line("!! [作者用物品] " + what + " 从手格里拿不出来，直接销毁");
                NoMore(item);
                item.Destroy();
            }
            else if (cut.Uses > 0) GameBridge.WriteUses(item, left, cut.Uses, Cfg);
            else { item.SetUnitCount(left.Count); GameBridge.RefreshUsesValue(item); }
            if (cell) _carried.Book.Cells(CellRules.AuthorUsed);
            RecFlush();
            ProbeLog.Line("[作者用物品] 扣掉 " + what + (gone ? "，没了" : "，剩 " + left.Count + " 件" + (left.Uses >= 0 ? "、" + left.Uses + " 次" : "")));
        }
    }
}
