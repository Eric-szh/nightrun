using System;

namespace NightRun.Rules
{

    internal static partial class ActionDesk
    {




        private static ActionQuote CheckUseItem(Battle b, Unit actor, BattleAction a)
        {
            ItemKind item = a.Item;
            if (ItemKinds.Thrown(item)) return ActionQuote.No("throw");
            if (ItemKinds.BetweenRoomsOnly(item)) return ActionQuote.No("between");
            if (item == ItemKind.RubbingAlcohol) return ActionQuote.No("target");

            if (item == ItemKind.Caffeine) return CheckIngest(b, actor, BattleAction.Ingest(Substances.ItemDose(ItemKind.Caffeine, -1, null, b.Cfg)));
            if (item == ItemKind.Naloxone) return CheckNaloxone(b, actor, a);
            ActionQuote no;
            int full = b.Cfg.CostOther, cost = ItemKinds.Medical(item) ? b.FirstAidCost(actor, full) : full;
            if (actor.Items[(int)item] <= 0) return ActionQuote.No("noitem");
            if (item == ItemKind.ZeroChew)
            {
                string why;
                if (actor.Needs == null) return ActionQuote.No("off");
                if (!actor.Needs.CanSuppress(b.Cfg, out why)) return ActionQuote.No(why);
                if (!Ap(actor, cost, out no)) return no;
                return ActionQuote.Yes(new ActionPlan { Do = a }, new ActionPrice { Ap = full });
            }
            bool useful;
            switch (item)
            {
                case ItemKind.HemoBandage: useful = BleedState.Now(actor.States) || Dressing.Short(actor.Dressing, Loadout.TempHpOf(item, b.Cfg, b.HealPct)); break;
                default: useful = ItemKinds.Medical(item) && (BleedState.Now(actor.States) || actor.Hp < actor.MaxHp); break;
            }
            if (!useful) return ActionQuote.No("useless");
            if (!Ap(actor, cost, out no)) return no;
            return ActionQuote.Yes(new ActionPlan { Do = a }, AidPrice(cost, full));
        }


        private static ActionPrice AidPrice(int cost, int full)
        {
            return new ActionPrice { Ap = cost, Free = cost == 0 && full > 0 ? FreeUse.Aid : FreeUse.None };
        }

        private static void PerformUseItem(Battle b, IActionHost h, Unit actor, in ActionQuote q)
        {
            ItemKind item = q.Plan.Do.Item;
            if (item == ItemKind.Naloxone) { PerformNaloxone(b, h, actor, q); return; }
            Unit p = actor;
            if (q.Free == FreeUse.Aid) h.SpendFirstAid(p);
            Pay(actor, q);
            if (item == ItemKind.ZeroChew)
            {
                p.Items[(int)item]--;
                p.Needs.SuppressAppetite(b.Cfg);
                b.Emit(EventType.ItemUsed, p.Id, 0, (int)item, p.Pos, p.Pos);
                return;
            }
            ItemKinds.Spend(p.Items, ref p.UsesLeft, item, b.Cfg);

            if (ItemKinds.Bandage(item)) b.StatsOf(p).BandagesUsed++;

            if (!ItemKinds.Bandage(item) || ItemKinds.Regen(item, b.Cfg) > 0) b.Emit(EventType.ItemUsed, p.Id, 0, (int)item, p.Pos, p.Pos);
            if (ItemKinds.StopsBleed(item) && BleedState.Now(p.States))
            {
                BleedState.Stop(p);
                b.Emit(EventType.BleedStopped, p.Id, 0, 0, p.Pos, p.Pos);
            }
            int heal = Math.Min(Loadout.HealOf(item, b.Cfg, b.HealPct), p.MaxHp - p.Hp);
            if (heal > 0)
            {
                p.Hp += heal;
                b.Emit(EventType.Healed, p.Id, 0, heal, p.Pos, p.Pos);
            }
            int temp = Loadout.TempHpOf(item, b.Cfg, b.HealPct), before = Battle.TempOf(p);
            p.Dressing = Dressing.Apply(p.Dressing, temp, ItemKinds.RegenTurns(item, b.Cfg), false);
            if (temp > 0) b.Emit(EventType.Dressed, p.Id, before, Battle.TempOf(p) - before, p.Pos, p.Pos);
        }


