using System;

namespace NightRun.Rules
{

    internal static partial class ActionDesk
    {




        private static ActionQuote CheckAim(Battle b, Unit actor, BattleAction a)
        {
            ActionQuote no;
            int cost = b.AimCost(actor, a.Hand), hand = b.AimHand(actor, a.Hand);
            var price = new ActionPrice { Ap = cost, Stamina = b.AimStaminaOf(actor), Free = cost == 0 && !b.FarAimFree(actor, b.AimGun(actor, a.Hand)) ? FreeUse.Aim : FreeUse.None };
            bool stack = Stacking(b, actor, a.Hand, hand);
            if (stack)
            {
                if (!CanStack(b, actor, hand)) return ActionQuote.No("already");
                if (Battle.AimLayersOf(actor) >= b.AimMaxLayersOf(actor)) return ActionQuote.No("stackmax");
            }
            if (!stack && hand < 0) return ActionQuote.No("weapon");
            if (!Stamina(actor, price.Stamina, out no)) return no;
            if (!Ap(actor, cost, out no)) return no;
            return ActionQuote.Yes(new ActionPlan { Do = a, Hand = hand, Again = stack }, price);
        }


        private static bool Stacking(Battle b, Unit actor, int prefer, int hand)
        {
            bool otherHand = prefer >= 0 && prefer != actor.AimedHand && hand == prefer;
            return actor.Aimed && !otherHand && actor.AimOnId == 0;
        }


        private static bool CanStack(Battle b, Unit actor, int hand)
        {
            WeaponSpec w = b.WeaponInHand(actor, actor.AimedHand);
            return b.UtilFx(actor).AimStack && hand == actor.AimedHand && w != null && w.IsGun;
        }

        private static void PerformAim(Battle b, Unit actor, in ActionQuote q)
        {
            Pay(actor, q);
            if (q.Free == FreeUse.Aim) actor.FreeAimsUsed++;
            if (q.Plan.Again)
            {
                actor.AimStacks = Battle.AimLayersOf(actor) + 1;
                b.Emit(EventType.Aimed, actor.Id, 0, actor.AimStacks, actor.Pos, actor.Pos);
            }
            else
            {
                actor.Aimed = true;
                actor.AimStacks = 1;
                actor.AimOnId = 0;
                actor.AimedHand = q.Plan.Hand;
                b.Emit(EventType.Aimed, actor.Id, 0, 0, actor.Pos, actor.Pos);
            }
            GunParts.AfterAimAction(b, actor);
            b.Glint(actor, q.Plan.Hand);
        }





        private static ActionQuote CheckReload(Battle b, Unit actor, BattleAction a)
        {
            if (a.Under) return CheckUnderReload(b, actor, a);
            ActionQuote no;
            HeldItem held;
            if (!GunIn(actor, a.Hand, out held, out no) && !b.ZapIn(actor, a.Hand, out held)) return no;
            ActionPrice price = ReloadPrice(b, actor, held.Weapon);
            AmmoKind kind = a.PickRounds ? a.Rounds : b.ReloadRounds(actor, a.Hand);
            if (held.Weapon.EatsCells)
            {
                string why;
                if (a.PickRounds) return ActionQuote.No("noammo");
                if (!Reloading.SwapCell(held, actor.Cells, a.PickCell, a.CellType, true, out why)) return ActionQuote.No(why);
                if (!Ap(actor, price.Ap, out no)) return no;
                return ActionQuote.Yes(new ActionPlan { Do = a, Held = held }, price);
            }
            int have;
            actor.Ammo.TryGetValue(AmmoKeys.Key(held.Weapon.Caliber, kind), out have);

            if (have <= 0) return ActionQuote.No("noammo");
            if (held.Loaded >= held.Weapon.Magazine && (!a.PickRounds || held.Rounds == kind)) return ActionQuote.No("full");
            if (!Ap(actor, price.Ap, out no)) return no;
            return ActionQuote.Yes(new ActionPlan { Do = a, Held = held, Rounds = kind }, price);
        }


        private static ActionPrice ReloadPrice(Battle b, Unit actor, WeaponSpec w)
        {
            int cost = b.ReloadCostOf(actor, w);
            bool free = cost == 0 && !w.FreeReloadReady && actor.FreeReloadsUsed < w.FreeReloads && b.PaidReloadCost(actor, w) > 0;
            return new ActionPrice { Ap = cost, Free = free ? FreeUse.Reload : FreeUse.None };
        }


        private static void PerformLoad(Battle b, Unit actor, in ActionQuote q)
        {
            bool under = q.Plan.Do.Under;
            if (q.Plan.Do.Type == ActionType.CellIn) PerformCellIn(b, actor, q);
            else if (under) PerformUnderReload(b, actor, q);
            else PerformReload(b, actor, q);
            ReloadedNews.Tell(b, actor, q.Plan.Held, under);
        }






