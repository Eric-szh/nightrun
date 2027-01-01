using System;

namespace NightRun.Rules
{

    internal static partial class ActionDesk
    {

        private static ActionQuote CheckMelee(Battle b, Unit actor, BattleAction a)
        {
            ActionQuote no;
            bool light = a.Type == ActionType.LightMelee, knock = a.Type == ActionType.KnockMelee, power = a.Type == ActionType.PowerShock;
            WeaponSpec w = b.WeaponInHand(actor, a.Hand);
            if (light && w != null && w.Zap == ZapKind.Tazer) return ActionQuote.No("weapon");
            if (knock && (w == null || !w.IsMelee || !w.Has(MeleeFx.Heavy))) return ActionQuote.No("weapon");
            if (power && b.PowerShockBlock(actor, w, a.Hand) == "weapon") return ActionQuote.No("weapon");

            if (b.BothHandsOnGunOf(actor) || TwoHands.Blocked(actor.Hands, a.Hand)) return ActionQuote.No("twohand");
            Unit t = b.Find(a.TargetId);
            if (w == null || !w.IsMelee) return ActionQuote.No("weapon");
            string why;
            if (b.ZapMeleeBlocked(actor, w, a.Hand, out why)) return ActionQuote.No(why);
            if (t == null || t.Down || t.IsAlly) return ActionQuote.No("target");
            if (!b.MeleeReaches(actor, w, t.Pos)) return ActionQuote.No("reach");
            if (power && (why = b.PowerShockBlock(actor, w, a.Hand)) != null) return ActionQuote.No(why);

            var price = new ActionPrice { Ap = b.MeleeCost(actor, w) };
            if (light || knock || power) { if (!CanPay(b, actor, a.Type, a.Hand, out price, out no)) return no; }
            else if (!Ap(actor, price.Ap, out no)) return no;
            if (light && w.FreeFirstLight && price.Stamina == 0) price.Free = FreeUse.LightHit;
            if (power) price.Charge = b.PowerShockEnergy(b.ZapHeldFor(actor, w, a.Hand));
            return ActionQuote.Yes(new ActionPlan { Do = a, Target = t }, price);
        }

        private static void PerformMelee(Battle b, IActionHost h, Unit actor, in ActionQuote q)
        {
            BattleAction a = q.Plan.Do;
            bool light = a.Type == ActionType.LightMelee, knock = a.Type == ActionType.KnockMelee, power = a.Type == ActionType.PowerShock;
            WeaponSpec w = b.WeaponInHand(actor, a.Hand);
            Pay(actor, q);
            if (light) h.SpendFreeLight(actor, w);
            int nth = b.Attacked(actor);
            b.ResolveAttack(AttackSpecs.Melee(b, actor, w, q.Plan.Target, SwingHand(actor, a), light, power, knock, nth));
        }


        private static int SwingHand(Unit actor, BattleAction a)
        {
            int picked = a.Picked - 1;
            return a.Hand < 0 && picked >= 0 && actor.Hands[picked] == null ? picked : a.Hand;
        }


        private static ActionQuote CheckTwinStrike(Battle b, Unit actor, BattleAction a)
        {
            ActionQuote no;
            ActionPrice price;
            if (!b.TwinHands(actor)) return ActionQuote.No("nodual");
            int h1 = a.Hand == 1 ? 1 : 0, h2 = 1 - h1;
            Unit t1 = b.Find(a.TargetId), t2 = b.Find(a.TargetId2);
            if (!Battle.Standing(t1) || !Battle.Standing(t2)) return ActionQuote.No("target");
            if (!b.Grid.Adjacent(actor.Pos, t1.Pos) || !b.Grid.Adjacent(actor.Pos, t2.Pos)) return ActionQuote.No("reach");
            if (!CanPay(b, actor, ActionType.TwinStrike, -1, out price, out no)) return no;
            return ActionQuote.Yes(new ActionPlan { Do = a, Hand = h1, Hand2 = h2, Target = t1, Target2 = t2 }, price);
        }

        private static void PerformTwinStrike(Battle b, Unit actor, in ActionQuote q)
        {
            int h1 = q.Plan.Hand, h2 = q.Plan.Hand2;
            Unit t1 = q.Plan.Target, t2 = q.Plan.Target2;
            Pay(actor, q);
            int nth = b.Attacked(actor);
            b.Emit(EventType.DualStrike, actor.Id, t1.Id, h1, actor.Pos, t1.Pos);
            b.ResolveAttack(AttackSpecs.Twin(b, actor, t1, h1, nth));
            if (t2.Down || b.IsOver) return;
            b.Emit(EventType.DualStrike, actor.Id, t2.Id, h2, actor.Pos, t2.Pos);
            b.ResolveAttack(AttackSpecs.Twin(b, actor, t2, h2, nth));
        }