        private static ActionQuote CheckNaloxone(Battle b, Unit actor, BattleAction a)
        {
            ActionQuote no;
            Unit p = actor;
            int shotCost = b.FirstAidCost(p, b.Cfg.NaloxoneCost);
            if (p.Items[(int)ItemKind.Naloxone] <= 0) return ActionQuote.No("noitem");
            if (p.Intake == null || !p.Intake.NaloxoneUseful) return ActionQuote.No("useless");
            if (!Ap(actor, shotCost, out no)) return no;
            return ActionQuote.Yes(new ActionPlan { Do = a }, AidPrice(shotCost, b.Cfg.NaloxoneCost));
        }

        private static void PerformNaloxone(Battle b, IActionHost h, Unit actor, in ActionQuote q)
        {
            Unit p = actor;
            if (q.Free == FreeUse.Aid) h.SpendFirstAid(p);
            Pay(actor, q);
            p.Items[(int)ItemKind.Naloxone]--;
            if (p.Intake == null) p.Intake = new Intake();
            p.Intake.Naloxone(b.Cfg);
            b.Emit(EventType.ItemUsed, p.Id, 0, (int)ItemKind.Naloxone, p.Pos, p.Pos);
            if (p.Hp <= 0 && !p.Down) b.LoseHp(p, 0, HpLoss.HoldOver);
        }


        private static ActionQuote CheckThrow(Battle b, Unit actor, BattleAction a)
        {
            ActionQuote no;
            ItemKind item = a.Item;
            ThrowableDef def = Throwables.Of(item);
            if (def == null) return ActionQuote.No("throw");
            int apCost = def.ApOf(b.Cfg);
            if (def.Stamina > 0 && actor.Stamina < def.Stamina) return ActionQuote.No("stamina", def.Stamina, actor.Stamina);
            if (actor.Items[(int)item] <= 0) return ActionQuote.No("noitem");
            int used = def.Count(b.Cfg);
            if (actor.Items[(int)item] < used) return ActionQuote.No("few", used, actor.Items[(int)item]);
            if (!Ap(actor, apCost, out no)) return no;
            Pos c = a.Cell;
            if (!b.Grid.InBounds(c)) return ActionQuote.No("target");
            Terrain t = b.Grid.Get(c);
            if (t == Terrain.FullCover || t == Terrain.Void || b.ClosedDoorAt(c)) return ActionQuote.No("target");
            if (!b.Grid.Within(actor.Pos, c, def.RangeOf(b.Cfg))) return ActionQuote.No("far", def.RangeOf(b.Cfg));
            if (c != actor.Pos && !b.Grid.LineOfSight(actor.Pos, c, b.ClosedDoorAt)) return ActionQuote.No("sight");
            if (def.NotOnSelf && Battle.GrenadeRing(c, actor.Pos) <= def.Radius) return ActionQuote.No("close", def.Radius);
            string refused = def.Refuse(b, c);
            if (refused != null) return ActionQuote.No(refused);
            return ActionQuote.Yes(new ActionPlan { Do = a, Index = used }, new ActionPrice { Ap = apCost, Stamina = def.Stamina });
        }

        private static void PerformThrow(Battle b, IActionHost h, Unit actor, in ActionQuote q)
        {
            BattleAction a = q.Plan.Do;
            ItemKind item = a.Item;
            ThrowableDef def = Throwables.Of(item);
            Pos c = a.Cell;
            Pay(actor, q);
            actor.Items[(int)item] -= q.Plan.Index;
            b.DropAim(actor);
            if (c != actor.Pos) actor.Facing = DirUtil.Toward(actor.Pos, c, actor.Facing);
            b.Emit(EventType.Thrown, actor.Id, 0, (int)item, actor.Pos, c);
            h.RunThrow(def, actor, c);
        }


        private static ActionQuote CheckEat(Battle b, Unit actor, BattleAction a)
        {
            ActionQuote no;
            string why;
            Unit p = actor;
            if (p.Needs == null) return ActionQuote.No("off");
            int cost = b.EatCost(actor, a.Fx);
            if (p.Items[(int)ItemKind.Food] <= 0) return ActionQuote.No("noitem");
            if (!p.Needs.CanEat(a.Amount, b.Cfg, out why, a.Anyway)) return ActionQuote.No(why);
            if (!Ap(actor, cost, out no)) return no;
            return ActionQuote.Yes(new ActionPlan { Do = a }, new ActionPrice { Ap = cost });
        }

