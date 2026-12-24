namespace NightRun.Rules
{





    public sealed partial class Battle
    {

        public bool Boss;
        private bool _bossAnnounced;





        public bool CoverBlown { get { return !Boss && Stats.Spotted > 0; } }





        public int BossPrizePct = -1;

        public int BossPrizeRoll;

        public string BossPrizeId;

        public bool BossPrizeJudged;

        public bool BossPrizeWon;

        public int BossVestRoll = 100;





        public bool KingsAlive
        {
            get
            {
                if (!Boss || Holes.Count == 0 || Difficulty == RunDifficulty.Normal) return false;
                foreach (Unit u in Units) if (!u.IsAlly && !u.Down && u.Def == EnemyDefs.MeatRat) return true;
                return false;
            }
        }

        private bool _ratsRouted;

        public bool RatsRouted { get { return _ratsRouted; } }






        private void RatKingFall()
        {
            if (_ratsRouted || !Boss || Holes.Count == 0 || Difficulty == RunDifficulty.Normal) return;
            bool any = false;
            foreach (Unit u in Units)
            {
                if (u.IsAlly || u.Def != EnemyDefs.MeatRat) continue;
                if (!u.Down) return;
                any = true;
            }
            if (!any) return;
            _ratsRouted = true;
            Reinforcements = 0;
            for (int i = 0; i < Holes.Count; i++) Holes[i].Pending = false;
            int fled = 0;
            foreach (Unit u in Units)
            {
                if (u.IsAlly || u.Down || !u.Pest) continue;
                u.Down = true;
                u.Body = BodyState.Fled;
                u.Intent = new Intent();
                fled++;
            }
            Emit(EventType.RatsRouted, RoomUnit, 0, fled, RoomEventPos, RoomEventPos);
        }




        public void ClearRats()
        {
            Units.RemoveAll(u => !u.IsAlly && u.Pest);
            Holes.Clear();
            Reinforcements = 0;
        }


        public int RatsInHoles
        {
            get
            {
                int n = Reinforcements;
                for (int i = 0; i < Holes.Count; i++) if (Holes[i].Pending) n++;
                return n;
            }
        }


        public bool BossCleared
        {
            get
            {
                if (HasCaptain) return CaptainDown;
                if (!Boss) return false;
                if (RatsInHoles > 0) return false;
                for (int i = 0; i < Units.Count; i++)
                {
                    Unit u = Units[i];
                    if (!u.IsAlly && !u.Down && !u.Surrendered) return false;
                }
                return true;
            }
        }


        private void AnnounceBoss()
        {
            if (_bossAnnounced || !BossCleared) return;
            _bossAnnounced = true;
            Emit(EventType.BossCleared, RoomUnit, 0, Round, RoomEventPos, RoomEventPos);
            if (BossPrizePct < 0 || BossPrizeJudged) return;
            BossPrizeJudged = true;
            BossPrizeWon = BossPrizeRoll < BossPrizePct;
            if (BossPrizeWon) Emit(EventType.BossPrize, RoomUnit, 0, BossPrizePct, RoomEventPos, RoomEventPos);
        }
    }
}
