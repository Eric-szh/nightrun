using System;
using System.Collections.Generic;
using NightRun.Rules;

namespace NightRun
{
    internal static partial class GameBridge
    {






        public static void HookConsumables(Carried c, Func<ItemKind, GameItem, bool> onUse, Func<bool> active)
        {
            _itemUse = onUse;
            _itemActive = active;
            _hookGen++;
            BeginCasingTrip();
            int hooked = 0;
            _skipLogged.Clear();
            foreach (KeyValuePair<ItemKind, List<GameItem>> kv in c.ItemStacks)
            {
                if (kv.Key == ItemKind.SmellingSalts)
                {

                    foreach (GameItem s in kv.Value)
                        if (s != null) ProbeLog.Try("记跳过的嗅盐", () => ProbeLog.Line("[装备] 跳过 " + s.identifier + "（uniqueId " + s.uniqueId + "）：嗅盐，倒下时自动使用，不接双击"));
                    continue;
                }
                foreach (GameItem item in kv.Value)
                {
                    if (item == null) { ProbeLog.Line("[装备] 跳过 " + ItemKinds.Name(kv.Key) + " 里的一件：物品对象是空的"); continue; }
                    HookConsumable(item, kv.Key);
                    hooked++;
                }
            }
            ProbeLog.Line("[装备] " + hooked + " 件绷带、医疗品、闪光弹、烟雾弹、吃的、喝的接上了双击使用");
        }


        private static readonly HashSet<string> _skipLogged = new HashSet<string>();

        private static void LogSkip(GameItem item, string why)
        {
            if (item == null) return;
            ProbeLog.Try("记跳过的物品", () =>
            {
                if (!_skipLogged.Add(item.uniqueId + "|" + why)) return;
                ProbeLog.Line("[装备] 没登记 " + item.identifier + "（" + item.name + "，uniqueId " + item.uniqueId + "）：" + why);
            });
        }





        internal static string ItemTraits(GameItem item)
        {
            if (item == null) return "";
            try
            {
                var sb = new System.Text.StringBuilder();
                sb.Append("值 ").Append(item.unitValue);
                if (item.unitBaseValue != item.unitValue) sb.Append("（底价 ").Append(item.unitBaseValue).Append("）");
                List<ItemFeature> fs = item.itemFeatures;
                if (fs != null && fs.Count > 0)
                {
                    sb.Append("，特征");
                    int n = 0;
                    foreach (ItemFeature f in fs)
                    {
                        if (f == null) continue;
                        if (++n > 6) { sb.Append(" …共 ").Append(fs.Count).Append(" 项"); break; }
                        sb.Append(" [").Append(f.featureType).Append("/").Append(f.valueStage)
                          .Append(f.isExposing ? "/已暴露" : "").Append(f.isDisabled ? "/停用" : "").Append("]");
                    }
                }
                return sb.ToString();
            }
            catch (Exception e) { return "特征读不到：" + e.Message; }
        }


        private static Func<ItemKind, GameItem, bool> _itemUse;
        private static Func<bool> _itemActive;





        private sealed class HookMark { public int Gen; }
        private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<GameItem, HookMark> _hooked =
            new System.Runtime.CompilerServices.ConditionalWeakTable<GameItem, HookMark>();
        private static int _hookGen;


        internal static bool IsHookedLive(GameItem item)
        {
            HookMark m;
            if (item == null || !_hooked.TryGetValue(item, out m) || m.Gen != _hookGen) return false;
            Func<bool> active = _itemActive;
            return active != null && active();
        }


        internal static void ForgetHooked()
        {
            _hookGen++;
        }


