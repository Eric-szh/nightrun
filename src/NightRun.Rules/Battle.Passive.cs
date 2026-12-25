using System;
using System.Collections.Generic;

namespace NightRun.Rules
{















    public sealed partial class Battle
    {

        private Rng _pierce;
        private static Rng PierceRng(ulong seed) { return new Rng(seed ^ 0xA24BAED4963EE407UL); }


        public UtilityFx UtilFx() { return UtilFx(Player); }


        public UtilityFx UtilFx(Unit u) { return u != null ? UtilityDefs.Fx(u.Passives) : new UtilityFx(); }





        public void TakeOffArmor(bool[] wornKept)
        {
            Unit p = Hero;
            if (wornKept == null || p.Kit == null || p.Kit.Pieces.Length != wornKept.Length) return;
            ArmorPiece[] left = Kept(p.Kit.CopyPieces(), wornKept);
            p.Kit = ArmorKit.Of(left);
            p.ArmorWeight = p.Kit != null ? p.Kit.Weight(Cfg) : ArmorWeight.None;
            DropMediumTemp(p);
        }


        private static void DropMediumTemp(Unit p)
        {
            if (p.Kit == null || p.ArmorWeight == ArmorWeight.Medium) return;
            foreach (ArmorPiece piece in p.Kit.Pieces) piece.MidTemp = 0;
        }

        private static T[] Kept<T>(T[] all, bool[] kept)
        {
            var list = new System.Collections.Generic.List<T>();
            for (int i = 0; i < all.Length; i++) if (kept[i]) list.Add(all[i]);
            return list.ToArray();
        }


        public int StaminaCap { get { return StaminaCapOf(Player); } }


        public int StaminaCapOf(Unit u) { return Guards.Least(Cfg.StaminaMax + StatLines.Add(Stat.MaxStamina, new StatAsk(this, Ways.None, u, null)), 0, "体力上限"); }


        internal void Remax(Unit u) { u.MaxHp = Guards.Least(Cfg.PlayerMaxHp + StatLines.Add(Stat.MaxHp, new StatAsk(this, Ways.None, u, null)), 1, "生命上限"); }





        public void SetPassives(Passive p) { SetPassives(Hero, p); }


        public void SetPassives(Unit u, Passive p)
        {
            u.Passives = p;
            UtilityFx fx = UtilityDefs.Fx(p);
            if (u.Needs != null) u.Needs.Chewing = fx.HalfFed;
            int cap = StaminaCapOf(u);
            if (u.Stamina > cap) ApLedger.Adjust(this, u, 0, cap - u.Stamina, 0, ApWhy.StaminaCap);
            if (u.Guarding && u.GuardHand == Abilities.SlotHand && !fx.SlotGuard) LoseStance(u, 2, 2);
            if (!fx.AimStack && u.AimStacks > 1) u.AimStacks = 1;
        }




        internal bool SneakOn(Unit by, Unit t) { return t != null && t.Mood == Mood.Unaware && !SeesAlly(t, by, false); }
        public bool SneakOn(Unit t) { return SneakOn(Player, t); }





        internal bool RangedSneak(Unit by, WeaponSpec w, Unit t) { return w != null && w.IsGun && w.NightOwl && SneakOn(by, t); }
        public bool RangedSneak(WeaponSpec w, Unit t) { return RangedSneak(Player, w, t); }




        public int AimLayers { get { return AimLayersOf(Player); } }
        internal static int AimLayersOf(Unit by) { return by.Aimed ? Math.Max(1, by.AimStacks) : 0; }


        internal int AimMaxLayersOf(Unit by) { return UtilFx(by).AimStack ? Math.Max(1, Cfg.AimStackMax) : 1; }
        public int AimMaxLayers { get { return AimMaxLayersOf(Player); } }





        public static int AimedHit(RulesConfig c, int baseHit, int layers)
        {
            if (layers <= 0) return baseHit;
            long num = 1, den = 1;
            for (int i = 0; i < layers; i++) { num *= c.AimHitMulPct; den *= 100; }
            return (int)(baseHit * num / den);
        }


        public int WeaponHit(WeaponSpec w) { return w == null ? 0 : w.IsGun ? w.HitPct : Cfg.MeleeHit; }





        private int AimHitFor(Unit by, WeaponSpec w)
        {
            int n = AimLayersOf(by);
            if (n <= 0 || w == null) return 0;
            return AimedHit(Cfg, WeaponHit(w), n) - WeaponHit(w);
        }
        public int AimHitFor(WeaponSpec w) { return AimHitFor(Player, w); }





        public int AimedDamage(int baseDamage, int layers, int overflow, WeaponSpec w = null) { return AimedDamageWith(Cfg, baseDamage, layers, overflow, w); }


