using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace NightRun
{





    internal static class StuckItemLog
    {
        private const int Max = 20;
        private const float Moved = 40f;

        private static readonly HashSet<GameItem> _seen = new HashSet<GameItem>();
        private static GameItem _held;
        private static Vector2 _from;


        internal static string Last = "";

        internal static void Reset() { _seen.Clear(); _held = null; Last = ""; }


        internal static void Look(ItemMouseDragHandler h)
        {
            if (h == null) return;
            if (Input.GetKeyDown(h.key))
            {
                _held = null;
                if (h.IsDraggingItem || _seen.Count >= Max) return;
                GameItem item = DragWatch.UnderCursor(null);
                if (item == null || Check(item)) return;
                _held = item;
                _from = (Vector2)Input.mousePosition;
                return;
            }
            if (_held == null) return;
            if (h.IsDraggingItem || !Input.GetKey(h.key)) { _held = null; return; }
            if (((Vector2)Input.mousePosition - _from).magnitude < Moved) return;
            Write(_held, "按住挪开了，拖动没起来", Gates(h));
            _held = null;
        }


        internal static bool Check(GameItem item)
        {
            if (_seen.Contains(item) || !GeneralHelper.IsItemOwned(item)) return true;
            bool may = item.MayRemove();
            int max = may ? item.MaxNumRemove() : 0;
            if (may && max > 0) return false;
            Write(item, may ? "原版让拿 0 份" : "原版不让拿");
            return true;
        }



        private static string Gates(ItemMouseDragHandler h)
        {
            var s = new StringBuilder();
            Add(s, "；原版记下按的是 ", () => { GameItem c = h.GetCurrentItem(); return c == null ? "无" : c == _held ? "这件" : c.identifier; });
            Add(s, "，界面被指着 ", () => (StoreUIManager.Instance != null && StoreUIManager.Instance.hoveringStoreUI).ToString());
            Add(s, "，在拖窗口 ", () => UIDragHandler.isDraggingAnyUI.ToString());
            Add(s, "，固定挡点击 ", () => ItemPinHelper.BlocksClicks.ToString());
            Add(s, "，拖动处理开着 ", () => h.isActiveAndEnabled.ToString());
            Add(s, "，这一帧 ", () => (Time.unscaledDeltaTime * 1000f).ToString("0") + " 毫秒");
            return s.ToString();
        }

        private static void Write(GameItem item, string why, string tail = "")
        {
            if (!_seen.Add(item)) return;
            var s = new StringBuilder("[拖不动] ").Append(why).Append("：");
            Add(s, "", () => item.identifier + "（uid " + item.uniqueId + "，份数 " + item.unitCount + "）");
            Add(s, "，能拿 ", () => item.MayRemove() + "/" + item.MaxNumRemove());
            Add(s, "，固定 ", () => ItemPinHelper.IsPinned(item).ToString());
            Add(s, "，在别人的容器里 ", () => GeneralHelper.IsInsideNonOwnedContainer(item).ToString());
            Add(s, "，物品自带的拦截 ", () => Who(item.mayInventoryRemoveItemFunc));
            GameInventory inv = item.parentInventory;
            if (inv == null) s.Append("，不在任何格子里");
            else
            {
                Add(s, "，格子锁着 ", () => inv.IsRemoveLocked().ToString());
                Add(s, "，格子的拦截 ", () => Who(inv.mayInventoryRemoveItemFunc));
                Add(s, "，格子单子里有它 ", () => inv.childItems.Contains(item).ToString());
                Add(s, "，一层层往外 ", () => Chain(item));
            }
            s.Append(tail);
            Last = s.ToString();
            ProbeLog.Line(Last);
            ProbeLog.Flush();
        }

        private static void Add(StringBuilder s, string name, Func<string> value)
        {
            s.Append(name);
            try { s.Append(value()); }
            catch (Exception e) { s.Append("读不出(").Append(e.GetType().Name).Append(')'); }
        }


        private static string Who(Delegate d)
        {
            if (d == null) return "无";
            var names = new List<string>();
            foreach (Delegate one in d.GetInvocationList())
                names.Add(one.Target == null ? "静态函数" : one.Target.ToString());
            return string.Join("+", names.ToArray());
        }

        private static string Chain(GameItem item)
        {
            var parts = new List<string>();
            GameInventory inv = item.parentInventory;
            for (int depth = 0; inv != null && depth < 6; depth++)
            {
                GameItem owner = inv.parent as GameItem;
                if (owner == null) { parts.Add("店里的格子"); break; }
                parts.Add(owner.identifier);
                inv = owner.parentInventory;
            }
            return parts.Count == 0 ? "无" : string.Join(" → ", parts.ToArray());
        }
    }
}
