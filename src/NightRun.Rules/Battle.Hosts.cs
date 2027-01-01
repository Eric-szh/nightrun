using System;
using System.Collections.Generic;
namespace NightRun.Rules
{









    public sealed partial class Battle : IActionHost, IAttackHost
    {

        public bool CritImmune(Unit u)
        {
            if (u == null || u.IsAlly) return false;
            if (u.Pest) return true;
            if (u.Def.Theirs != null) return false;
            string[] kinds = Cfg.CritImmuneKinds;
            if (kinds == null || u.Kind == null) return false;
            foreach (string k in kinds)
                if (!string.IsNullOrEmpty(k) && (u.Kind == k || u.Kind.StartsWith(k + "_", System.StringComparison.Ordinal))) return true;
            return false;
        }


        public int ComposureBase(Unit u)
        {
            if (u == null) return 0;
            if (u.IsAlly) return Cfg.ComposurePlayer;
            EnemyFamily f = u.Def.Family;
            Func<RulesConfig, int> more = FoeTiers.Of(u).Composure;
            int vet = more != null ? more(Cfg) : 0;
            if (f == EnemyFamily.Scav) return Cfg.ComposureScavenger + vet;
            if (f == EnemyFamily.Thief) return Cfg.ComposureThief + vet;
            return Cfg.ComposureDefault + vet;
        }


        public int HeldStyle(Unit u)
        {
            if (u == null) return 0;
            int best = 0;
            if (u.Hands != null)
                foreach (HeldItem h in u.Hands)
                    if (h != null && h.Weapon != null && h.Weapon.Style > best) best = h.Weapon.Style;
            if (u.Gun != null && u.Gun.Weapon != null && u.Gun.Weapon.Style > best) best = u.Gun.Weapon.Style;
            if (!u.IsAlly && u.MeleeStyle > best) best = u.MeleeStyle;
            return best;
        }


        public int ComposurePainLoss(Unit u)
        {
            PainTier t = PainLevels.Of(u, Cfg);
            return t >= PainTier.Severe ? Cfg.ComposureSevereLoss : t == PainTier.Hurt ? Cfg.ComposureHurtLoss : 0;
        }


        public int ComposureUnawareLoss(Unit u) { return u != null && !u.IsAlly && u.Mood == Mood.Unaware ? Cfg.ComposureUnawareLoss : 0; }


        public int Composure(Unit u)
        {
            if (u == null) return 0;
            return System.Math.Max(0, ComposureBase(u) + HeldStyle(u) - ComposurePainLoss(u) - ComposureUnawareLoss(u));
        }


        public int CritChance(int style, Unit target, GunTier tier = GunTier.Mid)
        {
            if (target == null || CritImmune(target)) return 0;
            return Weapons.CritPermille(Cfg, style - Composure(target), tier);
        }


        public int CritChance(Unit by, Ways way, WeaponSpec w, Unit target, Pos? stand = null, Pos? at = null) { return CritChance(by, way, w, w != null ? w.Style : 0, Weapons.StyleTier(Cfg, w), target, stand, at); }

        internal int CritChance(Unit by, Ways way, WeaponSpec w, int style, GunTier tier, Unit target, Pos? stand = null, Pos? at = null)
        {
            if (target == null || CritImmune(target)) return 0;
            int p = CritChance(style, target, tier);
            int more = StatLines.Add(Stat.Crit, new StatAsk(this, way, by, target) { W = w, Stand = stand ?? by.Pos, At = at ?? target.Pos });
            return more == 0 ? p : Math.Max(0, Math.Min(1000, p + more));
        }



        void IAttackHost.AfterHpLoss(Unit t) { AfterHpLoss(t); }
        void IAttackHost.MarkAttack(Unit t) { MarkAttack(t); }
        void IAttackHost.Shout(Unit t, WeaponClass cls, bool silent, Unit by) { Shout(t, cls, silent, by); }
        void IAttackHost.LoseStance(Unit t, int kind, int cause) { LoseStance(t, kind, cause); }
        void IAttackHost.KnockBack(Unit by, Unit t) { KnockBack(by, t); }




