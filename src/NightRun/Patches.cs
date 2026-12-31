using System;
using HarmonyLib;
using NightRun.Rules;

namespace NightRun
{























    [HarmonyPatch(typeof(ItemContextHandler), "SetButtonColor")]
    internal static class GunMenuLabelPatch
    {
        private static bool _warned;



        [HarmonyPriority(Priority.Last)]
        [HarmonyAfter("mod.dsh.diet")]
        private static void Postfix(RichTextElement button, RichTextElement selectedButton, bool isEnabled,
            RichTextElement ___buttonActivate, GameItem ___currentItem,
            RenderHandler.ColorPalette ___textColor, RenderHandler.ColorPalette ___textDisabledColor,
            RenderHandler.ColorPalette ___textSelectColor, RenderHandler.ColorPalette ___textSelectDisabledColor)
        {
            try
            {
                if (button == null || button != ___buttonActivate || ___currentItem == null) return;

                string label = BattleView.GunMenuLabel(___currentItem) ?? RunSession.ConsumeMenuLabel(___currentItem);
                if (label == null) return;

                bool selected = button == selectedButton;
                RenderHandler.ColorPalette color = isEnabled
                    ? (selected ? ___textSelectColor : ___textColor)
                    : (selected ? ___textSelectDisabledColor : ___textDisabledColor);
                button.SetText(label, 10000, color);
            }
            catch (Exception e)
            {
                if (_warned) return;
                _warned = true;
                ProbeLog.Line("!! 右键菜单改字出错，之后保持原版的字: " + e.GetType().Name + ": " + e.Message);
                ProbeLog.Flush();
            }
        }

        private static Exception Cleanup(Exception ex)
        {
            if (ex != null)
            {
                ProbeLog.Line("!! 右键菜单的补丁没装上（多半是游戏更新改了这段代码），这个功能关闭，别的照常: " + ex.GetType().Name + ": " + ex.Message);
                ProbeLog.Flush();
            }
            return null;
        }
    }

    [HarmonyPatch(typeof(GameItemElement), "ToggleFakeBackground", new[] { typeof(bool), typeof(UnityEngine.Vector4) })]
    internal static class DragImageScalePatch
    {
        private static bool _warned;








        private static void Postfix(GameItemElement __instance)
        {
            try
            {
                if (__instance != null && __instance.fakeMiddle != null) __instance.fakeMiddle.rectTransform.localScale = UnityEngine.Vector3.one;
            }
            catch (Exception e)
            {
                if (_warned) return;
                _warned = true;
                ProbeLog.Line("!! 拖动图缩放补丁出错，之后照原版: " + e.GetType().Name + ": " + e.Message);
                ProbeLog.Flush();
            }
        }

        private static Exception Cleanup(Exception ex)
        {
            if (ex != null)
            {
                ProbeLog.Line("!! 拖动图缩放补丁没装上，缩过的窗口里反复拿放长枪时拖动图会变小: " + ex.GetType().Name + ": " + ex.Message);
                ProbeLog.Flush();
            }
            return null;
        }
    }













    [HarmonyPatch(typeof(TreeNodeRender), "ResetParent")]
    internal static class ItemScaleKeepPatch
    {
        private static bool _warned;


        internal static bool DevOff;

        private static void Prefix(TreeNodeRender __instance, out UnityEngine.Vector3 __state)
        {
            __state = UnityEngine.Vector3.zero;
            if (DevOff) return;
            try
            {
                if (__instance != null && __instance.element is GameItemElement) __state = __instance.rectTransform.localScale;
            }
            catch (Exception e) { Warn(e); }
        }

        private static void Postfix(TreeNodeRender __instance, UnityEngine.Vector3 __state)
        {
            if (__state == UnityEngine.Vector3.zero) return;
            try
            {
                UnityEngine.RectTransform rt = __instance.rectTransform;
                if ((rt.localScale - __state).sqrMagnitude > 1e-8f) rt.localScale = __state;
            }
            catch (Exception e) { Warn(e); }
        }

