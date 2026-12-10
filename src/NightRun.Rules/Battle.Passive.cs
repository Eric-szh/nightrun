using System;
using System.Collections.Generic;

namespace NightRun.Rules
{
















    public sealed partial class Battle
    {

        private Rng _pierce;
        private static Rng PierceRng(ulong seed) { return new Rng(seed ^ 0xA24BAED4963EE407UL); }

        internal bool _silentGun;


        public UtilityFx UtilFx() { return UtilFx(ActingAlly); }


        public UtilityFx UtilFx(Unit u) { return u != null ? UtilityDefs.Fx(u.Passives) : new UtilityFx(); }






        public void TakeOffArmor(bool[] wornKept, bool[] utilKept)
        {
            Unit p = Player;
            if (utilKept != null && p.UtilArmorPieces != null && p.UtilArmorPieces.Length == utilKept.Length)
            {
                int flat = Math.Max(0, p.Armor - ArmorWear.LayersOf(p.UtilArmorPieces, p.UtilArmorPieces.Length));
                int[] left = Kept(p.UtilArmorPieces, utilKept);
                p.UtilArmorPieces = left.Length > 0 ? left : null;
                p.Armor = flat + ArmorWear.LayersOf(left, left.Length);
                if (p.Needs != null) p.Needs.UtilPieces = left.Length;
                if (left.Length == 0) p.ArmorWeight = AnyReinforced(p.ArmorPieceReinforced) ? ArmorWeight.Medium : ArmorWeight.None;
            }
            if (wornKept != null && p.ArmorDur >= 0 && p.ArmorLayers == wornKept.Length)
            {
                int[] pieces = Kept(ArmorPiecesOf(p), wornKept), maxes = Kept(PieceMaxes(p), wornKept);
                bool[] fixable = p.ArmorPieceFixable != null && p.ArmorPieceFixable.Length == wornKept.Length ? Kept(p.ArmorPieceFixable, wornKept) : null;
                int n = pieces.Length, sum = 0;
                foreach (int x in pieces) sum += x;
                p.ArmorLayers = n;
                p.ArmorPieces = n > 0 ? pieces : null;
                p.ArmorPieceMax = n > 0 ? maxes : null;
                p.ArmorPieceFixable = n > 0 ? fixable : null;
                bool[] reinf = p.ArmorPieceReinforced != null && p.ArmorPieceReinforced.Length == wornKept.Length ? Kept(p.ArmorPieceReinforced, wornKept) : null;
                p.ArmorPieceReinforced = n > 0 ? reinf : null;
                if (p.ArmorWeight == ArmorWeight.Medium && !AnyReinforced(p.ArmorPieceReinforced)) p.ArmorWeight = ArmorWeight.None;
                if (n > 0) { p.ArmorDur = sum; SyncArmorHp(p, true); }
                else { p.ArmorDur = -1; p.ArmorHp = 0; p.ArmorHpMax = 0; }
            }
        }

        private static T[] Kept<T>(T[] all, bool[] kept)
        {
            var list = new System.Collections.Generic.List<T>();
            for (int i = 0; i < all.Length; i++) if (kept[i]) list.Add(all[i]);
            return list.ToArray();
        }


        public int StaminaCap { get { return StaminaCapOf(ActingAlly); } }


        public int StaminaCapOf(Unit u) { return Cfg.StaminaMax + (UtilFx(u).StaminaUp ? Cfg.EnergySlotStaminaMax : 0); }





        public void SetPassives(Passive p) { SetPassives(Player, p); }


        public void SetPassives(Unit u, Passive p)
        {
            u.Passives = p;
            UtilityFx fx = UtilityDefs.Fx(p);
            if (u.Needs != null) u.Needs.Chewing = fx.HalfFed;
            if (u.Stamina > StaminaCapOf(u)) u.Stamina = StaminaCapOf(u);
            if (u.Guarding && u.GuardHand == Abilities.SlotHand && !fx.SlotGuard) LoseStance(u, 2, 2);
            if (!fx.AimStack && u.AimStacks > 1) u.AimStacks = 1;
        }




        public bool SneakOn(Unit t) { return t != null && t.Mood == Mood.Unaware && !SeesAlly(t, ActingAlly, false); }





        public bool RangedSneak(WeaponSpec w, Unit t) { return w != null && w.IsGun && w.NightOwl && SneakOn(t); }




