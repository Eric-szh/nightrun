using System;
using System.Collections.Generic;

namespace NightRun.Rules
{

    internal static partial class ActionDesk
    {

        private static ActionQuote CheckSearch(Battle b, Unit actor, BattleAction a)
        {
            ActionQuote no;
            Container c = a.TargetId >= 0 && a.TargetId < b.Containers.Count ? b.Containers[a.TargetId] : null;

            if (c == null || c.Emptied) return ActionQuote.No(c != null && c.Searched ? "empty" : "target");
            if (!b.Grid.Adjacent(actor.Pos, c.Pos)) return ActionQuote.No("reach");
            if (c.CardLocked && !(b.CaptainCardRoom && b.HasGateCard)) return ActionQuote.No("card");
            LockedBox locked = c.Locked ? b.LockedBoxOf(c.Id) : null;
            if (locked != null && locked.Layer == 0) return ActionQuote.No("locked");
            if (!Ap(actor, b.ChoreCost, out no)) return no;
            return ActionQuote.Yes(new ActionPlan { Do = a }, new ActionPrice { Ap = b.ChoreCost });
        }

        private static void PerformSearch(Battle b, IActionHost h, Unit actor, in ActionQuote q)
        {
            BattleAction a = q.Plan.Do;
            Container c = b.Containers[a.TargetId];
            Pay(actor, q);
            if (c.CardLocked) { c.CardLocked = false; b.HasGateCard = false; b.GateCardUsed = true; }
            bool again = c.Searched;
            c.Searched = true;
            if (!again) b.Stats.ContainersSearched++;
            b.Emit(EventType.Searched, actor.Id, c.Id, again ? 1 : 0, actor.Pos, c.Pos);
            if (!c.Locked || !b.LockedBoxOf(c.Id).Allowed) h.CaughtStealing(actor);
            h.CheckObjective();
        }

        private static ActionQuote CheckOpenDoor(Battle b, Unit actor, BattleAction a)
        {
            ActionQuote no;
            Door d = a.TargetId >= 0 && a.TargetId < b.Doors.Count ? b.Doors[a.TargetId] : null;
            if (d == null || d.Open) return ActionQuote.No("target");
            if (d.Shutter) return ActionQuote.No("shutter");
            if (d.Locked) return ActionQuote.No("locked");
            if (!b.Grid.Adjacent(actor.Pos, d.Pos)) return ActionQuote.No("reach");
            if (!Ap(actor, b.ChoreCost, out no)) return no;
            return ActionQuote.Yes(new ActionPlan { Do = a }, new ActionPrice { Ap = b.ChoreCost });
        }

        private static void PerformOpenDoor(Battle b, Unit actor, in ActionQuote q)
        {
            BattleAction a = q.Plan.Do;
            Door d = b.Doors[a.TargetId];
            Pay(actor, q);
            d.Open = true;
            actor.Facing = DirUtil.Toward(actor.Pos, d.Pos, actor.Facing);
            b.Emit(EventType.DoorOpened, actor.Id, d.Id, 0, actor.Pos, d.Pos);
        }


        private static ActionQuote CheckUnlock(Battle b, Unit actor, BattleAction a)
        {
            ActionQuote no;
            Door d = a.TargetId >= 0 && a.TargetId < b.Doors.Count ? b.Doors[a.TargetId] : null;
            if (d != null && d.Shutter) return CheckPryShutter(b, actor, a);
            if (d == null || d.Open || !d.Locked) return ActionQuote.No("target");
            if (d.CardDept > 0) return ActionQuote.No("card");
            if (!b.Grid.Adjacent(actor.Pos, d.Pos)) return ActionQuote.No("reach");
            bool crowbar = a.Hand == 1;
            if (!b.IsYou(actor) || (crowbar ? !b.HasCrowbar : !b.HasWire)) return ActionQuote.No("tool");
            if (!Ap(actor, b.LockOpenCost(crowbar), out no)) return no;
            return ActionQuote.Yes(new ActionPlan { Do = a }, new ActionPrice { Ap = b.LockOpenCost(crowbar) });
        }