        private static void HookConsumable(GameItem item, ItemKind kind)
        {
            Func<ItemKind, GameItem, bool> onUse = _itemUse;
            Func<bool> active = _itemActive;
            if (item == null || onUse == null || active == null) return;
            _hooked.GetValue(item, _ => new HookMark()).Gen = _hookGen;
            Func<GameItem, GameInventory, SlotMarker, bool> may = item.mayActivateSlotItemFunc;
            Func<GameItem, GameInventory, SlotMarker, bool> can = item.canActivateSlotItemFunc;
            Action<GameItem, GameInventory, SlotMarker> on = item.onActivateSlotItemFunc;
            item.mayActivateSlotItemFunc = (it, inv, slot) =>
            {
                if (active()) return true;
                bool r = may != null && may(it, inv, slot);
                if (!r) NoteHomeRefused(it, kind, may == null);
                return r;
            };
            item.canActivateSlotItemFunc = (it, inv, slot) => active() || (can != null && can(it, inv, slot));
            item.onActivateSlotItemFunc = (it, inv, slot) =>
            {
                if (active())
                {


                    string who = "?";
                    ProbeLog.Try("双击入口：物品名", () => who = it.identifier + "（" + it.name + "，uniqueId " + it.uniqueId + "，" + kind + "）");
                    string path = "夜行使用", stack = "";
                    ProbeLog.Try("双击入口：路径和份数", () => { path = RunSession.UsePath(kind); stack = RunSession.StackReport(kind, it); });
                    ProbeLog.Try("双击使用：按这一叠补份数", () => RunSession.CountStack(kind, it));
                    bool used = false;
                    RunSession.BeginUse();
                    ProbeLog.Try("双击使用", () => used = onUse(kind, it));
                    ProbeLog.Try("双击结果记录", () => ProbeLog.Line("[双击] " + who + " 路径 " + path
                        + "；" + stack + "：" + (used ? "用上了" : "没用上，理由：" + RunSession.UseWhy())));
                    ProbeLog.Flush();
                    return;
                }

                ProbeLog.Line("[双击] " + it.identifier + "（uniqueId " + it.uniqueId + "）路径 原版 CanUse（夜行没在进行，交还原版回调" + (on == null ? "，原版没有使用回调" : "") + "）");
                if (on != null) on(it, inv, slot);
            };
        }




        private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<GameItem, string> _homeRefused =
            new System.Runtime.CompilerServices.ConditionalWeakTable<GameItem, string>();

        private static void NoteHomeRefused(GameItem it, ItemKind kind, bool noVanilla)
        {
            if (it == null) return;
            if (kind != ItemKind.BasicBandage && kind != ItemKind.HemoBandage && kind != ItemKind.OintmentBandage
                && kind != ItemKind.SkinGraft && kind != ItemKind.MedicalRoe) return;
            ProbeLog.Try("店里绷带不让用：记一行", () =>
            {
                HealthData h = PlayerStore.Instance != null ? PlayerStore.Instance.healthData : null;
                bool owned = GeneralHelper.IsItemOwned(it);
                string state = h == null ? "读不到原版伤势" : "伤势 " + h.woundState + (h.isWoundStable ? "，伤口已稳定" : "，伤口未稳定") + (h.isWoundedFresh ? "，今晚新伤" : "")
                    + "，属于玩家 " + owned + (noVanilla ? "，原版没有'能不能用'回调" : "");
                string last;
                if (_homeRefused.TryGetValue(it, out last) && last == state) return;
                _homeRefused.Remove(it);
                _homeRefused.Add(it, state);
                bool vanillaRule = h != null && h.isWoundStable && owned && !noVanilla;
                ProbeLog.Line((vanillaRule ? "[店里绷带] " : "!! [店里绷带] ") + it.name + "（" + it.identifier + "）原版不让用：" + state
                    + (vanillaRule ? "（原版规矩：伤口已稳定时绷带用不了）" : "（不是伤口已稳定，原因不明）"));
                ProbeLog.Flush();
            });
        }