        private static void Warn(Exception e)
        {
            if (_warned) return;
            _warned = true;
            ProbeLog.Line("!! 物品缩放补丁出错，之后照原版（缩过的背包窗口里拿放物品图标会变小）: " + e.GetType().Name + ": " + e.Message);
            ProbeLog.Flush();
        }

        private static Exception Cleanup(Exception ex)
        {
            if (ex != null)
            {
                ProbeLog.Line("!! 物品缩放的补丁没装上（多半是游戏更新改了这段代码），别的照常: " + ex.GetType().Name + ": " + ex.Message);
                ProbeLog.Flush();
            }
            return null;
        }
    }













    [HarmonyPatch(typeof(GameOptionUIManager), "FindPendingKeyOwner")]
    internal static class KeyConflictPatch
    {
        private static bool _warned;

        private static void Postfix(UnityEngine.KeyCode key, string exceptOptionId, ref string __result,
            System.Collections.Generic.Dictionary<string, UnityEngine.KeyCode> ___pendingKeys)
        {
            if (__result == null) return;
            try
            {
                string before = __result;
                __result = KeyBinds.OwnerInGroup(___pendingKeys, key, exceptOptionId);
                if (__result == null) ProbeLog.Line("[改键] " + exceptOptionId + " 设成 " + KeyBindHelper.KeyName(key) + "：原版说已用于 " + before + "，不同组，放行");
            }
            catch (Exception e)
            {
                if (_warned) return;
                _warned = true;
                ProbeLog.Line("!! 改键冲突检查出错，之后按原版的规矩（和原版的键撞了也拒绝）: " + e.GetType().Name + ": " + e.Message);
                ProbeLog.Flush();
            }
        }

        private static Exception Cleanup(Exception ex)
        {
            if (ex != null)
            {
                ProbeLog.Line("!! 改键冲突的补丁没装上（多半是游戏更新改了这段代码），夜行的键和原版的键撞了会被拒绝，别的照常: " + ex.GetType().Name + ": " + ex.Message);
                ProbeLog.Flush();
            }
            return null;
        }
    }










    [HarmonyPatch]
    internal static class KeyShadowPatch
    {
        private static bool _warned;

        private static System.Collections.Generic.IEnumerable<System.Reflection.MethodBase> TargetMethods()
        {
            yield return AccessTools.Method(typeof(KeyBindHelper), "GetKeyDown", new[] { typeof(string) });
            yield return AccessTools.Method(typeof(KeyBindHelper), "GetKey", new[] { typeof(string) });
        }

        private static bool Prefix(string id, ref bool __result)
        {
            long perf = PerfMeter.Now();
            bool run = Shadow(id, ref __result);
            PerfMeter.Add("补丁：改键让位", perf);
            return run;
        }

        private static bool Shadow(string id, ref bool __result)
        {
            try
            {
                bool battle = BattleView.KeysLive, bag = BagDock.KeyLive;
                if (!battle && !bag) return true;
                UnityEngine.KeyCode k = KeyBindHelper.Get(id);
                if (k == UnityEngine.KeyCode.None) return true;
                bool ours = battle ? KeyBinds.ShadowsVanilla(k) : k == KeyBinds.Get(KeyBinds.Bag);
                if (!ours) return true;
                __result = false;
                return false;
            }
            catch (Exception e)
            {
                if (!_warned)
                {
                    _warned = true;
                    ProbeLog.Line("!! 改键让位出错，之后原版快捷键照常响应: " + e.GetType().Name + ": " + e.Message);
                }
                return true;
            }
        }

        private static Exception Cleanup(Exception ex)
        {
            if (ex != null)
            {
                ProbeLog.Line("!! 改键让位的补丁没装上，战斗里和原版撞了的键两边都会响应，别的照常: " + ex.GetType().Name + ": " + ex.Message);
                ProbeLog.Flush();
            }
            return null;
        }
    }











