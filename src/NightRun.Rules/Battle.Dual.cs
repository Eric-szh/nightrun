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






        public static int Gain(int full, int weak, Needs n, RulesConfig c)
        {
            if (n == null) return full;
            if (n.Starving || n.Dehydrated) return 0;
            int g = n.Hungry(c) || n.Thirsty(c) ? Math.Min(full, weak) : full;
            return n.Chewing ? Math.Max(0, g - c.ZeroChewSlotStaminaLoss) : g;
        }





        public static void PayNeeds(Needs n, int fedCost, int waterCost, out int fed, out int ml)
        {
            fed = 0; ml = 0;
            if (n == null) return;
            fed = Math.Min(n.Fed, fedCost);
            n.Fed -= fed;
            ml = Math.Min(n.Water, waterCost);
            n.Water -= ml;
        }
    }














    public sealed partial class Battle
    {

        private bool _dualKeepAim;

        private int _meleePenalty;







        public SkillCost CostOf(ActionType t) { return CostOf(t, -1); }


        public SkillCost CostOf(ActionType t, int hand)
        {
            SkillCost c = BaseCostOf(t, hand);
            int gels = t == ActionType.Volley ? (GelOn(0) ? 1 : 0) + (GelOn(1) ? 1 : 0) : (GelOn(GelHand(t, hand)) ? 1 : 0);
            c.Stamina = Math.Max(0, c.Stamina - gels * Cfg.GripGelStamina);
            return c;
        }

        private SkillCost BaseCostOf(ActionType t, int hand)
        {
            switch (t)
            {
                case ActionType.Sprint: return new SkillCost { Ap = Cfg.SprintCost, Stamina = Cfg.SprintStamina };
                case ActionType.Watch: return new SkillCost { Ap = WatchApFor(Cfg, HandWeapon(ActingAlly, WatchHandFor(hand))), Stamina = Cfg.WatchStamina };
                case ActionType.Snipe: return new SkillCost { Ap = WatchApFor(Cfg, HandWeapon(ActingAlly, SnipeHandFor(hand))), Stamina = Cfg.WatchStamina + Cfg.SnipeStaminaExtra };
                case ActionType.Retaliate: return new SkillCost { Ap = Cfg.RetaliateCost, Stamina = Cfg.RetaliateStamina };
                case ActionType.Dazzle: return new SkillCost { Ap = Cfg.DazzleCost, Stamina = Cfg.DazzleStamina };
                case ActionType.Laser: return new SkillCost { Ap = Cfg.LaserCost, Stamina = Cfg.LaserStamina };
                case ActionType.Volley: return new SkillCost { Ap = VolleyAp(), Stamina = Cfg.VolleyStamina + ShotStamina(0) + ShotStamina(1) };
                case ActionType.TwinStrike: return new SkillCost { Ap = DualAp(), Stamina = Cfg.TwinStrikeStamina };
                case ActionType.Cqb: return new SkillCost { Ap = CqbAp(), Stamina = Cfg.CqbStamina + CqbShotStamina() };
                case ActionType.Pry: return new SkillCost { Ap = Cfg.PryCost, Stamina = Cfg.PryStamina };
                case ActionType.HandShot: return new SkillCost { Ap = Cfg.HandShotCost };
                case ActionType.Breathe: return new SkillCost { Ap = Cfg.BreatheAp, Stamina = 0 };
                case ActionType.Guard: return new SkillCost { Ap = Cfg.GuardCost, Stamina = 0 };
                case ActionType.KnockMelee: return new SkillCost { Ap = MeleeCost(WeaponInHand(hand)), Stamina = Cfg.MeleeKnockStamina };
                case ActionType.LightMelee: return new SkillCost { Ap = Cfg.MeleeLightAp, Stamina = LightStaminaFor(ActingAlly, WeaponInHand(hand)) };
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

        private int CheapSkillIn(int hand)
        {
            WeaponSpec w = HandWeapon(ActingAlly, hand);
            return w != null && w.CheapSkills ? 1 : 0;
        }

        private int VolleyAp() { return Math.Max(1, Cfg.VolleyBaseAp - CheapSkillIn(0) - CheapSkillIn(1)); }

        private int CqbAp()
        {
            int gun, blade;
            return Math.Max(1, Cfg.CqbBaseAp - (CqbHands(out gun, out blade) ? CheapSkillIn(gun) : 0));
        }


        private int CqbShotStamina()
        {
            int gun, blade;
            return CqbHands(out gun, out blade) ? ShotStamina(gun) : 0;
        }


        public int DualAp()
        {
            int a = HandAp(0), b = HandAp(1);
            return Math.Max(Math.Min(a, b) + Cfg.DualExtraAp, Math.Max(a, b));
        }

        private int HandAp(int hand)
        {
            HeldItem h = hand < ActingAlly.Hands.Length ? ActingAlly.Hands[hand] : null;
            return h != null && h.Weapon != null && h.Weapon.IsMelee ? MeleeCost(h.Weapon) : ShotCost(h != null ? h.Weapon : null);
        }


        public bool CanPay(ActionType t, out string why) { return CanPay(t, -1, out why); }

        public bool CanPay(ActionType t, int hand, out string why)
        {
            SkillCost c = CostOf(t, hand);
            if (!NeedAp(c.Ap, out why)) return false;
            if (ActingAlly.Stamina < c.Stamina) { why = "stamina"; return false; }
            return true;
        }

        private void Pay(ActionType t, int hand = -1)
        {
            SkillCost c = CostOf(t, hand);
            ActingAlly.AP -= c.Ap;
            ActingAlly.Stamina -= c.Stamina;
        }

        private static bool Standing(Unit t) { return t != null && !t.IsAlly && !t.Down; }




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




        public bool VolleyHands()
        {
            for (int h = 0; h < 2; h++)
            {
                HeldItem held = h < ActingAlly.Hands.Length ? ActingAlly.Hands[h] : null;
                if (held == null || held.Weapon == null || !held.Weapon.IsGun || held.Weapon.TwoHanded || held.Weapon.FiresGrenade) return false;
            }
            return true;
        }




        private bool DoVolley(Unit actor, BattleAction a, bool dry, out string why)
        {
            if (!VolleyHands()) { why = "nodual"; return false; }
            if (actor.VolleyUsed) { why = "used"; return false; }
            int h1 = a.Hand == 1 ? 1 : 0, h2 = 1 - h1;
            HeldItem g1 = actor.Hands[h1], g2 = actor.Hands[h2];
            if (g1.Jammed || g2.Jammed) { why = "jammed"; return false; }
            if (g1.Loaded <= 0 || g2.Loaded <= 0) { why = "empty"; return false; }
            if (g1.NeedsBolt || g2.NeedsBolt) { why = "bolt"; return false; }
            Unit t1 = Find(a.TargetId), t2 = Find(a.TargetId2);
            if (!Standing(t1) || !Standing(t2)) { why = "target"; return false; }
            if (!CanSee(ShotOrigin(actor, actor.Pos, t1.Pos), t1.Pos) || !CanSee(ShotOrigin(actor, actor.Pos, t2.Pos), t2.Pos)) { why = "sight"; return false; }
            if (BipodBlocks(t1) || BipodBlocks(t2)) { why = "bipod"; return false; }
            if (!CanPay(ActionType.Volley, h1, out why)) return false;
            if (dry) return true;
            Pay(ActionType.Volley, h1);
            actor.VolleyUsed = true;
            Attacked();
            _shotPenalty = Cfg.VolleyHitPenalty;
            _dualKeepAim = true;
            Pos aim2 = t2.Pos;
            if (t1 == t2) HoldShouts();
            try
            {
                Emit(EventType.DualShot, actor.Id, t1.Id, h1, actor.Pos, t1.Pos);
                FireAt(h1, g1, t1, ShotOrigin(actor, actor.Pos, t1.Pos));
                _dualKeepAim = false;





                if (!IsOver)
                {
                    Emit(EventType.DualShot, actor.Id, t2.Id, h2, actor.Pos, t2.Pos);
                    FireAt(h2, g2, t2, ShotOrigin(actor, actor.Pos, t2.Pos));
                }
            }
            finally { _shotPenalty = 0; _dualKeepAim = false; if (t1 == t2) ReleaseShouts(); }
            SettleKick(actor, aim2, true, g1, g2);
            if (actor.Aimed) DropAim(actor);
            return true;
        }


        public ShotPreview PreviewVolley(int hand, Unit target)
        {
            return PreviewWith(ActionType.Volley, hand, target, Cfg.VolleyHitPenalty, 0);
        }


        public ShotPreview PreviewCqbShot(int gunHand, Unit target, bool knifeHit)
        {
            return PreviewWith(ActionType.Cqb, gunHand, target, 0, knifeHit ? Cfg.CqbShotBonus : 0);
        }

        private ShotPreview PreviewWith(ActionType t, int hand, Unit target, int penalty, int bonus)
        {
            _shotPenalty = penalty - bonus;
            _swingCost = CostOf(t).Ap;
            try
            {
                ShotPreview v = PreviewShot(hand, target);
                if (v.Shotgun) return v;
                v.VolleyPenalty = penalty;
                v.CqbBonus = bonus;
                if (v.HasGun)
                    v.Chance = ClampYou(v.Base - v.RangePenalty - v.CapPenalty - v.DodgePenalty - v.CoverPenalty - v.PainPenalty - v.JitterPenalty - v.NeedsPenalty - v.DazePenalty - v.MagPenalty - v.PartPenalty - v.RecoilNow
                        + v.AimBonus + v.DazzleBonus + v.Luck + v.SmokeBonus + v.HandBonus - v.NightBlind - penalty + bonus, target) - v.BlockPct;
                return v;
            }
            finally { _shotPenalty = 0; _swingCost = 0; }
        }


        public MeleeOdds PreviewDualMelee(Unit target, int hand)
        {
            _swingCost = CostOf(TwinHands() ? ActionType.TwinStrike : ActionType.Cqb).Ap;
            try { return PreviewMelee(target, hand); }
            finally { _swingCost = 0; }
        }




        public bool TwinHands()
        {
            for (int h = 0; h < 2; h++)
            {
                HeldItem held = h < ActingAlly.Hands.Length ? ActingAlly.Hands[h] : null;
                if (held == null || held.Weapon == null || !held.Weapon.IsMelee) return false;
                string zwhy;
                if (ZapMeleeBlocked(held.Weapon, h, out zwhy)) return false;
            }
            return true;
        }





        public bool LightHand(int hand)
        {
            if (hand < 0 || hand >= ActingAlly.Hands.Length) return false;
            WeaponSpec w = WeaponInHand(hand);
            if (w == null || !w.IsMelee || w.Zap == ZapKind.Tazer || w.Zap == ZapKind.StunGun) return false;
            return !BothHandsOnGun && !TwoHands.Blocked(ActingAlly.Hands, hand);
        }


        public bool KnockHand(int hand)
        {
            WeaponSpec w = WeaponInHand(hand);
            return LightHand(hand) && w != null && w.Has(MeleeFx.Heavy);
        }


        public int StandingDodge(Unit t)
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
            if (t.ArmorWeight == ArmorWeight.Medium && stand > 0) stand = Math.Max(0, stand - Cfg.ArmorMediumDodgeCut);
            if (IsHeavy(t)) { stand = Math.Min(0, stand); close = Math.Min(0, close); }
            double sum = Math.Min(Cfg.DodgeCap, close + stand);
            if (sum <= 0 || t.DodgesTaken <= 0) return sum;
            return Math.Max(0, sum - Cfg.DodgeFade * t.DodgesTaken);
        }


        private void NoteMeleeDodge(Unit t) { if (t != null && DodgeTotal(t, 0) > 0) t.DodgesTaken++; }


        public int LightPctOf(int hand)
        {
            WeaponSpec w = WeaponInHand(hand);
            return w == null || w.IsGun ? _unarmed.LightPct : w.LightPct;
        }


        public int TwinStrikeChance(Unit target, int hand = -1)
        {
            MeleeOdds o = PreviewDualMelee(target, hand);
            return ClampYou(o.Chance - Cfg.TwinStrikeHitPenalty, target);
        }


        private bool DoTwinStrike(Unit actor, BattleAction a, bool dry, out string why)
        {
            if (!TwinHands()) { why = "nodual"; return false; }
            int h1 = a.Hand == 1 ? 1 : 0, h2 = 1 - h1;
            Unit t1 = Find(a.TargetId), t2 = Find(a.TargetId2);
            if (!Standing(t1) || !Standing(t2)) { why = "target"; return false; }
            if (!Grid.Adjacent(actor.Pos, t1.Pos) || !Grid.Adjacent(actor.Pos, t2.Pos)) { why = "reach"; return false; }
            if (!CanPay(ActionType.TwinStrike, out why)) return false;
            if (dry) return true;
            Pay(ActionType.TwinStrike);
            Attacked();
            _meleePenalty = Cfg.TwinStrikeHitPenalty;
            try
            {
                Emit(EventType.DualStrike, actor.Id, t1.Id, h1, actor.Pos, t1.Pos);
                Strike(actor.Hands[h1].Weapon, t1, h1);
                if (!t2.Down && !IsOver)
                {
                    Emit(EventType.DualStrike, actor.Id, t2.Id, h2, actor.Pos, t2.Pos);
                    Strike(actor.Hands[h2].Weapon, t2, h2);
                }
            }
            finally { _meleePenalty = 0; }
            return true;
        }




        public bool CqbHands(out int gun, out int blade)
        {
            gun = -1; blade = -1;
            for (int h = 0; h < 2 && h < ActingAlly.Hands.Length; h++)
            {
                HeldItem held = ActingAlly.Hands[h];
                if (held == null || held.Weapon == null) continue;
                if (held.Weapon.IsGun && !held.Weapon.TwoHanded && !held.Weapon.FiresGrenade) gun = h;
                else if (Abilities.IsCqbBlade(held.Weapon)) blade = h;
            }
            if (gun >= 0 && blade >= 0) return true;
            gun = -1; blade = -1;
            return false;
        }


        private bool DoCqb(Unit actor, int targetId, bool dry, out string why)
        {
            int g, k;
            if (!CqbHands(out g, out k)) { why = "nodual"; return false; }
            if (actor.CqbUsed) { why = "used"; return false; }
            HeldItem gun = actor.Hands[g];
            if ((why = gun.FireBlock) != null) return false;
            Unit t = Find(targetId);
            if (!Standing(t)) { why = "target"; return false; }
            if (!Grid.Adjacent(actor.Pos, t.Pos)) { why = "reach"; return false; }
            if (BipodBlocks(t)) { why = "bipod"; return false; }
            if (!CanPay(ActionType.Cqb, out why)) return false;
            if (dry) return true;
            Pay(ActionType.Cqb);
            actor.CqbUsed = true;
            Attacked();
            Emit(EventType.CqbStep, actor.Id, t.Id, 0, new Pos(k, 0), t.Pos);
            bool hit = Strike(actor.Hands[k].Weapon, t, k);
            if (t.Down || IsOver) return true;
            Emit(EventType.CqbStep, actor.Id, t.Id, 1, new Pos(g, hit ? 1 : 0), t.Pos);
            _shotPenalty = hit ? -Cfg.CqbShotBonus : 0;
            Pos aim = t.Pos;
            try { FireAt(g, gun, t, ShotOrigin(actor, actor.Pos, t.Pos)); }
            finally { _shotPenalty = 0; }
            SettleKick(actor, aim, true, gun);
            return true;
        }




        public int PryTool()
        {
            for (int h = 0; h < ActingAlly.Hands.Length; h++)
            {
                HeldItem held = ActingAlly.Hands[h];
                if (held != null && held.Weapon != null && Abilities.IsCrowbar(held.Weapon.Id)) return h;
            }
            return ActingAlly.UtilityCrowbar ? Abilities.SlotHand : -1;
        }






        public bool PryCrashes(Unit t, out Pos dest, out Unit bumped)
        {
            var d = new Pos(Math.Sign(t.Pos.X - ActingAlly.Pos.X), Math.Sign(t.Pos.Y - ActingAlly.Pos.Y));
            dest = new Pos(t.Pos.X + d.X, t.Pos.Y + d.Y);
            bumped = Grid.InBounds(dest) ? UnitAt(dest) : null;
            return IsHeavy(t) || !Grid.Walkable(dest) || ClosedDoorAt(dest) || AlarmBlocks(dest) || bumped != null || !Grid.Adjacent(t.Pos, dest);
        }





        private bool DoPry(Unit actor, int targetId, bool dry, out string why)
        {
            if (PryTool() < 0) { why = "notool"; return false; }
            if (BothHandsOnGun) { why = "twohand"; return false; }
            Unit t = Find(targetId);
            if (!Standing(t)) { why = "target"; return false; }
            if (!Grid.Adjacent(actor.Pos, t.Pos)) { why = "reach"; return false; }
            if (t.PriedRound == Round) { why = "already"; return false; }
            if (!CanPay(ActionType.Pry, out why)) return false;
            if (dry) return true;
            Pay(ActionType.Pry);
            t.PriedRound = Round;
            actor.Facing = DirUtil.Toward(actor.Pos, t.Pos, actor.Facing);
            Pos from = t.Pos, dest;
            Unit bumped;
            bool crash = PryCrashes(t, out dest, out bumped);
            bool calm = AnyoneCalmNear(from);
            if (!crash)
            {
                t.Pos = dest;
                Emit(EventType.Pried, actor.Id, t.Id, 0, from, dest);
            }
            else
            {
                Emit(EventType.Pried, actor.Id, t.Id, 1, from, dest);
                PryPain(t, Cfg.PryCrashPain, bumped != null ? bumped.Id : -1);
                if (bumped != null) PryPain(bumped, Cfg.PryBumpPain, t.Id);
                MakeNoise(Cfg.PryCrashNoise, from, NoiseKind.Thud, calm);
            }

            if (!t.Pest) OnPlayerAttacked(t);
            if (bumped != null && !bumped.Pest && bumped.Mood != Mood.Hostile) OnPlayerAttacked(bumped);
            return true;
        }


        private void PryPain(Unit u, int n, int other)
        {
            u.HurtByPlayer = true;
            int before = u.Pain;
            if (IsHeavy(u)) n /= 2;
            if (u.FeelsPain && !PainLocked(u) && !IsNumb(u)) u.Pain = Math.Min(Cfg.PainMax, u.Pain + n);
            Emit(EventType.Crashed, u.Id, other, u.Pain - before, u.Pos, u.Pos);
        }




        public int BreatheGainNow()
        {

            int g = StaminaRules.Gain(Cfg.BreatheGain, Cfg.BreatheGainWeak, ActingAlly.Needs, Cfg);
            return Math.Max(0, Math.Min(g, StaminaCap - ActingAlly.Stamina));
        }


        private bool DoBreathe(Unit actor, bool dry, out string why)
        {
            if (actor.Stamina >= StaminaCap) { why = "full"; return false; }
            Needs n = actor.Needs;
            if (n != null && (n.Starving || n.Dehydrated)) { why = "spent"; return false; }
            if (BreatheGainNow() <= 0) { why = "zero"; return false; }
            if (!CanPay(ActionType.Breathe, out why)) return false;
            if (dry) return true;
            int gain = BreatheGainNow();
            Pay(ActionType.Breathe);
            actor.Stamina += gain;
            int fed = 0, ml = 0;
            StaminaRules.PayNeeds(n, Cfg.BreatheFed, Cfg.BreatheWater, out fed, out ml);
            Emit(EventType.Breathed, actor.Id, fed, gain, new Pos(ml, 0), actor.Pos);
            return true;
        }
    }
}