        private static bool CountOf(GameItem item, out ItemKind kind, out int ammoKey, out int units)
        {
            kind = ItemKind.BasicBandage;
            ammoKey = -1;
            units = item == null ? 0 : Math.Max(1, item.unitCount);
            if (item == null) return false;
            string id = item.identifier;
            if (Consumables.TryGetValue(id, out kind) && !FertilizedRoe(item)) return true;
            if (ModThrow(item, out kind)) return true;


            if (Abilities.IsJunk(id)) { kind = ItemKind.Junk; return true; }
            kind = ItemKind.BasicBandage;

            if (Drugs.Ids.TryGetValue(id, out kind)) return true;
            int key;
            if (AmmoKeyOf(item, out key))
            {
                int left, max;
                if (RoundsLeft(item, out left, out max) && left <= 0) return false;
                ammoKey = key;
                units = AmmoRounds(item);
                return true;
            }
            if (IsGunItem(item) || Melee.ContainsKey(id)) return false;

            if (Provisions.IsFood(item)) { kind = ItemKind.Food; return true; }


            if (Provisions.IsDrinkable(item)) { kind = ItemKind.Water; units = 1; return true; }

            string others;
            if (Provisions.Classify(item, out others) == DrinkKind.Mixed) { kind = ItemKind.Liquid; units = 1; return true; }
            return false;
        }









        public static int RegisterFound(Carried c, List<GameItem> items, Action<ItemKind, int> addItem, Action<int, int> addAmmo, bool anywhere = false)
        {
            if (c == null || items == null) return 0;
            List<GameItem> now = EmporiumEntry.Instance != null ? EmporiumEntry.Instance.GetAllAfterhourOwnedItems() : null;
            int hooked = 0, counted = 0, salts = 0;
            foreach (GameItem item in items)
            {
                ItemKind kind;
                int key, units;
                LogMixed(item, "搜到");
                if (BehindLock(item)) { LogSkip(item, "在锁着的箱子里（LockedShut 判据），拿不出来"); continue; }
                if (!CountOf(item, out kind, out key, out units)) { LogSkip(item, "夜行不认的东西（不是医疗品、闪光弹、烟雾弹、吃的、喝的、弹药，或弹药一发不剩）"); continue; }
                if (IsRegistered(c, item)) { LogSkip(item, "已经登记过（辅助格进出时可能再登一次）"); continue; }

                if (!anywhere && now != null && !now.Contains(item))
                {

                    LogSkip(item, "不在地面、背包、口袋里（放下时可能并进了地上别的一叠）");
                    continue;
                }
                counted++;
                if (key >= 0)
                {
                    if (addAmmo != null) addAmmo(key, units);
                    int have;
                    c.AmmoAtStart.TryGetValue(key, out have);
                    c.AmmoAtStart[key] = have + units;
                    Stack(c.AmmoStacks, key).Add(item);
                    ProbeLog.Line("[装备] 搜到 " + item.identifier + "（" + item.name + "，uniqueId " + item.uniqueId + "）×" + Math.Max(1, item.unitCount) + "：记进备弹 " + AmmoLabel(key) + " " + units + " 发；" + ItemTraits(item));
                }
                else
                {
                    if (addItem != null) addItem(kind, units);
                    c.ItemsAtStart[(int)kind] += units;
                    Stack(c.ItemStacks, kind).Add(item);
                    if (kind == ItemKind.SmellingSalts) salts++;
                    else if (_itemUse != null) { HookConsumable(item, kind); hooked++; }
                    ProbeLog.Line("[装备] 搜到 " + item.identifier + "（" + item.name + "，uniqueId " + item.uniqueId + "）×" + units + "：记进 " + ItemKinds.Name(kind) + "；" + ItemTraits(item));
                }
            }
            if (counted > 0)
                ProbeLog.Line("[装备] 搜到的 " + hooked + " 件接上了双击使用" + (salts > 0 ? "（另有嗅盐 " + salts + " 件，倒下时自动使用）" : ""));
            return hooked;
        }






