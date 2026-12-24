#if !NR_RELEASE
using System;
using System.Collections.Generic;

namespace NightRun
{





    internal static partial class GameBridge
    {

        private static readonly HashSet<GameItem> _groundThisStep = new HashSet<GameItem>();

        private static readonly HashSet<GameItem> _groundEarlier = new HashSet<GameItem>();
        private static string _groundFail;

        internal static void DevGroundNewSuite() { _groundThisStep.Clear(); _groundEarlier.Clear(); _groundFail = null; }

        internal static void DevGroundNewStep()
        {
            _groundEarlier.UnionWith(_groundThisStep);
            _groundThisStep.Clear();
            _groundFail = null;
        }


        internal static void DevGroundPin(GameItem item) { if (item != null) _groundThisStep.Add(item); }


        internal static string DevTakeGroundFail()
        {
            string s = _groundFail;
            _groundFail = null;
            return s;
        }





        public static bool DevToGround(GameItem item, params GameItem[] keep)
        {
            EmporiumEntry e = EmporiumEntry.Instance;
            if (item == null || e == null || e.afterhourInventory == null) return DevGroundRefuse(item, item == null ? "要放的东西是空的" : "没有外出的地面", "");
            GameInventory ground = e.afterhourInventory;
            if (item.parentInventory == ground) { DevGroundPin(item); return true; }
            LiningArt.ApplyLogged(item, "测试放到地面");
            string before = DevGroundList();
            if (TooBigForGround(item)) return DevGroundRefuse(item, "它比整个地面还大", before);
            if (ground.mayInventoryAddItemFunc != null && !ground.mayInventoryAddItemFunc(item, ground)) return DevGroundRefuse(item, "地面不收它", before);
            var gone = new List<string>();
            int left = GraphUtils.TryAcceptAll(ground, item, -1);
            while (left > 0)
            {
                GameItem victim = DevGroundVictim(item, keep);
                if (victim == null) break;
                gone.Add(DevGroundName(victim));
                _groundEarlier.Remove(victim);
                RunSession.DevEvictFromGround(victim);
                if (victim.parentInventory == ground) break;
                left = GraphUtils.TryAcceptAll(ground, item, -1);
            }
            if (gone.Count > 0) ProbeLog.Line("[地面] 为了放下 " + DevGroundName(item) + "，销毁了 " + gone.Count + " 件：" + string.Join("、", gone.ToArray()));
            if (left > 0) return DevGroundRefuse(item, "能销毁的都销毁了还是放不下", before);
            DevGroundPin(item);
            return true;
        }

        private static bool DevGroundRefuse(GameItem item, string why, string list)
        {
            _groundFail = "地面放不下 " + (item != null ? DevGroundName(item) : "（空）") + "（" + why + "）" + (list != "" ? "；地上有 " + list : "");
            ProbeLog.Line("!! [地面] " + _groundFail);
            return false;
        }

        private static string DevGroundName(GameItem item) { return item.identifier + (item.unitCount > 1 ? "×" + item.unitCount : ""); }

        private static string DevGroundList()
        {
            var names = new List<string>();
            EmporiumEntry e = EmporiumEntry.Instance;
            if (e != null && e.afterhourInventory != null)
                foreach (GameItem it in new List<GameItem>(e.afterhourInventory.childItems))
                    if (it != null) names.Add(DevGroundName(it));
            return names.Count + " 件：" + string.Join("、", names.ToArray());
        }





        private static GameItem DevGroundVictim(GameItem item, GameItem[] keep)
        {

            List<GameItem> ground = DevGroundItems();
            foreach (GameItem it in DevGroundContainers()) if (IsGunItem(it) && !ground.Contains(it)) ground.Add(it);
            var count = new Dictionary<string, int>();
            foreach (GameItem it in ground)
            {
                int n;
                count.TryGetValue(it.identifier, out n);
                count[it.identifier] = n + 1;
            }
            GameItem best = null;
            int bestTier = int.MaxValue;
            foreach (GameItem it in ground)
            {
                if (it == item || _groundThisStep.Contains(it) || (keep != null && Array.IndexOf(keep, it) >= 0)) continue;

                bool longGun = IsGunItem(it) && (it.identifier == "smg" || it.identifier == "shotgun" || it.identifier == "double_barrel_shotgun" || it.identifier == "decker_smg" || it.identifier == "stinger_smg" || !Pistols.Contains(it.identifier));
                if (!longGun && (IsGunItem(it) || IsMeleeItem(it) || IsOurReserve(it.identifier, out _))) continue;
                int tier = longGun ? 4 : _groundEarlier.Contains(it) ? 3 : !KitIds.Contains(it.identifier) ? 0 : count[it.identifier] > 1 ? 1 : 2;
                if (tier < bestTier) { best = it; bestTier = tier; }
            }
            return best;
        }
    }

    internal static partial class DevInspect
    {
        private static string _pendingSuite;


        internal static string KitSuiteNow { get { return DevAutoTest.Active ? DevAutoTest.Suite : Pending ? _pendingSuite : null; } }
    }

    internal static partial class RunSession
    {

        internal static void DevEvictFromGround(GameItem item)
        {
            if (item == null) return;
            _loot.Forget(item);
            _trip.Pulled.Remove(item);
            if (Active && _carried != null && _state != null) DevKeepAp(() => DevDestroy(item));
            else item.Destroy();
        }
    }
}
#endif
