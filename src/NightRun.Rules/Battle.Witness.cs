using System.Collections.Generic;

namespace NightRun.Rules
{









    public sealed partial class Battle
    {
        private bool _masked;


        public int MaskDur = -1;




        public bool Masked
        {
            get { return MaskDur < 0 ? _masked : MaskDur > 0; }
            set { _masked = value; }
        }


        public void Mask(int dur)
        {
            MaskDur = dur;
            if (!Masked) return;
            foreach (Unit u in Units)
                if (!u.IsAlly && !u.Down && !u.Pest && (u.Mood == Mood.Waiting || u.Mood == Mood.Challenging)) BecomeHostile(u);
        }




        public void MaskNow(int dur)
        {
            NoUndo();
            if (Witnesses().Count > 0) RoomRulesState.SawFace(this);
            Mask(dur);
        }


        public bool FaceHidden { get { return Masked && !RoomRulesState.FaceSeen(this); } }


        internal void NoteSawYou(Unit u)
        {
            if (u != null && !u.IsAlly && !u.Pest) u.SawYou = true;
        }


        public bool IsWitness(Unit u)
        {
            if (u == null || u.IsAlly || u.Pest || u.Grudge || !u.SawYou) return false;
            return u.Body != BodyState.Dead && u.Body != BodyState.Bleeding;
        }


        public List<Unit> Witnesses()
        {
            var list = new List<Unit>();
            foreach (Unit u in Units) if (IsWitness(u)) list.Add(u);
            return list;
        }


        public bool HurtAnyone()
        {
            foreach (Unit u in Units) if (!u.IsAlly && !u.Pest && !u.Grudge && u.HurtByPlayer) return true;
            return false;
        }
    }
}
