using System;
using System.Collections.Generic;
using HarmonyLib;
using NightRun.Rules;

namespace NightRun
{
    internal static partial class GameBridge
    {









        internal static bool Countable(GameItem item)
        {
            ItemKind kind; int key, units;
            return item != null && !BehindLock(item) && CountOf(item, out kind, out key, out units);
        }


        internal static bool MedKindOf(string id, out ItemKind kind) { return Consumables.TryGetValue(id, out kind); }

        internal static void OnSplit(GameItem from, GameItem piece)
        {
            if (from == null || piece == null || piece == from) return;
            StoreShelf.MarkSplit(from, piece);
            MedStack.CopyTo(from, piece);
            if (!RunSession.Active) return;
            Carried c = RunSession.DevCarriedNow;
            if (c == null) return;
            foreach (KeyValuePair<ItemKind, List<GameItem>> kv in c.ItemStacks)
            {
                if (!kv.Value.Contains(from)) continue;
                if (!kv.Value.Contains(piece)) kv.Value.Add(piece);
                if (kv.Key != ItemKind.SmellingSalts) HookConsumable(piece, kv.Key);
                ProbeLog.Line("[装备] " + from.identifier + " 拆出 " + Math.Max(1, piece.unitCount) + " 份（原来那叠剩 " + Math.Max(1, from.unitCount) + "）：拆出来的照 " + ItemKinds.Name(kv.Key) + " 接上双击，不加份数");
                return;
            }

            foreach (KeyValuePair<int, List<GameItem>> kv in c.AmmoStacks)
            {
                if (!kv.Value.Contains(from)) continue;
                if (!kv.Value.Contains(piece)) kv.Value.Add(piece);
                ProbeLog.Line("[装备] " + from.identifier + " 拆出 " + Math.Max(1, piece.unitCount) + " 件：记进备弹 " + AmmoLabel(kv.Key) + " 的登记，不加发数");
                return;
            }
        }
    }





    [HarmonyPatch(typeof(GameItem), "GetSplitItem")]
    internal static class SplitItemPatch
    {
        private static bool _warned;

        private static void Postfix(GameItem __instance, GameItem __result)
        {
            if (NRD.DirectorHost.Native) NRD.TrialFlashSplit.After(__instance, __result);
            try { GameBridge.OnSplit(__instance, __result); }
            catch (Exception e)
            {
                if (_warned) return;
                _warned = true;
                ProbeLog.Line("!! 拆叠后接双击出错: " + e.GetType().Name + ": " + e.Message);
            }
        }

        private static Exception Cleanup(Exception ex)
        {
            if (ex != null) ProbeLog.Line("!! 拆叠补丁装不上（GameItem.GetSplitItem），拆出来的吃喝夜行里双击不了: " + ex.Message);
            return null;
        }
    }
}
