using System;
using System.Collections.Generic;

namespace NightRun.Rules
{







    public sealed partial class Battle
    {

        public int RadioId = -1;

        public int RadioCount, ChaseRounds;


        private readonly List<ChaserMan[]> _chaseWaiting = new List<ChaserMan[]>();



        internal bool ChasersAtDoor
        {
            get
            {
                if (_chaseWaiting.Count > 0) return true;
                if (CaptainShouts == _shoutsSeen || !MercPostSwipe || ChaseShoutsLeftFn == null) return false;
                int need = ChaseShoutsLeftFn();
                return need > 0 && need <= CaptainShouts - _shoutsSeen;
            }
        }


        public Func<List<ChaserMan[]>> ChaseTick;

        public Func<List<ChaserMan[]>> RadioCall;

        public Func<List<ChaserMan[]>> ChaseShout;


        private int _shoutsSeen;

        private void ChaseShouted()
        {
            int fresh = CaptainShouts - _shoutsSeen;
            _shoutsSeen = CaptainShouts;
            if (!MercPostSwipe || ChaseShout == null) return;
            for (int i = 0; i < fresh; i++)
            {
                List<ChaserMan[]> came = ChaseShout();
                if (came != null) foreach (ChaserMan[] sq in came) QueueChasers(sq);
            }
        }


        public Func<int> ChaseLeftFn;

        public Func<int> ChaseShoutsLeftFn;




        private void ChasersCopy(Battle o)
        {
            foreach (ChaserMan[] sq in o._chaseWaiting) _chaseWaiting.Add(Array.ConvertAll(sq, m => m == null ? null : m.Copy()));
            _shoutsSeen = o._shoutsSeen;
            ChaseLeftFn = o.ChaseLeftFn;
            ChaseShoutsLeftFn = o.ChaseShoutsLeftFn;
        }


        public bool IsRadio(Unit u) { return u != null && u.Id == RadioId; }


        public List<int> ChaseWaitingSquads()
        {
            var ids = new List<int>();
            foreach (ChaserMan[] sq in _chaseWaiting) if (sq.Length > 0) ids.Add(sq[0].Squad);
            return ids;
        }


        public int RadioLeft()
        {
            Unit r = RadioId >= 0 ? Find(RadioId) : null;
            if (r == null || !MercPostSwipe || !RadioStanding(r)) return -1;
            return Math.Max(1, Cfg.RadioCallRounds - RadioCount);
        }


        private static bool RadioStanding(Unit r) { return !r.Down && r.Body == BodyState.Up && r.StunTurns <= 0 && !r.Surrendered && !r.Panicked && r.Mood != Mood.Pacified; }


        private bool HasFoes()
        {
            foreach (Unit o in Units) if (!o.IsAlly && !o.Down && !o.Pest && !o.Surrendered && !o.Panicked && o.Body == BodyState.Up && o.Mood != Mood.Pacified) return true;
            return false;
        }


        public bool ChaseCounting(out int stepsLeft)
        {
            stepsLeft = -1;
            if (ChasersAtDoor) { stepsLeft = 0; return true; }
            if (!MercPostSwipe || ChaseLeftFn == null || !HasFoes()) return false;
            stepsLeft = ChaseLeftFn();
            return stepsLeft > 0;
        }



        private Unit ChaserUnit(ChaserMan m, Pos at)
        {
            var rng = new Rng(m.Seed ^ 0xC4A5E5UL);
            Unit u = Merc.Soldier(_nextId++, at, Cfg, m.Ch, rng, m.Seed, Merc.RollTier(Cfg, Difficulty, m.Seed), Guns);
            Toughen(u);
            if (m.Hp > 0) u.Hp = Math.Min(m.Hp, u.MaxHp);
            u.ChaseSquad = m.Squad;
            u.ChaseSlot = m.Slot;
            OwnGearState.Hang(u, m.Seed, m.Zone);
            SoilGuns(u);
            if (m.Left != null) PutBack(u, m.Left);
            return u;
        }


        private void ChasersStart(RoomSetup setup)
        {
            if (setup.ChaserPlaced != null && setup.ChaserPlaced.Length > 0)
            {
                var queue = new Queue<ChaserMan>(setup.ChaserPlaced);
                SpawnArrivals(setup.ChaserPlaced.Length, c => ChaserUnit(queue.Dequeue(), c), ExitDoor, false, false);
            }
            if (setup.ChaserArriving != null && setup.ChaserArriving.Length > 0) QueueChasers(setup.ChaserArriving);
        }