        public static bool UnregisterFound(Carried c, GameItem item, Action<ItemKind, int> subItem, Action<int, int> subAmmo, string why = "放回箱子")
        {
            if (c == null || item == null) return false;
            foreach (KeyValuePair<int, List<GameItem>> kv in c.AmmoStacks)
            {
                if (!kv.Value.Remove(item)) continue;
                int units = AmmoRounds(item), have;
                c.AmmoAtStart.TryGetValue(kv.Key, out have);
                c.AmmoAtStart[kv.Key] = Math.Max(0, have - units);
                if (subAmmo != null) subAmmo(kv.Key, units);
                ProbeLog.Line("[装备] " + why + " " + item.identifier + "（" + units + " 发）：从备弹 " + AmmoLabel(kv.Key) + " 里去掉");
                return true;
            }
            foreach (KeyValuePair<ItemKind, List<GameItem>> kv in c.ItemStacks)
            {
                if (!kv.Value.Remove(item)) continue;
                ItemKind kind; int key, units;
                if (!CountOf(item, out kind, out key, out units)) { kind = kv.Key; units = 1; }
                c.ItemsAtStart[(int)kv.Key] = Math.Max(0, c.ItemsAtStart[(int)kv.Key] - units);
                if (subItem != null) subItem(kv.Key, units);
                ProbeLog.Line("[装备] " + why + " " + item.identifier + " ×" + units + "：从 " + ItemKinds.Name(kv.Key) + " 里去掉");
                return true;
            }
            return false;
        }


        public static bool IsRegistered(Carried c, GameItem item)
        {
            if (c == null || item == null) return false;
            foreach (KeyValuePair<ItemKind, List<GameItem>> kv in c.ItemStacks) if (kv.Value.Contains(item)) return true;
            foreach (KeyValuePair<int, List<GameItem>> kv in c.AmmoStacks) if (kv.Value.Contains(item)) return true;
            return false;
        }





        public static bool UnregisterAmmo(Carried c, GameItem item, out int key, out int units)
        {
            key = -1; units = 0;
            if (c == null || item == null) return false;
            foreach (KeyValuePair<int, List<GameItem>> kv in c.AmmoStacks)
            {
                if (!kv.Value.Remove(item)) continue;
                key = kv.Key;
                units = AmmoRounds(item);
                int have;
                c.AmmoAtStart.TryGetValue(key, out have);
                c.AmmoAtStart[key] = Math.Max(0, have - units);
                ProbeLog.Line("[装备] " + item.identifier + "（" + units + " 发）放进辅助格：不算备弹（" + AmmoLabel(key) + "）");
                return true;
            }
            return false;
        }






        public static void HookGuns(Carried c, Func<GameItem, bool> onUse, Func<bool> active)
        {
            _gunUse = onUse;
            _gunActive = active;
            int hooked = 0;
            foreach (HandOption o in c.Options)
            {
                GameItem item = o.Item;
                if (item == null || o.Held == null || o.Held.Weapon == null || !o.Held.Weapon.IsGun) continue;
                HookGun(item, onUse, active);
                hooked++;
            }
            ProbeLog.Line("[装备] " + hooked + " 把枪接上了双击使用（排除卡壳、换弹）");
        }


        private static Func<GameItem, bool> _gunUse;
        private static Func<bool> _gunActive;

        private static void HookGun(GameItem item, Func<GameItem, bool> onUse, Func<bool> active)
        {
            {
                Func<GameItem, GameInventory, SlotMarker, bool> may = item.mayActivateSlotItemFunc;
                Func<GameItem, GameInventory, SlotMarker, bool> can = item.canActivateSlotItemFunc;
                Action<GameItem, GameInventory, SlotMarker> on = item.onActivateSlotItemFunc;
                item.mayActivateSlotItemFunc = (it, inv, slot) => active() || (may != null && may(it, inv, slot));
                item.canActivateSlotItemFunc = (it, inv, slot) => active() || (can != null && can(it, inv, slot));
                item.onActivateSlotItemFunc = (it, inv, slot) =>
                {
                    if (active())
                    {
                        ProbeLog.Try("使用枪械", () => onUse(it));
                        ProbeLog.Flush();
                        return;
                    }
                    if (on != null) on(it, inv, slot);
                };
            }
        }
    }
}
