using System;
using NightRun.Rules;

namespace NightRun
{
    internal static partial class RunSession
    {







        private static string _useWhy = "";


        internal static void BeginUse() { _useWhy = ""; }


        internal static string UseWhy() { return string.IsNullOrEmpty(_useWhy) ? "没有写明理由（OnItemUsed 返回假，可能是弹确认框、选落点或规则拒绝，看前后几行）" : _useWhy; }

        private static void WhyNot(string why) { _useWhy = why; }


        internal static string UsePath(ItemKind kind)
        {
            bool fighting = _battle != null && !_battle.IsOver;
            if (fighting && BattleView.CartelGiftTarget() != null) return "给予（卡特尔士兵）";
            if (fighting && BattleView.GiftPending()) return "给予";
            return "夜行使用（" + (fighting ? "房间内" : _route == null ? "目标板" : "路线图") + "）";
        }


        internal static string StackReport(ItemKind kind, GameItem item)
        {
            if (item == null || _state == null) return "登记情况读不到";
            bool fighting = _battle != null && !_battle.IsOver;
            int have = fighting ? _battle.Player.Items[(int)kind] : _state.Items[(int)kind];
            return "登记 " + have + " 份，这一叠 " + Math.Max(1, item.unitCount) + " 份" + (GameBridge.IsRegistered(_carried, item) ? "" : "（这一件没在登记表里）");
        }

        internal static void CountStack(ItemKind kind, GameItem item) { if (_carried != null) _carried.Book.Recount(item, kind); }
    }
}
