namespace NightRun.Rules
{

    internal static partial class ActionDesk
    {




        private static ActionQuote CheckFire(Battle b, Unit actor, ActionPlan plan, Pos at, bool reaches = true)
        {
            ActionQuote no;
            HeldItem held = plan.Held;
            FireModeDef mode = b.ModeOf(held.Weapon);
            if (mode.Ground) return ActionQuote.No("band");
            if (!GunReady(b, held, out no)) return no;
            if (b.UtilFx(actor).NoPointBlank && Grid.PointBlank(actor.Pos, at)) return ActionQuote.No("bipod");
            if (!reaches) return ActionQuote.No("reach");
            if (mode.OncePerRound && actor.PourRound == b.Round) return ActionQuote.No(mode.Source == GunRegistry.BuiltInSource ? "pour_used" : "mode_used");
            if (mode.NeedsWalk && actor.WalkedRound != b.Round) return ActionQuote.No(mode.Source == GunRegistry.BuiltInSource ? "pour_not_walked" : "mode_not_walked");
            Pos origin;
            if (!b.CanAimAt(actor, at, out origin)) return ActionQuote.No("sight");
            int cost = b.ShotCost(actor, held.Weapon);
            int stamina = b.ShotStamina(actor, plan.Do.Hand);
            if (!Stamina(actor, stamina, out no)) return no;
            if (!Ap(actor, cost, out no)) return no;
            return ActionQuote.Yes(plan, new ActionPrice { Ap = cost, Stamina = stamina });
        }


        private static int PayFire(Battle b, Unit actor, in ActionQuote q)
        {
            Pay(actor, q);
            if (!q.Plan.Grenade && b.ModeOf(q.Plan.Held.Weapon).OncePerRound) actor.PourRound = b.Round;
            return b.Attacked(actor, true);
        }

        private static ActionQuote CheckShoot(Battle b, Unit actor, BattleAction a)
        {
            ActionQuote no;
            HeldItem held;
            if (!GunIn(actor, a.Hand, out held, out no)) return no;
            Unit t = b.Find(a.TargetId);
            if (t == null || t.Down || t.IsAlly) return ActionQuote.No("target");
            if (held.Weapon.FiresGrenade) return CheckGrenade(b, actor, a, held, t.Pos);
            return CheckFire(b, actor, new ActionPlan { Do = a, Held = held, Target = t }, t.Pos);
        }


        private static ActionQuote CheckShootAt(Battle b, Unit actor, BattleAction a)
        {
            ActionQuote no;
            HeldItem held;
            if (!GunIn(actor, a.Hand, out held, out no)) return no;
            if (held.Weapon.FiresGrenade) return CheckGrenade(b, actor, a, held, a.Cell);
            if (!held.Weapon.Shotgun) return ActionQuote.No("weapon");
            Unit t = b.ShotTargetAt(a.Cell);
            if (t != null) return CheckShoot(b, actor, BattleAction.Shoot(a.Hand, t.Id));
            return CheckFire(b, actor, new ActionPlan { Do = a, Held = held, Cell = a.Cell }, a.Cell);
        }


        private static ActionQuote CheckGrenade(Battle b, Unit actor, BattleAction a, HeldItem held, Pos c)
        {
            if (held.Weapon.UnderNow) { if (held.Weapon.UnderLoaded <= 0) return ActionQuote.No("underempty"); }
            else
            {
                if (held.Jammed) return ActionQuote.No("jammed");
                if (held.Loaded <= 0) return ActionQuote.No("empty");
            }
            string why;
            if (!b.GrenadeReach(actor.Pos, c, Battle.GrenadeKindOf(held), out why)) return ActionQuote.No(why, why == "far" ? b.Cfg.GrenadeRangeMax : why == "close" ? b.GrenadeRadius(Battle.GrenadeKindOf(held)) : 0);
            Pos origin;
            if (!b.CanAimAt(actor, c, out origin)) return ActionQuote.No("sight");
            ActionQuote no;
            if (!Ap(actor, b.GrenadeShotAp, out no)) return no;
            return ActionQuote.Yes(new ActionPlan { Do = a, Held = held, Cell = c, Grenade = true }, new ActionPrice { Ap = b.GrenadeShotAp });
        }

        private static void PerformShoot(Battle b, Unit actor, in ActionQuote q)
        {
            ActionPlan p = q.Plan;
            int nth = PayFire(b, actor, q);
            b.ResolveAttack(p.Grenade ? AttackSpecs.Grenade(b, actor, p.Do.Hand, p.Cell, nth) : AttackSpecs.Of(b, actor, p.Do, nth));
        }

        private static ActionQuote CheckBand(Battle b, Unit actor, BattleAction a)
        {
            ActionQuote no;
            HeldItem held = a.Hand >= 0 && a.Hand < actor.Hands.Length ? actor.Hands[a.Hand] : null;
            int cost = held != null ? b.ShotCost(actor, held.Weapon) : 0;
            if (!Ap(actor, cost, out no)) return no;
            BandPlan band = MgBand.Plan(b, actor, a.Hand, a.Cell, a.Cell2);
            if (band.Why != null) return ActionQuote.No(band.Why);
            return ActionQuote.Yes(new ActionPlan { Do = a, Band = band }, new ActionPrice { Ap = cost });
        }

        private static void PerformBand(Battle b, Unit actor, in ActionQuote q)
        {
            Pay(actor, q);
            int nth = b.Attacked(actor, true);
            b.ResolveAttack(AttackSpecs.Band(b, actor, q.Plan.Do.Hand, q.Plan.Band, nth));
        }