        public int AimLayers { get { return ActingAlly.Aimed ? Math.Max(1, ActingAlly.AimStacks) : 0; } }


        public int AimMaxLayers { get { return UtilFx().AimStack ? Math.Max(1, Cfg.AimStackMax) : 1; } }





        public static int AimedHit(RulesConfig c, int baseHit, int layers)
        {
            if (layers <= 0) return baseHit;
            long num = 1, den = 1;
            for (int i = 0; i < layers; i++) { num *= c.AimHitMulPct; den *= 100; }
            return (int)(baseHit * num / den);
        }


        public int WeaponHit(WeaponSpec w) { return w == null ? 0 : w.IsGun ? w.HitPct : Cfg.MeleeHit; }





        public int AimHitFor(WeaponSpec w)
        {
            int n = AimLayers;
            if (n <= 0 || w == null) return 0;
            return AimedHit(Cfg, WeaponHit(w), n) - WeaponHit(w);
        }





        public int AimedDamage(int baseDamage, int layers, int overflow, WeaponSpec w = null) { return AimedDamageWith(Cfg, baseDamage, layers, overflow, w); }


        public static int AimedDamageWith(RulesConfig c, int baseDamage, int layers, int overflow, WeaponSpec w = null)
        {
            if (layers <= 0 || baseDamage <= 0) return baseDamage;
            return AimedCalcWith(c, baseDamage, layers, overflow, w).Ceil();
        }


        public static DamageCalc AimedCalcWith(RulesConfig c, int baseDamage, int layers, int overflow, WeaponSpec w = null)
        {
            DamageCalc d = DamageCalc.Of(baseDamage);
            if (baseDamage <= 0) return d;
            for (int i = 0; i < layers; i++) d = d.Mul(Math.Max(1, c.AimDamageMulNum), Math.Max(1, c.AimDamageMulDen));
            return d.Pct(100 + Weapons.OverflowPct(c, w) * Math.Max(0, overflow));
        }





        public int AimedDamageFor(WeaponSpec w, int distance, int overflow = 0)
        {
            int n = AimLayers;
            if (n <= 0 || w == null) return 0;
            return AimedDamageOf(w, distance, n, overflow);
        }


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





        public int ShotOverflow(WeaponSpec w, Unit target, int layers)
        {
            if (w == null || !w.IsGun || target == null) return 0;
            if (layers <= 0 && !Cfg.Class(w.Kind).OverflowUnaimed) return 0;
            if (Ballistics.Uses(w))
            {
                double body, theta;
                int cover, all, rmax;
                int m = YourM(w, target, 0, 0);
                HitParts(ActingAlly, ActingAlly.Pos, w, target.Pos, layers, m, out body, out theta, out cover, out all, out rmax);
                double dx = target.Pos.X - ActingAlly.Pos.X, dy = target.Pos.Y - ActingAlly.Pos.Y;

                return Ballistics.Overflow(Cfg, w.OverflowHitPct, all, layers, rmax, w.FalloffPerCell, Math.Sqrt(dx * dx + dy * dy), CoverKeep(ActingAlly, ActingAlly.Pos, w, target.Pos, layers, m));
            }
            return Math.Max(0, HitSum(w, target, layers, 0) + AimedHit(Cfg, w.OverflowHitPct, layers) - AimedHit(Cfg, w.HitPct, layers) - 100);
        }


        public WeaponSpec AimedWeapon { get { return ActingAlly.Aimed ? WeaponInHand(ActingAlly.AimedHand) : null; } }




        public int RangeMaxFor(Unit shooter, WeaponSpec w)
        {
            if (w == null) return 0;

            int dark = Dark && !(shooter != null && shooter.IsAlly && LightOnOf(shooter)) ? Cfg.DarkRangeLoss : 0;
            return Math.Max(1, w.RangeMax - dark) + (shooter != null && shooter.IsAlly && UtilFx(shooter).LongRange ? Cfg.BipodRangeBonus : 0);
        }


        public bool BipodBlocks(Unit t) { return BipodBlocks(ActingAlly, t); }


        public bool BipodBlocks(Unit shooter, Unit t) { return t != null && UtilFx(shooter).NoPointBlank && Grid.PointBlank(shooter.Pos, t.Pos); }




