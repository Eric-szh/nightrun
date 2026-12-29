using System;
using HarmonyLib;
using NightRun.Rules;

namespace NightRun
{





    [HarmonyPatch(typeof(SlotMarker), "StackItemUnchecked")]
    internal static class StackItemPatch
    {
        internal struct Move { public int Units; public bool Out, In, Body, Box, Own, InBox, BackBox, OwnBox, Goods; public long Worth; }

        private static void Prefix(GameItem item, GameItem targetItem, int amount, out Move __state)
        {
            __state = default(Move);
            if (item == null || targetItem == null || !RunSession.Active) return;
            ProbeLog.Try("并叠前先结清", () => { RunSession.SettleForStack(item); RunSession.SettleForStack(targetItem); });
            bool box = LootWindow.IsOpen, cap = CaptureWindow.IsOpen;

            bool from = box ? LootWindow.Within(item) : cap && CaptureWindow.Within(item);
            bool to = box ? LootWindow.Within(targetItem) : cap && CaptureWindow.Within(targetItem);
            if (from && to)
            {
                WindowPieces.Merging = item;
                if (!box)
                {

                    if (!CaptureWindow.Shown(targetItem) && RunSession.YoursInWindow(targetItem, false) && !RunSession.LeavesFree(item, false))
                        __state = new Move { Units = amount == -1 ? item.unitCount : amount, Out = true };
                    return;
                }
                int units = amount == -1 ? item.unitCount : amount;
                bool mineFrom = RunSession.LeavesFree(item, true), mineTo = RunSession.YoursInWindow(targetItem, true);

                if (mineTo && !mineFrom) __state = new Move { Units = units, InBox = true, Worth = (long)item.GetBaseValue() };

                else if (mineFrom) __state = new Move { Units = units, BackBox = !mineTo, OwnBox = mineTo };

                else __state = new Move { Units = units, Goods = true, Worth = GameBridge.InsideValue(item) * units };
                return;
            }

            __state = new Move { Units = amount == -1 ? item.unitCount : amount, Out = from, In = to, Body = !from && !to, Box = box, Own = from && RunSession.LeavesFree(item, box) };
        }

        private static void Postfix(GameItem item, GameItem targetItem, Move __state)
        {
            WindowPieces.Merging = null;
            if (__state.Out) ProbeLog.Try("窗口里的并到身上", () => RunSession.StackedOut(item, targetItem, __state.Units, __state.Box, __state.Own));
            else if (__state.In) ProbeLog.Try("身上的并进窗口", () => RunSession.StackedIn(item, targetItem, __state.Units, __state.Box));
            else if (__state.Body) ProbeLog.Try("身上两叠互并", () => RunSession.StackedBody(item, targetItem, __state.Units));
            else if (__state.InBox) ProbeLog.Try("箱子里的货并进自己那叠", () => RunSession.StackedInBox(item, targetItem, __state.Units, __state.Worth));
            else if (__state.BackBox || __state.OwnBox) ProbeLog.Try("箱子里自己那叠并出去", () => RunSession.StackedInsideBox(item, targetItem, __state.Units, __state.BackBox));
            else if (__state.Goods) ProbeLog.Try("箱货并箱货", () => RunSession.StackedGoods(item, targetItem, __state.Units, __state.Worth));
        }

        private static Exception Cleanup(Exception ex)
        {
            if (ex != null) ProbeLog.Line("!! 并叠补丁装不上（SlotMarker.StackItemUnchecked），从箱子直接叠到身上的不算搜到: " + ex.Message);
            return null;
        }
    }

    internal static partial class RunSession
    {

        private static bool TheftHere { get { return _battle != null && _battle.Private && _location != null && _location.Owner != null && !(LockedNow != null && LockedNow.Free); } }




        internal static bool YoursInWindow(GameItem x, bool box)
        {
            if (box ? LootWindow.Foreign(x) : _captureOwn.Contains(x)) return true;
            return !(box ? LootWindow.Shown(x) : CaptureWindow.Shown(x)) && _loot.HeldInside(x);
        }


        internal static bool LeavesFree(GameItem x, bool box) { return YoursInWindow(x, box) || (_loot.NotMine(x) && !(box ? LootWindow.Shown(x) : CaptureWindow.Shown(x))); }


