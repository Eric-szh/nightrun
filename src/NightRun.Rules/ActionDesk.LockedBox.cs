using System.Collections.Generic;

namespace NightRun.Rules
{
    using Row = Dictionary<string, object>;


    internal static partial class ActionDesk
    {

        internal static string LockedWhy(Battle b, Unit actor, int container, out LockedBox x)
        {
            x = b.LockedBoxOf(container);
            if (x == null || !b.StillLocked(x)) return "target";
            if (!b.IsYou(actor)) return "actor";
            return b.Grid.Adjacent(actor.Pos, x.At) ? null : "reach";
        }

        private static ActionQuote CheckTakeApart(Battle b, Unit actor, BattleAction a)
        {
            LockedBox x;
            string why = LockedWhy(b, actor, a.TargetId, out x);
            if (why != null) return ActionQuote.No(why);
            LockedBoxKind k = b.KindOf(x);
            LockBoard board = x.Board(k, x.Layer);
            LockTouch touch = board.Try(x.Off(x.Layer), a.Amount);
            if (touch == LockTouch.Nothing) return ActionQuote.No("target");
            if (!b.HasToolFor(x, board.Parts[a.Amount])) return ActionQuote.No("tool");
            if (touch == LockTouch.Held) return ActionQuote.No("pinned");
            int ap = x.StepsLeft(b.Round) > 0 ? 0 : b.ChoreCost;
            ActionQuote no;
            if (!Ap(actor, ap, out no)) return no;
            return ActionQuote.Yes(new ActionPlan { Do = a }, new ActionPrice { Ap = ap });
        }

        private static void PerformTakeApart(Battle b, IActionHost h, Unit actor, in ActionQuote q)
        {
            LockedBox x = b.LockedBoxOf(q.Plan.Do.TargetId);
            LockedBoxKind k = b.KindOf(x);
            LockBoard board = x.Board(k, x.Layer);
            LockPart part = board.Parts[q.Plan.Do.Amount];
            bool wrong = board.Try(x.Off(x.Layer), part.No) == LockTouch.Wrong;
            Pay(actor, q);
            if (x.StepsLeft(b.Round) == 0) x.Pay(b.Round, k.PerAp);
            x.Step();
            actor.Facing = DirUtil.Toward(actor.Pos, x.At, actor.Facing);
            if (wrong) Break(b, h, actor, x, k, LockOpen.Wrong);
            else
            {
                x.TakeOff(board, part.No);
                b.Emit(EventType.LockPartOff, actor.Id, x.Id, (int)part.Kind, actor.Pos, x.At);
                if (board.Opens(part.No)) Spring(b, actor, x, k, LockOpen.Clean);
            }
            if (!x.Allowed) h.CaughtStealing(actor);

            int layer = x.Layer - (wrong || board.Opens(part.No) ? 1 : 0);
            if (wrong) LockedBoxes.Tell(b, x, actor, k.OnWrong, On(layer, "part", Word(part.Kind)));
            else LockedBoxes.Tell(b, x, actor, k.OnStep, On(layer, "part", Word(part.Kind)));
            if (x.Layer > layer) LockedBoxes.Tell(b, x, actor, k.OnOpen, On(layer, "how", wrong ? "wrong" : "clean"));
        }

        private static ActionQuote CheckPryBox(Battle b, Unit actor, BattleAction a)
        {
            LockedBox x;
            string why = LockedWhy(b, actor, a.TargetId, out x);
            if (why != null) return ActionQuote.No(why);
            LockedBoxKind k = b.KindOf(x);
            if (k.PryChance == 0) return ActionQuote.No("target");
            if (!b.HasCrowbar) return ActionQuote.No("tool");
            ActionQuote no;
            if (!Ap(actor, b.PryAp(k), out no)) return no;
            return ActionQuote.Yes(new ActionPlan { Do = a }, new ActionPrice { Ap = b.PryAp(k) });
        }

        private static void PerformPryBox(Battle b, IActionHost h, Unit actor, in ActionQuote q)
        {
            LockedBox x = b.LockedBoxOf(q.Plan.Do.TargetId);
            LockedBoxKind k = b.KindOf(x);
            Pay(actor, q);
            actor.Facing = DirUtil.Toward(actor.Pos, x.At, actor.Facing);
            int layer = x.Layer;
            bool won = h.Rng.Percent(k.PryChance);
#if !NR_RELEASE
            DevTape.Roll(b, TapeKind.ShutterPry, k.PryChance, 100, won, null, actor);
#endif
            if (won) Break(b, h, actor, x, k, LockOpen.Pry);
            else
            {
                b.Emit(EventType.LockPryFailed, actor.Id, x.Id, 0, actor.Pos, x.At);
                Creak(b, h, actor, k);
            }
            if (!x.Allowed) h.CaughtStealing(actor);
            LockedBoxes.Tell(b, x, actor, k.OnPry, On(layer, "opened", won));
            if (won) LockedBoxes.Tell(b, x, actor, k.OnOpen, On(layer, "how", "pry"));
        }


        private static void Break(Battle b, IActionHost h, Unit actor, LockedBox x, LockedBoxKind k, LockOpen how)
        {
            Spring(b, actor, x, k, how);
            Creak(b, h, actor, k);
        }

        private static void Creak(Battle b, IActionHost h, Unit actor, LockedBoxKind k)
        {
            if (k.Noise > 0) h.QuietNoise(actor.Pos, k.Noise, NoiseKind.Crowbar, AlertSource.Crowbar);
        }


        private static void Spring(Battle b, Unit actor, LockedBox x, LockedBoxKind k, LockOpen how)
        {
            int layer = x.Layer;
            x.Open(x.Board(k, layer), how);
            Container c = b.Containers[x.Id];
            if (!c.Searched) { c.Searched = true; b.Stats.ContainersSearched++; }
            c.Emptied = false;
            b.Emit(EventType.LockLayerOpen, actor.Id, x.Id, layer, actor.Pos, x.At);
        }

        private static Row On(int layer, string key, object v) { return new Row(2) { { "layer", layer + 1 }, { key, v } }; }

        private static string Word(LockPartKind k) { return ModStats.Snake(k.ToString()); }
    }
}
