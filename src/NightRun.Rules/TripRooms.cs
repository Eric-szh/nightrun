using System;

namespace NightRun.Rules
{

    public enum RoomSort { Room, Rest, Corridor, GateCorridor, Stop }


    public sealed class CorridorLeg
    {
        public readonly int A, B, Gate;
        public CorridorLeg(int a, int b, int gate) { A = a; B = b; Gate = gate; }
    }





    public sealed class RoomVisit
    {
        public readonly RouteNode Node;
        public readonly RoomSort Sort;

        public readonly CorridorLeg Leg;
        private Battle _battle;

        internal RoomVisit(RouteNode node, CorridorLeg leg)
        {
            if (node == null) throw new ArgumentNullException("node");
            Node = node;
            Leg = leg;
            Sort = leg != null ? (leg.Gate >= 0 ? RoomSort.GateCorridor : RoomSort.Corridor) : node.Kind == RoomKind.Rest ? RoomSort.Rest : node.Kind == RoomKind.Stop ? RoomSort.Stop : RoomSort.Room;
        }


        public bool Corridor { get { return Sort == RoomSort.Corridor || Sort == RoomSort.GateCorridor; } }
        public int Id { get { return Node.Id; } }

        public int ChaseAnchor { get { return Leg != null ? Leg.A : Node.Id; } }

        public Battle Battle { get { return _battle; } }

        internal void SetBattle(Battle b)
        {
            if (_battle != null) throw new InvalidOperationException("RoomVisit #" + Id + " 的对局已经写过一次");
            _battle = b;
        }
    }





    public sealed class TripRooms
    {




        public static readonly bool CorridorIsAway = true;

        public static readonly int CorridorBigRoom = -1;

        private RoomVisit _now, _last, _lastRoom;
        private Battle _battle;


        public RoomVisit Now { get { return _now; } }

        public RoomVisit Last { get { return _last; } }

        public RoomVisit LastRoom { get { return _lastRoom; } }

        public Battle Battle { get { return _battle; } }





        public RoomVisit Old { get { return _now ?? (_last != null && !_last.Corridor ? _last : null); } }


        public RoomVisit Enter(RouteNode n, CorridorLeg leg)
        {
            var v = new RoomVisit(n, leg);
            _now = v;
            return v;
        }


        public void Fight(RoomVisit v, Battle b)
        {
            if (v == null) throw new ArgumentNullException("v");
            v.SetBattle(b);
            _battle = b;
        }


        public void FightOver(RoomVisit v) { _battle = null; }


        public void Left(RoomVisit v)
        {
            if (v == null) return;
            if (ReferenceEquals(_now, v)) _now = null;
            _last = v;
            if (!v.Corridor) _lastRoom = v;
        }


        public bool RollBig(RouteNode to)
        {
            RoomVisit prev = CorridorIsAway ? Old : _now ?? _lastRoom;
            return prev == null || prev.Id != to.Id;
        }


        public int BigRoomOf(RoomVisit from)
        {
            if (from == null) return -1;
            return from.Corridor ? CorridorBigRoom : from.Id;
        }
    }
}