        private static void PerformUnlock(Battle b, IActionHost h, Unit actor, in ActionQuote q)
        {
            BattleAction a = q.Plan.Do;
            Door d = b.Doors[a.TargetId];
            if (d.Shutter) { PerformPryShutter(b, h, actor, q); if (d.Open) d.Welded = false; return; }
            bool crowbar = a.Hand == 1;
            Pay(actor, q);
            actor.Facing = DirUtil.Toward(actor.Pos, d.Pos, actor.Facing);
            if (crowbar || DevTape.Wire(b, actor, h.Rng.Percent(b.Cfg.LockWireChance)))
            {
                d.Locked = false;
                d.Open = true;
                b.Emit(EventType.Unlocked, actor.Id, d.Id, crowbar ? 1 : 0, actor.Pos, d.Pos);
            }
            else b.Emit(EventType.UnlockFailed, actor.Id, d.Id, 0, actor.Pos, d.Pos);

            if (crowbar) h.CrowbarSound(actor.Pos);
            h.CaughtStealing(actor);
        }


        private static ActionQuote CheckPryShutter(Battle b, Unit actor, BattleAction a)
        {
            ActionQuote no;
            Door d = b.Doors[a.TargetId];
            if (d.Open) return ActionQuote.No("target");
            if (a.Hand != 1) return ActionQuote.No("shutter");
            if (!b.IsYou(actor) || !b.HasCrowbar) return ActionQuote.No("tool");
            if (!b.Grid.Adjacent(actor.Pos, d.Pos)) return ActionQuote.No("reach");
            if (!Ap(actor, b.ShutterPryAp, out no)) return no;
            return ActionQuote.Yes(new ActionPlan { Do = a }, new ActionPrice { Ap = b.ShutterPryAp });
        }

        private static void PerformPryShutter(Battle b, IActionHost h, Unit actor, in ActionQuote q)
        {
            BattleAction a = q.Plan.Do;
            Door d = b.Doors[a.TargetId];
            Pay(actor, q);
            actor.Facing = DirUtil.Toward(actor.Pos, d.Pos, actor.Facing);
            bool won = h.Rng.Percent(b.Cfg.ShutterPryChance);
#if !NR_RELEASE
            DevTape.Roll(b, TapeKind.ShutterPry, b.Cfg.ShutterPryChance, 100, won, null, actor);
#endif
            if (won)
            {
                d.Open = true;
                d.Pried = true;
                b.Emit(EventType.Unlocked, actor.Id, d.Id, 1, actor.Pos, d.Pos);
            }
            else b.Emit(EventType.UnlockFailed, actor.Id, d.Id, 1, actor.Pos, d.Pos);
            h.QuietNoise(actor.Pos, b.Cfg.ShutterPryRadius, NoiseKind.Crowbar, AlertSource.Crowbar);
            h.CaughtStealing(actor);
        }


        private static ActionQuote CheckSwipeCard(Battle b, Unit actor, BattleAction a)
        {
            ActionQuote no;
            Door d = a.TargetId >= 0 && a.TargetId < b.Doors.Count ? b.Doors[a.TargetId] : null;
            if (d == null || d.Open || d.CardDept <= 0) return ActionQuote.No("target");
            int card = a.Hand;
            bool gateCard = card == KeyCards.GateCard;
            if (!KeyCards.Accepts(d.CardDept, card) || (gateCard ? !b.HasGateCard : actor.Keys == null || actor.Keys[card] <= 0)) return ActionQuote.No("card");
            if (!b.Grid.Adjacent(actor.Pos, d.Pos)) return ActionQuote.No("reach");
            int cost = b.SwipeCost(card);
            if (!Ap(actor, cost, out no)) return no;
            return ActionQuote.Yes(new ActionPlan { Do = a }, new ActionPrice { Ap = cost });
        }

        private static void PerformSwipeCard(Battle b, IActionHost h, Unit actor, in ActionQuote q)
        {
            BattleAction a = q.Plan.Do;
            Door d = b.Doors[a.TargetId];
            int card = a.Hand;
            bool gateCard = card == KeyCards.GateCard;
            Pay(actor, q);
            if (gateCard) { b.HasGateCard = false; b.GateCardUsed = true; }
            else actor.Keys[card]--;
            actor.Facing = DirUtil.Toward(actor.Pos, d.Pos, actor.Facing);
            d.Locked = false;
            d.Open = true;
            b.MercPostSwipe = true;
            b.Emit(EventType.CardSwiped, actor.Id, d.Id, card, actor.Pos, d.Pos);
            h.AlertOnSwipe();
        }


