using System.Collections.Generic;
using NightRun.Rules;

namespace NightRun
{

    internal static partial class RunSession
    {

        private static bool CutSpill(GameItem item)
        {
            GameInventory was = item.parentInventory;
            ModHelper.MoveItemToAfterhours(item);
            return item.parentInventory != was;
        }


        private static void SettleDayPerks(bool down)
        {
            if (Perks.Has(Perks.SoftHeart) && _trip.Incidents.Exists(i => i.Kind == IncidentKind.Killed)) Perks.PunishSoftHeartTomorrow();
            bool entered = _trip.RoomsDone > 0 || (_route != null && _route.Current >= 0);

            if (Perks.Has(Perks.Itchy) && !down && entered && !_trip.Incidents.Exists(i => i.Kind != IncidentKind.FledHurt)) Perks.PunishItchyTomorrow();
        }

#if !NR_RELEASE

        internal static void DevLootAdd(GameItem item) { if (item != null) _loot.Take(item); }


        internal static int DevKeepIncidents()
        {
            if (_battle == null) return -1;
            List<Incident> done = _battle.Incidents();
            _trip.Incidents.AddRange(done);
            return done.Count;
        }
#endif
    }
}
