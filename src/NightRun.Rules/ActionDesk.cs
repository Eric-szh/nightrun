using System.Collections.Generic;

namespace NightRun.Rules
{

    internal interface IActionHost
    {


        List<Unit> StandCaptives();
        void SeatCaptives(List<Unit> up);
        bool AnyMercWatch();

        bool MercBeforeAction(BattleAction a, Unit actor);
        bool CaptainWatching();
        void CaptainRespond(BattleAction a, Unit actor);
        void EndTurn();

        void Notice();


        void ReactToStance(Unit u);

        void LoseStance(Unit u, int kind, int cause);


        void SpendFreeLight(Unit u, WeaponSpec w);
        void SpendFirstAid(Unit u);

        void PillboxKick(Unit u);


        void Flavor(Unit u, FoodFx fx);
        void FlavorEvents(Unit u, FxResult r);
        void Flavored(Unit u, FoodWord w, int amount);
        void Energize(Unit u, int stamina);



        bool WalkTo(Unit u, Pos dest, int maxCells, int skip = -1, Pos[] way = null);

        void HoldSurvives();
        void WakeDazed(Unit u);


        void CaughtStealing(Unit thief);
        void CrowbarSound(Pos source);
        void AlertOnSwipe();
        void QuietNoise(Pos source, int baseRadius, int kind, int alertSource);
        void QuietNoises(List<KeyValuePair<Pos, int>> sources, int kind, int alertSource);
        void RaiseAlert(int amount, bool soft, int source, int unitId);
        void Lure(Unit u, Pos at, int kind);


        void RunThrow(ThrowableDef def, Unit thrower, Pos c);
        void TipDown(Unit by, Pos shelf, List<Pos> cells);
        void RamCrash(Unit by, Pos at, WeaponSpec w, int dmgPct);
        void TakeGateCard(Pos cell);
        void CheckObjective();

        Rng Rng { get; }

        Rng DrinkRng { get; }
    }






    internal static partial class ActionDesk
    {

        internal static ActionQuote Quote(Battle b, BattleAction a)
        {
            IActionHost h = b;
            bool stand = ActionTraits.Of(a.Type).Captives == CaptiveUse.Always;
            List<Unit> up = stand ? h.StandCaptives() : null;
            try { Unit actor; return Ask(b, a, out actor); }
            finally { if (stand) h.SeatCaptives(up); }
        }


        internal static bool Run(Battle b, BattleAction a, out string why)
        {
            IActionHost h = b;
            bool stand = ActionTraits.Of(a.Type).Captives == CaptiveUse.Always;
            List<Unit> up = stand ? h.StandCaptives() : null;
            try { return Do(b, h, a, out why); }
            finally { if (stand) h.SeatCaptives(up); }
        }





        internal static void Rehearse(Battle sim, BattleAction a)
        {
            if (!sim.Rehearsing) throw new System.InvalidOperationException("排练只能用 Clone(seed, rehearse: true) 出来的复制品：真局上走这里等于白走一步不掷骰");
            string why;
            if (Run(sim, a, out why) && !sim.IsOver) ((IActionHost)sim).Notice();
        }


        internal static bool Try(Battle sim, BattleAction a, out string why)
        {
            if (!sim.Rehearsing || a.Type != ActionType.Registered) throw new System.InvalidOperationException("只给排练里的登记的按钮用");
            return Run(sim, a, out why);
        }

        private static bool Do(Battle b, IActionHost h, BattleAction a, out string why)
        {
            Unit actor;
            ActionQuote q = Ask(b, a, out actor);
            why = q.Why;
            if (!q.Allowed) return false;
            bool captain = h.CaptainWatching();
            if (h.AnyMercWatch())
            {
                if (h.MercBeforeAction(a, actor)) { why = "guard"; return false; }


                q = Ask(b, a, out actor);
                why = q.Why;
                if (!q.Allowed) return false;
            }
            int heldBy = actor.HeldBy1;
            if (q.BreakGripAp > 0)
            {
                Pay(actor, q.BreakGripAp);
                actor.HeldBy1 = 0;
            }
            if (!Perform(b, h, actor, q))
            {
                Pay(actor, -q.BreakGripAp);
                actor.HeldBy1 = heldBy;
                why = q.Plan.WhyUndone;
                return false;
            }
            if (q.BreakGripAp > 0) b.Emit(EventType.GripBroken, actor.Id, 0, q.BreakGripAp, actor.Pos, actor.Pos);
            if (captain) h.CaptainRespond(a, actor);
            return true;
        }


