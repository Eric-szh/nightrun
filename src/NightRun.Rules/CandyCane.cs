using System;

namespace NightRun.Rules
{

    public sealed class CanePull
    {

        public Pos From, To;
        public int Cells;

        public string Why;
    }





    public static class CandyCane
    {

        public const string ItemId = "nightrun.candy_cane", BrokenId = "nightrun.broken_candy_cane";

        public const int BrokenKcal = 200;

        public const int BrokenPrice = 5;


        public static int Ap(RulesConfig c) { return c.CostOther; }


        internal static ActionQuote Check(Battle b, Unit actor, BattleAction a)
        {
            Unit t = b.Find(a.TargetId);
            if (actor.Items[(int)ItemKind.CandyCane] <= 0) return ActionQuote.No("noitem");
            if (!Battle.Standing(t)) return ActionQuote.No("target");
            if (Battle.IsHeavy(t)) return ActionQuote.No("heavy");
            if (Chief(b, t)) return ActionQuote.No("boss");
            if (b.StunFreeNow(t)) return ActionQuote.No("woke");
            if (b.Grid.RangeCells(actor.Pos, t.Pos) > b.Cfg.CaneRange) return ActionQuote.No("far", b.Cfg.CaneRange);
            if (!b.CanSee(actor.Pos, t.Pos)) return ActionQuote.No("sight");
            string why = Ask(b, actor, t).Why;
            if (why != null) return ActionQuote.No(why);
            int ap = b.CaneAp;
            if (actor.AP < ap) return ActionQuote.No("ap", ap, actor.AP);
            return ActionQuote.Yes(new ActionPlan { Do = a, Target = t }, new ActionPrice { Ap = ap });
        }


        private static bool Chief(Battle b, Unit t)
        {
            if (b.IsCaptain(t)) return true;
            foreach (SiteDef s in Sites.All)
            {
                MapFoe f = s.Boss.Head == "" ? null : MapFoes.At(s.Boss.Head[0]);
                if (f != null && f.Def == t.Def && (f.Is == null || f.Is(t))) return true;
            }
            return false;
        }


        internal static CanePull Ask(Battle b, Unit by, Unit t)
        {
            var d = new Pos(t.Pos.X - by.Pos.X, t.Pos.Y - by.Pos.Y);
            var pull = new CanePull { From = t.Pos, To = t.Pos };
            if (d.X != 0 && d.Y != 0 && Math.Abs(d.X) != Math.Abs(d.Y)) { pull.Why = "line"; return pull; }
            ShiftAnswer s = b.AskShift(t, d, b.Cfg.CaneRange, true);

            if (s.Stop != ShiftStop.Person || s.Bumped != by || !b.Grid.Adjacent(s.To, by.Pos)) { pull.Why = "blocked"; return pull; }
            pull.To = s.To;
            pull.Cells = s.Cells;
            return pull;
        }


        internal static void Use(Battle b, Unit actor, Unit t)
        {
            CanePull pull = Ask(b, actor, t);
            ItemKinds.Spend(actor.Items, ref actor.UsesLeft, ItemKind.CandyCane, b.Cfg);
            b.DropAim(actor);
            actor.Facing = DirUtil.Toward(actor.Pos, t.Pos, actor.Facing);
            b.Emit(EventType.CaneHooked, actor.Id, t.Id, b.Cfg.CaneStun, actor.Pos, pull.From);
            t.Pos = pull.To;
            if (pull.Cells > 0) b.Emit(EventType.Shifted, t.Id, actor.Id, pull.Cells, pull.From, pull.To);
            HookedState.Hang(t, actor.Id);
            b.ResolveAttack(AttackSpecs.Cane(b, actor, t));
            if (!t.Pest) b.OnPlayerAttacked(t, actor);
        }
    }
}
