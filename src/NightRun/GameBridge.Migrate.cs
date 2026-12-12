using System;
using System.Collections.Generic;
using NightRun.Rules;

namespace NightRun
{












    internal static partial class GameBridge
    {
        internal const string OrigShotgunAmmo = "shotgun_ammo";
        internal const string OrigGrenadeAmmo = "grenade_ammo";
        internal const string OrigUsedCasing10 = "used_casing_10";


        internal const int UsedCasingUses = 10;

        internal const int CasingsPerHandful = 10;


        internal static void MigrateOldAmmo()
        {
            EmporiumEntry e = EmporiumEntry.Instance;
            if (e == null) return;
            List<GameItem> all = e.GetAllItems();
            if (all == null) return;
            var snapshot = new List<GameItem>(all);
            int legacy = 0, shells = 0, grenades = 0, casings = 0, failed = 0;
            foreach (GameItem it in snapshot)
            {
                if (it == null || string.IsNullOrEmpty(it.identifier)) continue;
                try
                {
                    string id = it.identifier;
                    if (id == ModItems.Ammo12) { if (ReplaceOldAmmo(it, OrigShotgunAmmo)) shells++; else failed++; }
                    else if (id == ModItems.Grenade25) { if (ReplaceOldAmmo(it, OrigGrenadeAmmo)) grenades++; else failed++; }
                    else if (id == ModItems.Casing) { if (ReplaceOldCasing(it)) casings++; else failed++; }
                    else if (RescaleLegacyAmmo(it)) legacy++;
                }
                catch (Exception ex)
                {
                    failed++;
                    ProbeLog.Line("!! [读档换弹药] " + it.identifier + "（uniqueId " + it.uniqueId + "）出错：" + ex.GetType().Name + ": " + ex.Message);
                }
            }
            if (legacy + shells + grenades + casings + failed > 0)
                ProbeLog.Line("[读档换弹药] 老的一件 50 发折成按口径的发数 " + legacy + " 件；12 号换原版 " + shells + " 件；25 毫米榴弹换原版 " + grenades + " 件；弹壳换原版旧 10 毫米弹壳 " + casings + " 件；没换成 " + failed + " 件");
        }


        internal static int RescaleRounds(int oldLeft, int oldMax, int per)
        {
            if (oldMax <= 0 || oldLeft >= oldMax) return per;
            int n = (int)(((long)Math.Max(0, oldLeft) * per + oldMax - 1) / oldMax);
            return Math.Max(1, Math.Min(per, n));
        }





        private static bool RescaleLegacyAmmo(GameItem it)
        {
            int key, left, max;
            if (!Ammo.ContainsKey(it.identifier) || !AmmoKeyOf(it, out key) || !RoundsLeft(it, out left, out max)) return false;
            int legacy = (RunSession.Config ?? DefaultCfg).AmmoRoundsPerItem, per = PerItemOf(it);
            if (max != legacy || per == legacy) return false;
            int now = RescaleRounds(left, max, per);
            UseCountHelper.InitUseCountItem(it, per, false, true, false, 0, 0);
            UseCountHelper.SetCurrentUseCount(it, now);
            ProbeLog.Line("[读档换弹药] " + it.identifier + "（uniqueId " + it.uniqueId + "）" + left + "/" + max + " → " + now + "/" + per);
            return true;
        }


        private static bool ReplaceOldAmmo(GameItem old, string newId)
        {
            if (!DirectoryMaster.Has<GameItem>(newId)) { NoteNoTarget(old, newId); return false; }
            int units = Math.Max(1, old.unitCount), left, max;
            bool partial = RoundsLeft(old, out left, out max) && left < max;
            bool ok = true;
            for (int i = 0; i < units; i++)
            {
                GameItem fresh = SpawnById(newId);
                if (fresh == null) { ok = false; break; }
                if (partial && i == 0)
                {
                    int per = PerItemOf(fresh), now = RescaleRounds(left, max, per);
                    if (now < per)
                    {
                        UseCountHelper.InitUseCountItem(fresh, per, false, true, false, 0, 0);
                        UseCountHelper.SetCurrentUseCount(fresh, now);
                    }
                }
                PutWhereOldWas(old, fresh, i == 0);
            }
            ProbeLog.Line("[读档换弹药] " + old.identifier + " ×" + units + (partial ? "（剩 " + left + "/" + max + "）" : "") + " → " + newId);
            old.Destroy();
            return ok;
        }


        private static bool ReplaceOldCasing(GameItem old)
        {
            if (!DirectoryMaster.Has<GameItem>(OrigUsedCasing10)) { NoteNoTarget(old, OrigUsedCasing10); return false; }
            int n = CasingRounds(old) * Math.Max(1, old.unitCount);
            int handfuls = Math.Max(1, (n + CasingsPerHandful - 1) / CasingsPerHandful), left = handfuls, made = 0;
            while (left > 0)
            {
                GameItem fresh = SpawnById(OrigUsedCasing10);
                if (fresh == null) break;
                int put = Math.Min(UsedCasingUses, left);
                SetReloadUses(fresh, put);
                PutWhereOldWas(old, fresh, made == 0);
                left -= put;
                made++;
            }
            ProbeLog.Line("[读档换弹药] " + old.identifier + " " + n + " 枚 → " + OrigUsedCasing10 + " " + handfuls + " 把（" + made + " 件）");
            old.Destroy();
            return left == 0;
        }


        internal static void SetReloadUses(GameItem item, int n)
        {
            if (item == null) return;
            int left, max;
            if (RoundsLeft(item, out left, out max)) n = Math.Min(n, max);
            UseCountHelper.SetCurrentUseCount(item, Math.Max(1, n));
            AmmoPressHelper.RefreshComponentValue(item);
        }


        private static void PutWhereOldWas(GameItem old, GameItem fresh, bool first)
        {
            GraphUtils.EmporiumTryAdd(fresh);
            if (fresh.parentInventory == null) { GraphUtils.DestroyIfUnplaced(fresh, "nightrun.migrate"); ProbeLog.Line("!! [读档换弹药] 店里放不下 " + fresh.identifier + "，没了"); return; }
            if (!first || old.parentInventory == null) return;
            if (!GraphUtils.SwapItemsInPlace(fresh, old))
                ProbeLog.Line("[读档换弹药] " + fresh.identifier + " 没能放回 " + old.identifier + " 原来的位置，留在店里");
        }

        private static readonly HashSet<string> _noTargetLogged = new HashSet<string>();

        private static void NoteNoTarget(GameItem old, string newId)
        {
            if (_noTargetLogged.Add(newId))
                ProbeLog.Line("[读档换弹药] 原版没有 " + newId + "（游戏不是 1.0.1？），" + old.identifier + " 留着不换");
        }
    }
}