    [HarmonyPatch(typeof(GraphUtils), "DestroyIfUnplaced")]
    internal static class ReturnNoDestroyPatch
    {
        private static bool Prefix(GameItem item, string context, ref bool __result)
        {
            try
            {
                if (item == null || item.parentInventory != null || item.unitCount <= 0) return true;
                GameItemElement el = item as GameItemElement;
                if (el != null && el.IsDestroyed()) return true;

                bool watch = HomeReturn.ReturnGate || RunSession.Active;
                if (!HomeReturn.ReturnGate || (context != null && context.StartsWith("nightrun.")))
                {

                    if (watch && !(context != null && context.StartsWith("nightrun.dev", StringComparison.Ordinal))) Gone(item, context);
                    return true;
                }
                string name = item.name, id = item.identifier;
                string crate = OverflowCrate.TryPut(item, x => x.parentInventory == null);
                if (crate == null) { Gone(item, context); return true; }
                HomeReturn.NoteName(name, HomeKind.Crate, crate);
                ProbeLog.Line("[回店] 原版要销毁的 " + id + "（" + context + "）放进临时储藏区");
                __result = true;
                return false;
            }
            catch (Exception ex)
            {

                ProbeLog.Line("!! [回店] 接手原版销毁出错，交还原版: " + ex.GetType().Name + ": " + ex.Message);
                return true;
            }
        }

        private static void Gone(GameItem item, string context)
        {
            int units = 1;
            try { units = item.unitCount; } catch (Exception) { }
            ProbeLog.Line("[原版销毁] " + item.identifier + "（" + item.name + (units > 1 ? " ×" + units : "") + "），原因："
                + (string.IsNullOrEmpty(context) ? "放不下" : context) + (HomeReturn.ReturnGate ? "（回店时）" : "（夜行里）"));
        }

        private static Exception Cleanup(Exception ex)
        {
            if (ex != null)
            {
                ProbeLog.Line("!! 回店接手原版销毁的补丁没装上，回店放不下的照原版销毁: " + ex.GetType().Name + ": " + ex.Message);
                ProbeLog.Flush();
            }
            return null;
        }
    }









    [HarmonyPatch(typeof(GraphUtils), "EmporiumTryAdd", new Type[] { typeof(GraphNodeStorage), typeof(GameItem) })]
    internal static class ReturnStoreAddPatch
    {
        private static bool Prefix(GraphNodeStorage currentNode, GameItem item)
        {
            if (!HomeReturn.ReturnGate || item == null) return true;
            try
            {


                GameInventory from = item.parentInventory;
                string id = item.identifier, where;
                HomeReturn.FirstTry asked = (out string w) =>
                {
                    w = null;
                    if (currentNode != null && GraphUtils.CanAccept(currentNode, item) && GraphUtils.TryAcceptAll(currentNode, item, -1) <= 0)
                    {
                        if (item.parentInventory == null) GraphUtils.DestroyIfUnplaced(item, null);
                        return true;
                    }
                    from = item.parentInventory;
                    return false;
                };
                HomeKind kind = HomeReturn.Send(HomeRoutes.VanillaAdd, item, x => x.parentInventory == from && x.unitCount > 0, out where, asked);
                if (kind == HomeKind.Origin) return false;
                ProbeLog.Line((kind == HomeKind.Lost ? "!! " : "") + "[回店] 原版兜底接手 " + id + "：" + kind + " " + where + "（不放前台柜台）");

                if (kind == HomeKind.Lost && item.parentInventory == null && item.unitCount > 0) GraphUtils.DestroyIfUnplaced(item, "nightrun.return_lost");
                return false;
            }
            catch (Exception ex)
            {

                ProbeLog.Line("!! [回店] 接手原版兜底出错: " + ex.GetType().Name + ": " + ex.Message);
                return item.parentInventory == null;
            }
        }

        private static Exception Cleanup(Exception ex)
        {
            if (ex != null)
            {
                ProbeLog.Line("!! 回店接手原版兜底的补丁没装上，回店放不下的照原版可能上前台柜台: " + ex.GetType().Name + ": " + ex.Message);
                ProbeLog.Flush();
            }
            return null;
        }
    }

