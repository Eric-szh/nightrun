using System;
using System.Collections.Generic;
using NightRun.Rules;

namespace NightRun
{









    internal static class Aftermath
    {
        public const string InsuranceUpgradeId = "nightrun.insurance";







        public static void RegisterInsurance(RulesConfig cfg)
        {




            NetworkUpgrade existing = ModHelper.GetNetworkUpgrade(InsuranceUpgradeId);
            string before = existing == null
                ? "存档里还没有这一条"
                : "存档里已有这一条（" + (existing.IsUnlocked() ? "已开通" : "未开通") + "）";
            ModHelper.AddNetworkUpgrade(
                NightRunMod.Id,
                InsuranceUpgradeId,
                cfg.InsuranceUnlockCost,

                "nightrun",
                () => Loc.T("nightrun.insure.title"),
                () => Loc.T("nightrun.insure.desc", cfg.InsuranceValueDivisor, cfg.InsuranceBaseFee),
                () =>
                {
                    ProbeLog.Line("[保险] 在人脉面板里开通了夜行保险");
                    ProbeLog.Flush();
                },
                subtitleLabel: () => Loc.T("nightrun.insure.subtitle"));
            NetworkUpgrade after = ModHelper.GetNetworkUpgrade(InsuranceUpgradeId);
            ProbeLog.Line("[保险] 已往人脉面板里登记了\"夜行保险\"定义，开通价 " + cfg.InsuranceUnlockCost
                + "；登记前" + before + "，登记后存档里" + (after == null ? "没有" : "有") + "这一条"
                + (after != null ? "（" + (after.IsUnlocked() ? "已开通" : "未开通") + "）" : "")
                + "；InsuranceUnlocked()=" + InsuranceUnlocked());
        }

        public static bool InsuranceUnlocked()
        {
            return ModHelper.IsNetworkUpgradeUnlocked(InsuranceUpgradeId);
        }



        public const string UpperUpgradeId = "nightrun.upper_storage";


        public static void RegisterUpperStorage(RulesConfig cfg)
        {
            ModHelper.AddNetworkUpgrade(
                NightRunMod.Id,
                UpperUpgradeId,
                cfg.UpperStorageUnlockCost,
                "nightrun",
                () => Loc.T("nightrun.insure.upper_title"),
                () => Loc.T("nightrun.insure.upper_desc"),
                () =>
                {
                    ProbeLog.Line("[门槛] 在人脉面板里开通了上层区储藏室");
                    TargetBoard.ForgetTonight();
                    ProbeLog.Flush();
                },
                iconKey: NightRunMod.Id + ":nr_net_upper",
                subtitleLabel: () => Loc.T("nightrun.insure.subtitle"));
            ProbeLog.Line("[门槛] 已往人脉面板里登记了\"上层区储藏室\"，开通价 " + cfg.UpperStorageUnlockCost
                + "；" + (ModHelper.IsNetworkUpgradeUnlocked(UpperUpgradeId) ? "已开通" : "未开通"));
        }


        internal static bool DevUpperReal = false;

        public static bool UpperUnlocked()
        {
            if (NightRunMod.Dev && !DevUpperReal && (DevAutoTest.Active || DevInspect.Running)) return true;
            return ModHelper.IsNetworkUpgradeUnlocked(UpperUpgradeId);
        }



        private static bool HasPerk(string id)
        {
            PlayerStore store = PlayerStore.Instance;
            if (store == null || store.startingPerks == null) return false;
            foreach (StartingPerk p in store.startingPerks)
                if (p != null && p.id == id) return true;
            return false;
        }


        public static long CarriedValue()
        {
            List<GameItem> items = GameBridge.CarriedOwned();
            if (items == null) return 0;

            var all = new List<GameItem>(items);
            all.AddRange(GearWindow.Items());
            HashSet<GameItem> keep = Keepsake.WithAttached(all);
            long total = 0;
            foreach (GameItem item in items)
                if (item != null && !keep.Contains(item)) total += item.unitValue * Math.Max(1, item.unitCount);
            foreach (GameItem item in GearWindow.Items())
                if (item != null && !keep.Contains(item)) total += item.unitValue * Math.Max(1, item.unitCount);
            return total;
        }