        private static void PerformEat(Battle b, IActionHost h, Unit actor, in ActionQuote q)
        {
            BattleAction a = q.Plan.Do;
            Unit p = actor;
            Pay(actor, q);
            p.Items[(int)ItemKind.Food]--;
            int gained = p.Needs.Eat(a.Amount, b.Cfg);
            b.Emit(EventType.Ate, p.Id, a.Amount, gained, p.Pos, p.Pos);
            h.Flavor(p, a.Fx);
        }


        private static ActionQuote CheckDrink(Battle b, Unit actor, BattleAction a)
        {
            ActionQuote no;
            string why;
            Unit p = actor;
            if (p.Needs == null) return ActionQuote.No("off");
            int cost = b.EatCost(actor, a.Fx);
            if (p.Items[(int)ItemKind.Water] <= 0) return ActionQuote.No("noitem");
            WaterGrade g = (WaterGrade)a.Grade;
            if (!p.Needs.CanDrink(a.Amount, g, a.Whole, b.Cfg, out why, a.Anyway)) return ActionQuote.No(why);
            if (!Ap(actor, cost, out no)) return no;
            return ActionQuote.Yes(new ActionPlan { Do = a }, new ActionPrice { Ap = cost });
        }

        private static void PerformDrink(Battle b, IActionHost h, Unit actor, in ActionQuote q)
        {
            BattleAction a = q.Plan.Do;
            Unit p = actor;
            WaterGrade g = (WaterGrade)a.Grade;
            bool serum = p.Intake != null && p.Intake.SerumRooms > 0;
            DrinkResult r = p.Needs.Drink(a.Amount, g, a.Whole, b.Cfg, h.DrinkRng, a.Harm, serum || (p.Intake != null && p.Intake.Immune), a.Fx.Chilled, serum, a.Anyway);
            Pay(actor, q);
            if (a.Whole || r.Ml >= a.Amount) p.Items[(int)ItemKind.Water]--;
            int hpLost = 0;
            if (r.HpLost > 0)
            {
                int after = Math.Max(Math.Min(p.Hp, b.Cfg.NeedsHpFloor), p.Hp - r.HpLost);
                hpLost = p.Hp - after;
                p.Hp = after;
            }
            b.Emit(EventType.Drank, p.Id, r.Gained, r.Ml, new Pos((int)r.Grade, hpLost), p.Pos);
            if (r.GotSick) b.Emit(EventType.FellSick, p.Id, 0, r.SickChance >= 100 ? 1 : 0, p.Pos, p.Pos);
            if (r.GotPoisoned) b.Emit(EventType.Poisoned, p.Id, 0, 0, p.Pos, p.Pos);

            if (a.Boost > 0) h.Energize(p, a.Boost);
            h.Flavor(p, a.Fx);
        }


        private static ActionQuote CheckOpenGift(Battle b, Unit actor, BattleAction a)
        {
            ActionQuote no;
            if (a.Amount <= 0) return ActionQuote.No("noitem");
            int cost = b.Cfg.CostOther;
            return Ap(actor, cost, out no) ? ActionQuote.Yes(new ActionPlan { Do = a }, new ActionPrice { Ap = cost }) : no;
        }


        private static ActionQuote CheckIngest(Battle b, Unit actor, BattleAction a)
        {
            ActionQuote no;
            Dose d = a.Dose;
            Unit p = actor;
            if (d == null) return ActionQuote.No("noitem");
            if (Substances.BetweenRoomsOnly(d.Item)) return ActionQuote.No("between");
            bool pill = d.Item == ItemKind.Caffeine;
            bool kick = !pill && b.PillboxFree(actor, d.Item);
            int cost = b.IngestCost(actor, d);
            if (p.Items[(int)d.Item] <= 0) return ActionQuote.No("noitem");
            if (pill && p.CaffeineRound == b.Round) return ActionQuote.No("again");
            if (d.Item == ItemKind.Liquid && d.Ml <= 0) return ActionQuote.No("full");
            if (!Ap(actor, cost, out no)) return no;
            return ActionQuote.Yes(new ActionPlan { Do = a }, new ActionPrice { Ap = cost, Free = kick ? FreeUse.Pillbox : FreeUse.None });
        }

