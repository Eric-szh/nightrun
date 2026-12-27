using System;

namespace NightRun.Rules
{





    public sealed partial class Battle
    {

        public bool HasGateCard;

        public bool GateCardUsed;

        public bool CaptainCardRoom;
        private int _gateCarrier = -1;
        private bool _gateCardFloor;
        private Pos _gateCardPos, _gateCardFrom;


        private void GateCopy(Battle o)
        {
            HasGateCard = o.HasGateCard; GateCardUsed = o.GateCardUsed; CaptainCardRoom = o.CaptainCardRoom;
            _gateCarrier = o._gateCarrier; _gateCardFloor = o._gateCardFloor; _gateCardPos = o._gateCardPos; _gateCardFrom = o._gateCardFrom;
        }

#if !NR_RELEASE

        public void DevGateCardTo(int unitId) { _gateCarrier = unitId; _gateCardFloor = false; }
#endif


        public bool MyHasGateCard { get { return HasGateCard; } }





        private void GateStart(RoomSetup setup, RoomMemory mem)
        {
            CaptainCardRoom = setup.GateCaptain != null;
            if (setup.GateCarrier == null && !CaptainCardRoom) return;
            if (mem != null && mem.GateCardUsed) { GateCardUsed = true; return; }
            if (mem != null && mem.GateCardFloor) { _gateCardFloor = true; _gateCardPos = new Pos(mem.GateCardX, mem.GateCardY); return; }
            if (CaptainCardRoom) { _gateCarrier = _captainId; return; }
            if (setup.GateCarrier.Length < 2) return;
            var at = new Pos(setup.GateCarrier[0], setup.GateCarrier[1]);
            foreach (Unit u in Units) if (!u.IsAlly && u.Pos == at) { _gateCarrier = u.Id; break; }
        }


        public bool IsGateCardCarrier(Unit u) { return u != null && u.Id == _gateCarrier; }


        public bool GateCardCell(out Pos cell)
        {
            cell = default(Pos);
            if (HasGateCard || GateCardUsed) return false;
            if (_gateCardFloor) { cell = _gateCardPos; return true; }
            Unit c = _gateCarrier >= 0 ? Find(_gateCarrier) : null;
            if (c != null && (c.Down || c.Body != BodyState.Up)) { cell = c.Pos; return true; }
            return false;
        }


        public bool GateCardAt(Pos p) { Pos c; return GateCardCell(out c) && c == p; }


        private void GateRemember(RoomMemory m, RoomMemory prev)
        {
            if (prev != null && prev.GateCardUsed) GateCardUsed = true;
            if (GateCardUsed) { m.GateCardUsed = true; return; }
            Pos at;
            if (HasGateCard) at = _gateCardFrom;
            else if (!GateCardCell(out at))
            {
                Unit c = Find(_gateCarrier);
                if (c == null || !c.Panicked) return;
                at = c.Pos;
            }
            m.GateCardFloor = true;
            m.GateCardX = at.X;
            m.GateCardY = at.Y;
        }


        private void DoorsRemember(RoomMemory m, RoomMemory prev)
        {
            if (prev != null && prev.OpenCardDoors != null) m.OpenCardDoors.UnionWith(prev.OpenCardDoors);
            foreach (Door d in Doors) if (d.CardDept > 0 && d.Open) m.OpenCardDoors.Add(d.Id);
        }


        private void DoorsRestore(RoomMemory mem)
        {
            if (mem == null || mem.OpenCardDoors == null) return;
            foreach (Door d in Doors) if (d.CardDept > 0 && mem.OpenCardDoors.Contains(d.Id)) { d.Locked = false; d.Open = true; }
        }
    }
}
