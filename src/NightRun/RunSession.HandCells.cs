using System;
using System.Collections.Generic;
using NightRun.Rules;

namespace NightRun
{

    internal static partial class RunSession
    {






        internal static bool ResyncHandCells()
        {
            if (!Fighting || _carried == null || _state == null || GameBridge.SwappingCell || _resyncing) return false;

            _resyncing = true;
            try { return ResyncHandCellsCore(); }
            finally { _resyncing = false; }
        }

        private static bool _resyncing;

        private static bool ResyncHandCellsCore()
        {
            bool changed = false;
            for (int h = 0; h < 2; h++)
            {
                HeldItem bh = _battle.Hero.Hands[h];
                int idx = h == 0 ? _carried.Left : _carried.Right;
                if (bh == null || bh.Weapon == null || !bh.Weapon.EatsCells || idx < 0 || idx >= _carried.Options.Count) continue;
                HandOption o = _carried.Options[idx];
                GameItem now = o.Item != null ? GameBridge.CellIn(o.Item) : null;
                if (o.Item == null || now == o.CellItem) continue;


                bool inserted = now != null;
                if (inserted && !BattleView.CanPayCellIn(h))
                {
                    string how = GameBridge.UndoCellIn(o, now);
                    ProbeLog.Line("[电池] 战斗中 " + o.Name + " 插进 " + now.identifier + " 付不起换弹的行动点，退回：" + how);
                    changed = true;
                    continue;
                }
                o.Held = bh;
                RecMark("电池");
                int shots = GameBridge.RereadCellsInBattle(_carried, o, CellRules.SlotChanged);
                if (shots < 0) continue;
                _carried.Book.CopyToRoom(false);
                PlayScreen.Outside(OutsidePart.Hands);
                if (inserted) BattleView.PayCellIn(h);
                ProbeLog.Line("[电池] 战斗中 " + o.Name + " 槽里的电池变了" + (inserted ? "（插进一块，扣换弹的行动点）" : "（拔出，不花行动点）") + "：现在弹匣 " + o.Held.Loaded + "/" + o.Held.Cap);
                changed = true;
            }
            if (changed) BattleView.RebuildSoon();
            if (changed) ProbeLog.Flush();
            return changed;
        }





        internal static bool ResyncRouteCells()
        {
            if (_battle != null || _carried == null || _state == null) return false;
            if (!_carried.Options.Exists(o => o.Item != null && o.Held != null && o.Held.Weapon != null && o.Held.Weapon.EatsCells && GameBridge.CellIn(o.Item) != o.CellItem)) return false;
            GameBridge.RereadCells(_carried, CellRules.RouteSlot);
            ShowRoute();
            return true;
        }






        internal static bool MayInsertCell(GameInventory slot, GameItem item)
        {
            if (!Fighting || _carried == null || slot == null || GameBridge.SwappingCell || GearWindow.DevForce || !GameBridge.IsCellItem(item)) return true;
            GameItem weapon = slot.GetParentItem();
            int hand = _carried.HandHolding(weapon);
            if (hand < 0) return true;
            int idx = hand == 0 ? _carried.Left : _carried.Right;
            HandOption o = _carried.Options[idx];
            if (o.Held == null || o.Held.Weapon == null || !o.Held.Weapon.EatsCells || item == o.CellItem) return true;
            return BattleView.CanInsertCell(hand);
        }
    }
}