        private static ActionQuote CheckPressSwitch(Battle b, Unit actor, BattleAction a)
        {
            ActionQuote no;
            ShutterSwitch s = a.TargetId >= 0 && a.TargetId < b.Switches.Count ? b.Switches[a.TargetId] : null;
            if (s == null) return ActionQuote.No("target");
            if (b.SwitchOn(s)) return ActionQuote.No("open");
            if (!b.Grid.Adjacent(actor.Pos, s.Pos)) return ActionQuote.No("reach");
            if (!Ap(actor, b.ShutterSwitchAp, out no)) return no;
            return ActionQuote.Yes(new ActionPlan { Do = a }, new ActionPrice { Ap = b.ShutterSwitchAp });
        }

        private static void PerformPressSwitch(Battle b, IActionHost h, Unit actor, in ActionQuote q)
        {
            BattleAction a = q.Plan.Do;
            ShutterSwitch s = b.Switches[a.TargetId];
            Pay(actor, q);
            actor.Facing = DirUtil.Toward(actor.Pos, s.Pos, actor.Facing);
            var raised = new List<Pos>();
            foreach (int d in s.Doors) if (!b.Doors[d].Open) { b.Doors[d].Open = true; raised.Add(b.Doors[d].Pos); }
            b.Emit(EventType.ShutterRaised, actor.Id, s.Id, raised.Count, actor.Pos, s.Pos);
            var sources = new List<KeyValuePair<Pos, int>> { new KeyValuePair<Pos, int>(actor.Pos, b.Cfg.ShutterSwitchRadius) };
            foreach (Pos p in raised) sources.Add(new KeyValuePair<Pos, int>(p, b.Cfg.ShutterLiftRadius));
            h.QuietNoises(sources, NoiseKind.Shutter, AlertSource.Switch);

            int n = 0;
            Pos at = actor.Pos;
            foreach (Door d in b.Doors) if (d.Welded && d.Open) { d.Open = false; n++; at = d.Pos; }
            if (n > 0) b.Emit(EventType.HardCardFx, actor.Id, -1, (int)CardKind.CartelWeld, actor.Pos, at);
        }


        private static ActionQuote CheckCutAlarm(Battle b, Unit actor, BattleAction a)
        {
            ActionQuote no;
            if (!b.AlarmArmed) return ActionQuote.No("target");
            if (!b.IsYou(actor) || !b.HasWireCutter) return ActionQuote.No("tool");
            if (!b.Grid.Adjacent(actor.Pos, b.Alarm.Cell)) return ActionQuote.No("reach");
            if (!Ap(actor, b.AlarmCutAp, out no)) return no;
            return ActionQuote.Yes(new ActionPlan { Do = a }, new ActionPrice { Ap = b.AlarmCutAp });
        }

        private static void PerformCutAlarm(Battle b, Unit actor, in ActionQuote q)
        {
            Pay(actor, q);
            actor.Facing = DirUtil.Toward(actor.Pos, b.Alarm.Cell, actor.Facing);
            b.Alarm.State = AlarmState.Cut;
            Unit runner = b.AlarmRunner;
            if (runner != null && (runner.Intent.Kind == IntentKind.AlarmRun || runner.Intent.Kind == IntentKind.AlarmPull)) runner.Intent = new Intent();
            b.AlarmRunnerId = -1;
            b.Emit(EventType.AlarmCut, actor.Id, 0, 0, actor.Pos, b.Alarm.Cell);
            foreach (Unit u in b.Units)
            {
                if (u.IsAlly || u.Down || u.Pest) continue;
                if (u.Mood != Mood.Pacified && u.Mood != Mood.Waiting && u.Mood != Mood.Challenging) continue;
                if (!b.Sees(u, actor.Pos, u.Mood != Mood.Pacified)) continue;
                b.Emit(EventType.AlarmCutSeen, u.Id, actor.Id, 0, u.Pos, actor.Pos);
                b.BecomeHostile(u, actor);
            }
        }