        public static int Fee(RulesConfig cfg)
        {
            return Economy.InsuranceFee(CarriedValue(), HasPerk("wild_favorite"), HasPerk("wild_bad_side"), cfg);
        }

        public static bool CanPay(int amount)
        {
            return PlayerStore.Instance != null && PlayerStore.Instance.CanPay(amount);
        }


        public static bool PayFee(int amount)
        {
            if (!CanPay(amount)) return false;
            int before = PlayerStore.Instance.GetCash();
            PlayerStore.Instance.PayMoney(amount, true);
            ProbeLog.Line("[保险] 付保费 " + amount + "，现金 " + before + " → " + PlayerStore.Instance.GetCash());
            return true;
        }









        public static int LoseCarried()
        {
            EmporiumEntry entry = EmporiumEntry.Instance;
            List<GameItem> items = entry != null ? GameBridge.CarriedOwned() : null;
            if (items == null) return 0;

            GameItem bag = entry.afterhourPocketSlotInvBackpack != null ? entry.afterhourPocketSlotInvBackpack.childItem : null;
            if (bag == null) bag = entry.selectedBackpack;
            int lost = 0;

            var all = new List<GameItem>(items);
            all.AddRange(GearWindow.Items());

            if (TrashWindow.Item != null && !all.Contains(TrashWindow.Item)) all.Add(TrashWindow.Item);
            all.Remove(bag);
            if (bag != null) all.Add(bag);

            var origins = new Dictionary<GameItem, string>();
            foreach (GameItem item in all)
                if (item != null) { string o = null; ProbeLog.Try("倒下：查来历", () => o = GameBridge.OriginOf(item)); origins[item] = o ?? "来历读不到"; }
            foreach (GameItem item in all)
            {
                if (item == null) continue;
                string what = item.identifier;
                try
                {
                    item.Destroy();
                    lost++;
                    ProbeLog.Line("[倒下] 丢了 " + what + "（uniqueId " + item.uniqueId + "，" + origins[item] + "）");
                }
                catch (Exception e)
                {
                    ProbeLog.Line("[倒下] 销毁 " + what + " 时出错（多半是它的容器已经先没了）: " + e.GetType().Name);
                }
            }
            return lost;
        }



        private static string FactionConst(string key)
        {
            switch (key)
            {
                case Factions.Lower: return StoreReputation.FACTION_LOWER_LEVEL;
                case Factions.Upper: return StoreReputation.FACTION_UPPER_LEVEL;
                case Factions.Security: return StoreReputation.FACTION_SECURITY;
                case Factions.BlackMarket: return StoreReputation.FACTION_BLACK_MARKET;
                case Factions.Revolution: return StoreReputation.FACTION_REVOLUTION;
                default: return null;
            }
        }

        public static string FactionName(string key)
        {
            switch (key)
            {
                case Factions.Lower: return Loc.T("nightrun.faction.lower");
                case Factions.Upper: return Loc.T("nightrun.faction.upper");
                case Factions.Security: return Loc.T("nightrun.faction.security");
                case Factions.BlackMarket: return Loc.T("nightrun.faction.black_market");
                case Factions.Revolution: return Loc.T("nightrun.faction.revolution");
                default: return key;
            }
        }