    [HarmonyPatch(typeof(MapUIManager), "Return")]
    internal static class TrashBeforeReturnPatch
    {






        private static void Prefix()
        {
            ProbeLog.Try("返回之前：销毁格子放回", () => RunSession.AsideBack("按了返回"));
        }

        private static Exception Cleanup(Exception ex)
        {
            if (ex != null)
            {
                ProbeLog.Line("!! 返回之前放回销毁格子的补丁没装上: " + ex.GetType().Name + ": " + ex.Message);
                ProbeLog.Flush();
            }
            return null;
        }
    }







    internal static class ItemUseAsk
    {
        private static bool _warned;

        internal static void Again(GameItem item, bool may, ref bool result)
        {
            try
            {
                if (result || !GameBridge.IsHookedLive(item) || item.forceDisableActivate || item.parentInventory == null
                    || !GeneralHelper.IsItemEffectivelyOwned(item)) return;
                Func<GameItem, GameInventory, SlotMarker, bool> ask = may ? item.mayActivateSlotItemFunc : item.canActivateSlotItemFunc;
                result = ask(item, item.parentInventory, item.parentInventory.GetIncompleteItemInventorySlot(item));
            }
            catch (Exception e)
            {
                if (_warned) return;
                _warned = true;
                ProbeLog.Line("!! 夜行里问能不能用出错，之后照别人的答案: " + e.GetType().Name + ": " + e.Message);
                ProbeLog.Flush();
            }
        }

        internal static Exception Failed(Exception ex)
        {
            if (ex != null)
            {
                ProbeLog.Line("!! 能不能用的补丁没装上，装了公司增强时夜行里它的吃喝和枪双击没反应，别的照常: " + ex.GetType().Name + ": " + ex.Message);
                ProbeLog.Flush();
            }
            return null;
        }
    }

    [HarmonyPatch(typeof(GameItem), "MayActivateSlotItem")]
    internal static class ItemUseMayPatch
    {
        [HarmonyPriority(Priority.Last)]
        private static void Postfix(GameItem __instance, ref bool __result) { ItemUseAsk.Again(__instance, true, ref __result); }

        private static Exception Cleanup(Exception ex) { return ItemUseAsk.Failed(ex); }
    }

    [HarmonyPatch(typeof(GameItem), "CanActivateSlotItem")]
    internal static class ItemUseCanPatch
    {
        [HarmonyPriority(Priority.Last)]
        private static void Postfix(GameItem __instance, ref bool __result) { ItemUseAsk.Again(__instance, false, ref __result); }

        private static Exception Cleanup(Exception ex) { return ItemUseAsk.Failed(ex); }
    }

















    [HarmonyPatch(typeof(GameItem), "ActivateSlotItem")]
    internal static class ItemUseFirstPatch
    {
        private static bool _warned;

        [HarmonyPriority(Priority.First)]
        private static bool Prefix(GameItem __instance)
        {
            bool handled = false;
            try
            {
                if (!GameBridge.IsHookedLive(__instance)) return true;
                GameInventory inv = __instance.parentInventory;
                if (inv == null) return false;
                SlotMarker slot = inv.GetIncompleteItemInventorySlot(__instance);
                Action<GameItem, GameInventory, SlotMarker> on = __instance.onActivateSlotItemFunc;
                handled = true;
                if (on != null) on(__instance, __instance.parentInventory, slot);
                GameInventory after = __instance.parentInventory;
                if (after != null && after.onActivateSlotItemFunc != null) after.onActivateSlotItemFunc(__instance, after, slot);
                if (AudioManager.Instance != null) AudioManager.Instance.TryPlayOne(new[] { __instance.soundActivate });
                if (OverlayHandler.current != null) OverlayHandler.current.UpdateInventoryStateUI();
                return false;
            }
            catch (Exception e)
            {
                if (!_warned)
                {
                    _warned = true;
                    ProbeLog.Line("!! 夜行双击使用的抢先补丁出错（" + (handled ? "已处理过，不再交给原版" : "还没处理，交还原版") + "）: " + e.GetType().Name + ": " + e.Message);
                    ProbeLog.Flush();
                }
                return !handled;
            }
        }

