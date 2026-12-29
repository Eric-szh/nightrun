using System;
using System.Collections.Generic;
using HarmonyLib;

namespace NightRun
{












    internal static class DeadItems
    {

        internal static string Last = "";

        internal static bool DevExpected;


        internal static bool IsDead(GameItem it)
        {
            GameItemElement el = it as GameItemElement;
            if (el == null) return false;
            try { return el.IsDestroyed() || el.inner == null; }
            catch (Exception) { return true; }
        }


        private static List<GameInventory> Roots()
        {
            var list = new List<GameInventory>();
            EmporiumEntry s = EmporiumEntry.Instance;
            if (s == null) return list;
            Action<Func<GameInventory>> add = f => { try { GameInventory g = f(); if (g != null && !list.Contains(g)) list.Add(g); } catch (Exception) { } };
            add(() => s.invElement);
            add(() => s.backInvinvElement);
            add(() => s.backInvinvElementCounter);
            add(() => s.frontInvinvElement);
            add(() => s.hiddenElement);
            add(() => s.showcaseElement);
            add(() => s.soldElement);
            add(() => s.bazarLeftinvElement);
            add(() => s.afterhourInventory);
            add(() => s.afterhourPocketSlotInvLeft);
            add(() => s.afterhourPocketSlotInvRight);
            add(() => s.afterhourPocketSlotInvBackpack);
            add(() => s.hirelingInv);
            return list;
        }


        public static int Purge(string where)
        {
            int seen = 0, removed = 0, failed = 0;
            var names = new List<string>();
            var done = new HashSet<GameItem>();
            foreach (GameInventory root in Roots())
            {
                List<GameItem> tops;
                try { tops = root.childItems; } catch (Exception) { continue; }
                if (tops == null) continue;
                foreach (GameItem top in tops)
                {
                    foreach (GameItem it in GameBridge.SelfAndKids(top, "查坏掉的物品"))
                    {
                        if (it == null || !done.Add(it)) continue;
                        seen++;
                        if (!IsDead(it)) continue;
                        GameInventory inv = it.parentInventory;
                        string name = Describe(it, inv);
                        if (inv != null)
                        {
                            try { inv.Expel(it); }
                            catch (Exception e) { ProbeLog.Line("[坏物品] 拿掉 " + name + " 时原版碰界面那一步出错（单子里已删就不管）：" + e.GetType().Name); }
                        }
                        bool gone;
                        try { gone = it.parentInventory == null && (inv == null || !inv.childItems.Contains(it)); } catch (Exception) { gone = false; }
                        if (gone) { removed++; names.Add(name); }
                        else { failed++; names.Add(name + "（没拿掉）"); }
                    }
                }
            }
            if (removed > 0 || failed > 0)
                Last = "!! [坏物品] " + where + "：店里和外出窗口 " + seen + " 件里有 " + (removed + failed) + " 件界面已经没了、还占着格子（原版刷新这个窗口、存档都会在它身上出错），拿掉 "
                    + removed + " 件" + (failed > 0 ? "、没拿掉 " + failed + " 件" : "") + "：" + string.Join("、", names.ToArray())
                    + (DevExpected && failed == 0 ? "（看板 313 坏物品，无人测试预期）" : "");
            else
                Last = "[坏物品] " + where + "：店里和外出窗口 " + seen + " 件，没有界面已经没了的";
            if (removed > 0 || failed > 0) ProbeLog.Line(Last);
            return removed;
        }

        private static string Describe(GameItem it, GameInventory inv)
        {
            string id = "?", owner = "";
            try { id = it.identifier; } catch (Exception) { }
            try
            {
                GameItem o = inv != null ? inv.parent as GameItem : null;
                EmporiumEntry s = EmporiumEntry.Instance;
                string slot = s == null || inv == null ? null
                    : inv == (GameInventory)s.afterhourInventory ? "地面"
                    : inv == (GameInventory)s.afterhourPocketSlotInvLeft || inv == (GameInventory)s.afterhourPocketSlotInvRight ? "口袋"
                    : inv == (GameInventory)s.afterhourPocketSlotInvBackpack ? "背包槽" : null;
                owner = o != null ? "，在 " + o.identifier + " 里" : slot != null ? "，在" + slot : inv != null ? "，在店里的格子里" : "，不在格子里";
            }
            catch (Exception) { }
            return id + owner;
        }
    }






    [HarmonyPatch(typeof(HusbandryHelper), "OnAnimalItemDayEnd")]
    internal static class OrphanAnimalNight
    {
        private static bool Prefix(GameItem item, GameInventory inventory)
        {
            if (inventory != null) return true;
            ProbeLog.Line("[过夜] " + item.identifier + " 轮到结算时已经不在任何格子里（" + (((GameItemElement)item).IsDestroyed() ? "销毁了" : "没销毁") + "），这一只跳过");
            return false;
        }

        private static Exception Cleanup(Exception ex)
        {
            if (ex != null) ProbeLog.Line("!! 过夜跳过不在格子里的动物：补丁装不上（HusbandryHelper.OnAnimalItemDayEnd）: " + ex.Message);
            return null;
        }
    }
}
