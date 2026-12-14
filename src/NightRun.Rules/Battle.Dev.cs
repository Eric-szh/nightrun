#if !NR_RELEASE
using System;

namespace NightRun.Rules
{



    public sealed partial class Battle
    {

        public bool DevReturnNext;





        public ShotOutcome DevForceFate;

        private int DevRollFor(ShotLine L, int r)
        {
            for (int k = 0; k < 100; k++) if (FateOf(L, k) == DevForceFate) return k;
            return r;
        }








        public int DevSpotFix;


        public void DevMarkMoved() { _alertMoved = true; }

        public void DevPutOnPlate(Unit u) { PutOnPlate(u, 0); }


        public void DevStrike(Unit t, int dmg, int pierce = 0, WeaponClass cls = WeaponClass.Blade)
        {
            var s = new ArmorStrike { Pierce = pierce };
            DamageCalc raw = DamageCalc.Of(dmg);
            Hurt(t, ArmorCut(raw, t, s), cls, false, Absorbed(raw, t, s), strike: s);
        }





        public string DevSetHostile(Unit u)
        {
            if (u == null || u.IsAlly) return "不是敌人";
            if (u.Down) return "他已经倒下了";
            u.Mood = Mood.Hostile;
            if (u.Attitude == Attitude.Parley) u.Attitude = Attitude.Hostile;
            u.Facing = DirUtil.Toward(u.Pos, TargetFor(u).Pos, u.Facing);
            return null;
        }





        public bool DevSetPlayerHp(int n)
        {
            if (Player == null || IsOver || Player.Down) return false;
            if (Dummies && n < 1) return false;
            int was = Player.Hp;
            Player.Hp = Math.Min(n, Player.MaxHp);
            if (Player.Hp < was) AfterHpLoss(Player);
            return true;
        }





        public bool DevSetPlayerBleed(bool on)
        {
            if (Player == null || IsOver || Player.Down || Player.Bleeding == on) return false;
            if (on) StartBleed(Player); else Player.Bleeding = false;
            return Player.Bleeding == on;
        }





        public string DevPlaceUnit(Unit u, Pos p)
        {
            if (u == null || u.Down) return "那个人不存在或已倒下";
            if (!Grid.InBounds(p)) return "(" + p.X + "," + p.Y + ") 在地图外（地图 " + Grid.W + "x" + Grid.H + "）";
            if (!Grid.Walkable(p)) return "(" + p.X + "," + p.Y + ") 不是空地（墙、掩体或别的地形）";
            Unit o = UnitAt(p);
            if (o != null && o != u) return "(" + p.X + "," + p.Y + ") 已有人（编号 " + o.Id + (o.IsAlly ? "，是你" : "") + "）";
            if (ClosedDoorAt(p)) return "(" + p.X + "," + p.Y + ") 是关着的门";
            u.Pos = p;
            return null;
        }





        public int DevBleedAt(Pos p)
        {
            if (!Grid.Walkable(p) || AllyAt(p)) return -1;
            Unit pick = null;
            foreach (Unit u in Units)
            {
                if (u.IsAlly || u.Down || u.Pest) continue;
                if (pick == null || u.CarriesGoods && !pick.CarriesGoods) pick = u;
            }
            if (pick == null) return -1;
            pick.Pos = p;
            pick.LastHitByPlayer = true;
            pick.HurtByPlayer = true;
            _lastLethal = true;
            pick.Hp = 0;
            AfterHpLoss(pick);
            return pick.Id;
        }





        public string DevKnockOut(Unit u)
        {
            if (u == null || u.IsAlly || u.Down) return "那个人不存在或已倒下";
            u.LastHitByPlayer = true;
            u.HurtByPlayer = true;
            _lastLethal = false;
            u.Hp = 0;
            AfterHpLoss(u);
            return null;
        }





        public int DevDownAllEnemies()
        {
            Reinforcements = 0;
            for (int i = 0; i < Holes.Count; i++) Holes[i].Pending = false;
            int n = 0;
            for (int i = 0; i < Units.Count; i++)
            {
                Unit u = Units[i];
                if (u.IsAlly || u.Down) continue;
                u.LastHitByPlayer = true;
                u.HurtByPlayer = true;
                u.Hp = 0;
                AfterHpLoss(u);
                n++;
            }
            AnnounceClear();
            return n;
        }


        public bool DevKill(Unit u)
        {
            if (u == null || u.IsAlly || u.Down) return false;
            u.LastHitByPlayer = true;
            u.HurtByPlayer = true;
            u.Hp = 0;
            AfterHpLoss(u);
            return true;
        }




        public void DevCompleteObjective()
        {
            if (Objective == RoomObjective.Fetch)
            {
                foreach (Container c in Containers) if (c.Marked) c.Searched = true;
            }
            else if (Objective == RoomObjective.Sneak)
            {
                _reachedExit = true;
            }
            else
            {
                DevDownAllEnemies();
            }
            CheckObjective();
        }
    }
}
#endif