        public void ChaseJoin(ChaserMan[] men) { if (men != null && men.Length > 0) QueueChasers(men); }


        private void QueueChasers(ChaserMan[] men)
        {
            var bySquad = new List<List<ChaserMan>>();
            foreach (ChaserMan m in men)
            {
                List<ChaserMan> g = bySquad.Find(l => l[0].Squad == m.Squad);
                if (g == null) { g = new List<ChaserMan>(); bySquad.Add(g); }
                g.Add(m);
            }
            foreach (List<ChaserMan> g in bySquad) _chaseWaiting.Add(g.ToArray());
        }


        internal void ChaseArrive()
        {
            for (int i = 0; i < _chaseWaiting.Count; i++)
            {
                ChaserMan[] sq = _chaseWaiting[i];
                var queue = new Queue<ChaserMan>(sq);
                int n = SpawnArrivals(sq.Length, c => ChaserUnit(queue.Dequeue(), c), sq[0].Behind ? Entry : ExitDoor, false, true);
                if (n >= sq.Length) { _chaseWaiting.RemoveAt(i); i--; }
                else if (n > 0)
                {
                    var rest = new List<ChaserMan>(queue);
                    _chaseWaiting[i] = rest.ToArray();
                }
            }
        }




        internal void ChaseRoundStart()
        {
            if (!MercPostSwipe || IsOver) return;
            ChaseShouted();
            if (HasFoes())
            {
                if (++ChaseRounds >= Cfg.ChaserRoomRounds)
                {
                    ChaseRounds = 0;
                    List<ChaserMan[]> came = ChaseTick != null ? ChaseTick() : null;
                    if (came != null) foreach (ChaserMan[] sq in came) QueueChasers(sq);
                }
            }
        }





        internal void RadioRoundStart()
        {
            if (!MercPostSwipe || IsOver) return;
            Unit r = RadioId >= 0 ? Find(RadioId) : null;
            if (r == null || !RadioStanding(r)) return;
            if (++RadioCount < Cfg.RadioCallRounds) return;
            RadioCount = 0;
            List<ChaserMan[]> came = RadioCall != null ? RadioCall() : null;
            if (came != null) foreach (ChaserMan[] sq in came) QueueChasers(sq);
        }




        public List<Chasers.Outcome> ChaserOutcomes()
        {
            var list = new List<Chasers.Outcome>();
            foreach (Unit u in Units)
            {
                if (u.IsAlly || u.ChaseSquad < 0) continue;
                list.Add(new Chasers.Outcome { Squad = u.ChaseSquad, Slot = u.ChaseSlot, Hp = u.Hp, Left = LeftOf(u), Alive = !u.Down && !u.Panicked && u.Body == BodyState.Up && !u.Surrendered });
            }
            return list;
        }


        public List<int> ChaserSquads()
        {
            var ids = new List<int>();
            foreach (Unit u in Units) if (!u.IsAlly && u.ChaseSquad >= 0 && !ids.Contains(u.ChaseSquad)) ids.Add(u.ChaseSquad);
            foreach (int id in ChaseWaitingSquads()) if (!ids.Contains(id)) ids.Add(id);
            return ids;
        }



        private void VisitChasers(RecVisitor v)
        {
            RadioId = v.I("RadioId1", RadioId + 1) - 1;
            RadioCount = v.I("RadioCount", RadioCount);
            ChaseRounds = v.I("ChaseRounds", ChaseRounds);
            _shoutsSeen = v.I("ShoutsSeen", _shoutsSeen);
            if (v.Reading || _chaseWaiting.Count > 0)
            {
                var all = new List<string>();
                foreach (ChaserMan[] sq in _chaseWaiting) { string[] e = Chasers.Encode(sq); if (e != null) all.Add(string.Join("|", e)); }
                string[] cur = v.SA("ChaseWaiting", all.Count > 0 ? all.ToArray() : null);
                if (v.Reading)
                {
                    _chaseWaiting.Clear();
                    if (cur != null) foreach (string g in cur) _chaseWaiting.Add(Chasers.Decode(g.Split('|')));
                }
            }
        }
    }
}
