using System;
using NightRun.Rules;

namespace NightRun
{




    internal static partial class RunSession
    {

        internal static void BindMoments()
        {
            if (TripMoments.Unbound().Count == 0) return;
            TripMoments.Bind("remains.place", SetupRemains);
            TripMoments.Bind("upper.chase_hooks", c => ChaseHooks(c.Battle, _rooms.Now.ChaseAnchor));
            TripMoments.Bind("upper.cabinet", c => SyncSecurityCabinet());
            TripMoments.Bind("upper.security_toast", c => SecurityEntered());
            TripMoments.Bind("upper.swipe_toast", c => SwipeRoomEntered(c.Node));
            TripMoments.Bind("remains.settle", SettleRemains);
            foreach (string id in TripMoments.Unbound()) ProbeLog.Line("!! [时机] 没接上：" + id);
        }


        private static void MomentTry(string id, Action act) { ProbeLog.Try(id, () => { DevFail("时机 " + id); act(); }); }


        private static Action<string> MomentMark(string part)
        {
#if NR_RELEASE
            return null;
#else
            return name => RoomMark(part, name);
#endif
        }


        private static TripCtx StayCtx(TripCtx c, LegEnd stay)
        {
            c.Corridor = stay != LegEnd.None;
            if (c.Corridor && _move.Amb != null) c.Stay = stay == LegEnd.A ? _move.Amb.A : _move.Amb.B;
            return c;
        }





        private static TripCtx MomentCtx(RouteNode n, Battle b, string part)
        {
            return new TripCtx(_route, Cfg)
            {
                Host = new MapDeals(n),
                Node = n, Battle = b, Masked = b != null ? b.Masked : HeadscarfNow() > 0, LogTo = s => ProbeLog.Line(s), TryIt = MomentTry, MarkTo = MomentMark(part), FactionName = Aftermath.FactionName,
            };
        }
    }
}