        public static int AimedDamageWith(RulesConfig c, int baseDamage, int layers, int overflow, WeaponSpec w = null)
        {
            if (layers <= 0 || baseDamage <= 0) return baseDamage;
            return AimedCalcWith(c, baseDamage, layers, overflow, w).Ceil();
        }


        private static DamageCalc AimedCalcWith(RulesConfig c, int baseDamage, int layers, int overflow, WeaponSpec w = null)
        {
            StatVal aim = AimTimes(c, layers), over = OverflowTimes(c, w, overflow);
            return DamageCalc.Of(baseDamage).Mul(aim.Num, aim.Den).Mul(over.Num, over.Den);
        }


        internal static StatVal AimTimes(RulesConfig c, int layers)
        {
            int num = 1, den = 1;
            for (int i = 0; i < layers; i++) { num *= Math.Max(1, c.AimDamageMulNum); den *= Math.Max(1, c.AimDamageMulDen); }
            return new StatVal(num, den);
        }


        internal static StatVal OverflowTimes(RulesConfig c, WeaponSpec w, int overflow) { return StatVal.Pct(100 + Weapons.OverflowPct(c, w) * Math.Max(0, overflow)); }





        private int AimedDamageFor(Unit by, WeaponSpec w, int distance, int overflow = 0)
        {
            int n = AimLayersOf(by);
            if (n <= 0 || w == null) return 0;
            return AimedDamageOf(w, distance, n, overflow);
        }
        public int AimedDamageFor(WeaponSpec w, int distance, int overflow = 0) { return AimedDamageFor(Player, w, distance, overflow); }


        public int AimedDamageOf(WeaponSpec w, int distance, int layers, int overflow = 0)
        {
            if (w == null || layers <= 0) return 0;
            return AimedDamage(BaseDamage(w, distance), w.IsGun ? layers : 1, w.IsGun ? overflow : 0, w);
        }





        public static string AimHitMulText(RulesConfig c, int layers)
        {
            return Math.Round(Math.Pow(c.AimHitMulPct / 100.0, Math.Max(1, layers)) * 100).ToString("0", System.Globalization.CultureInfo.InvariantCulture) + "%";
        }


        public static string AimDamageMulText(RulesConfig c, int layers)
        {
            return Math.Round(Math.Pow((double)c.AimDamageMulNum / Math.Max(1, c.AimDamageMulDen), Math.Max(1, layers)) * 100).ToString("0", System.Globalization.CultureInfo.InvariantCulture) + "%";
        }


        public string AimHitTextOf(WeaponSpec w, int layers) { return AimHitMulText(Cfg, w != null && !w.IsGun ? 1 : layers); }
        public string AimDamageTextOf(WeaponSpec w, int layers) { return AimDamageMulText(Cfg, w != null && !w.IsGun ? 1 : layers); }






        public int AimOverflow(WeaponSpec w, Unit target) { return ShotOverflow(w, target, AimLayers); }





        internal int ShotOverflow(Hitter h, WeaponSpec w, Unit target, int layers, int hitCut = 0)
        {
            if (w == null || !w.IsGun || target == null) return 0;
            if (layers <= 0 && !w.OverflowUnaimedOf(Cfg)) return 0;
            if (Ballistics.Uses(w))
            {
                double body, theta;
                int cover, all, rmax;
                StatAsk q = AskYourShot(h, w, target, 0, hitCut);
                int m = StatLines.Add(Stat.Hit, q);
                HitParts(h.By, h.By.Pos, w, target.Pos, layers, m, out body, out theta, out cover, out all, out rmax);
                double dx = target.Pos.X - h.By.Pos.X, dy = target.Pos.Y - h.By.Pos.Y;

                return Math.Max(0, Ballistics.Overflow(Cfg, w.OverflowHitPct, all, layers, rmax, w.FalloffPerCell, Math.Sqrt(dx * dx + dy * dy), CoverKeep(h.By, h.By.Pos, w, target.Pos, layers, m)) + StatLines.Late(Stat.Hit, q));
            }
            double b0, t0;
            int c0, a0, r0;
            int raw = HitParts(h.By, h.By.Pos, w, target.Pos, layers, StatLines.Add(Stat.Hit, AskYourShot(h, w, target, 0, hitCut)), out b0, out t0, out c0, out a0, out r0);
            return Math.Max(0, raw + AimedHit(Cfg, w.OverflowHitPct, layers) - AimedHit(Cfg, w.HitPct, layers) - 100);
        }
        public int ShotOverflow(WeaponSpec w, Unit target, int layers, int hitCut = 0) { return ShotOverflow(NowHitting, w, target, layers, hitCut); }


