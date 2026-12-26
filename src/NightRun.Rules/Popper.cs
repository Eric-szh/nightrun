using System;
using System.Collections.Generic;

namespace NightRun.Rules
{

    public sealed class PopperFly
    {
        public int UnitId;

        public Pos From, To;
        public int Cells;

        public bool Swept;

        public bool Hurt;
        public int OtherId = -1;
    }


    public sealed class PopperPlan
    {
        public Pos Dir;

        public List<Pos> Cells;

        public readonly List<PopperFly> Flies = new List<PopperFly>();
    }






    public static class Popper
    {

        public const string ItemId = "nightrun.party_cannon";

        private const int Rows = 3, Side = 2;

        private const int Loud = 4;


        public static int Ap(RulesConfig c) { return c.CostOther; }


        internal static ActionQuote Check(Battle b, Unit actor, BattleAction a)
        {
            Pos d;
            if (actor.Items[(int)ItemKind.Popper] <= 0) return ActionQuote.No("noitem");
            if (!Dir(actor.Pos, a.Cell, out d)) return ActionQuote.No("reach");
            if (Swept(b, actor.Pos, d, Cells(b, actor.Pos, d)).Count == 0) return ActionQuote.No("target");
            int ap = b.PopperAp;
            if (actor.AP < ap) return ActionQuote.No("ap", ap, actor.AP);
            return ActionQuote.Yes(new ActionPlan { Do = a }, new ActionPrice { Ap = ap });
        }


        internal static void Use(Battle b, Unit actor, Pos toward)
        {
            ItemKinds.Spend(actor.Items, ref actor.UsesLeft, ItemKind.Popper, b.Cfg);
            b.DropAim(actor);
            actor.Facing = DirUtil.Toward(actor.Pos, toward, actor.Facing);
            Fire(b, actor, toward);
        }


        internal static List<Pos> Toward(Battle b, Pos at, Pos toward)
        {
            Pos d;
            return Dir(at, toward, out d) ? Cells(b, at, d) : new List<Pos>();
        }


        private static bool Dir(Pos at, Pos cell, out Pos d)
        {
            d = new Pos(cell.X - at.X, cell.Y - at.Y);
            return Math.Abs(d.X) + Math.Abs(d.Y) == 1;
        }


        private static List<Pos> Cells(Battle b, Pos at, Pos d)
        {
            var list = new List<Pos>();
            for (int row = 0; row <= Rows; row++)
                for (int side = -Side; side <= Side; side++)
                {
                    if (row == 0 && Math.Abs(side) != 1) continue;
                    var c = new Pos(at.X + d.X * row - d.Y * side, at.Y + d.Y * row + d.X * side);
                    if (b.Grid.InBounds(c) && b.Grid.Walkable(c) && !b.ClosedDoorAt(c) && b.Grid.LineOfSight(at, c, b.ClosedDoorAt)) list.Add(c);
                }
            return list;
        }


        private static List<Unit> Swept(Battle b, Pos at, Pos d, List<Pos> cells)
        {
            var list = new List<Unit>();
            foreach (Unit u in b.Units) if (Battle.Standing(u) && cells.Contains(u.Pos)) list.Add(u);
            list.Sort((x, y) => { int far = Row(at, d, y).CompareTo(Row(at, d, x)); return far != 0 ? far : x.Id.CompareTo(y.Id); });
            return list;
        }

        private static int Row(Pos at, Pos d, Unit u) { return (u.Pos.X - at.X) * d.X + (u.Pos.Y - at.Y) * d.Y; }


        internal static PopperPlan Ask(Battle b, Unit by, Pos cell)
        {
            var plan = new PopperPlan();
            if (!Dir(by.Pos, cell, out plan.Dir)) { plan.Cells = new List<Pos>(); return plan; }
            plan.Cells = Cells(b, by.Pos, plan.Dir);
            Battle sim = b.Clone(1UL, true);
            foreach (Unit u in Swept(sim, by.Pos, plan.Dir, plan.Cells)) plan.Flies.Add(new PopperFly { UnitId = u.Id, From = u.Pos, To = u.Pos, Swept = true });
            int swept = plan.Flies.Count;
            for (int i = 0; i < swept; i++)
            {
                PopperFly f = plan.Flies[i];
                Unit u = sim.Find(f.UnitId);
                ShiftAnswer a = sim.AskShift(u, plan.Dir, b.Cfg.PopperPush);
                u.Pos = f.To = a.To;
                f.Cells = a.Cells;
                if (a.Stop == ShiftStop.None) continue;
                Unit hit = a.Bumped;
                Crash(f, hit != null ? hit.Id : -1);
                if (!Battle.Standing(hit)) continue;
                PopperFly other = plan.Flies.Find(x => x.UnitId == hit.Id);
                if (other == null) plan.Flies.Add(other = new PopperFly { UnitId = hit.Id, From = hit.Pos, To = hit.Pos });
                Crash(other, u.Id);
            }
            return plan;
        }


        private static void Crash(PopperFly f, int otherId)
        {
            if (f.Hurt) return;
            f.Hurt = true;
            f.OtherId = otherId;
        }


        internal static IEnumerable<AttackSpec> Attacks(Battle b, Unit by, PopperPlan plan)
        {
            foreach (PopperFly f in plan.Flies) if (f.Swept) yield return AttackSpecs.Popper(b, by, b.Find(f.UnitId));
            foreach (PopperFly f in plan.Flies) if (f.Hurt) yield return AttackSpecs.Shove(b, by, b.Find(f.UnitId), b.Cfg.PopperPain, f.OtherId);
        }


        private static void Fire(Battle b, Unit by, Pos cell)
        {
            bool calm = b.AnyoneCalmNear(by.Pos);
            PopperPlan plan = Ask(b, by, cell);
            int swept = 0;
            foreach (PopperFly f in plan.Flies) if (f.Swept) swept++;
            b.Emit(EventType.PopperFired, by.Id, 0, swept, by.Pos, cell);
            foreach (PopperFly f in plan.Flies)
            {
                if (f.Cells == 0) continue;
                b.Find(f.UnitId).Pos = f.To;
                b.Emit(EventType.Shifted, f.UnitId, by.Id, f.Cells, f.From, f.To);
            }
            foreach (AttackSpec s in Attacks(b, by, plan)) b.ResolveAttack(s);
            foreach (PopperFly f in plan.Flies)
            {
                Unit u = b.Find(f.UnitId);
                if (!u.Pest && !u.Down) b.OnPlayerAttacked(u, by);
            }
            b.MakeNoise(Loud, by.Pos, NoiseKind.Bang, calm);
        }
    }
}