        private static void PerformIngest(Battle b, IActionHost h, Unit actor, in ActionQuote q)
        {
            BattleAction a = q.Plan.Do;
            Unit p = actor;
            Dose d = a.Dose;
            bool pill = d.Item == ItemKind.Caffeine;
            Pay(actor, q);
            if (d.Item != ItemKind.Liquid || d.Emptied) p.Items[(int)d.Item]--;
            if (p.Intake == null) p.Intake = new Intake();

            if (d.Caffeine > 0 && p.CaffeineRound == b.Round) d = d.WithoutCaffeine();
            int pain = p.Pain;
            IntakeResult r = Substances.Take(d, ref pain, p.Needs, p.Intake, true, b.Round, b.Cfg, h.DrinkRng);
            p.Pain = pain;
            if (pill) b.Emit(EventType.ItemUsed, p.Id, d.CaffeineClean ? -d.Caffeine : d.Caffeine, (int)d.Item, p.Pos, p.Pos);
            else b.Emit(EventType.Dosed, p.Id, r.Relief, (int)d.Item, new Pos(d.Ml, r.Void ? 2 : r.Cleared ? 1 : 0), p.Pos);
            if (r.HitAdded > 0) b.Emit(EventType.Tipsy, p.Id, p.Intake.BoozeHit(b.Cfg), r.HitAdded, p.Pos, p.Pos);
            if (r.LockRoom) b.Emit(EventType.PainLocked, p.Id, 0, 0, p.Pos, p.Pos);
            else if (r.LockRounds > 0) b.Emit(EventType.PainLocked, p.Id, 0, r.LockRounds, p.Pos, p.Pos);
            if (r.Hold) b.Emit(EventType.Holding, p.Id, 0, p.Intake.FantaHoldUntil, p.Pos, p.Pos);
            if (d.DreamDust > 0) b.Emit(EventType.Hasted, p.Id, p.Intake.DreamLayers, p.Intake.MoveBonus(b.Cfg), p.Pos, p.Pos);
            if (d.Oxymo > 0) b.Emit(EventType.Numbed, p.Id, p.Intake.LockRounds, p.Intake.NumbCut(b.Cfg), p.Pos, p.Pos);
            if (r.Daze > 0) b.Emit(EventType.Dazed, p.Id, p.Intake.Daze, r.Daze, p.Pos, p.Pos);

            if (d.Caffeine > 0)
            {
                int ap = b.CaffeineApOf(d.Caffeine);
                ApLedger.Adjust(b, p, ap, 0, 0, ApWhy.Caffeine);
                p.CaffeineRound = b.Round;
                p.CaffeineGiven = ap;
                p.CaffeinePoints = d.CaffeineClean ? 0 : ap;
                p.CaffeineSwings = 0;
                if (pill) b.Tape?.Retake(b);
                if (!pill) b.Emit(EventType.Caffeinated, p.Id, d.Caffeine, ap, p.Pos, p.Pos);
            }
            else if (pill) p.CaffeineRound = b.Round;

            if (r.OverdoseHp > 0) b.LoseHp(p, r.OverdoseHp, HpLoss.OverSafe, p.Intake.MildPoison, r.OverdoseHp);
            if (d.Steroid) b.Remax(p);
            if (r.Cured) h.Flavored(p, FoodWord.Charcoal, 0);
            if (d.ImmuneSerum) h.Flavored(p, FoodWord.Serum, b.Cfg.ImmuneSerumRooms);
            if (d.Steroid) h.Flavored(p, FoodWord.Steroid, b.Cfg.SteroidRooms);
            if (d.Kcal > 0 && p.Needs != null) b.Emit(EventType.Nourished, p.Id, d.Kcal, r.KcalGained, p.Pos, p.Pos);
            if (r.Water.Ml > 0)
            {
                int hpLost = 0;
                if (r.Water.HpLost > 0)
                {
                    int after = Math.Max(Math.Min(p.Hp, b.Cfg.NeedsHpFloor), p.Hp - r.Water.HpLost);
                    hpLost = p.Hp - after;
                    p.Hp = after;
                }
                b.Emit(EventType.Drank, p.Id, r.Water.Gained, r.Water.Ml, new Pos((int)r.Water.Grade, hpLost), p.Pos);
                if (r.Water.GotSick) b.Emit(EventType.FellSick, p.Id, 0, r.Water.SickChance >= 100 ? 1 : 0, p.Pos, p.Pos);
                if (r.Water.GotPoisoned) b.Emit(EventType.Poisoned, p.Id, 0, 0, p.Pos, p.Pos);
            }
            if (r.GotPoisoned) b.Emit(EventType.Poisoned, p.Id, 0, 0, p.Pos, p.Pos);
            h.FlavorEvents(p, r.Fx);
            if (r.Lethal && !p.Down && !b.IsOver) b.LoseHp(p, Math.Max(0, p.Hp), HpLoss.Overdose, 0, d.Lethal);
            if (q.Free == FreeUse.Pillbox && !p.Down && !b.IsOver) h.PillboxKick(p);
        }