        private static ActionQuote CheckVolley(Battle b, Unit actor, BattleAction a)
        {
            ActionQuote no;
            if (!b.VolleyHands(actor)) return ActionQuote.No("nodual");
            int h1 = a.Hand == 1 ? 1 : 0;
            HeldItem g1 = actor.Hands[h1], g2 = actor.Hands[1 - h1];
            if (g1.Jammed || g2.Jammed) return ActionQuote.No("jammed");
            if (g1.Loaded <= 0 || g2.Loaded <= 0) return ActionQuote.No("empty");
            if (g1.NeedsBolt || g2.NeedsBolt) return ActionQuote.No("bolt");
            Unit t1 = b.Find(a.TargetId), t2 = b.Find(a.TargetId2);
            if (!Battle.Standing(t1) || !Battle.Standing(t2)) return ActionQuote.No("target");
            if (!b.ShotSees(actor, actor.Pos, t1.Pos) || !b.ShotSees(actor, actor.Pos, t2.Pos)) return ActionQuote.No("sight");
            if (b.BipodBlocks(actor, t1) || b.BipodBlocks(actor, t2)) return ActionQuote.No("bipod");
            ActionPrice price;
            if (!CanPay(b, actor, ActionType.Volley, h1, out price, out no)) return no;
            return ActionQuote.Yes(new ActionPlan { Do = a }, price);
        }

        private static void PerformVolley(Battle b, Unit actor, in ActionQuote q)
        {
            Pay(actor, q);
            SkillUsesState.Count(actor, ActionType.Volley);
            int nth = b.Attacked(actor, true);
            b.ResolveAttack(AttackSpecs.Of(b, actor, q.Plan.Do, nth));
        }

        private static ActionQuote CheckCqb(Battle b, Unit actor, BattleAction a)
        {
            ActionQuote no;
            int gun, blade;
            if (!b.CqbHands(actor, out gun, out blade)) return ActionQuote.No("nodual");
            if (!GunReady(b, actor.Hands[gun], out no)) return no;
            if (b.UtilFx(actor).NoPointBlank) return ActionQuote.No("bipod");
            ActionPrice price;
            if (!CanPay(b, actor, ActionType.Cqb, -1, out price, out no)) return no;
            Unit t = b.Find(a.TargetId);
            if (!CanTarget(t)) return ActionQuote.No("target");
            if (!CanWalkIn(b, actor, a, t)) return ActionQuote.No("reach");
            return ActionQuote.Yes(new ActionPlan { Do = a, Hand = gun, Hand2 = blade, Target = t }, price);
        }


        private static bool PerformCqb(Battle b, IActionHost h, Unit actor, in ActionQuote q)
        {
            int gun = q.Plan.Hand, blade = q.Plan.Hand2;
            Unit t = q.Plan.Target;
            if (!WalkIn(b, h, actor, q.Plan.Do)) return false;
            Pay(actor, q);
            SkillUsesState.Count(actor, ActionType.Cqb);
            if (!Strikes(b, actor, q.Plan.Do, t)) return true;
            int nth = b.Attacked(actor);
            Blow(h, () =>
            {
                b.Emit(EventType.CqbStep, actor.Id, t.Id, 0, new Pos(blade, 0), t.Pos);
                bool hit = b.ResolveAttack(AttackSpecs.Cut(b, actor, t, blade, nth)).MainLanded;
                if (!t.Down && !b.IsOver)
                {
                    b.Emit(EventType.CqbStep, actor.Id, t.Id, 1, new Pos(gun, 0), t.Pos);
                    b.ResolveAttack(AttackSpecs.Second(b, actor, gun, t, nth));
                }
                if (hit && !b.IsOver) ApLedger.GiveSteps(b, actor, b.Cfg.CqbAwayCells, ApWhy.Cqb);
            });
            return true;
        }


        private static ActionQuote CheckWatch(Battle b, Unit actor, BattleAction a)
        {
            ActionQuote no;
            bool snipe = a.Type == ActionType.Snipe;
            int h = snipe ? b.SnipeHandFor(actor, a.Hand) : b.WatchHandFor(actor, a.Hand);
            if (h < 0) return ActionQuote.No("nosight");
            HeldItem held = actor.Hands[h];
            if (held.Weapon.UnderNow) { if (held.Weapon.UnderLoaded <= 0) return ActionQuote.No("underempty"); }
            else if (!GunReady(b, held, out no)) return no;
            if (WatchStance.On(actor, b.Round)) return ActionQuote.No("already");
            if (NonShotState.Now(actor)) return ActionQuote.No("attacked");
            ActionPrice price;
            if (!CanPay(b, actor, a.Type, h, out price, out no)) return no;
            Unit t = snipe && a.TargetId > 0 ? b.Find(a.TargetId) : null;
            if (snipe && !Battle.SnipeCandidate(t)) return ActionQuote.No("target");
            return ActionQuote.Yes(new ActionPlan { Do = a, Hand = h, Target = t }, price);
        }

        private static void PerformWatch(Battle b, IActionHost h, Unit actor, in ActionQuote q)
        {
            int hand = q.Plan.Hand;
            Pay(actor, q);
            actor.Watching = true;
            actor.WatchHand = hand;
            actor.WatchTarget = q.Plan.Target != null ? q.Plan.Target.Id : 0;
            WatchStance.Note(actor, b.Round);
            b.Emit(EventType.Watching, actor.Id, 0, hand, actor.Pos, actor.Pos);
            b.Glint(actor, hand);
            h.ReactToStance(actor);
        }
    }
}
