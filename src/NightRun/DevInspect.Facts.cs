#if !NR_RELEASE
using System;
using System.Collections.Generic;
using System.Linq;
using NightRun.Rules;

namespace NightRun
{






    internal static partial class DevInspect
    {

        private static List<KeyValuePair<string, string>> FcRead(Func<GameItem, string> name, IEnumerable<GameItem> more, bool shop)
        {
            var rows = new List<KeyValuePair<string, string>>();
            var order = new List<GameItem>();
            var seen = new HashSet<GameItem>();
            Action<GameItem> need = it => { if (it != null && seen.Add(it)) order.Add(it); };
            Action<string, IEnumerable<GameItem>> list = (key, items) =>
            {
                if (items == null) { rows.Add(new KeyValuePair<string, string>("单 " + key, "读不到")); return; }
                var l = items.ToList();
                foreach (GameItem it in l) need(it);
                rows.Add(new KeyValuePair<string, string>("单 " + key, string.Join(",", l.Select(it => it == null ? "空" : name(it)).ToArray())));
            };
            EmporiumEntry e = EmporiumEntry.Instance;
            list("原版", e != null ? e.GetAllAfterhourOwnedItems() : null);
            list("装备", Enumerable.Range(0, GearWindow.FirstUtilitySlot + Abilities.UtilitySlots).Select(i => GearWindow.ItemIn(i)));
            list("背心", GearWindow.StoredItems());
            if (e != null)
            {
                list("格", new[] { e.afterhourPocketSlotInvBackpack, e.afterhourPocketSlotInvLeft, e.afterhourPocketSlotInvRight }.Select(s => s != null ? s.childItem : null));
                list("额外", DevSpots.ExtraPockets().Select(s => s.childItem));
                list("地面", e.afterhourInventory != null ? e.afterhourInventory.childItems : null);
            }
            list("销毁", new[] { TrashWindow.Item });
            list("别房", RunSession.DevFcStashed());
            list("货", RunSession.DevFcLoot());
            foreach (GameItem it in more) need(it);
            if (shop && e != null)
            {
                Func<GameItem, bool> want = it => it != null && (seen.Contains(it) || it.identifier == GameBridge.GunPartId || it.identifier == Repute.HeadscarfId);
                list("全店", e.GetAllItems().Where(want));
                list("店找", PlayerStore.Instance != null ? (PlayerStore.Instance.FindAllItem(true) ?? new List<GameItem>()).Where(want) : null);
            }
            for (int i = 0; i < order.Count; i++)
            {
                GameItem it = order[i];
                string at = "", kids = "";
                if (!FtDead(it))
                {
                    GameItem up = it.parentInventory != null ? it.parentInventory.GetParentItem() : null;
                    need(up);
                    at = up != null ? "里>" + name(up) : FcSlot(it);
                    try
                    {
                        List<GameItem> below = it.FindAllChildItems();
                        foreach (GameItem c in below) need(c);
                        kids = string.Join(",", below.Select(c => c == null ? "空" : name(c)).ToArray());
                    }
                    catch (Exception ex) { kids = "!" + ex.GetType().Name; }
                }
                rows.Add(new KeyValuePair<string, string>("件 " + name(it), it.identifier + "^" + at + "^" + FcFlags(it) + "^" + FcNumbers(it) + "^" + kids));
            }
            return rows;
        }


        internal static List<KeyValuePair<string, string>> DevFcRows(Func<GameItem, string> name, IEnumerable<GameItem> more) { return FcRead(name, more, false); }


        private static string FcSlot(GameItem it)
        {
            GameInventory inv = it.parentInventory;
            if (inv == null) return "无";
            for (int i = 0; i < GearWindow.FirstUtilitySlot + Abilities.UtilitySlots; i++) if (GearWindow.ItemIn(i) == it) return "装备" + i;
            if (TrashWindow.Item == it) return "销毁";
            EmporiumEntry e = EmporiumEntry.Instance;
            if (e != null)
            {
                if ((object)inv == (object)e.afterhourPocketSlotInvBackpack) return "背包槽";
                if ((object)inv == (object)e.afterhourPocketSlotInvLeft) return "口袋1";
                if ((object)inv == (object)e.afterhourPocketSlotInvRight) return "口袋2";
                if ((object)inv == (object)e.afterhourInventory) return "地面";
                int x = DevSpots.ExtraPockets().FindIndex(s => (object)s == (object)inv);
                if (x >= 0) return "额外" + x;
                if ((object)inv == (object)e.invElement) return "店";
            }
            if (LootWindow.IsOpen && (object)inv == (object)LootWindow.DevGrid) return "箱窗";
            if (CaptureWindow.IsOpen && (object)inv == (object)CaptureWindow.DevGrid) return "缴窗";
            return "别处";
        }

        private static string FcFlags(GameItem it)
        {
            if (FtDead(it)) return "死";
            string s = "";
            if (GameBridge.IsGunItem(it)) s += "枪";
            if (ShockSlots.IsShockId(it.identifier)) s += "电";
            if (KnifeSlots.IsKnife(it)) s += "刀";
            if (GameBridge.CanEquip(it)) s += "能";
            if (it.IsTag("WEAPON_MOD_TAG")) s += "配";
            if (GearWindow.HasMedGrid(it)) s += "背";
            if (DevSpots.LockedShut(it)) s += "锁";
            if (GeneralHelper.IsItemOwned(it)) s += "主";
            if (StoreShelf.IsFromShelf(it)) s += "库";
            return s;
        }


        private static string FcNumbers(GameItem it)
        {
            var l = new List<string> { "份" + it.unitCount };
            if (FtDead(it)) return l[0];
            string kind = GameBridge.DevFcCount(it);
            if (kind != null) l.Add(kind);
            int key, left, max;
            if (GameBridge.AmmoKeyOf(it, out key))
                l.Add("弹" + key + "/" + GameBridge.AmmoRounds(it) + "/" + GameBridge.PerItemOf(it) + (GameBridge.RoundsLeft(it, out left, out max) ? "/开" + left + "-" + max : ""));
            if (GameBridge.IsCellItem(it))
            {
                CellCharge c = GameBridge.ChargeOf(it, RunSession.Config);
                l.Add("电" + c + "/" + c.Energy + "/" + c.MaxEnergy + "/" + c.PerShot);
            }
            if (GameBridge.IsGunItem(it)) l.Add("膛" + GameBridge.CaliberOf(it));
            if (GameBridge.DevFcCasing(it)) l.Add("把" + GameBridge.Handfuls(it));
            if (it.identifier == LiningRepair.FabricId) l.Add("成" + LiningRepair.FabricPct(it));
            if (KeyCards.IndexOf(it.identifier) >= 0) l.Add("卡" + KeyCards.IndexOf(it.identifier));
            if (GameBridge.HasTacticalLight(it)) l.Add("灯");
            if (Provisions.IsFood(it)) l.Add("吃");
            if (Provisions.IsDrinkable(it)) l.Add("喝");
            if (GameBridge.IsMedical(it)) l.Add("医");
            if (Abilities.IsJunk(it.identifier)) l.Add("垃圾");
            if (GearCase.Is(it)) l.Add("装备箱");
            if (Keepsake.Is(it)) l.Add("不丢");
            l.Add("价" + it.unitValue);
            return string.Join(" ", l.ToArray());
        }
    }
}
#endif