        private static ActionQuote Ask(Battle b, BattleAction a, out Unit actor)
        {
            actor = null;
            if (b.IsOver) return ActionQuote.No("over");
            if (b.FoesThinking() != (a.Type == ActionType.FoesDecide)) return ActionQuote.No(a.Type == ActionType.FoesDecide ? "unknown" : "thinking");
            actor = b.ActorOf(a);
            if (actor == null || !Battle.InPlay(actor)) return ActionQuote.No("actor");
            if (!b.CanDo(actor, a.Type)) return ActionQuote.No("actor");
            ActionTraits kind = ActionTraits.Of(a.Type);
            if (b.PerkGunShy && kind.IsGun && b.IsYou(actor)) return ActionQuote.No("gunshy");
            int grip = ActionTraits.WalksIn(a, actor) ? b.HeldBreakCost(actor) : 0;
            if (grip == 0) return Check(b, actor, a);
            if (actor.AP < grip) return ActionQuote.No("held", grip, actor.AP);
            actor.AP -= grip;
            try { return Check(b, actor, a).WithGrip(grip); }
            finally { actor.AP += grip; }
        }

        private static ActionQuote Check(Battle b, Unit actor, BattleAction a)
        {
            switch (a.Type)
            {
                case ActionType.Shoot: return CheckShoot(b, actor, a);
                case ActionType.ShootAt: return CheckShootAt(b, actor, a);
                case ActionType.Band: return CheckBand(b, actor, a);
                case ActionType.Volley: return CheckVolley(b, actor, a);
                case ActionType.Cqb: return CheckCqb(b, actor, a);
                case ActionType.Watch: case ActionType.Snipe: return CheckWatch(b, actor, a);
                case ActionType.Melee: case ActionType.LightMelee: case ActionType.KnockMelee: case ActionType.PowerShock: return CheckMelee(b, actor, a);
                case ActionType.TwinStrike: return CheckTwinStrike(b, actor, a);
                case ActionType.Pry: return CheckPry(b, actor, a);
                case ActionType.Zap: return CheckZap(b, actor, a);
                case ActionType.HandShot: return CheckHandShot(b, actor, a);
                case ActionType.Retaliate: return CheckRetaliate(b, actor, a);
                case ActionType.Guard: return CheckGuard(b, actor, a);
                case ActionType.Dazzle: return CheckDazzle(b, actor, a);
                case ActionType.Aim: return CheckAim(b, actor, a);
                case ActionType.Reload: return CheckReload(b, actor, a);
                case ActionType.CellIn: return CheckCellIn(b, actor, a);
                case ActionType.Bolt: return CheckBolt(b, actor, a);
                case ActionType.ClearJam: return CheckClearJam(b, actor, a);
                case ActionType.FixArmor: return CheckFixArmor(b, actor, a);
                case ActionType.Equip: return CheckEquip(b, actor, a);
                case ActionType.FireMode: return CheckFireMode(b, actor, a);
                case ActionType.SetPart: return CheckSetPart(b, actor, a);
                case ActionType.UseItem: return CheckUseItem(b, actor, a);
                case ActionType.Throw: return CheckThrow(b, actor, a);
                case ActionType.Eat: return CheckEat(b, actor, a);
                case ActionType.Drink: return CheckDrink(b, actor, a);
                case ActionType.Ingest: return CheckIngest(b, actor, a);
                case ActionType.Give: return CheckGive(b, actor, a);
                case ActionType.Rescue: return CheckRescue(b, actor, a);
                case ActionType.Pour: return CheckPour(b, actor, a);
                case ActionType.Search: return CheckSearch(b, actor, a);
                case ActionType.OpenDoor: return CheckOpenDoor(b, actor, a);
                case ActionType.Unlock: return CheckUnlock(b, actor, a);
                case ActionType.SwipeCard: return CheckSwipeCard(b, actor, a);
                case ActionType.PressSwitch: return CheckPressSwitch(b, actor, a);
                case ActionType.CutAlarm: return CheckCutAlarm(b, actor, a);
                case ActionType.TakeGateCard: return CheckTakeGateCard(b, actor, a);
                case ActionType.TipShelf: return CheckTipShelf(b, actor, a);
                case ActionType.Popper: return Popper.Check(b, actor, a);
                case ActionType.CandyCane: return CandyCane.Check(b, actor, a);
                case ActionType.OpenGift: return CheckOpenGift(b, actor, a);
                case ActionType.TakeApart: return CheckTakeApart(b, actor, a);
                case ActionType.PryBox: return CheckPryBox(b, actor, a);
                case ActionType.SetTrap: return CheckSetTrap(b, actor, a);
                case ActionType.TakeTrap: return CheckTakeTrap(b, actor, a);
                case ActionType.Laser: return CheckLaser(b, actor, a);
                case ActionType.Breathe: return CheckBreathe(b, actor, a);
                case ActionType.Move: return CheckMove(b, actor, a);
                case ActionType.Charge: return CheckCharge(b, actor, a);
                case ActionType.Sprint: return CheckSprint(b, actor, a);
                case ActionType.Leave: return CheckLeave(b, actor, a);
                case ActionType.Shed: return CheckShed(b, actor, a);
                case ActionType.BashShutter: return CheckBashShutter(b, actor, a);
                case ActionType.ShootShutter: return CheckShootShutter(b, actor, a);
                case ActionType.Registered: return b.Guns.Mods.CheckAct(b, actor, a);
                case ActionType.FoesDecide:
                case ActionType.EndTurn: return ActionQuote.Yes(new ActionPlan { Do = a }, default(ActionPrice));
                default: return ActionQuote.No("unknown");
            }
        }