        private static ActionQuote CheckGive(Battle b, Unit actor, BattleAction a)
        {
            ActionQuote no;
            Unit ct = b.Find(a.TargetId);
            if (ct != null && !ct.IsAlly && Battle.IsCartel(ct.Kind)) return CheckGiveCartel(b, actor, a);

            if (a.Item != ItemKind.Food && a.Item != ItemKind.Water && a.Item != ItemKind.ZeroChew) return ActionQuote.No("useless");
            if (actor.Items[(int)a.Item] <= 0) return ActionQuote.No("noitem");
            Unit t = b.Find(a.TargetId);
            if (t == null || t.IsAlly || t.Down || t.Pest) return ActionQuote.No("target");
            if (!b.Grid.Adjacent(actor.Pos, t.Pos)) return ActionQuote.No("reach");
            if (!b.AcceptsGift(t)) return ActionQuote.No("useless");
            if (!Ap(actor, b.ChoreCost, out no)) return no;
            return ActionQuote.Yes(new ActionPlan { Do = a, Target = t }, new ActionPrice { Ap = b.ChoreCost });
        }

        private static void PerformGive(Battle b, IActionHost h, Unit actor, in ActionQuote q)
        {
            BattleAction a = q.Plan.Do;
            Unit t = q.Plan.Target;
            if (q.Plan.ToCartel) { PerformGiveCartel(b, h, actor, q); return; }
            Pay(actor, q);
            actor.Items[(int)a.Item]--;
            if (t.Mood == Mood.Unaware)
            {
                b.Stats.Noticed++;
                b.Stats.Spotted++;
                t.Facing = DirUtil.Toward(t.Pos, actor.Pos, t.Facing);
            }
            b.NoteSawYou(t);
            b.Emit(EventType.Gave, actor.Id, t.Id, (int)a.Item, actor.Pos, t.Pos);

            bool barter = b.Barter && t.Barters;
            if (barter) t.Barters = false;
            bool group = t.Attitude == Attitude.Parley && !barter;
            for (int i = 0; i < b.Units.Count; i++)
            {
                Unit u = b.Units[i];
                if (u.IsAlly || u.Down) continue;
                if (u == t || (group && u.Attitude == Attitude.Parley && (u.Mood == Mood.Waiting || u.Mood == Mood.Unaware)))
                {
                    u.Mood = Mood.Pacified;
                    u.Intent = new Intent();
                    b.Emit(EventType.Pacified, u.Id, 0, 0, u.Pos, u.Pos);
                }
            }
            if (barter)
            {
                b.Stats.Bartered++;
                b.Emit(EventType.Bartered, actor.Id, t.Id, (int)a.Item, actor.Pos, t.Pos);
            }
            h.CheckObjective();
        }


        private static ActionQuote CheckGiveCartel(Battle b, Unit actor, BattleAction a)
        {
            ActionQuote no;
            string why;
            Unit t = b.Find(a.TargetId);
            if (!b.CartelAccepts(t, a.Item, a.Amount, out why)) return ActionQuote.No(why);
            if (actor.Items[(int)a.Item] <= 0) return ActionQuote.No("noitem");
            if (t.IsAlly || t.Down || t.Pest) return ActionQuote.No("target");
            if (!b.Grid.Adjacent(actor.Pos, t.Pos)) return ActionQuote.No("reach");
            if (!b.AcceptsGift(t)) return ActionQuote.No("useless");
            if (!Ap(actor, b.ChoreCost, out no)) return no;
            return ActionQuote.Yes(new ActionPlan { Do = a, Target = t, ToCartel = true }, new ActionPrice { Ap = b.ChoreCost });
        }