        private static ActionQuote CheckTakeGateCard(Battle b, Unit actor, BattleAction a)
        {
            Pos cell;
            if (!b.GateCardCell(out cell)) return ActionQuote.No("target");
            if (!b.Grid.Touches(actor.Pos, cell)) return ActionQuote.No("reach");
            return ActionQuote.Yes(new ActionPlan { Do = a, Cell = cell }, default(ActionPrice));
        }

        private static void PerformTakeGateCard(Battle b, IActionHost h, Unit actor, in ActionQuote q)
        {
            Pos cell = q.Plan.Cell;
            Pay(actor, q);
            h.TakeGateCard(cell);
            b.Emit(EventType.GateCardTaken, actor.Id, 0, 0, actor.Pos, cell);
        }


        private static ActionQuote CheckTipShelf(Battle b, Unit actor, BattleAction a)
        {
            ActionQuote no;
            Pos shelf = a.Cell;
            Topple t = b.ToppleAt(shelf);
            if (t == null) return ActionQuote.No("target");
            if (Math.Abs(shelf.X - actor.Pos.X) + Math.Abs(shelf.Y - actor.Pos.Y) != 1) return ActionQuote.No("reach");
            List<Pos> cells;
            if (!b.TipCells(actor.Pos, shelf, out cells)) return ActionQuote.No("wall");
            if (!Ap(actor, t.Ap, out no)) return no;
            return ActionQuote.Yes(new ActionPlan { Do = a, Cells = cells }, new ActionPrice { Ap = t.Ap });
        }

        private static void PerformTipShelf(Battle b, IActionHost h, Unit actor, in ActionQuote q)
        {
            BattleAction a = q.Plan.Do;
            Pos shelf = a.Cell;
            Pay(actor, q);
            actor.Facing = DirUtil.Toward(actor.Pos, shelf, actor.Facing);
            h.TipDown(actor, shelf, q.Plan.Cells);
        }


        private static ActionQuote CheckSetTrap(Battle b, Unit actor, BattleAction a)
        {
            ActionQuote no;
            if (b.TrapsInHandOf(actor) <= 0) return ActionQuote.No("notrap");
            if (!b.Grid.InBounds(a.Cell) || !b.Grid.Walkable(a.Cell) || b.ClosedDoorAt(a.Cell) || b.AlarmBlocks(a.Cell) || b.TrapAt(a.Cell) != null) return ActionQuote.No("target");
            if (!b.Grid.Adjacent(actor.Pos, a.Cell)) return ActionQuote.No("reach");
            if (b.UnitAt(a.Cell) != null) return ActionQuote.No("occupied");
            if (!Ap(actor, b.TrapSetCost, out no)) return no;
            return ActionQuote.Yes(new ActionPlan { Do = a }, new ActionPrice { Ap = b.TrapSetCost });
        }

        private static void PerformSetTrap(Battle b, Unit actor, in ActionQuote q)
        {
            BattleAction a = q.Plan.Do;
            Pay(actor, q);
            b.Traps.Add(new Trap { Pos = a.Cell });
            actor.Facing = DirUtil.Toward(actor.Pos, a.Cell, actor.Facing);
            b.Emit(EventType.TrapSet, actor.Id, 0, 0, actor.Pos, a.Cell);
        }


        private static ActionQuote CheckTakeTrap(Battle b, Unit actor, BattleAction a)
        {
            ActionQuote no;
            Trap t = b.TrapAt(a.Cell);
            if (t == null) return ActionQuote.No("target");
            if (!b.Grid.Touches(actor.Pos, a.Cell)) return ActionQuote.No("reach");
            if (!Ap(actor, b.TrapTakeCost, out no)) return no;
            return ActionQuote.Yes(new ActionPlan { Do = a }, new ActionPrice { Ap = b.TrapTakeCost });
        }

        private static void PerformTakeTrap(Battle b, Unit actor, in ActionQuote q)
        {
            BattleAction a = q.Plan.Do;
            Pay(actor, q);
            b.Traps.Remove(b.TrapAt(a.Cell));
            b.Emit(EventType.TrapTaken, actor.Id, 0, 0, actor.Pos, a.Cell);
        }