        public int GuardHandFor()
        {
            for (int h = 0; h < ActingAlly.Hands.Length; h++)
            {
                HeldItem held = ActingAlly.Hands[h];
                if (held != null && held.Weapon != null && Abilities.IsPipe(held.Weapon.Id)) return h;
            }
            return UtilFx().SlotGuard ? Abilities.SlotHand : -1;
        }




        private bool DoGuard(Unit actor, bool dry, out string why)
        {
            int h = GuardHandFor();
            if (h < 0) { why = "nopipe"; return false; }
            if (BothHandsOnGun) { why = "twohand"; return false; }
            if (actor.Guarding) { why = "already"; return false; }
            if (actor.AttackRound == Round) { why = "attacked"; return false; }
            if (!CanPay(ActionType.Guard, out why)) return false;
            if (dry) return true;
            Pay(ActionType.Guard);
            actor.Guarding = true;
            actor.GuardHand = h;
            Emit(EventType.Guarding, actor.Id, 0, h, actor.Pos, actor.Pos);
            ReactToStance(actor);
            return true;
        }


        internal bool GuardReady(Unit t) { return t != null && t.IsAlly && t.Guarding && t.Stamina >= Cfg.GuardStaminaPerHit; }





        private int GuardHit(Unit t, int dmg)
        {
            if (!GuardReady(t) || dmg <= 0) return dmg;
            int left = DamageCalc.Of(dmg).Pct(100 - Cfg.GuardBlockPct).Ceil();
            GuardSpend(t, dmg - left);
            return left;
        }


        private void GuardSpend(Unit t, int blocked)
        {
            if (!GuardReady(t)) return;
            t.Stamina -= Cfg.GuardStaminaPerHit;
            Emit(EventType.Guarded, t.Id, Cfg.GuardStaminaPerHit, Math.Max(0, blocked), t.Pos, t.Pos);
        }




        public int MoveOf(Unit u)
        {
            if (u == null) return 0;
            return SuppressedCells(u, u.MoveCells);
        }


        public int ChargeOf(Unit u)
        {
            if (u == null || u.ChargeCells <= 0) return 0;
            return SuppressedCells(u, u.ChargeCells);
        }


        public int SuppressedCells(Unit u, int cells)
        {
            if (u == null) return cells;
            if (u.SuppressLayers > 0) cells = Math.Min(cells, Math.Max(Cfg.SuppressMinCells, cells - SuppressLess(u)));
            return Math.Max(0, cells - BodyParts.CellLoss(Cfg, u));
        }


        public int SuppressLess(Unit u)
        {
            if (u == null || u.SuppressLayers <= 0) return 0;
            return u.SuppressLayers * Cfg.SuppressCellsPerLayer + u.PinnedExtraCells;
        }


        private int _actingUnitId = -1;

        private Rng _replan;
        private static Rng ReplanRng(ulong seed) { return new Rng(seed ^ 0x3C6EF372FE94F82BUL); }





        internal void Replan(Unit u)
        {
            if (u.Id == _actingUnitId || u.Brain == null || u.Down || u.StunTurns > 0) return;
            if (u.Mood != Mood.Hostile && !u.Pest) return;

            if (u.Id == AlarmRunnerId)
            {
                if (u.Intent.Kind != IntentKind.AlarmRun || !AlarmArmed) return;
                if (Grid.InBounds(u.Intent.Dest)) _claimed.Remove(Grid.Index(u.Intent.Dest));
                PlanAlarm(u, _claimed);
                Emit(EventType.Intent, u.Id, u.Intent.TargetId, (int)u.Intent.Kind, u.Pos, u.Intent.Dest);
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
                u.Intent = new Intent();
                u.Brain.Plan(this, u, _claimed);
            }
            finally { _replan = _rng; _rng = keep; }
            Emit(EventType.Intent, u.Id, u.Intent.TargetId, (int)u.Intent.Kind, u.Pos, u.Intent.Dest);
        }










        private int GelHand(ActionType t, int hand)
        {
            switch (t)
            {
                case ActionType.Watch: return WatchHandFor(hand);
                case ActionType.Cqb: { int g, k; return CqbHands(out g, out k) ? g : -1; }
            }
            return -1;
        }


        private bool GelOn(int hand)
        {
            if (hand < 0 || hand >= ActingAlly.Hands.Length) return false;
            HeldItem h = ActingAlly.Hands[hand];
            return h != null && h.Weapon != null && h.Weapon.IsGun && h.Weapon.GripGel;
        }