        public WeaponSpec AimedWeapon { get { return Player.Aimed ? WeaponInHand(Player.AimedHand) : null; } }




        public int RangeMaxFor(Unit shooter, WeaponSpec w)
        {
            if (w == null) return 0;

            int dark = Dark && !(shooter != null && shooter.IsAlly && LightOnOf(shooter)) ? Cfg.DarkRangeLoss : 0;
            return Math.Max(1, w.RangeMax - dark) + (shooter != null && shooter.IsAlly && UtilFx(shooter).LongRange ? Cfg.BipodRangeBonus : 0)
                + HandUse.Brace(shooter, Round);
        }


        public bool BipodBlocks(Unit t) { return BipodBlocks(Player, t); }


        public bool BipodBlocks(Unit shooter, Unit t) { return t != null && UtilFx(shooter).NoPointBlank && Grid.PointBlank(shooter.Pos, t.Pos); }




        internal int GuardHandFor(Unit by)
        {
            for (int h = 0; h < by.Hands.Length; h++)
            {
                HeldItem held = by.Hands[h];
                if (held != null && held.Weapon != null && Abilities.IsPipe(held.Weapon.Id)) return h;
            }
            return UtilFx(by).SlotGuard ? Abilities.SlotHand : -1;
        }
        public int GuardHandFor() { return GuardHandFor(Player); }


        internal bool GuardReady(Unit t) { return t != null && t.IsAlly && t.Guarding && t.Stamina >= Cfg.GuardStaminaPerHit; }




        public int MoveOf(Unit u)
        {
            if (u == null) return 0;
            return CellsOf(u, Ways.FoeWalk, u.MoveCells);
        }


        public int ChargeOf(Unit u)
        {
            if (u == null || u.ChargeCells <= 0) return 0;
            return CellsOf(u, Ways.FoeWalk, u.ChargeCells);
        }


        internal int SuppressCut(Unit u, int cells)
        {
            cells = Math.Max(0, cells);
            return SuppressedState.LayersOn(u) > 0 ? Math.Min(0, Math.Max(Cfg.SuppressMinCells, cells - SuppressLess(u)) - cells) : 0;
        }


        public int SuppressLess(Unit u)
        {
            SuppressedState s = u != null ? u.State<SuppressedState>() : null;
            return s != null && s.Layers > 0 ? s.Layers * Cfg.SuppressCellsPerLayer + s.Extra : 0;
        }


        internal int _actingUnitId = -1;

        private Rng _replan;
        private static Rng ReplanRng(ulong seed) { return new Rng(seed ^ 0x3C6EF372FE94F82BUL); }






        public void Replan(Unit u, bool same = false)
        {
            if (u.Id == _actingUnitId || u.Brain == null || u.Down || u.StunTurns > 0) return;
            if (u.Mood != Mood.Hostile && !u.Pest) return;

            if (u.Id == AlarmRunnerId)
            {
                if (u.Intent.Kind != IntentKind.AlarmRun && u.Intent.Kind != IntentKind.Struggle || !AlarmArmed) return;
                if (Grid.InBounds(u.Intent.Dest)) _claimed.Remove(Grid.Index(u.Intent.Dest));
                if (!PinPlans(u, _claimed)) PlanAlarm(u, _claimed);
                EmitIntent(u);
                return;
            }

            if (Grid.InBounds(u.Intent.Dest)) _claimed.Remove(Grid.Index(u.Intent.Dest));
            if (Grid.InBounds(u.Pos)) _claimed.Remove(Grid.Index(u.Pos));
            if (_replan == null) _replan = ReplanRng(0);
            Rng keep = _rng;
            _rng = _replan;
            try
            {

                if (u.Intent.Kind == IntentKind.Dash || u.Intent.Kind == IntentKind.Devour) u.JustBit = true;
                Intent old = u.Intent;
                u.Intent = new Intent();
                FoeTargets.Keep(this, u);
                if (PinPlans(u, _claimed, same ? old.Card : CardKind.None)) { }
                else if (same && old.Card != CardKind.None) ApplyCard(u, old.Card, _claimed); else u.Brain.Plan(this, u, _claimed);
                if (same && !PinRules.Stuck(u) && (!FoeTargets.Follows(u.Intent.Kind) || u.Intent.Card != old.Card)) { old.TargetId = TargetFor(u).Id; u.Intent = old; }
            }
            finally { _replan = _rng; _rng = keep; }
            EmitIntent(u);
        }