        private static void PerformGiveCartel(Battle b, IActionHost h, Unit actor, in ActionQuote q)
        {
            BattleAction a = q.Plan.Do;
            Unit t = q.Plan.Target;
            Pay(actor, q);
            actor.Items[(int)a.Item]--;
            if (t.Mood == Mood.Unaware)
            {
                b.Stats.Noticed++;
                b.Stats.Spotted++;
                t.Facing = DirUtil.Toward(t.Pos, actor.Pos, t.Facing);
            }
            b.NoteSawYou(t);
            b.Emit(EventType.Gave, actor.Id, t.Id, (int)a.Item, actor.Pos, t.Pos);
            t.Mood = Mood.Pacified;
            t.Intent = new Intent();
            b.Emit(EventType.Pacified, t.Id, 0, 0, t.Pos, t.Pos);
            b.CartelGiftsGiven++;
            if (b.CartelGiftsLeft > 0)
            {
                b.CartelGiftsLeft--;
                if (b.CartelGiftsLeft == 0) b.Emit(EventType.GiftLimit, actor.Id, t.Id, b.CartelGiftsGiven, actor.Pos, t.Pos);
            }
            h.CheckObjective();
        }


        private static ActionQuote CheckRescue(Battle b, Unit actor, BattleAction a)
        {
            ActionQuote no;
            int rescueCost = b.FirstAidCost(actor, b.Cfg.CostOther);
            if (!ItemKinds.Rescues(a.Item)) return ActionQuote.No("useless");
            if (actor.Items[(int)a.Item] <= 0) return ActionQuote.No("noitem");
            Unit t = b.Find(a.TargetId);
            if (t == null || t.Body != BodyState.Bleeding) return ActionQuote.No("target");
            if (actor.Pos != t.Pos && !b.Grid.Adjacent(actor.Pos, t.Pos)) return ActionQuote.No("reach");
            if (!Ap(actor, rescueCost, out no)) return no;
            return ActionQuote.Yes(new ActionPlan { Do = a, Target = t }, AidPrice(rescueCost, b.Cfg.CostOther));
        }

        private static void PerformRescue(Battle b, IActionHost h, Unit actor, in ActionQuote q)
        {
            BattleAction a = q.Plan.Do;
            Unit t = q.Plan.Target;
            if (q.Free == FreeUse.Aid) h.SpendFirstAid(actor);
            Pay(actor, q);
            ItemKinds.Spend(actor.Items, ref actor.UsesLeft, a.Item, b.Cfg);
            b.StatsOf(actor).BandagesUsed++;
            t.Body = BodyState.Unconscious;
            BleedState.Stop(t);
            t.Rescued = true;

            t.RescuedGood = a.Item != ItemKind.BasicBandage || actor.Items[(int)ItemKind.SurgeryKit] > 0;
            b.Emit(EventType.Rescued, actor.Id, t.Id, (int)a.Item, actor.Pos, t.Pos);
        }


        private static ActionQuote CheckPour(Battle b, Unit actor, BattleAction a)
        {
            ActionQuote no;
            if (actor.Items[(int)ItemKind.RubbingAlcohol] <= 0) return ActionQuote.No("noitem");
            Unit t = b.Find(a.TargetId);
            if (t == null || t.IsAlly || t.Down || t.Pest) return ActionQuote.No("target");
            if (!b.Grid.Adjacent(actor.Pos, t.Pos) || !b.CanSee(actor.Pos, t.Pos)) return ActionQuote.No("reach");
            if (!t.FeelsPain || b.IsNumb(t)) return ActionQuote.No("numb");
            if (t.Hp >= t.MaxHp) return ActionQuote.No("whole");
            if (!Ap(actor, b.PourAp, out no)) return no;
            return ActionQuote.Yes(new ActionPlan { Do = a, Target = t }, new ActionPrice { Ap = b.PourAp });
        }

        private static void PerformPour(Battle b, Unit actor, in ActionQuote q)
        {
            Unit t = q.Plan.Target;
            Pay(actor, q);
            ItemKinds.Spend(actor.Items, ref actor.UsesLeft, ItemKind.RubbingAlcohol, b.Cfg);
            b.ResolveAttack(AttackSpecs.Pour(b, actor, t));
        }
    }
}
