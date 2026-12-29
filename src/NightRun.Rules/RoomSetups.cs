using System;

namespace NightRun.Rules
{




    public static class RoomSetups
    {




        public static void Fill(Route r, RouteNode n, RoomSetup s, RulesConfig c, Action<RoomSetup> corridor = null, bool preview = false,
            Action<string, Action> tryIt = null, Action<string> mark = null, Action<string> log = null)
        {
            Action<string, Action> guard = tryIt ?? ((id, act) => act());

            guard("交给房间的警报", () => Alarms.Setup(r, n, s, c));

            guard("交给房间的今晚情况", () =>
            {
                Tonight.Setup(r, n, s);
                Challenge.Setup(r, n, s);
                LayoutParts.Setup(r, n, s);
                StandingPeople.Place(r, n, s);
                LockedBoxes.FromLayout(n, s);
            });
            if (mark != null) mark("房间设置");
            if (corridor != null)
            {
                guard("改房间设置", () => corridor(s));
                if (mark != null) mark("过道改设置");
            }
            if (Sites.ZoneOf(r.SiteId, n).Needs != true) RoomRulesState.On(s).NoNeeds = true;
            TripMoments.RoomSetup.Run(new TripCtx(r, c) { Node = n, Corridor = n != null && n.IsCorridor, Setup = s, Preview = preview, TryIt = tryIt, MarkTo = mark, LogTo = log });

            var trip = new TripNumbers(r.States, r.SiteId, r.Facts);
            s.Trip = preview ? trip.Scratch() : trip;
        }
    }





    public static class LayoutParts
    {

        public static void Assign(Route r, RulesConfig c)
        {
            if (r == null) return;
            foreach (RouteNode n in r.Nodes) n.MachinePhases = n.Layout == null ? null : Cartel.RollPhases(n.Layout, n.PlaceSeed, c);
        }

        public static void Setup(Route r, RouteNode node, RoomSetup s)
        {
            if (s == null) return;
            if (node != null && node.Layout != null) { s.Switches = node.Layout.Switches; s.SendHome = node.Layout.SendHome; s.Ground = node.Layout.Ground; s.GuardAt = node.Layout.GuardAt; s.Locals = node.Layout.Locals; }
            if (node != null) s.MachinePhases = node.MachinePhases;
            s.TonightHigh = r != null && r.Tonight == TonightKind.Testing && Tonight.At(TonightKind.Testing, r.SiteId) && (node == null || !node.Boss);
            if (node != null) { s.ShutterPhases = node.ShutterPhases; s.LedgerSpawns = node.LedgerSpawns; }
            if (node != null && node.PlaceSeed != 0) s.GunSeed = Placements.Mix(node.PlaceSeed, 0x47554E504943UL);
        }
    }
}
