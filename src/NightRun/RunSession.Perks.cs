using System.Collections.Generic;
using NightRun.Rules;

namespace NightRun
{

    internal static partial class RunSession
    {

        private static string _summaryCut;
        private static bool _shedBag, _summaryShed;


        private static List<GameItem> CarriedRoots()
        {
            var roots = new List<GameItem>();
            List<GameItem> items = EmporiumEntry.Instance != null ? EmporiumEntry.Instance.GetAllAfterhourOwnedItems() : null;
            if (items != null) roots.AddRange(items);
            roots.AddRange(GearWindow.Items());
            if (TrashWindow.Item != null) roots.Add(TrashWindow.Item);
            foreach (GameItem it in _groundRooms.All()) if (GroundStashed(it)) roots.Add(it);
            roots.AddRange(_loot);
            return roots;
        }


        private static void KeepKeepsakes()
        {
            Keepsake.SendHome(CarriedRoots(), "倒下没投保", ForgetStashedLoot);
        }


        private static void ShedOut(Battle b, bool corridor)
        {
            ProbeLog.Line("[特质] 金蝉脱壳：第 " + b.Round + " 回合丢下背包撤离" + (corridor ? "（过道房）" : ""));
            if (corridor) { _amb = null; _node = null; RouteMap.ClearHalt(); }
            else
            {
                if (b.ObjectiveDone && !_node.Done) { _node.Done = true; _roomsDone++; }
                ProbeLog.Try("记难关房打通过", () => NoteBossCleared(b));
            }
            _shedBag = true;
            FinishRun(false);
        }





        private static void LeaveBackpack()
        {
            EmporiumEntry entry = EmporiumEntry.Instance;
            if (entry == null) return;
            GameItem bag = entry.afterhourPocketSlotInvBackpack != null ? entry.afterhourPocketSlotInvBackpack.childItem : null;
            if (bag == null && entry.selectedBackpack != null && GameBridge.StillHere(entry.selectedBackpack)) bag = entry.selectedBackpack;
            if (bag == null) { ProbeLog.Line("[特质] 金蝉脱壳：没有背包可丢"); return; }
            Keepsake.SendHome(new[] { bag }, "金蝉脱壳", ForgetStashedLoot);
            var all = new List<GameItem>();
            foreach (GameItem g in GameBridge.SelfAndKids(bag, "金蝉脱壳：背包里的")) if (g != null && g != bag && !all.Contains(g)) all.Add(g);
            all.Reverse();
            all.Add(bag);
            foreach (GameItem item in all)
            {
                KeyValuePair<long, int> theft;
                if (_loot.Remove(item) && _boxTheft.TryGetValue(item, out theft))
                {
                    _stolenValue = System.Math.Max(0, _stolenValue - theft.Key);
                    _hotCount = System.Math.Max(0, _hotCount - theft.Value);
                }
                ForgetStashedLoot(item);
            }
            int lost = 0;
            foreach (GameItem item in all)
            {
                string id = "?";
                try { id = item.identifier; item.Destroy(); lost++; ProbeLog.Line("[特质] 金蝉脱壳：留下 " + id); }
                catch (System.Exception e) { ProbeLog.Line("[特质] 金蝉脱壳：销毁 " + id + " 时出错（多半是它的容器已经先没了）: " + e.GetType().Name); }
            }
            ProbeLog.Line("[特质] 金蝉脱壳：一共留下 " + lost + " 件");
        }


        private static void SettleDayPerks(bool down)
        {
            if (Perks.Has(Perks.SoftHeart) && _incidents.Exists(i => i.Kind == IncidentKind.Killed)) Perks.PunishSoftHeartTomorrow();
            bool entered = _roomsDone > 0 || (_route != null && _route.Current >= 0);

            if (Perks.Has(Perks.Itchy) && !down && entered && !_incidents.Exists(i => i.Kind != IncidentKind.FledHurt)) Perks.PunishItchyTomorrow();
        }





        private static void TakeCut()
        {
            if (!Perks.Has(Perks.Cut)) return;
            GameItem best = null;
            long bestValue = -1;
            foreach (GameItem item in _loot)
            {
                if (item == null || !GameBridge.StillHere(item)) continue;
                long v = item.unitValue * System.Math.Max(1, item.unitCount);
                if (v > bestValue) { best = item; bestValue = v; }
            }
            if (best == null) { ProbeLog.Line("[特质] 有人抽成：这一趟没有带得回的货"); return; }
            string id = best.identifier, name = HomeReturn.NameOf(best);
            if (best.IsTag("CONTAINER_TAG") || best.IsTag("BACKPACK_TAG"))
                foreach (GameItem c in GameBridge.Kids(best, "有人抽成：箱包里的"))
                    if (c != null && ParentOf(c) == best) ModHelper.MoveItemToAfterhours(c);
            KeyValuePair<long, int> theft;
            if (_boxTheft.TryGetValue(best, out theft)) _hotCount = System.Math.Max(0, _hotCount - theft.Value);
            _loot.Remove(best);
            best.Destroy();
            _summaryCut = name;
            ProbeLog.Line("[特质] 有人抽成：拿走 " + id + "（" + name + "，值 " + bestValue + "）");
        }

#if !NR_RELEASE

        internal static void DevLootAdd(GameItem item) { if (item != null) _loot.Add(item); }


        internal static int DevKeepIncidents()
        {
            if (_battle == null) return -1;
            List<Incident> done = _battle.Incidents();
            _incidents.AddRange(done);
            return done.Count;
        }
#endif
    }
}