        private static ActionQuote CheckPry(Battle b, Unit actor, BattleAction a)
        {
            ActionQuote no;
            ActionPrice price;
            if (b.PryTool(actor) < 0) return ActionQuote.No("notool");
            if (b.BothHandsOnGunOf(actor)) return ActionQuote.No("twohand");
            Unit t = b.Find(a.TargetId);
            if (!Battle.Standing(t)) return ActionQuote.No("target");
            if (!b.Grid.Adjacent(actor.Pos, t.Pos)) return ActionQuote.No("reach");
            if (t.PriedRound == b.Round) return ActionQuote.No("already");
            if (!CanPay(b, actor, ActionType.Pry, -1, out price, out no)) return no;
            return ActionQuote.Yes(new ActionPlan { Do = a, Target = t }, price);
        }

        private static void PerformPry(Battle b, Unit actor, in ActionQuote q)
        {
            Unit t = q.Plan.Target;
            Pay(actor, q);
            t.PriedRound = b.Round;
            actor.Facing = DirUtil.Toward(actor.Pos, t.Pos, actor.Facing);
            Pos from = t.Pos, dest;
            Unit bumped;
            bool crash = b.PryCrashes(actor, t, out dest, out bumped);
            bool calm = b.AnyoneCalmNear(from);
            if (!crash) b.Displace(t, dest, EventType.Pried, actor.Id, t.Id, 0);
            else
            {
                b.Emit(EventType.Pried, actor.Id, t.Id, 1, from, dest);
                b.ResolveAttack(AttackSpecs.Shove(b, actor, t, b.Cfg.PryCrashPain, bumped != null ? bumped.Id : -1));
                if (bumped != null) b.ResolveAttack(AttackSpecs.Shove(b, actor, bumped, b.Cfg.PryBumpPain, t.Id));
                b.MakeNoise(b.Cfg.PryCrashNoise, from, NoiseKind.Thud, calm);
            }

            b.Provoke(t, actor);
            if (bumped != null && !bumped.Pest && bumped.Mood != Mood.Hostile) b.OnPlayerAttacked(bumped, actor);
        }


        private static ActionQuote CheckZap(Battle b, Unit actor, BattleAction a)
        {
            ActionQuote no;
            HeldItem held;
            if (!b.ZapIn(actor, a.Hand, out held) || held.Weapon.Zap != ZapKind.StunGun) return ActionQuote.No("weapon");
            Unit t = b.Find(a.TargetId);
            if (t == null || t.Down || t.IsAlly) return ActionQuote.No("target");
            if (held.Loaded <= 0) return ActionQuote.No("nocell");
            int cost = b.ShotCost(actor, held.Weapon);
            ZapOdds o = b.PreviewZap(b.NextHit(actor, cost), a.Hand, t);
            if (!o.InRange) return ActionQuote.No("range", held.Weapon.RangeMax);
            if (!o.Visible) return ActionQuote.No("sight");
            if (!Ap(actor, cost, out no)) return no;
            return ActionQuote.Yes(new ActionPlan { Do = a, Target = t }, new ActionPrice { Ap = cost });
        }

        private static void PerformZap(Battle b, Unit actor, in ActionQuote q)
        {
            BattleAction a = q.Plan.Do;
            Unit t = q.Plan.Target;
            Pay(actor, q);
            int nth = b.Attacked(actor);
            b.ResolveAttack(AttackSpecs.Zap(b, actor, t, a.Hand, nth));
        }


        private static ActionQuote CheckHandShot(Battle b, Unit actor, BattleAction a)
        {
            ActionQuote no;
            ActionPrice price;
            HandFx hf = actor.UtilityHand;
            if (hf == null || hf.ShotDmg <= 0) return ActionQuote.No("notool");
            if (HandUse.BladeAway(b, actor)) return ActionQuote.No("used");
            Unit t = b.Find(a.TargetId);
            if (!Battle.Standing(t)) return ActionQuote.No("target");
            if (b.Grid.RangeCells(actor.Pos, t.Pos) > b.Cfg.HandShotMaxRange) return ActionQuote.No("far", b.Cfg.HandShotMaxRange);
            if (!b.ShotSees(actor, actor.Pos, t.Pos)) return ActionQuote.No("sight");
            if (!CanPay(b, actor, ActionType.HandShot, -1, out price, out no)) return no;
            return ActionQuote.Yes(new ActionPlan { Do = a, Target = t }, price);
        }

