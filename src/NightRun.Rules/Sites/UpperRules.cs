#pragma warning disable CS0618
using System.Collections.Generic;

namespace NightRun.Rules
{




    public sealed class GateTrip : TripState
    {

        public int CardsSwiped;

        public int SecurityRoom = -1;

        public bool SecurityDropped;

        public readonly List<ChaserSquad> Squads = new List<ChaserSquad>();
        public int SquadSeq;

        public ChasePlan Fight;

        public readonly SortedSet<int> SwipeToasted = new SortedSet<int>();

        public override string Id { get { return "upper.gates"; } }
        public override void Visit(RecVisitor v)
        {
            CardsSwiped = v.I("CardsSwiped", CardsSwiped);
            SecurityRoom = v.I("SecurityRoom", SecurityRoom);
            SecurityDropped = v.B("SecurityDropped", SecurityDropped);
            v.S("Squads", Chasers.ToText(this));
            v.B("Fight", Fight != null);
            v.S("SwipeToasted", string.Join(",", SwipeToasted));
        }


        public static GateTrip Of(Route r) { return r != null && r.Net ? r.State<GateTrip>() : null; }


        public static bool On(Route r) { return Of(r) != null; }
        public static int SwipedOf(Route r) { GateTrip t = Of(r); return t != null ? t.CardsSwiped : 0; }
        public static int SecurityRoomOf(Route r) { GateTrip t = Of(r); return t != null ? t.SecurityRoom : -1; }
        public static bool DroppedOf(Route r) { GateTrip t = Of(r); return t != null && t.SecurityDropped; }

        public static List<ChaserSquad> SquadsOf(Route r) { GateTrip t = Of(r); return t != null ? t.Squads : new List<ChaserSquad>(); }





        public static int CaptainOf(Route r)
        {
            if (!On(r) || r.MapExitCount <= 0) return -1;
            return (int)(Placements.Mix(r.Seed, 0x4341505441494EUL) % (ulong)r.MapExitCount);
        }





        public static int Drop(Route r, int room)
        {
            GateTrip t = Of(r);
            if (t == null) return -1;
            t.CardsSwiped++;
            int best = WouldDrop(r, room);
            if (best >= 0) r.Exits[best].Closed = true;
            if (best >= 0 && best == CaptainOf(r)) UpperSecurity.Arm(r);
            return best;
        }


        public static int WouldDrop(Route r, int room)
        {
            if (!On(r)) return -1;
            int closed = 0;
            foreach (RouteExit x in r.Exits) if (x.Closed) closed++;
            if (closed >= 2) return -1;

            int cg = CaptainOf(r);
            if (closed == 1 && cg >= 0 && cg < r.Exits.Count && !r.Exits[cg].Closed && !r.Exits[cg].FromEntry) return cg;
            int best = -1, bestDist = int.MaxValue;
            foreach (RouteExit x in r.Exits)
            {
                if (x.Closed || x.FromEntry) continue;
                int d = RouteNet.RoomDistance(r, room, x.Room);
                if (d < 0) continue;
                if (d < bestDist) { best = x.Index; bestDist = d; }
            }
            return best;
        }
    }


    public static class UpperRules
    {
        public const string Site = Sites.UpperId;




        internal static void ChaseIn(TripCtx c)
        {
            GateTrip t = GateTrip.Of(c.Route);
            if (c.Preview || t == null) return;
            RoomSetup setup = c.Setup;
            if (t.CardsSwiped > 0) setup.MercPostSwipe = true;
            ChasePlan f = t.Fight;
            t.Fight = null;
            if (f == null || f.Hit == null) return;
            ChaseHit h = f.Hit;
            ChaserMan[] placed = Chasers.BattleMen(c.Route, h.Placed), arriving = Chasers.BattleMen(c.Route, h.Arriving);
            setup.ChaserPlaced = placed.Length > 0 ? placed : null;
            setup.ChaserArriving = arriving.Length > 0 ? arriving : null;
            setup.MercReturnRoom = true;

            bool anyFast = false, anySlow = false;
            foreach (int id in h.Placed) { ChaserSquad sq = Chasers.Find(c.Route, id); if (sq != null) { if (sq.Fast) anyFast = true; else anySlow = true; } }
            foreach (int id in h.Arriving) { ChaserSquad sq = Chasers.Find(c.Route, id); if (sq != null) { if (sq.Fast) anyFast = true; else anySlow = true; } }
            if (anyFast) setup.MercZone = MercZones.ChaserFast;
            else if (anySlow) setup.MercZone = MercZones.ChaserSlow;
            c.Log("[追兵] 进房时：已经在房里 " + placed.Length + " 人，走进来 " + arriving.Length + " 人");
        }


        internal static void ChaseOut(TripCtx c)
        {
            GateTrip t = GateTrip.Of(c.Route);
            if (t == null) return;
            List<int> squads = c.Battle.ChaserSquads();
            if (squads.Count == 0) return;
            Chasers.Settle(c.Route, c.Battle.ChaserOutcomes(), squads, c.Stay);
            if (t.Squads.Count > 0) c.Log("[追兵] 打完了（" + (c.Corridor ? "过道房" : "房间") + "）：" + Chasers.ToText(t));
        }
    }
}