        private static void PerformReload(Battle b, Unit actor, in ActionQuote q)
        {
            BattleAction a = q.Plan.Do;
            HeldItem held = q.Plan.Held;
            bool cell = held.Weapon.EatsCells;
            Pay(actor, q);
            if (q.Free == FreeUse.Reload) actor.FreeReloadsUsed++;
            string why;
            if (cell) Reloading.SwapCell(held, actor.Cells, a.PickCell, a.CellType, false, out why);
            else Reloading.LoadFromStock(held, q.Plan.Rounds, actor.Ammo);
            b.StatsOf(actor).AmmoUsed++;
            b.Emit(EventType.Reloaded, actor.Id, cell ? Battle.ReloadedCell : (int)q.Plan.Rounds, held.Loaded, actor.Pos, actor.Pos);
        }


        private static ActionQuote CheckUnderReload(Battle b, Unit actor, BattleAction a)
        {
            ActionQuote no;
            HeldItem held;
            if (!GunIn(actor, a.Hand, out held, out no)) return no;
            if (!held.Weapon.CanUnder) return ActionQuote.No("weapon");
            if (held.Weapon.UnderLoaded > 0) return ActionQuote.No("full");
            AmmoKind kind = a.Rounds;
            if (a.PickRounds ? UnderRounds.Of(actor.Grenades25By, a.Rounds) <= 0 : !UnderRounds.Pick(actor.Grenades25By, held.Weapon.UnderKind, out kind)) return ActionQuote.No("noammo");
            int cost = b.UnderReloadCost;
            if (!Ap(actor, cost, out no)) return no;
            return ActionQuote.Yes(new ActionPlan { Do = a, Held = held, Rounds = kind }, new ActionPrice { Ap = cost });
        }

        private static void PerformUnderReload(Battle b, Unit actor, in ActionQuote q)
        {
            BattleAction a = q.Plan.Do;
            HeldItem held = q.Plan.Held;
            AmmoKind kind = q.Plan.Rounds;
            Pay(actor, q);
            int[] left = UnderRounds.Copy(actor.Grenades25By);
            left[(int)kind]--;
            actor.Grenades25By = left;
            held.Weapon.UnderLoaded = 1;
            held.Weapon.UnderKind = kind;
            b.Emit(EventType.UnderLoaded, actor.Id, a.Hand, (int)kind, actor.Pos, actor.Pos);
        }


        private static ActionQuote CheckCellIn(Battle b, Unit actor, BattleAction a)
        {
            ActionQuote no;
            HeldItem held;
            if (!GunIn(actor, a.Hand, out held, out no) && !b.ZapIn(actor, a.Hand, out held)) return no;
            if (held.Weapon == null || !held.Weapon.EatsCells) return ActionQuote.No("weapon");
            ActionPrice price = ReloadPrice(b, actor, held.Weapon);
            if (!Ap(actor, price.Ap, out no)) return no;
            return ActionQuote.Yes(new ActionPlan { Do = a, Held = held }, price);
        }

        private static void PerformCellIn(Battle b, Unit actor, in ActionQuote q)
        {
            HeldItem held = q.Plan.Held;
            Pay(actor, q);
            if (q.Free == FreeUse.Reload) actor.FreeReloadsUsed++;
            BoltAction.Chamber(held);
            b.StatsOf(actor).AmmoUsed++;
            b.Emit(EventType.Reloaded, actor.Id, Battle.ReloadedCell, held.Loaded, actor.Pos, actor.Pos);
        }

        private static ActionQuote CheckBolt(Battle b, Unit actor, BattleAction a)
        {
            ActionQuote no;
            HeldItem held;
            if (!GunIn(actor, a.Hand, out held, out no)) return no;
            if (!held.NeedsBolt) return ActionQuote.No("nobolt");
            int cost = held.Weapon.BoltCost;
            if (!Ap(actor, cost, out no)) return no;
            return ActionQuote.Yes(new ActionPlan { Do = a, Held = held }, new ActionPrice { Ap = cost });
        }

        private static void PerformBolt(Battle b, Unit actor, in ActionQuote q)
        {
            HeldItem held = q.Plan.Held;
            Pay(actor, q);
            BoltAction.Chamber(held);
            b.Emit(EventType.Bolted, actor.Id, 0, 0, actor.Pos, actor.Pos);
        }

        private static ActionQuote CheckClearJam(Battle b, Unit actor, BattleAction a)
        {
            ActionQuote no;
            HeldItem held;
            if (!GunIn(actor, a.Hand, out held, out no)) return no;
            int cost = b.ClearJamCost(held.Weapon);
            if (!held.Jammed) return ActionQuote.No("notjammed");
            if (!Ap(actor, cost, out no)) return no;
            return ActionQuote.Yes(new ActionPlan { Do = a, Held = held }, new ActionPrice { Ap = cost });
        }