        public bool SpareMagOn(WeaponSpec w) { return SpareMagOn(ActingAlly, w); }


        public bool SpareMagOn(Unit u, WeaponSpec w)
        {
            if (w == null || !w.IsGun) return false;
            return UtilFx(u).SpareMag;
        }


        public int ReloadCostOf(WeaponSpec w)
        {
            if (w == null || w.FreeReloadReady || ActingAlly.FreeReloadsUsed < w.FreeReloads) return 0;
            return PaidReloadCost(w);
        }


        private void SpendReload(Unit actor, WeaponSpec w, int cost)
        {
            actor.AP -= cost;
            if (w.FreeReloadReady) return;
            if (cost == 0 && actor.FreeReloadsUsed < w.FreeReloads && PaidReloadCost(w) > 0) actor.FreeReloadsUsed++;
        }

        private int PaidReloadCost(WeaponSpec w)
        {
            return Math.Max(0, w.ReloadCost - (SpareMagOn(w) ? Cfg.SpareMagReload * Cfg.CostOther : 0));
        }


        public int SpareMagPenalty(Unit shooter, WeaponSpec w)
        {
            return shooter != null && shooter.IsAlly && SpareMagOn(shooter, w) ? Cfg.SpareMagHitPenalty : 0;
        }





        public bool NoArmorWorn { get { return ActingAlly.Armor <= 0 && ActingAlly.ArmorWeight == ArmorWeight.None; } }


        private bool DoSprint(Unit actor, bool dry, out string why)
        {
            if (!NoArmorWorn) { why = "armor"; return false; }
            if (actor.SprintMoves > 0) { why = "already"; return false; }
            if (Tripped) { why = "tripped"; return false; }
            if (!CanPay(ActionType.Sprint, out why)) return false;
            if (dry) return true;
            Pay(ActionType.Sprint);
            actor.SprintMoves = Cfg.SprintFreeMoves;
            Emit(EventType.Sprinted, actor.Id, 0, Cfg.SprintFreeMoves, actor.Pos, actor.Pos);
            return true;
        }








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
            if (!CanPutOnGear || lo == null || Player == null) return false;
            RefitArmorUtility(Player, lo);
            return true;
        }





        public void DevRefitPlayer(Loadout lo)
        {
            if (lo == null || Player == null) return;
            Unit p = Player;
            p.Toolbox = lo.Toolbox; p.Traps = Math.Max(0, lo.RatTraps);
            RefitArmorUtility(p, lo);
            p.Fabrics = Math.Max(0, lo.Fabrics);
        }





        private void RefitArmorUtility(Unit p, Loadout lo)
        {
            p.UtilityLight = lo.UtilityLight; p.UtilityBlade = lo.UtilityBlade; p.UtilityCrowbar = lo.UtilityCrowbar;
            SetPassives(p, lo.Passives);
            p.UtilityHand = lo.UtilityHand;
            p.Armor = 0;
            p.ArmorLayers = lo.Armor;
            p.ArmorPieces = null;
            p.UtilArmorPieces = null;
            p.ArmorHp = 0; p.ArmorHpMax = 0;
            p.ArmorWeight = WeightOf(lo);
            p.ArmorDurPerLayer = lo.ArmorDurPerLayer > 0 ? lo.ArmorDurPerLayer : Cfg.ArmorDurPerLayer;
            p.ArmorPieceMax = null; p.ArmorPieceFixable = null; p.ArmorPieceReinforced = null;
            if (lo.Armor > 0) LoadWornArmor(p, lo);
            else p.ArmorDur = -1;
            if (p.Needs != null) p.Needs.UtilPieces = lo.UtilArmor;
            if (lo.UtilArmor > 0)
            {
                if (lo.UtilArmorPieces != null && lo.UtilArmorPieces.Length == lo.UtilArmor)
                {
                    var up = new int[lo.UtilArmor];
                    for (int i = 0; i < up.Length; i++) up[i] = Math.Max(0, Math.Min(p.ArmorDurPerLayer, lo.UtilArmorPieces[i]));
                    p.UtilArmorPieces = up;
                    p.Armor = ArmorWear.LayersOf(up, up.Length);
                }
                else p.Armor = lo.UtilArmor;
            }
        }
    }
}
