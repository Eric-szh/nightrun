using System.Collections.Generic;
using NightRun.Rules;

namespace NightRun
{





    internal static class TransitNotice
    {
        private const string EventId = "nightrun.closed_tonight";

        private static string _last;


        public static void Register(string locationId)
        {
            ModHelper.AddAfterhourEvent(NightRunMod.Id, EventId, locationId,
                title: () => Loc.T("nightrun.board.closed_tag"),
                durationDays: 1,
                description: () => Names() + "\n",
                tone: AfterhourEventTone.Mixed);
        }


        public static void Sync()
        {
            if (PlayerStore.Instance == null || StoreStation.Instance == null) return;
            string names = Names();
            if (names.Length > 0) ModHelper.StartAfterhourEvent(EventId);
            else ModHelper.EndAfterhourEvent(EventId);
            if (names == _last) return;
            _last = names;
            ProbeLog.Line("[交通图] 今晚不开放：" + (names.Length > 0 ? names : "无"));
        }

        private static string Names()
        {
            return string.Join(Loc.T("nightrun.run.list_sep"), TargetBoard.ClosedNames().ToArray());
        }
    }
}
