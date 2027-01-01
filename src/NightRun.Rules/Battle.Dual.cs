using System;
using System.Collections.Generic;

namespace NightRun.Rules
{

    public struct SkillCost
    {
        public int Ap;
        public int Stamina;
    }


    public static class StaminaRules
    {




        public static int Regain(int full, Needs n, RulesConfig c)
        {
            if (n == null) return full;
            if (n.Starving || n.Dehydrated) return 0;
            int g = n.Hungry(c) || n.Thirsty(c) ? full / 2 : full;
            return n.Chewing ? Math.Max(0, g - c.ZeroChewSlotStaminaLoss) : g;
        }


        public static int Full(int full, StatAsk q) { return (int)(StatLines.Gain(Stat.StaminaGain, q, full, StatLines.GainUnit) / StatLines.GainUnit); }






        public static int Gain(int full, int weak, Needs n, RulesConfig c)
        {
            if (n == null) return full;
            if (n.Starving || n.Dehydrated) return 0;
            int g = n.Hungry(c) || n.Thirsty(c) ? Math.Min(full, weak) : full;
            return n.Chewing ? Math.Max(0, g - c.ZeroChewSlotStaminaLoss) : g;
        }





        public static void PayNeeds(Needs n, int fedCost, int waterCost, out int fed, out int ml)
        {
            NeedsCost(n, fedCost, waterCost, out fed, out ml);
            if (n == null) return;
            n.Fed -= fed;
            n.Water -= ml;
        }


        public static void NeedsCost(Needs n, int fedCost, int waterCost, out int fed, out int ml)
        {
            fed = n == null ? 0 : Math.Min(n.Fed, fedCost);
            ml = n == null ? 0 : Math.Min(n.Water, waterCost);
        }
    }


    public enum ShiftStop
    {

        None,

        Heavy,

        Person,

        Door,

        Alarm,

        Cover,

        Wall,
    }


    public struct ShiftAnswer
    {

        public int Cells;

        public Pos To;
        public ShiftStop Stop;

        public Unit Bumped;

        public bool Offline;
    }














    public sealed partial class Battle
    {







        internal SkillCost CostOf(Unit by, ActionType t) { return CostOf(by, t, -1); }
        public SkillCost CostOf(ActionType t) { return CostOf(Player, t); }


        internal SkillCost CostOf(Unit by, ActionType t, int hand)
        {
            SkillCost c = BaseCostOf(by, t, hand);
            Ways way = t == ActionType.LightMelee || t == ActionType.KnockMelee ? Ways.PayMelee : Ways.PaySkill;
            c.Ap = Priced(by, Stat.Ap, way, c.Ap, null, hand, t);
            c.Stamina = Priced(by, Stat.Stamina, way, c.Stamina, null, hand, t);
            return c;
        }





        internal int Priced(Unit by, Stat s, Ways way, int price, WeaponSpec w = null, int hand = -1, ActionType act = default(ActionType))
        {
            if (price == 0) return 0;
            int others;
            price = Math.Max(0, price + StatLines.Add(s, new StatAsk(this, way, by, null) { W = w, Hand = hand, Act = act }, out others)) + others;
            return s == Stat.Ap && way == Ways.PayShot ? Math.Max(1, Math.Min(99, price)) : Math.Max(0, price);
        }
        public SkillCost CostOf(ActionType t, int hand) { return CostOf(Player, t, hand); }