        private int GelHand(Unit by, ActionType t, int hand)
        {
            switch (t)
            {
                case ActionType.Watch: return WatchHandFor(by, hand);
                case ActionType.Snipe: return SnipeHandFor(by, hand);
                case ActionType.Cqb: { int g, k; return CqbHands(by, out g, out k) ? g : -1; }
            }
            return -1;
        }


        internal int GelsFor(Unit by, ActionType t, int hand)
        {
            return t == ActionType.Volley ? (GelOn(by, 0) ? 1 : 0) + (GelOn(by, 1) ? 1 : 0) : GelOn(by, GelHand(by, t, hand)) ? 1 : 0;
        }


        private bool GelOn(Unit by, int hand)
        {
            if (hand < 0 || hand >= by.Hands.Length) return false;
            HeldItem h = by.Hands[hand];
            return h != null && h.Weapon != null && h.Weapon.IsGun && h.Weapon.GripGel;
        }





        public bool SpareMagOn(WeaponSpec w) { return SpareMagOn(Player, w); }


        public bool SpareMagOn(Unit u, WeaponSpec w)
        {
            if (w == null || !w.IsGun) return false;
            return UtilFx(u).SpareMag;
        }


        internal int ReloadCostOf(Unit by, WeaponSpec w)
        {
            if (w == null || w.FreeReloadReady || by.FreeReloadsUsed < w.FreeReloads) return 0;
            return Priced(by, Stat.Ap, Ways.PayReload, PaidReloadCost(by, w), w);
        }
        public int ReloadCostOf(WeaponSpec w) { return ReloadCostOf(Player, w); }

        internal int PaidReloadCost(Unit by, WeaponSpec w)
        {
            return ReloadCostWith(w, SpareMagOn(by, w), Cfg);
        }



        public static int ReloadCostWith(WeaponSpec w, bool spareMag, RulesConfig c)
        {
            return Math.Max(0, w.ReloadCost - (spareMag && w.IsGun ? SpareMagSaves(c) : 0));
        }

        public static int SpareMagSaves(RulesConfig c) { return c.SpareMagReload * c.CostOther; }


        public int SpareMagPenalty(Unit shooter, WeaponSpec w)
        {
            return shooter != null && shooter.IsAlly && SpareMagOn(shooter, w) ? Cfg.SpareMagHitPenalty : 0;
        }





        internal bool NoArmorWornOf(Unit by) { return by.Armor <= 0 && by.ArmorWeight == ArmorWeight.None; }
        public bool NoArmorWorn { get { return NoArmorWornOf(Player); } }








        public bool CanPutOnGear
        {
            get
            {
                if (IsOver || !Cleared) return false;
                for (int i = 0; i < Units.Count; i++)
                {
                    Unit u = Units[i];
                    if (!u.IsAlly && !u.Pest && !u.Down) return false;
                }
                return true;
            }
        }





        public bool PutOnGear(Loadout lo)
        {
            Unit p = Hero;
            if (!CanPutOnGear || lo == null || p == null) return false;
            ArmorPiece[] was = p.Kit != null ? p.Kit.CopyPieces() : new ArmorPiece[0];
            RefitArmorUtility(p, lo);
            KeepTemp(p, was);
            return true;
        }


        private static void KeepTemp(Unit p, ArmorPiece[] was)
        {
            if (p.Kit == null) return;
            foreach (ArmorPiece now in p.Kit.Pieces)
            {
                now.Temp = 0; now.MidTemp = 0;
                for (int i = 0; i < was.Length; i++)
                    if (was[i] != null && was[i].Id == now.Id) { now.Temp = was[i].Temp; now.MidTemp = was[i].MidTemp; was[i] = null; break; }
            }
            DropMediumTemp(p);
        }





        public void DevRefitPlayer(Loadout lo)
        {
            Unit p = Hero;
            if (lo == null || p == null) return;
            p.Toolbox = lo.Toolbox; p.Traps = Math.Max(0, lo.RatTraps);
            RefitArmorUtility(p, lo);
            if (p.Kit != null) { p.Kit.FillTemp(); p.Kit.FillMediumTemp(Cfg); }
            p.Fabrics = Math.Max(0, lo.Fabrics);
            p.FabricPcts = lo.FabricPcts;
            p.Keys = KeyCards.Copy(lo.Keys);
        }





        private void RefitArmorUtility(Unit p, Loadout lo)
        {
            p.UtilityLight = lo.UtilityLight; p.UtilityBlade = lo.UtilityBlade; p.UtilityCrowbar = lo.UtilityCrowbar;
            SetPassives(p, lo.Passives);
            p.UtilityHand = lo.UtilityHand;
            p.Armor = 0;
            p.Kit = ArmorKit.Of(lo.Worn);
            p.ArmorWeight = WeightOf(lo, Cfg);
        }
    }
}