        void IAttackHost.HandThorn(Unit by, Unit t)
        {
            HandFx hf = t.UtilityHand;
            if (hf == null || hf.ThornDmg <= 0 || by.Down) return;
            Emit(EventType.HandThorn, t.Id, by.Id, 0, t.Pos, by.Pos);
            ResolveAttack(AttackSpecs.Thorn(this, t, by));
        }
        void IAttackHost.Counter(Unit by, Unit t) { Counter(by, t); }
        void IAttackHost.EliteRetort(Unit by, Unit t) { EliteRetort(by, t); }
        Rng IAttackHost.Spread { get { return _spread; } }
        bool IAttackHost.LastLethal { set { _lastLethal = value; } }
        Streaks IAttackHost.You { get { return _you; } }
        Dictionary<int, int> IAttackHost.FoeHit { get { return _foeHit; } }
        Dictionary<int, int> IAttackHost.FoeJam { get { return _foeJam; } }
        Rng IAttackHost.Pierce { get { return _pierce; } }
        void IAttackHost.MissedUnaware(Unit t) { if (!_missedUnaware.Contains(t.Id)) _missedUnaware.Add(t.Id); }




        List<Unit> IActionHost.StandCaptives() { return StandCaptives(); }
        void IActionHost.SeatCaptives(List<Unit> up) { SeatCaptives(up); }
        bool IActionHost.AnyMercWatch() { return AnyMercWatch(); }
        bool IActionHost.MercBeforeAction(BattleAction a, Unit actor) { return MercBeforeAction(a, actor); }
        bool IActionHost.CaptainWatching() { return CaptainWatching(); }
        void IActionHost.CaptainRespond(BattleAction a, Unit actor) { CaptainRespond(a, actor); }
        void IActionHost.EndTurn() { EndTurn(); }
        void IActionHost.Notice() { Notice(); }
        void IActionHost.ReactToStance(Unit u) { ReactToStance(u); }
        void IActionHost.LoseStance(Unit u, int kind, int cause) { LoseStance(u, kind, cause); }
        void IActionHost.SpendFreeLight(Unit u, WeaponSpec w) { SpendFreeLight(u, w); }
        void IActionHost.SpendFirstAid(Unit u) { SpendFirstAid(u); }
        void IActionHost.PillboxKick(Unit u) { PillboxKick(u); }
        void IActionHost.Flavor(Unit u, FoodFx fx) { Flavor(u, fx); }
        void IActionHost.FlavorEvents(Unit u, FxResult r) { FlavorEvents(u, r); }
        void IActionHost.Flavored(Unit u, FoodWord w, int amount) { Flavored(u, w, amount); }
        void IActionHost.Energize(Unit u, int stamina) { Energize(u, stamina); }
        bool IActionHost.WalkTo(Unit u, Pos dest, int maxCells, int skip, Pos[] way)
        {
            if (!WalkTo(u, dest, maxCells, skip, way)) return false;
            if (skip >= 0) _lastWalkSkip = skip;
            return true;
        }
        void IActionHost.HoldSurvives() { HoldSurvives(); }
        void IActionHost.WakeDazed(Unit u) { WakeDazed(u); }
        void IActionHost.CaughtStealing(Unit thief) { CaughtStealing(thief); }
        void IActionHost.CrowbarSound(Pos source) { CrowbarSound(source); }
        void IActionHost.AlertOnSwipe() { AlertOnSwipe(); }
        void IActionHost.QuietNoise(Pos source, int baseRadius, int kind, int alertSource) { QuietNoise(source, baseRadius, kind, alertSource); }
        void IActionHost.QuietNoises(List<KeyValuePair<Pos, int>> sources, int kind, int alertSource) { QuietNoises(sources, kind, alertSource); }
        void IActionHost.RaiseAlert(int amount, bool soft, int source, int unitId) { RaiseAlert(amount, soft, source, unitId); }
        void IActionHost.Lure(Unit u, Pos at, int kind) { Lure(u, at, kind); }
        void IActionHost.RunThrow(ThrowableDef def, Unit thrower, Pos c) { RunThrow(def, thrower, c); }
        void IActionHost.TipDown(Unit by, Pos shelf, List<Pos> cells) { this.TipDown(by, shelf, cells); }
        void IActionHost.RamCrash(Unit by, Pos at, WeaponSpec w, int dmgPct) { RamCrash(by, at, w, dmgPct); }
        void IActionHost.TakeGateCard(Pos cell)
        {
            HasGateCard = true;
            _gateCardFrom = cell;
            _gateCarrier = -1;
            _gateCardFloor = false;
        }
        void IActionHost.CheckObjective() { CheckObjective(); }
        Rng IActionHost.Rng { get { return _rng; } }
        Rng IActionHost.DrinkRng { get { return _drink; } }