        private SkillCost BaseCostOf(Unit by, ActionType t, int hand)
        {
            switch (t)
            {
                case ActionType.Charge: return new SkillCost { Ap = Cfg.CostCharge, Stamina = Cfg.ChargeStamina };
                case ActionType.Sprint: return new SkillCost { Ap = Cfg.SprintCost, Stamina = Cfg.SprintStamina };
                case ActionType.Watch: return new SkillCost { Ap = WatchApFor(Cfg, HandWeapon(by, WatchHandFor(by, hand))), Stamina = Cfg.WatchStamina };
                case ActionType.Snipe: return new SkillCost { Ap = WatchApFor(Cfg, HandWeapon(by, SnipeHandFor(by, hand))), Stamina = Cfg.WatchStamina + Cfg.SnipeStaminaExtra };
                case ActionType.Retaliate: return new SkillCost { Ap = Cfg.RetaliateCost, Stamina = Cfg.RetaliateStamina };
                case ActionType.Dazzle: return new SkillCost { Ap = Cfg.DazzleCost, Stamina = Cfg.DazzleStamina };
                case ActionType.Laser: return new SkillCost { Ap = Cfg.LaserCost, Stamina = Cfg.LaserStamina };
                case ActionType.Volley: return new SkillCost { Ap = VolleyAp(by), Stamina = Cfg.VolleyStamina + SkillUsesState.Extra(Cfg, by, t) + ShotStamina(by, 0) + ShotStamina(by, 1) };
                case ActionType.TwinStrike: return new SkillCost { Ap = DualAp(by), Stamina = Cfg.TwinStrikeStamina };
                case ActionType.Cqb: return new SkillCost { Ap = CqbAp(by), Stamina = Cfg.CqbStamina + SkillUsesState.Extra(Cfg, by, t) + CqbShotStamina(by) };
                case ActionType.Pry: return new SkillCost { Ap = Cfg.PryCost, Stamina = Cfg.PryStamina };
                case ActionType.HandShot: return new SkillCost { Ap = Cfg.HandShotCost };
                case ActionType.Breathe: return new SkillCost { Ap = Cfg.BreatheAp, Stamina = 0 };
                case ActionType.Guard: return new SkillCost { Ap = Cfg.GuardCost, Stamina = 0 };
                case ActionType.KnockMelee: return new SkillCost { Ap = AttackWays.MeleeAp(Cfg, WeaponInHand(by, hand)), Stamina = Cfg.MeleeKnockStamina };
                case ActionType.PowerShock: return new SkillCost { Ap = Cfg.PowerShockAp, Stamina = Cfg.PowerShockStamina };
                case ActionType.LightMelee: return new SkillCost { Ap = Cfg.MeleeLightAp, Stamina = LightStaminaFor(by, WeaponInHand(by, hand)) };
                default: return new SkillCost();
            }
        }


        public static int WatchApFor(RulesConfig c, WeaponSpec w)
        {
            if (w == null) return c.WatchCost;
            if (w.CheapSkills) return c.PistolSkillWatchAp;
            int ap = c.Class(w.Kind).WatchAp;
            return ap > 0 ? ap : c.WatchCost;
        }

        private int CheapSkillIn(Unit by, int hand)
        {
            WeaponSpec w = HandWeapon(by, hand);
            return w != null && w.CheapSkills ? 1 : 0;
        }

        private int VolleyAp(Unit by) { return Math.Max(1, Cfg.VolleyBaseAp - CheapSkillIn(by, 0) - CheapSkillIn(by, 1)); }

        private int CqbAp(Unit by)
        {
            int gun, blade;
            if (!CqbHands(by, out gun, out blade)) return Cfg.CqbBaseAp;
            return Math.Max(1, Cfg.CqbBaseAp - CheapSkillIn(by, gun));
        }


        private int CqbShotStamina(Unit by)
        {
            int gun, blade;
            return CqbHands(by, out gun, out blade) ? ShotStamina(by, gun) : 0;
        }


        private int DualAp(Unit by)
        {
            int a = HandAp(by, 0), b = HandAp(by, 1);
            return Math.Max(Math.Min(a, b) + Cfg.DualExtraAp, Math.Max(a, b));
        }

        private int HandAp(Unit by, int hand)
        {
            HeldItem h = hand < by.Hands.Length ? by.Hands[hand] : null;
            return h != null && h.Weapon != null && h.Weapon.IsMelee ? AttackWays.MeleeAp(Cfg, h.Weapon) : ShotBase(by, h != null ? h.Weapon : null);
        }


        public bool CanPay(ActionType t, out string why) { return CanPay(t, -1, out why); }

        public bool CanPay(ActionType t, int hand, out string why)
        {
            SkillCost c = CostOf(t, hand);
            why = Player.AP < c.Ap ? "ap" : Player.Stamina < c.Stamina ? "stamina" : null;
            return why == null;
        }

        internal static bool Standing(Unit t) { return t != null && !t.IsAlly && !t.Down; }




        private readonly Dictionary<int, int> _freeLight = new Dictionary<int, int>();


        internal int LightStaminaFor(Unit u, WeaponSpec w)
        {
            if (w == null || w.IsGun) w = _unarmed;
            int used;
            if (w.FreeFirstLight && u != null && !(_freeLight.TryGetValue(u.Id, out used) && used == Round)) return 0;
            return Math.Max(0, w.LightStamina);
        }


        private void SpendFreeLight(Unit u, WeaponSpec w)
        {
            if (u != null && w != null && w.FreeFirstLight) _freeLight[u.Id] = Round;
        }