        private static bool Perform(Battle b, IActionHost h, Unit actor, in ActionQuote q)
        {
            switch (q.Plan.Do.Type)
            {
                case ActionType.Shoot: case ActionType.ShootAt: PerformShoot(b, actor, q); break;
                case ActionType.Band: PerformBand(b, actor, q); break;
                case ActionType.Volley: PerformVolley(b, actor, q); break;
                case ActionType.Cqb: return PerformCqb(b, h, actor, q);
                case ActionType.Watch: case ActionType.Snipe: PerformWatch(b, h, actor, q); break;
                case ActionType.Melee: case ActionType.LightMelee: case ActionType.KnockMelee: case ActionType.PowerShock: PerformMelee(b, h, actor, q); break;
                case ActionType.TwinStrike: PerformTwinStrike(b, actor, q); break;
                case ActionType.Pry: PerformPry(b, actor, q); break;
                case ActionType.Zap: PerformZap(b, actor, q); break;
                case ActionType.HandShot: PerformHandShot(b, actor, q); break;
                case ActionType.Retaliate: PerformRetaliate(b, h, actor, q); break;
                case ActionType.Guard: PerformGuard(b, h, actor, q); break;
                case ActionType.Dazzle: PerformDazzle(b, actor, q); break;
                case ActionType.Aim: PerformAim(b, actor, q); break;
                case ActionType.Reload: case ActionType.CellIn: PerformLoad(b, actor, q); break;
                case ActionType.Bolt: PerformBolt(b, actor, q); break;
                case ActionType.ClearJam: PerformClearJam(b, actor, q); break;
                case ActionType.FixArmor: PerformFixArmor(b, actor, q); break;
                case ActionType.Equip: PerformEquip(b, h, actor, q); break;
                case ActionType.FireMode: PerformFireMode(b, actor, q); break;
                case ActionType.SetPart: PerformSetPart(actor, q); break;
                case ActionType.UseItem: PerformUseItem(b, h, actor, q); break;
                case ActionType.Throw: PerformThrow(b, h, actor, q); ShuttersAfterThrow(b, actor, q); break;
                case ActionType.Eat: PerformEat(b, h, actor, q); break;
                case ActionType.Drink: PerformDrink(b, h, actor, q); break;
                case ActionType.Ingest: PerformIngest(b, h, actor, q); break;
                case ActionType.Give: PerformGive(b, h, actor, q); break;
                case ActionType.Rescue: PerformRescue(b, h, actor, q); break;
                case ActionType.Pour: PerformPour(b, actor, q); break;
                case ActionType.Search: PerformSearch(b, h, actor, q); break;
                case ActionType.OpenDoor: PerformOpenDoor(b, actor, q); break;
                case ActionType.Unlock: PerformUnlock(b, h, actor, q); break;
                case ActionType.SwipeCard: PerformSwipeCard(b, h, actor, q); break;
                case ActionType.PressSwitch: PerformPressSwitch(b, h, actor, q); break;
                case ActionType.CutAlarm: PerformCutAlarm(b, actor, q); break;
                case ActionType.TakeGateCard: PerformTakeGateCard(b, h, actor, q); break;
                case ActionType.TipShelf: PerformTipShelf(b, h, actor, q); break;
                case ActionType.Popper: Pay(actor, q); Popper.Use(b, actor, q.Plan.Do.Cell); break;
                case ActionType.CandyCane: Pay(actor, q); CandyCane.Use(b, actor, q.Plan.Target); break;
                case ActionType.OpenGift: Pay(actor, q); break;
                case ActionType.TakeApart: PerformTakeApart(b, h, actor, q); break;
                case ActionType.PryBox: PerformPryBox(b, h, actor, q); break;
                case ActionType.BashShutter: PerformBashShutter(b, h, actor, q); break;
                case ActionType.ShootShutter: PerformShootShutter(b, h, actor, q); break;
                case ActionType.SetTrap: PerformSetTrap(b, actor, q); break;
                case ActionType.TakeTrap: PerformTakeTrap(b, actor, q); break;
                case ActionType.Laser: PerformLaser(b, h, actor, q); break;
                case ActionType.Breathe: PerformBreathe(b, actor, q); break;
                case ActionType.Move: return PerformMove(b, h, actor, q);
                case ActionType.Charge: return PerformCharge(b, h, actor, q);
                case ActionType.Sprint: PerformSprint(b, actor, q); break;
                case ActionType.Leave: PerformLeave(b, h, actor, q); break;
                case ActionType.Shed: PerformShed(b, h, actor, q); break;
                case ActionType.Registered: return PerformRegistered(b, actor, q);
                case ActionType.EndTurn: h.EndTurn(); break;
                case ActionType.FoesDecide: b.FoesDecide(q.Plan.Do.Orders); break;
            }
            return true;
        }