        private static void PerformClearJam(Battle b, Unit actor, in ActionQuote q)
        {
            HeldItem held = q.Plan.Held;
            Pay(actor, q);
            held.Jammed = false;
            b.Emit(EventType.JamCleared, actor.Id, 0, 0, actor.Pos, actor.Pos);
        }


        private static ActionQuote CheckFixArmor(Battle b, Unit actor, BattleAction a)
        {
            ActionQuote no;
            Unit p = actor;
            if (p.Fabrics <= 0) return ActionQuote.No("nofabric");
            int i = b.FixArmorPick(actor);
            if (i < 0) return ActionQuote.No("nothing");
            if (!Ap(actor, b.FixArmorCost, out no)) return no;
            return ActionQuote.Yes(new ActionPlan { Do = a, Index = i }, new ActionPrice { Ap = b.FixArmorCost });
        }

        private static void PerformFixArmor(Battle b, Unit actor, in ActionQuote q)
        {
            Unit p = actor;
            int i = q.Plan.Index;
            Pay(actor, q);
            p.Fabrics--;
            int pct = 100;
            int[] pcts = p.FabricPcts;
            if (pcts != null && pcts.Length > 0)
            {
                pct = pcts[0];
                var rest = new int[pcts.Length - 1];
                Array.Copy(pcts, 1, rest, 0, rest.Length);
                p.FabricPcts = rest;
            }
            ArmorKit k = p.Kit.Clone();
            int was = k.Pieces[i].Dur;
            k.Pieces[i].Dur = ArmorDefs.FabricRepaired(was, k.Pieces[i].Max, pct);
            p.Kit = k;
            b.Emit(EventType.ArmorFixed, p.Id, k.Dur, i, p.Pos, p.Pos);
            b.Emit(EventType.ArmorMended, p.Id, 0, k.Pieces[i].Dur - was, p.Pos, p.Pos);
        }


        private static ActionQuote CheckEquip(Battle b, Unit actor, BattleAction a)
        {
            ActionQuote no;
            if (a.Hand < 0 || a.Hand >= actor.Hands.Length) return ActionQuote.No("hand");

            if (TwoHands.Clash(actor.Hands[1 - a.Hand], a.Held)) return ActionQuote.No("twohand");
            int cost = b.EquipCost(actor, a.Held);
            if (!Ap(actor, cost, out no)) return no;
            return ActionQuote.Yes(new ActionPlan { Do = a }, new ActionPrice { Ap = cost, Free = b.ToolboxFree(actor, a.Held) ? FreeUse.Toolbox : FreeUse.None });
        }

        private static void PerformEquip(Battle b, IActionHost h, Unit actor, in ActionQuote q)
        {
            BattleAction a = q.Plan.Do;
            Pay(actor, q);
            actor.Hands[a.Hand] = b.IsCopy && a.Held != null ? a.Held.Owned() : a.Held;

            b.HandGone(actor, a.Hand, true);
            if (a.Held != null && a.Held.Weapon != null && a.Held.Weapon.DrawFirstHit > 0) actor.QuickDrawRound = b.Round;
            if (q.Free == FreeUse.Toolbox)
            {
                actor.ToolboxRound = b.Round;
                b.Emit(EventType.ToolboxEquip, actor.Id, 0, a.Hand, actor.Pos, actor.Pos);
            }
        }


        private static ActionQuote CheckFireMode(Battle b, Unit actor, BattleAction a)
        {
            string why;
            HeldItem held = a.Hand >= 0 && a.Hand < actor.Hands.Length ? actor.Hands[a.Hand] : null;
            if (held == null || held.Weapon == null || !(held.Weapon.IsGun || held.Weapon.Zap == ZapKind.Baton)) return ActionQuote.No("weapon");
            WeaponSpec w = held.Weapon;
            if (!w.HasModes) return ActionQuote.No("mode");
            FireMode next = a.Amount >= 0 ? (FireMode)a.Amount : b.NextModeOf(w);
            if (!w.Has(next) || b.ModeOff(next)) return ActionQuote.No("mode");
            if (next == FireMode.AllBarrels && !Battle.CanPickAll(b.Cfg, actor, held, out why)) return why == "stamina" ? ActionQuote.No(why, Battle.AllBarrelsStaminaOf(b.Cfg, held), actor.Stamina) : ActionQuote.No(why);
            return ActionQuote.Yes(new ActionPlan { Do = a, Held = held, Mode = next }, default(ActionPrice));
        }

        private static void PerformFireMode(Battle b, Unit actor, in ActionQuote q)
        {
            q.Plan.Held.Weapon.Mode = q.Plan.Mode;
        }


        private static ActionQuote CheckSetPart(Battle b, Unit actor, BattleAction a)
        {
            return b.UtilFx(actor).AimPart ? ActionQuote.Yes(new ActionPlan { Do = a }, default(ActionPrice)) : ActionQuote.No("weapon");
        }

        private static void PerformSetPart(Unit actor, in ActionQuote q) { actor.AimPart = (BodyPart)q.Plan.Do.Amount; }
    }
}
