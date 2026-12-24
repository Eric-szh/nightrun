using System.Collections.Generic;

namespace NightRun.Rules
{
    public sealed partial class Battle
    {




        public int DeadRats()
        {
            int n = 0;
            foreach (Unit u in Units) if (!u.IsAlly && u.Pest && u.Body == BodyState.Dead && !u.Eaten && u.Def != EnemyDefs.MeatRat) n++;
            return n;
        }


        public int DeadMeatRats()
        {
            int n = 0;
            foreach (Unit u in Units) if (!u.IsAlly && u.Def == EnemyDefs.MeatRat && u.Body == BodyState.Dead) n++;
            return n;
        }





        internal void Devour(Unit u, Unit prey)
        {
            if (u.Down || WaylayCutNow(u) || prey == null || prey.Down || prey.Body != BodyState.Up || !Grid.Adjacent(u.Pos, prey.Pos)) return;
            u.Facing = DirUtil.Toward(u.Pos, prey.Pos, u.Facing);
            prey.Eaten = true;
            prey.LastHitByPlayer = false;
            prey.Hp = 0;
            AfterHpLoss(prey);
            Grow(u, 1);
            if (Cfg.MeatRatGrowHeal) u.Hp = u.MaxHp;
            Emit(EventType.Devoured, u.Id, prey.Id, u.Grown, u.Pos, prey.Pos);
        }


        public void Grow(Unit u, int n)
        {
            for (int i = 0; i < n && u.Grown < Cfg.MeatRatGrowMax; i++)
            {
                u.Grown++;
                u.MaxHp += Cfg.MeatRatGrowHp;
                u.Hp += Cfg.MeatRatGrowHp;
                u.AttackDamage += Cfg.MeatRatGrowBite;
            }
        }
    }






    public static class RatMeat
    {

        public static int Roll(int rats, Rng rng, RulesConfig c)
        {
            int dry = 0;
            return Roll(rats, rng, c, ref dry, false);
        }





        public static int Roll(int rats, Rng rng, RulesConfig c, ref int dry, bool pity = true)
        {
            int n = 0;
            if (rng == null || c.RatMeatChance <= 0 || c.RatMeatPieces <= 0) return 0;
            for (int i = 0; i < rats; i++)
            {
                bool hit = rng.Percent(c.RatMeatChance);
                if (!hit && pity && c.RatMeatPity > 0 && dry + 1 >= c.RatMeatPity) hit = true;
                if (hit) { n += c.RatMeatPieces; dry = 0; }
                else dry++;
            }
            return n;
        }


        public static List<string> Ids(int rats, Rng rng, RulesConfig c)
        {
            int dry = 0;
            return Ids(rats, 0, rng, c, ref dry, false);
        }


        public static List<string> Ids(int rats, int kings, Rng rng, RulesConfig c, ref int dry, bool pity = true)
        {
            var list = new List<string>();
            int n = Roll(rats, rng, c, ref dry, pity);
            for (int i = 0; i < n; i++) list.Add(c.RatMeatId);
            for (int i = 0; i < kings * c.MeatRatMeatPieces; i++) list.Add(c.MeatRatMeatId);
            return list;
        }
    }
}