        private static ActionQuote CheckLaser(Battle b, Unit actor, BattleAction a)
        {
            ActionQuote no;
            ActionPrice price;
            if (!b.LaserReadyOf(actor)) return ActionQuote.No("nolaser");
            int hand = b.LaserHandFor(actor, a.Hand);
            Pos c = a.Cell;
            if (!b.Grid.InBounds(c)) return ActionQuote.No("target");
            Terrain t = b.Grid.Get(c);
            if (t == Terrain.FullCover || t == Terrain.Void || b.ClosedDoorAt(c)) return ActionQuote.No("target");
            if (!b.Grid.Within(actor.Pos, c, b.Cfg.LaserRange)) return ActionQuote.No("far", b.Cfg.LaserRange);
            if (c != actor.Pos && !b.CanSee(actor.Pos, c)) return ActionQuote.No("sight");
            if (!CanPay(b, actor, ActionType.Laser, hand, out price, out no)) return no;
            return ActionQuote.Yes(new ActionPlan { Do = a }, price);
        }

        private static void PerformLaser(Battle b, IActionHost h, Unit actor, in ActionQuote q)
        {
            BattleAction a = q.Plan.Do;
            Pos c = a.Cell;
            Pay(actor, q);
            Unit u = b.LaserLureTarget(c);
            if (u != null) h.Lure(u, c, 1);
            else b.Emit(EventType.Lured, Battle.RoomUnit, 1, 0, c, c);
            if (b.AlertShown) h.RaiseAlert(b.Cfg.LaserAlert, true, AlertSource.Laser, u != null ? u.Id : 0);
        }


        private static bool PerformRegistered(Battle b, Unit actor, in ActionQuote q)
        {
            Pay(actor, q);
            if (q.Plan.Act.Run(b, actor, q)) return true;
            Pay(actor, ActionQuote.Yes(q.Plan, new ActionPrice { Ap = -q.BaseAp, Stamina = -q.Stamina }));
            return false;
        }


        private static ActionQuote CheckBreathe(Battle b, Unit actor, BattleAction a)
        {
            ActionQuote no;
            ActionPrice price;
            if (actor.Stamina >= b.StaminaCapOf(actor)) return ActionQuote.No("full");
            Needs n = actor.Needs;
            if (n != null && (n.Starving || n.Dehydrated)) return ActionQuote.No("spent");
            if (b.BreatheGainNow(actor) <= 0) return ActionQuote.No("zero");
            if (!CanPay(b, actor, ActionType.Breathe, -1, out price, out no)) return no;
            StaminaRules.NeedsCost(n, b.Cfg.BreatheFed, b.Cfg.BreatheWater, out price.Kcal, out price.Water);
            return ActionQuote.Yes(new ActionPlan { Do = a }, price);
        }

        private static void PerformBreathe(Battle b, Unit actor, in ActionQuote q)
        {
            int gain = b.BreatheGainNow(actor);
            Pay(actor, q);
            ApLedger.Adjust(b, actor, 0, gain, 0, ApWhy.Breathe);
            int fed = 0, ml = 0;
            StaminaRules.PayNeeds(actor.Needs, b.Cfg.BreatheFed, b.Cfg.BreatheWater, out fed, out ml);
            b.Emit(EventType.Breathed, actor.Id, fed, gain, new Pos(ml, 0), actor.Pos);
        }



        private static Door ShutDoor(Battle b, int id)
        {
            Door d = id >= 0 && id < b.Doors.Count ? b.Doors[id] : null;
            return d != null && d.Shutter && !d.Open ? d : null;
        }


        private static bool Smashable(Battle b, BattleAction a, out Door door, out Pos at)
        {
            door = a.TargetId >= 0 ? ShutDoor(b, a.TargetId) : null;
            at = door != null ? door.Pos : a.Cell;
            return door != null || a.TargetId < 0 && b.Breakable(a.Cell) != null;
        }


