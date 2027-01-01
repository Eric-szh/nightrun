using System;
using System.Collections.Generic;
using NightRun.Rules;

namespace NightRun
{






    internal static class GoneGoods
    {

        private const string SureId = "bandage_item";

        internal static void Hook()
        {
            ModHook.OnGameLoadedLate += Check;
            ModHook.OnNewGameStarted += OnNewGame;
        }

        private static void OnNewGame(string scenario) { Check(); }

        internal static void Check() { ProbeLog.Try("掉落名单里游戏没有的物品", Look); }

        private static void Look()
        {
            if (!GameBridge.HasItem(SureId)) { ProbeLog.Line("!! [掉落] 物品目录里连 " + SureId + " 都查不到，这次不核对掉落名单"); return; }
            List<string> gone = LootGone.Names().FindAll(id => !GameBridge.CanMake(id));
            gone.Sort(StringComparer.Ordinal);
            HashSet<string> had = new HashSet<string>(LootGone.Names().FindAll(LootGone.Has));
            if (!LootGone.Set(gone)) return;
            foreach (string id in gone) ProbeLog.Line("[掉落] 游戏里没有 " + id + "：不进掉落，它那一份按比例分给同一档别的；存着的踩点里有也去掉");
            foreach (string tier in LootGone.EmptyTiers()) ProbeLog.Line("!! [掉落] 整档都没有了：" + tier + "，抽到时跳过，用隔壁有货的一档");
            if (gone.Count == 0) ProbeLog.Line("[掉落] 掉落名单里的物品游戏里又都有了");


            foreach (string site in ModItems.LootTables)
                foreach (string id in gone)
                    if (!had.Contains(id) && SiteLoot.Tables[site].Lists(id)) ModHelper.RemoveLootEntry(NightRunMod.Id, site, id);
        }
    }

    internal static partial class GameBridge
    {
        private static readonly HashSet<string> _notMade = new HashSet<string>();


        internal static bool CanMake(string id)
        {
            switch (id)
            {
                case null: return false;
                case Challenge.BrokenAlarm: return HasItem("security_alarm");
                case Challenge.BrokenFurnace: return HasItem("furnace");
                case Challenge.BrokenMoistureFarm: return HasItem("moisture_farm");
                case SiteLoot.WaterBottle: return HasItem("bottled_water");
                case SiteLoot.UsedCasingLoot: return !CasingMissing(id);
                case PredecessorRemains.WornLiningId:
                case ModItems.AmmoCarton:
                case UpperWine.Aged:
                case UpperWine.Cellar: return true;
            }
            return HasItem(AmmoDefs.Resolve(id, HasItem)) || PreBuiltItemHelper.preBuiltItems.ContainsKey(id);
        }


        internal static GameItem SpawnPlain(string id) { return CanMake(id) ? Honest(ModHelper.SpawnItem(Fallback101(id))) : NotMade(id); }


        private static GameItem NotMade(string id)
        {
            if (_notMade.Add(id ?? "")) ProbeLog.Line("[生成] 游戏里没有 " + id + "，这一件不出");
            return null;
        }
    }
}