        internal bool VolleyHands(Unit by)
        {
            for (int h = 0; h < 2; h++)
            {
                HeldItem held = h < by.Hands.Length ? by.Hands[h] : null;
                if (held == null || held.Weapon == null || !held.Weapon.IsGun || held.Weapon.TwoHanded || held.Weapon.FiresGrenade) return false;
            }
            return true;
        }
        public bool VolleyHands() { return VolleyHands(Player); }


        public ShotPreview PreviewVolley(int hand, Unit target, Unit after)
        {
            if (after == null) return PreviewWith(ActionType.Volley, hand, target, Cfg.VolleyHitPenalty);
            ShotPreview v = default(ShotPreview);
            AttackResolver.AfterFirst(this, Player, 1 - hand, after, () => v = PreviewVolley(hand, target, null));
            return v;
        }


        public ShotPreview PreviewCqbShot(int gunHand, Unit target) { return PreviewWith(ActionType.Cqb, gunHand, target, 0); }

        private ShotPreview PreviewWith(ActionType t, int hand, Unit target, int penalty)
        {
            ShotPreview v = GunCard(NextHit(Player, CostOf(t).Ap), hand, target, penalty);
            if (v.Shotgun) return v;
            v.VolleyPenalty = penalty;
            return v;
        }


        public MeleeOdds PreviewDualMelee(Unit target, int hand)
        {
            return PreviewMeleeWith(NextHit(Player, CostOf(TwinHands() ? ActionType.TwinStrike : ActionType.Cqb).Ap), target, hand, null, false);
        }




        internal bool TwinHands(Unit by)
        {
            for (int h = 0; h < 2; h++)
            {
                HeldItem held = h < by.Hands.Length ? by.Hands[h] : null;
                if (held == null || held.Weapon == null || !held.Weapon.IsMelee) return false;
                string zwhy;
                if (ZapMeleeBlocked(by, held.Weapon, h, out zwhy)) return false;
            }
            return true;
        }
        public bool TwinHands() { return TwinHands(Player); }





        public bool LightHand(int hand)
        {
            if (hand < 0 || hand >= Player.Hands.Length) return false;
            WeaponSpec w = WeaponInHand(hand);
            if (w == null || !w.IsMelee || w.Zap == ZapKind.Tazer || w.Zap == ZapKind.StunGun) return false;
            return !BothHandsOnGun && !TwoHands.Blocked(Player.Hands, hand);
        }


        public bool KnockHand(int hand)
        {
            WeaponSpec w = WeaponInHand(hand);
            return LightHand(hand) && w != null && w.Has(MeleeFx.Heavy);
        }


        public int StandingDodge(Unit t) { return t == null ? 0 : StatLines.Add(Stat.Dodge, new StatAsk(this, Ways.None, t, null)); }


        internal static int BladeDodge(Unit t)
        {
            if (t == null || t.Hands == null) return 0;
            int s = 0;
            foreach (HeldItem h in t.Hands)
                if (h != null && h.Weapon != null && !h.Weapon.IsGun) s += h.Weapon.Dodge;
            return s;
        }





        public double DodgeTotal(Unit t, double close)
        {
            if (t == null) return close;
            double stand = StandingDodge(t);

            if (IsHeavy(t)) { stand = Math.Min(0, stand); close = Math.Min(0, close); }
            double sum = Math.Min(Cfg.DodgeCap, close + stand + ArmorDodge(t));
            if (sum <= 0 || t.DodgesTaken <= 0) return sum;
            return Math.Max(0, sum - Cfg.DodgeFade * t.DodgesTaken);
        }


        public int LightPctOf(int hand)
        {
            WeaponSpec w = WeaponInHand(hand);
            return w == null || w.IsGun ? _unarmed.LightPct : w.LightPct;
        }


        public int TwinStrikeChance(Unit target, int hand = -1)
        {
            Hitter h = NextHit(Player, CostOf(TwinHands() ? ActionType.TwinStrike : ActionType.Cqb).Ap);
            return YourOdds(YourSwingHit(h, target, hand, null, -Cfg.TwinStrikeHitPenalty), target != null ? (int)Math.Round(DodgeTotal(target, 0)) : 0).P;
        }




