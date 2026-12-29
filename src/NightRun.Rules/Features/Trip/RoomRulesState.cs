using System;
using System.Collections.Generic;

namespace NightRun.Rules
{




    public sealed class RoomRulesState : RoomState
    {

        public bool NoNeeds { get; internal set; }

        public bool NoChallenge { get; internal set; }

        public bool Calm { get; internal set; }

        public int Notice { get; internal set; }


        public bool Face { get; private set; }


        private readonly SortedDictionary<string, int> _letGo = new SortedDictionary<string, int>(StringComparer.Ordinal);

        public override string Id { get { return "room_rules"; } }
        public override Ends Ends { get { return Ends.Room; } }
        public override bool Blank { get { return !NoNeeds && !NoChallenge && !Calm && Notice == 0 && !Face && _letGo.Count == 0; } }

        public override BattleState Copy()
        {
            var s = new RoomRulesState { NoNeeds = NoNeeds, NoChallenge = NoChallenge, Calm = Calm, Notice = Notice, Face = Face };
            foreach (KeyValuePair<string, int> kv in _letGo) s._letGo[kv.Key] = kv.Value;
            return s;
        }

        public override void Visit(RecVisitor v)
        {
            NoNeeds = v.B("NoNeeds", NoNeeds);
            NoChallenge = v.B("NoChallenge", NoChallenge);
            Calm = v.B("Calm", Calm);
            Notice = v.I("Notice", Notice);
            Face = v.B("Face", Face);
            string was = SiteTrip.Join(_letGo), now = v.S("LetGo", was);
            if (now != was) SiteTrip.Split(now, _letGo);
        }


        internal static RoomRulesState On(RoomSetup s) { return On(s.States); }

        private static RoomRulesState On(StateBag bag)
        {
            if (bag.Get<RoomRulesState>() == null) bag.Put(new RoomRulesState());
            return bag.Get<RoomRulesState>();
        }

        internal static void SawFace(Battle b) { On(b.States).Face = true; }
        internal static bool FaceSeen(Battle b) { RoomRulesState s = b.States.Get<RoomRulesState>(); return s != null && s.Face; }

        internal void LetGo(string name, int times) { _letGo[name] = times; }


        internal static void Reread(Battle b)
        {
            RoomRulesState s = b.States.Get<RoomRulesState>();
            if (s == null) return;
            foreach (string name in new List<string>(s._letGo.Keys)) s._letGo[name] = b.Running.Trip.Get(name);
        }


        internal static bool TakeLetGo(Battle b)
        {
            RoomRulesState s = b.States.Get<RoomRulesState>();
            if (s == null) return false;
            foreach (KeyValuePair<string, int> kv in s._letGo)
            {
                if (kv.Value <= 0) continue;
                s._letGo[kv.Key] = kv.Value - 1;
                if (b.Running.Trip != null) b.Running.Trip.Set(kv.Key, kv.Value - 1);
                return true;
            }
            return false;
        }


        internal static void CalmDown(Battle b)
        {
            RoomRulesState s = b.States.Get<RoomRulesState>();
            if (s == null || !s.Calm) return;
            foreach (Unit u in b.Units)
                if (u.Attitude == Attitude.Territorial) { u.Attitude = Attitude.Neutral; u.Mood = Mood.Pacified; }
        }

        internal static bool Hostile(Battle b) { RoomRulesState s = b.States.Get<RoomRulesState>(); return s != null && s.NoChallenge; }
        internal static bool Fed(Battle b) { RoomRulesState s = b.States.Get<RoomRulesState>(); return s != null && s.NoNeeds; }

        internal static int Eyes(Battle b, Unit u)
        {
            RoomRulesState s = b.States.Get<RoomRulesState>();
            return s == null || s.Notice == 0 || u.IsAlly || u.VisionCells <= 0 ? u.VisionCells : Math.Max(1, u.VisionCells + s.Notice);
        }
    }
}