        public Action<Unit, WeaponSpec> DownedWith;


        internal AttackResult ResolveAttack(AttackSpec s)
        {
            if (AttackBroken(s.By)) return AttackResult.Nothing;
            AttackResult r = _rehearsal != null ? AttackResolver.Rehearse(this, s, _rehearsal) : _attack.Resolve(this, s);
            ReleaseGrips();
            return r;
        }


        public ShownTape Tape { get { return Running.Tape; } set { Running.Tape = value; } }


        private bool Frozen(string what)
        {
            if (Kind != CopyKind.Frame) return false;
#if NR_RELEASE
            return true;
#else
            throw new InvalidOperationException("在播放用的相上叫了 " + what + "：相只许看，做动作要找真局");
#endif
        }


        internal void EmitIntent(Unit u, int next = int.MaxValue)
        {
            if (Tape != null) for (int i = 0; i < next && i < Units.Count; i++) Tape.Release(Units[i], HeldPart.Plan);
            Emit(EventType.Intent, u.Id, u.Intent.TargetId, (int)u.Intent.Kind, u.Pos, u.Intent.Dest);
        }


        internal bool Rehearsing { get { return _rehearsal != null; } }
        internal Rehearsal Rehearsal { get { return _rehearsal; } }

        internal void Note(ActEffect e) { if (_rehearsal != null) _rehearsal.Effects.Add(e); }
        internal void NoteChance() { if (_rehearsal != null) _rehearsal.Chancy = true; }


        internal void Join(Unit u) { Units = new List<Unit>(Units) { u }; }


        internal List<RehearsedAttack> Rehearsed { get { return _rehearsal == null ? null : _rehearsal.Attacks; } }


        internal AlertPreview RehearsedAlert(Unit walker)
        {
            List<AlertPart> parts = _lastWalk == null ? null : MoveAlertParts(walker, _lastWalk, _lastWalkSkip);
            if (_rehearsal != null && _rehearsal.Effects.Count > 0) (parts ?? (parts = new List<AlertPart>())).AddRange(_rehearsal.AlertParts());
            return _rehearsal != null && _rehearsal.AlertFrom >= 0 ? PreviewParts(parts, _rehearsal.AlertFrom, _rehearsal.AlertFromSpill, true) : PreviewParts(parts);
        }


        internal void LoseHp(Unit t, int n, HpLoss why, int eventTarget = 0, int eventAmount = 0, Unit by = null)
        {
            var from = new HitSource(by, why == HpLoss.Mod ? HitFrom.Mod : HitFrom.Wound, false, 0);
            HurtTold told = OwnHurt.Ask(this, t, n, from, false, !IsCopy);
            if (told != null)
            {
                if (eventAmount == n) eventAmount = told.Points;
                n = told.Points;
            }
            if (why.Kind == LossKind.Lethal) _lastLethal = true;
            t.Hp -= n;
            if (why.Floor == LossFloor.Zero && t.Hp < 0) t.Hp = 0;
            if (why.Stat == LossStat.Bled && IsYou(t)) Stats.BledHp += n;
            if (why.Event != null) Emit(why.Event.Value, t.Id, eventTarget, eventAmount, t.Pos, t.Pos);
            OwnHurt.Settle(this, t, told);
            if (told != null && told.Gone) return;
            bool was = _noHold;
            _noHold = why.Hold == LossHold.Ignored;
            try { AfterHpLoss(t); }
            finally { _noHold = was; }
            ReleaseGrips();
            HurtNews.Tell(this, t, n, from, null);
        }
    }
}