        private static void PerformHandShot(Battle b, Unit actor, in ActionQuote q)
        {
            Unit t = q.Plan.Target;
            Pay(actor, q);
            if (actor.HandUse == null) actor.HandUse = new HandUse();
            actor.HandUse.BladeIn = t.Id;
            int nth = b.Attacked(actor);
            if (!b.ResolveAttack(AttackSpecs.HandShot(b, actor, t, nth)).MainLanded) actor.HandUse.BladeIn = 0;
        }


        private static ActionQuote CheckRetaliate(Battle b, Unit actor, BattleAction a)
        {
            ActionQuote no;
            ActionPrice price;
            if (b.BothHandsOnGunOf(actor)) return ActionQuote.No("twohand");
            int h = b.CounterHandFor(actor, a.Hand);
            if (h < 0) return ActionQuote.No("nocounter");
            if (actor.Retaliating) return ActionQuote.No("already");

            if (!CanPay(b, actor, ActionType.Retaliate, -1, out price, out no)) return no;
            return ActionQuote.Yes(new ActionPlan { Do = a, Hand = h }, price);
        }

        private static void PerformRetaliate(Battle b, IActionHost h, Unit actor, in ActionQuote q)
        {
            int hand = q.Plan.Hand;
            Pay(actor, q);
            actor.Retaliating = true;
            actor.CounterHand = hand;
            b.Emit(EventType.Retaliating, actor.Id, 0, hand, actor.Pos, actor.Pos);
            h.ReactToStance(actor);
        }


        private static ActionQuote CheckGuard(Battle b, Unit actor, BattleAction a)
        {
            ActionQuote no;
            ActionPrice price;
            int h = b.GuardHandFor(actor);
            if (h < 0) return ActionQuote.No("nopipe");
            if (b.BothHandsOnGunOf(actor)) return ActionQuote.No("twohand");
            if (actor.Guarding) return ActionQuote.No("already");
            if (actor.AttackRound == b.Round) return ActionQuote.No("attacked");
            if (!CanPay(b, actor, ActionType.Guard, -1, out price, out no)) return no;
            return ActionQuote.Yes(new ActionPlan { Do = a, Hand = h }, price);
        }

        private static void PerformGuard(Battle b, IActionHost h, Unit actor, in ActionQuote q)
        {
            int hand = q.Plan.Hand;
            Pay(actor, q);
            actor.Guarding = true;
            actor.GuardHand = hand;
            b.Emit(EventType.Guarding, actor.Id, 0, hand, actor.Pos, actor.Pos);
            h.ReactToStance(actor);
        }


        private static ActionQuote CheckDazzle(Battle b, Unit actor, BattleAction a)
        {
            ActionQuote no;
            ActionPrice price;
            Unit t = b.Find(a.TargetId);
            if (!actor.UtilityLight) return ActionQuote.No("nolight");
            if (t == null || t.IsAlly || t.Down) return ActionQuote.No("target");
            DazzledState was = t.State<DazzledState>();
            if (was != null && was.On) return ActionQuote.No("already");
            if (b.Grid.RangeCells(actor.Pos, t.Pos) > b.Cfg.DazzleRange) return ActionQuote.No("far", b.Cfg.DazzleRange);
            if (!b.CanSee(actor.Pos, t.Pos)) return ActionQuote.No("sight");

            bool watching = t.Mood == Mood.Hostile || t.Pest;
            if (!b.Sees(t, actor.Pos, watching, Math.Max(b.Cfg.DazzleRange, t.VisionCells))) return ActionQuote.No("facing");
            if (was != null && was.Round > 0 && was.Round == b.Round - 1) return ActionQuote.No("tired");
            if (!CanPay(b, actor, ActionType.Dazzle, -1, out price, out no)) return no;
            return ActionQuote.Yes(new ActionPlan { Do = a, Target = t }, price);
        }

        private static void PerformDazzle(Battle b, Unit actor, in ActionQuote q)
        {
            Unit t = q.Plan.Target;
            Pay(actor, q);
            actor.Facing = DirUtil.Toward(actor.Pos, t.Pos, actor.Facing);
            t.States.Put(new DazzledState(true, b.Round));
            b.Emit(EventType.Dazzled, actor.Id, t.Id, b.Cfg.DazzleHitPenalty, actor.Pos, t.Pos);
            b.Provoke(t, actor);
        }
    }
}