        private static ActionQuote CheckBashShutter(Battle b, Unit actor, BattleAction a)
        {
            ActionQuote no;
            WeaponSpec w = b.WeaponInHand(actor, a.Hand);
            if (b.BothHandsOnGunOf(actor) || TwoHands.Blocked(actor.Hands, a.Hand)) return ActionQuote.No("twohand");
            if (w == null || !w.IsMelee) return ActionQuote.No("weapon");
            string why;
            if (b.ZapMeleeBlocked(actor, w, a.Hand, out why)) return ActionQuote.No(why);
            Door d; Pos at;
            if (!Smashable(b, a, out d, out at)) return ActionQuote.No("target");
            if (!(d != null ? b.Grid.Adjacent(actor.Pos, at) : PoolsState.Span(b, at).Exists(c => b.Grid.Adjacent(actor.Pos, c)))) return ActionQuote.No("reach");
            int cost = b.MeleeCost(actor, w);
            if (!Ap(actor, cost, out no)) return no;
            return ActionQuote.Yes(new ActionPlan { Do = a }, new ActionPrice { Ap = cost });
        }

        private static void PerformBashShutter(Battle b, IActionHost h, Unit actor, in ActionQuote q)
        {
            BattleAction a = q.Plan.Do;
            Door d; Pos at;
            Smashable(b, a, out d, out at);
            Pay(actor, q);
            actor.Facing = DirUtil.Toward(actor.Pos, at, actor.Facing);
            b.Attacked(actor);
            b.Smash(actor, d, at, a.Hand, null, 0);
            h.QuietNoise(actor.Pos, b.Cfg.ShutterPryRadius, NoiseKind.Crowbar, AlertSource.Bash);
            if (d != null) h.CaughtStealing(actor);
        }


        private static ActionQuote CheckShootShutter(Battle b, Unit actor, BattleAction a)
        {
            ActionQuote no;
            HeldItem held;
            if (!GunIn(actor, a.Hand, out held, out no)) return no;
            if (held.Weapon.FiresGrenade) return ActionQuote.No("weapon");
            FireModeDef mode = b.ModeOf(held.Weapon);
            if (mode.Ground) return ActionQuote.No("band");
            Door d; Pos at;
            if (!Smashable(b, a, out d, out at)) return ActionQuote.No("target");
            if (!GunReady(b, held, out no)) return no;
            if (b.UtilFx(actor).NoPointBlank && Grid.PointBlank(actor.Pos, at)) return ActionQuote.No("bipod");
            if (d == null && held.Weapon.Shotgun && b.Grid.RangeCells(actor.Pos, at) > held.Weapon.RangeMax) return ActionQuote.No("reach");
            if (mode.OncePerRound && actor.PourRound == b.Round) return ActionQuote.No(mode.Source == GunRegistry.BuiltInSource ? "pour_used" : "mode_used");
            if (mode.NeedsWalk && actor.WalkedRound != b.Round) return ActionQuote.No(mode.Source == GunRegistry.BuiltInSource ? "pour_not_walked" : "mode_not_walked");
            Pos origin;
            if (!b.CanAimAt(actor, at, out origin)) return ActionQuote.No("sight");
            int cost = b.ShotCost(actor, held.Weapon);
            int stamina = b.ShotStamina(actor, a.Hand);
            if (!Stamina(actor, stamina, out no)) return no;
            if (!Ap(actor, cost, out no)) return no;
            return ActionQuote.Yes(new ActionPlan { Do = a, Held = held }, new ActionPrice { Ap = cost, Stamina = stamina });
        }

        private static void PerformShootShutter(Battle b, IActionHost h, Unit actor, in ActionQuote q)
        {
            BattleAction a = q.Plan.Do;
            Door d; Pos at;
            Smashable(b, a, out d, out at);
            HeldItem held = q.Plan.Held;
            Pay(actor, q);
            if (b.ModeOf(held.Weapon).OncePerRound) actor.PourRound = b.Round;
            b.ShootShutterNow(actor, a.Hand, d, at, b.Attacked(actor, true));
            if (d != null) h.CaughtStealing(actor);
        }


        private static void ShuttersAfterThrow(Battle b, Unit actor, in ActionQuote q)
        {
            ThrowableDef def = Throwables.Of(q.Plan.Do.Item);
            foreach (ThrowEffect e in def.Effects)
                if (e is BlastFx) b.ShuttersCaughtByThrow(actor, q.Plan.Do.Cell, def.Damage, def.Radius);
        }
    }
}
