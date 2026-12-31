using System;
using System.Collections.Generic;
using NightRun.Rules;

namespace NightRun
{













    internal static partial class GameBridge
    {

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
                    AmmoDef d = AmmoDefs.Of(id);
                    if (d != null && d.LoadAs != null) { if (!ReplaceOldAmmo(it, d.LoadAs)) failed++; else if (d.Reserve) shells++; else grenades++; }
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
            if (!IsOurReserve(it.identifier, out key) || !AmmoKeyOf(it, out key) || !RoundsLeft(it, out left, out max)) return false;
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
            int units = Math.Max(1, old.unitCount), left, max, done = 0;
            bool partial = RoundsLeft(old, out left, out max) && left < max;
            GameItem first = null;
            for (; done < units; done++)
            {
                GameItem fresh = SpawnById(newId);
                if (fresh == null) break;
                if (partial && done == units - 1)
                {
                    int per = PerItemOf(fresh), now = RescaleRounds(left, max, per);
                    if (now < per)
                    {
                        UseCountHelper.InitUseCountItem(fresh, per, false, true, false, 0, 0);
                        UseCountHelper.SetCurrentUseCount(fresh, now);
                    }
                }
                if (!PutInStore(fresh, "[读档换弹药]", "旧的留着，下次读档再换")) break;
                if (done == 0) first = fresh;
            }
            ProbeLog.Line("[读档换弹药] " + old.identifier + " ×" + units + (partial ? "（剩 " + left + "/" + max + "）" : "") + " → " + newId + (done < units ? "，只换成 " + done + " 件，剩下的留着" : ""));
            if (done < units) { if (done > 0) old.SetUnitCount(units - done); return false; }
            TakePlaceOf(old, first);
            return true;
        }


        private static bool ReplaceOldCasing(GameItem old)
        {
            if (!DirectoryMaster.Has<GameItem>(Abilities.UsedCasing10)) { NoteNoTarget(old, Abilities.UsedCasing10); return false; }
            int n = CasingRounds(old) * Math.Max(1, old.unitCount);
            int handfuls = Math.Max(1, (n + Abilities.CasingsPerHandful - 1) / Abilities.CasingsPerHandful), left = handfuls, made = 0;
            GameItem first = null;
            while (left > 0)
            {
                GameItem fresh = SpawnById(Abilities.UsedCasing10);
                if (fresh == null) break;
                int put = Math.Min(Abilities.UsedCasingUses, left);
                SetReloadUses(fresh, put);
                if (!PutInStore(fresh, "[读档换弹药]", "旧的留着，下次读档再换")) break;
                if (made == 0) first = fresh;
                left -= put;
                made++;
            }
            ProbeLog.Line("[读档换弹药] " + old.identifier + " " + n + " 枚 → " + Abilities.UsedCasing10 + " " + (handfuls - left) + " 把（" + made + " 件）" + (left > 0 ? "，还有 " + left + " 把没换成，留着" : ""));
            if (left > 0) { if (made > 0) old.SetUnitCount((left * Abilities.CasingsPerHandful + CasingRounds(old) - 1) / CasingRounds(old)); return false; }
            TakePlaceOf(old, first);
            return true;
        }


        internal static void SetReloadUses(GameItem item, int n)
        {
            if (item == null) return;
            int left, max;
            if (RoundsLeft(item, out left, out max)) n = Math.Min(n, max);
            UseCountHelper.SetCurrentUseCount(item, Math.Max(1, n));
            AmmoPressHelper.RefreshComponentValue(item);
        }





        internal static bool PutInStore(GameItem fresh, string who, string then)
        {
            GraphUtils.EmporiumTryAdd(fresh);
            if (fresh.parentInventory != null && fresh.parentInventory == (GameInventory)EmporiumEntry.Instance.frontInvinvElement)
            {
                ProbeLog.Line(who + " 店里只剩前台柜台放得下 " + fresh.identifier + "，睡觉、出门会清掉，" + then);
                fresh.Destroy();
                return false;
            }
            if (fresh.parentInventory != null || fresh.unitCount <= 0) return true;
            ProbeLog.Line(who + " 店里放不下 " + fresh.identifier + "，" + then);
            return false;
        }





        private static void TakePlaceOf(GameItem old, GameItem first)
        {
            if (first != null && first.parentInventory != null && old.parentInventory != null && !(SameFootprint(first, old) && GraphUtils.SwapItemsInPlace(first, old)))
                ProbeLog.Line("[读档换弹药] " + first.identifier + " 没能放回 " + old.identifier + " 原来的位置，留在店里");
            old.Destroy();
        }

        private static readonly HashSet<string> _noTargetLogged = new HashSet<string>();

        private static void NoteNoTarget(GameItem old, string newId)
        {
            if (_noTargetLogged.Add(newId))
                ProbeLog.Line("[读档换弹药] 原版没有 " + newId + "（游戏不是 1.0.1？），" + old.identifier + " 留着不换");
        }
    }
}