        private static void Pay(Unit actor, in ActionQuote q)
        {
            actor.AP = q.EndsAp ? 0 : System.Math.Max(0, actor.AP - q.BaseAp - q.DisengageAp);
            actor.Stamina = System.Math.Max(0, actor.Stamina - q.Stamina);
            actor.FreeSteps -= q.FreeSteps;
        }





        private static void Pay(Unit actor, int gripAp)
        {
            actor.AP -= gripAp;
        }



        private static bool Ap(Unit actor, int cost, out ActionQuote no)
        {
            bool ok = actor.AP >= cost;
            no = ok ? default(ActionQuote) : ActionQuote.No("ap", cost, actor.AP);
            return ok;
        }

        private static bool Stamina(Unit actor, int cost, out ActionQuote no)
        {
            bool ok = actor.Stamina >= cost;
            no = ok ? default(ActionQuote) : ActionQuote.No("stamina", cost, actor.Stamina);
            return ok;
        }


        private static bool CanPay(Battle b, Unit actor, ActionType t, int hand, out ActionPrice price, out ActionQuote no)
        {
            SkillCost c = b.CostOf(actor, t, hand);
            price = new ActionPrice { Ap = c.Ap, Stamina = c.Stamina };
            return Stamina(actor, c.Stamina, out no) && Ap(actor, c.Ap, out no);
        }

        private static bool GunIn(Unit actor, int hand, out HeldItem held, out ActionQuote no)
        {
            held = hand >= 0 && hand < actor.Hands.Length ? actor.Hands[hand] : null;
            bool ok = held != null && held.Weapon != null && held.Weapon.IsGun;
            no = ok ? default(ActionQuote) : ActionQuote.No("weapon");
            return ok;
        }


        private static bool GunReady(Battle b, HeldItem held, out ActionQuote no)
        {
            string why = held.FireBlock(b);
            no = why == null ? default(ActionQuote) : ActionQuote.No(why);
            return why == null;
        }
    }
}