        internal static void StackedOut(GameItem from, GameItem to, int units, bool box, bool own)
        {
            if (_carried == null || _state == null || units <= 0) return;
            RecMark("拾取");
            if (_carried.Book.Has(to)) _carried.Book.EnterUnits(to, units, BookRules.StackOut);
            RecFlush();

            if (own || _captureOwn.Contains(from))
            {

                if (_loot.NotMine(from) && !_loot.Has(from)) units -= _loot.DepositOut(from, units, to);
                _loot.Moved(from, to, units);
                return;
            }
            if (box) units -= _loot.DepositOut(from, units, to);
            if (units <= 0) return;

            if (_loot.Pour(from, units, to, box ? _lootBox : 0) <= 0) return;
            if (!box) return;
            ProbeLog.Line("[箱子] " + from.identifier + " 直接叠了 " + units + " 份到身上那叠，箱子里剩 " + from.unitCount);
            if (BattleView.IsOpen) BattleView.LogLine(Loc.T("nightrun.log.box_take", from.name));
            TellTook(from);
            if (!TheftHere) return;
            _loot.Stole(from, (long)from.GetBaseValue(), 0);
            ProbeLog.Line("[盗窃] 这一趟拿走的货累计价值 " + _loot.Stolen);
        }


        internal static void StackedIn(GameItem from, GameItem to, int units, bool box)
        {
            if (_carried == null || units <= 0) return;
            bool gone = Spent(from);
            RecMark("放回");
            _carried.Book.LeaveUnits(from, units, gone, BookRules.StackIn);
            RecFlush();

            if (YoursInWindow(to, box))
            {

                if (_loot.Pending(from)) { _loot.PourInBox(from, units, to, box ? _lootBox : 0, (long)from.GetBaseValue(), box && TheftHere); if (box) TellTook(from); return; }
                _loot.Moved(from, to, units);
                if (gone) _loot.Forget(from);
                return;
            }

            long was = _loot.Stolen;
            if (box)
            {

                _loot.FittedBack(from, to, units, _lootBox);
                _loot.BackFromMine(from, units, to, _lootBox, gone);
                if (_loot.Stolen != was) ProbeLog.Line("[盗窃] 并回 " + units + " 份：累计价值 " + was + " → " + _loot.Stolen + "，热度件数 " + _loot.Hot);
                return;
            }
            int mixed, poured, refunded;
            _loot.StackBack(from, units, 0, gone, out mixed, out poured, out refunded);
        }


        internal static void StackedGoods(GameItem from, GameItem to, int units, long worth)
        {
            if (_carried == null || units <= 0) return;
            _loot.GoodsMerged(from, to, units, worth);
        }


        internal static void StackedBody(GameItem from, GameItem to, int units)
        {
            if (_carried == null || units <= 0) return;


            if (_loot.Pending(from)) { StackedOut(from, to, units, LootWindow.IsOpen, false); return; }

            bool fromAside = Aside(from), toAside = Aside(to);
            if (fromAside && !toAside && _carried.Book.Has(to)) _carried.Book.EnterUnits(to, units, BookRules.StackOut);
            if (toAside && !fromAside) _carried.Book.LeaveUnits(from, units, Spent(from), BookRules.StackIn);
            _loot.Moved(from, to, units);
            if (Spent(from)) _loot.Forget(from);
        }


        internal static void StackedInBox(GameItem from, GameItem to, int units, long worth)
        {
            if (_carried == null || units <= 0) return;
            _loot.PourInBox(from, units, to, _lootBox, worth, TheftHere);
            TellTook(from);
            ProbeLog.Line("[箱子] " + from.identifier + " 在箱子里并了 " + units + " 份进你自己放进来的 " + to.identifier + "，算拿走；盗窃累计价值 " + _loot.Stolen);
        }





        internal static void StackedInsideBox(GameItem from, GameItem to, int units, bool back)
        {
            if (_carried == null || units <= 0) return;
            bool gone = Spent(from);
            if (!back)
            {
                _loot.Moved(from, to, units);
                if (gone) _loot.Forget(from);
                return;
            }
            long was = _loot.Stolen;
            _loot.FittedBack(from, to, units, _lootBox);
            _loot.BackFromMine(from, units, to, _lootBox, gone);
            if (_loot.Stolen != was) ProbeLog.Line("[盗窃] 箱子里你那叠并回 " + units + " 份：累计价值 " + was + " → " + _loot.Stolen + "，热度件数 " + _loot.Hot);
        }


        private static bool Spent(GameItem x) { return x == null || x.unitCount <= 0 || DeadItems.IsDead(x); }
    }
}
