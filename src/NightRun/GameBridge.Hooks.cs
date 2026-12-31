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
            foreach (ItemKind kind in c.Book.Kinds)
            {
                if (kind == ItemKind.SmellingSalts)
                {

                    foreach (GameItem s in c.Book.Of(kind))
                        if (s != null) ProbeLog.Try("记跳过的嗅盐", () => ProbeLog.Line("[装备] 跳过 " + s.identifier + "（uniqueId " + s.uniqueId + "）：嗅盐，倒下时自动使用，不接双击"));
                    continue;
                }
                foreach (GameItem item in c.Book.Of(kind))
                {
                    if (item == null) { ProbeLog.Line("[装备] 跳过 " + ItemKinds.Name(kind) + " 里的一件：物品对象是空的"); continue; }
                    HookConsumable(item, kind);
                    hooked++;
                }
            }
            ProbeLog.Line("[装备] " + hooked + " 件绷带、医疗品、闪光弹、烟雾弹、吃的、喝的接上了双击使用");
        }


        private static readonly HashSet<string> _skipLogged = new HashSet<string>();

        internal static void LogSkip(GameItem item, string why)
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





        private sealed class HookMark { public int Gen; public Func<GameItem, bool> Ours; }
        private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<GameItem, HookMark> _hooked =
            new System.Runtime.CompilerServices.ConditionalWeakTable<GameItem, HookMark>();
        private static int _hookGen;

        private static void Claim(GameItem item, Func<GameItem, bool> ours)
        {
            HookMark m = _hooked.GetValue(item, _ => new HookMark());
            m.Gen = _hookGen;
            m.Ours = ours;
        }





        internal static bool IsHookedLive(GameItem item)
        {
            HookMark m;
            return item != null && _hooked.TryGetValue(item, out m) && m.Gen == _hookGen && m.Ours(item);
        }


        internal static void ForgetHooked()
        {
            _hookGen++;
        }





        internal static bool HookUse(GameItem item, ItemKind kind)
        {
            if (_itemUse == null) return false;
            HookConsumable(item, kind);
            return true;
        }


        private static void HookConsumable(GameItem item, ItemKind kind)
        {
            Func<ItemKind, GameItem, bool> onUse = _itemUse;
            Func<bool> active = _itemActive;
            if (item == null || onUse == null || active == null) return;
            Claim(item, _ => active());
            Func<GameItem, GameInventory, SlotMarker, bool> may = item.mayActivateSlotItemFunc;
            Func<GameItem, GameInventory, SlotMarker, bool> can = item.canActivateSlotItemFunc;
            Action<GameItem, GameInventory, SlotMarker> on = item.onActivateSlotItemFunc;
            item.mayActivateSlotItemFunc = (it, inv, slot) =>
            {
                if (active()) return ItemPlaces.Is(PlaceRules.DoubleUse, it);
                bool r = may != null && may(it, inv, slot);
                if (!r) NoteHomeRefused(it, kind, may == null);
                return r;
            };
            item.canActivateSlotItemFunc = (it, inv, slot) => active() ? ItemPlaces.Is(PlaceRules.DoubleUse, it) : can != null && can(it, inv, slot);
            item.onActivateSlotItemFunc = (it, inv, slot) =>
            {
                if (active())
                {
                    if (!ItemPlaces.Is(PlaceRules.DoubleUse, it)) { ProbeLog.Line("[双击] " + it.identifier + "（uniqueId " + it.uniqueId + "）不在身上、也不在地上（放回箱子的），不用"); return; }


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






        internal static bool CountOf(GameItem item, out ItemKind kind, out int ammoKey, out int units)
        {
            kind = ItemKind.BasicBandage;
            ammoKey = -1;
            units = item == null ? 0 : Math.Max(1, item.unitCount);
            if (item == null || AllyGear.DefOf(item) != null) return false;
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


        public static bool IsRegistered(Carried c, GameItem item) { return c != null && c.Book.Has(item); }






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
                Claim(item, _ => active());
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