        internal bool CqbHands(Unit by, out int gun, out int blade)
        {
            gun = -1; blade = -1;
            for (int h = 0; h < 2 && h < by.Hands.Length; h++)
            {
                HeldItem held = by.Hands[h];
                if (held == null || held.Weapon == null) continue;
                if (held.Weapon.IsGun && !held.Weapon.TwoHanded && !held.Weapon.FiresGrenade) gun = h;
                else if (Abilities.IsCqbBlade(held.Weapon)) blade = h;
            }
            if (gun >= 0 && blade >= 0) return true;
            gun = -1; blade = -1;
            return false;
        }
        public bool CqbHands(out int gun, out int blade) { return CqbHands(Player, out gun, out blade); }




        internal int PryTool(Unit by)
        {
            for (int h = 0; h < by.Hands.Length; h++)
            {
                HeldItem held = by.Hands[h];
                if (held != null && held.Weapon != null && Abilities.IsCrowbar(held.Weapon.Id)) return h;
            }
            return by.UtilityCrowbar ? Abilities.SlotHand : -1;
        }
        public int PryTool() { return PryTool(Player); }






        internal bool PryCrashes(Unit by, Unit t, out Pos dest, out Unit bumped)
        {
            return PushCrashes(t, new Pos(t.Pos.X - by.Pos.X, t.Pos.Y - by.Pos.Y), out dest, out bumped);
        }


        private bool PushCrashes(Unit t, Pos dir, out Pos dest, out Unit bumped)
        {
            var d = new Pos(Math.Sign(dir.X), Math.Sign(dir.Y));
            dest = new Pos(t.Pos.X + d.X, t.Pos.Y + d.Y);
            return ShiftStep(t, t.Pos, dest, false, out bumped) != ShiftStop.None;
        }
        public bool PryCrashes(Unit t, out Pos dest, out Unit bumped) { return PryCrashes(Player, t, out dest, out bumped); }











        public ShiftAnswer AskShift(Unit who, Pos dir, int cells, bool pull = false, bool heavyToo = false)
        {
            var a = new ShiftAnswer { To = who.Pos };
            int sign = pull ? -1 : 1;
            var d = new Pos(sign * Math.Sign(dir.X), sign * Math.Sign(dir.Y));
            if (d.X == 0 && d.Y == 0) return a;
            a.Offline = pull && d.X != 0 && d.Y != 0 && Math.Abs(dir.X) != Math.Abs(dir.Y);
            while (a.Cells < cells)
            {
                var next = new Pos(a.To.X + d.X, a.To.Y + d.Y);
                Unit there;
                a.Stop = ShiftStep(who, a.To, next, heavyToo, out there);
                if (pull && a.Stop == ShiftStop.Person && !Grid.Adjacent(a.To, next)) a.Stop = ShiftStop.Wall;
                if (a.Stop == ShiftStop.Person) a.Bumped = there;
                if (a.Stop != ShiftStop.None) return a;
                a.To = next;
                a.Cells++;
            }
            return a;
        }





        internal void Displace(Unit who, Pos to, EventType type, int unitId, int targetId, int amount)
        {
            Pos from = who.Pos;
            who.Pos = to;
            StrodeState.Forget(who);
            Emit(type, unitId, targetId, amount, from, to);
            Landed(who);
        }





        private ShiftStop ShiftStep(Unit who, Pos from, Pos next, bool heavyToo, out Unit there)
        {
            there = Grid.InBounds(next) ? UnitAt(next) : null;
            if (!heavyToo && IsHeavy(who)) return ShiftStop.Heavy;
            if (there != null) return ShiftStop.Person;
            if (!Grid.InBounds(next)) return ShiftStop.Wall;
            if (ClosedDoorAt(next)) return ShiftStop.Door;
            if (AlarmBlocks(next)) return ShiftStop.Alarm;
            if (!Grid.Walkable(next)) return Grid.Get(next) == Terrain.HalfCover ? ShiftStop.Cover : ShiftStop.Wall;
            return Grid.Adjacent(from, next) ? ShiftStop.None : ShiftStop.Wall;
        }




        internal int BreatheGainNow(Unit by)
        {

            int g = StaminaRules.Gain(BreatheFull(by), Cfg.BreatheGainWeak, by.Needs, Cfg);
            return Math.Max(0, Math.Min(g, StaminaCapOf(by) - by.Stamina));
        }
        public int BreatheGainNow() { return BreatheGainNow(Player); }
        private int BreatheFull(Unit by) { return StaminaRules.Full(Cfg.BreatheGain, new StatAsk(this, Ways.RegainBreathe, by, null)); }

    }
}