        private static Exception Cleanup(Exception ex)
        {
            if (ex != null)
            {
                ProbeLog.Line("!! 夜行双击使用的抢先补丁没装上，装了饮食需求时夜行里部分吃喝用药会被它截走，别的照常: " + ex.GetType().Name + ": " + ex.Message);
                ProbeLog.Flush();
            }
            return null;
        }
    }








    [HarmonyPatch(typeof(GameSlotInventory), "MayHaveValidInventorySlot")]
    internal static class CellInBattlePatch
    {
        private static bool _warned;

        private static void Postfix(GameSlotInventory __instance, GameItem item, ref bool __result)
        {
            if (!__result || !RunSession.Fighting) return;
            try
            {
                if (!RunSession.MayInsertCell(__instance, item)) __result = false;
            }
            catch (Exception e)
            {
                if (_warned) return;
                _warned = true;
                ProbeLog.Line("!! 战斗中插电池扣行动点的补丁出错，照原版收下: " + e.GetType().Name + ": " + e.Message);
                ProbeLog.Flush();
            }
        }

        private static Exception Cleanup(Exception ex)
        {
            if (ex != null)
            {
                ProbeLog.Line("!! 战斗中插电池扣行动点的补丁没装上，电池落下前不再弹回，插进去后照样扣点、付不起退回: " + ex.GetType().Name + ": " + ex.Message);
                ProbeLog.Flush();
            }
            return null;
        }
    }





    [HarmonyPatch(typeof(KeyBindHelper), "SuppressHotkeys", MethodType.Getter)]
    internal static class PonderKeysPatch
    {
        private static void Postfix(ref bool __result) { __result |= PonderView.IsOpen; }

        private static Exception Cleanup(Exception ex)
        {
            if (ex != null) ProbeLog.Line("!! 思索开着时停快捷键的补丁没装上，看讲解时按键会漏给底下的画面: " + ex.GetType().Name + ": " + ex.Message);
            return null;
        }
    }

    [HarmonyPatch(typeof(KeyBindHelper), "GetBackDown")]
    internal static class PonderBackPatch
    {
        private static bool Prefix(ref bool __result)
        {
            if (!PonderView.IsOpen) return true;
            __result = false;
            return false;
        }

        private static Exception Cleanup(Exception ex)
        {
            if (ex != null) ProbeLog.Line("!! 思索开着时拦 Esc 的补丁没装上，关讲解时会连暂停菜单一起开: " + ex.GetType().Name + ": " + ex.Message);
            return null;
        }
    }





    [HarmonyPatch(typeof(ModSourceHelper), "CreateTooltip")]
    internal static class PonderLinePatch
    {
        private static void Postfix(RichTextBuilder __0, GameItem __1) { ProbeLog.Try("思索：提示框那行", () => PonderHold.Tip(__0, __1)); }

        private static Exception Cleanup(Exception ex)
        {
            if (ex != null) ProbeLog.Line("!! 提示框最底下那行思索提示的补丁没装上: " + ex.GetType().Name + ": " + ex.Message);
            return null;
        }
    }


    [HarmonyPatch(typeof(ItemTooltipHandler), "BuildOrReuseTooltip")]
    internal static class PonderTipPatch
    {
        private static void Prefix(ref RichText ___heldTooltip) { if (PonderHold.Filling) ___heldTooltip = null; }

        private static Exception Cleanup(Exception ex)
        {
            if (ex != null) ProbeLog.Line("!! 按住思索键时重拼提示框的补丁没装上，进度条会走得不顺: " + ex.GetType().Name + ": " + ex.Message);
            return null;
        }
    }
}