        public static Dictionary<string, int> ApplyReputation(Dictionary<string, int> changes, RulesConfig cfg, Dictionary<string, int> refused)
        {
            var applied = new Dictionary<string, int>();
            foreach (KeyValuePair<string, int> kv in changes)
            {
                string faction = FactionConst(kv.Key);
                if (faction == null || kv.Value == 0) continue;
                StoreReputation rep = StoreReputation.GetStoreReputation(faction);
                if (rep == null) { ProbeLog.Line("[声望] 存档里没有 " + kv.Key + " 这个派系的记录，跳过"); continue; }
                int before = rep.GetReputation(), delta = kv.Value;
                if (delta < 0 && before + delta < cfg.RepFloor) delta = Math.Min(0, cfg.RepFloor - before);

                double was = rep.GetReputationExact();
                if (delta != 0) StoreReputation.ModReputationRaw(faction, delta, true);
                double now = rep.GetReputationExact();
                int actual = (int)Math.Round(now - was);
                applied[kv.Key] = actual;

                bool atEnd = Math.Abs(now) >= 199.99;
                if (actual != delta && !atEnd) refused[kv.Key] = delta;
                ProbeLog.Line("[声望] " + FactionName(kv.Key) + " " + was.ToString("0.##") + " → " + now.ToString("0.##") + "（应该变 " + kv.Value + "，实际变 " + actual
                    + (actual == kv.Value ? "" : delta != kv.Value && actual == delta ? "，被 mod 的下限截短" : atEnd ? "，被原版的上下限截短" : "，没按这个数变（别的 mod 改了声望？）") + "）");
            }
            return applied;
        }











        public static int ApplyWounds(int points, bool stable)
        {
            PlayerStore store = PlayerStore.Instance;
            if (store == null || store.healthData == null) return -1;
            HealthData h = store.healthData;
            if (points <= 0) return h.woundState;
            int before = h.woundState;
            h.woundState = before + points;
            h.isWoundedFresh = true;
            h.isWoundStable = stable;
            ProbeLog.Line("[伤势] 原版伤势值 " + before + " → " + h.woundState + "（大于 " + HealthData.SERIOUS_WOUND_THRESHOLD
                + " 出不了门），伤口标成" + (stable ? "已稳定（带回了外科手术工具套装）" : "未稳定"));
            return h.woundState;
        }

        public static int WoundThreshold { get { return HealthData.SERIOUS_WOUND_THRESHOLD; } }


        public static void DevClearWounds()
        {
            PlayerStore store = PlayerStore.Instance;
            if (store == null || store.healthData == null) return;
            HealthData h = store.healthData;
            ProbeLog.Line("[伤势] 开发清零：原版伤势值 " + h.woundState + " → 0");
            h.woundState = 0;
            h.isWoundedFresh = false;
            h.isWoundStable = true;
        }


















        public static int PayBounty(int heads, int perHead, out int each)
        {
            each = -1;
            PlayerStore store = PlayerStore.Instance;
            if (store == null || heads <= 0 || perHead <= 0) return 0;
            List<int> amounts = BountyAmounts(heads, perHead);
            int total = 0;
            foreach (int a in amounts) total += a;
            each = SameAmount(amounts);
            int before = store.GetCash();
            if (total > 0) store.ModCash(total, true);
            ProbeLog.Line("[赏金] 小偷 " + heads + " 名，每名 " + perHead + "，过开局特质后共 " + total + "（" + string.Join("、", amounts.ConvertAll(a => a.ToString()).ToArray())
                + "）；现金 " + before + " → " + store.GetCash() + (heads == 1 ? "；弹原版到账提示" : "；两名以上不弹原版到账提示（那句只说一名）"));
            if (heads != 1) return total;
            try
            {
                Toast.Info(LocHelper.GetLocalizedMechanic("mech_report_thief_body", new object[] { total }));
            }
            catch (Exception e)
            {
                ProbeLog.Line("!! [赏金] 弹提示出错（钱已入账）：" + e.GetType().Name + ": " + e.Message);
            }
            return total;
        }


        public static List<int> BountyAmounts(int heads, int perHead)
        {
            var list = new List<int>();
            for (int i = 0; i < heads; i++)
                list.Add(StartingPerkContent.HandleReportRewardModelCitizen(StartingPerkContent.HandleReportRewardConvict(perHead)));
            return list;
        }


        public static int SameAmount(List<int> amounts)
        {
            if (amounts == null || amounts.Count == 0) return -1;
            foreach (int a in amounts) if (a != amounts[0]) return -1;
            return amounts[0];
        }
    }
}
