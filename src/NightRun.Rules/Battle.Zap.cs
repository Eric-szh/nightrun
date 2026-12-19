using System;
using System.Collections.Generic;

namespace NightRun.Rules
{



    public sealed class ZapOdds
    {
        public bool Has;
        public int Distance;
        public bool InRange;
        public bool Visible;
        public Pos From;
        public int Base;
        public int Cover;
        public int Pain, Jitter, Needs, Daze;
        public int Dazzle;
        public int Luck;
        public int Smoke;
        public int Chance;
        public int CritPermille;
        public int Damage;
    }









    public sealed partial class Battle
    {

        private bool ZapIn(int hand, out HeldItem held)
        {
            held = hand >= 0 && hand < ActingAlly.Hands.Length ? ActingAlly.Hands[hand] : null;
            return held != null && held.Weapon != null && held.Weapon.Zap != ZapKind.None;
        }


        private HeldItem ZapHeldFor(WeaponSpec w, int hand)
        {
            if (w == null || w.Zap == ZapKind.None) return null;
            if (hand >= 0 && hand < ActingAlly.Hands.Length && ActingAlly.Hands[hand] != null && ReferenceEquals(ActingAlly.Hands[hand].Weapon, w)) return ActingAlly.Hands[hand];
            foreach (HeldItem h in ActingAlly.Hands) if (h != null && ReferenceEquals(h.Weapon, w)) return h;
            return null;
        }


        public static bool ZapCharged(HeldItem held) { return held != null && held.Weapon != null && held.Weapon.Zap != ZapKind.None && held.Loaded > 0; }


        public int MeleeCost(WeaponSpec w) { return AttackWays.MeleeAp(Cfg, w); }




        private bool ZapMeleeBlocked(WeaponSpec w, int hand, out string why)
        {
            why = null;
            if (w == null) return false;
            if (w.Zap == ZapKind.StunGun) { why = "weapon"; return true; }
            if (w.Zap == ZapKind.Tazer && !ZapCharged(ZapHeldFor(w, hand))) { why = "nocell"; return true; }
            return false;
        }




        private bool SpendZap(WeaponSpec w, int hand, bool light)
        {
            if (w.Zap == ZapKind.Baton && (light || w.ModeNow == FireMode.Harm)) return false;
            HeldItem h = ZapHeldFor(w, hand);
            if (!ZapCharged(h)) return false;
            h.Loaded--;
            Stats.ZapsUsed++;
            return true;
        }




        private string PowerShockBlock(WeaponSpec w, int hand)
        {
            if (w == null || w.Zap != ZapKind.Baton || (w.Mods & MeleeMod.PowerShock) == 0) return "weapon";
            HeldItem h = ZapHeldFor(w, hand);
            int need = PowerShockEnergy(h);
            return need > 0 && EnergyCells.EnergyLeft(h) >= need ? null : "nocell";
        }


        public bool PowerShockReady(int hand) { return PowerShockBlock(WeaponInHand(hand), hand) == null; }


        private int PowerShockEnergy(HeldItem h) { return h != null && h.CellAt.MaxEnergy > 0 ? h.CellAt.MaxEnergy * Cfg.PowerShockCellPct / 100 : 0; }





        private bool SpendPowerShock(WeaponSpec w, int hand)
        {
            if (PowerShockBlock(w, hand) != null) return false;
            HeldItem h = ZapHeldFor(w, hand);
            int left = EnergyCells.EnergyLeft(h) - PowerShockEnergy(h);
            CellCharge at = h.CellAt;
            h.CellAt = new CellCharge(EnergyCells.Shots(left, at.PerShot), at.Cap, at.Type, left, at.MaxEnergy, at.PerShot);
            h.Loaded = h.CellAtLoaded = EnergyCells.Shots(left, w.CellUse);
            Stats.ZapsUsed++;
            return true;
        }




        private List<Unit> ArcTargets(Unit t)
        {
            var list = new List<Unit>();
            foreach (Unit u in Units)
                if (u != t && !u.IsAlly && !u.Down && u.Mood == Mood.Hostile
                    && Grid.Adjacent(t.Pos, u.Pos))
                    list.Add(u);
            return list;
        }


        private void Arc(Unit t, List<Unit> near)
        {
            foreach (Unit u in near)
            {
                if (u.Down) continue;
                int before = u.Pain;
                if (u.FeelsPain && !PainLocked(u) && !IsNumb(u)) u.Pain += Cfg.ShockPain;
                if (IsVeteran(u) && u.Pain > before) u.Pain = before + (u.Pain - before) * (IsElite(u) ? Cfg.ElitePainPct : Cfg.VeteranPainPct) / 100;
                if (u.Pain > Cfg.PainMax) u.Pain = Cfg.PainMax;
                if (AllyActing) { MarkAttack(u); u.HurtByPlayer = true; }
                Emit(EventType.ArcShocked, u.Id, t.Id, u.Pain - before, t.Pos, u.Pos);
            }
        }





        internal void ApplyShock(Unit t, int turns = 1)
        {
            if (t.FeelsPain && !PainLocked(t)) t.Pain += Cfg.ShockPain;
            if (t.StunFreeRound > 0 && t.StunFreeRound == Round)
            {
                Emit(EventType.StunShrugged, t.Id, 0, 0, t.Pos, t.Pos);
                return;
            }
            t.StunTurns = Math.Max(t.StunTurns, turns);
            t.ShockStunned = true;

            if (AllyActing && !t.IsAlly && !t.Pest && SneakOn(t)) t.ZapDazed = true;
            Emit(EventType.Stunned, t.Id, 0, 0, t.Pos, t.Pos);
        }





        private int ZapCoverCut(Pos stand, Pos origin, Pos at, int hit)
        {
            double p0 = Math.Max(1, Math.Min(100, hit));
            CoverShot g = CoverGeometry.Solve(Cfg, Grid, ClosedDoorAt, 0.5 * (stand.X + origin.X), 0.5 * (stand.Y + origin.Y), at, p0, false);
            return g.Any ? Math.Max(0, (int)Math.Round(p0 - g.Hit)) : 0;
        }





        public ZapOdds PreviewZap(int hand, Unit t)
        {
            var o = new ZapOdds();
            HeldItem held;
            if (t == null || !ZapIn(hand, out held) || held.Weapon.Zap != ZapKind.StunGun) return o;
            WeaponSpec w = held.Weapon;
            o.Has = true;
            o.Distance = Grid.RangeCells(ActingAlly.Pos, t.Pos);
            o.InRange = o.Distance <= w.RangeMax;
            o.From = ShotOrigin(ActingAlly, ActingAlly.Pos, t.Pos);
            o.Visible = CanSee(o.From, t.Pos);
            o.Base = w.HitPct;
            o.Cover = ZapCoverCut(ActingAlly.Pos, o.From, t.Pos, w.HitPct);
            o.Pain = PainHitPenalty(ActingAlly);
            o.Jitter = JitterPenalty(ActingAlly);
            o.Needs = NeedsHitPenalty(ActingAlly);
            o.Daze = DazeHitPenalty(ActingAlly);
            o.Dazzle = DazzleBonus(t);
            o.Luck = LuckHit;
            o.Smoke = SmokeHit;
            o.Chance = ClampYou(o.Base - o.Cover - o.Pain - o.Jitter - o.Needs - o.Daze + o.Dazzle + o.Luck + o.Smoke, t);
            o.CritPermille = CritChance(w.Style, t);
            o.Damage = ArmorCut(DamageCalc.Of(w.Damage), t);
            return o;
        }





        private bool DoZap(Unit actor, BattleAction a, bool dry, out string why)
        {
            HeldItem held;
            if (!ZapIn(a.Hand, out held) || held.Weapon.Zap != ZapKind.StunGun) { why = "weapon"; return false; }
            if (!NeedAp(Cfg.CostAttack, out why)) return false;
            Unit t = Find(a.TargetId);
            if (t == null || t.Down || t.IsAlly) { why = "target"; return false; }
            if (held.Loaded <= 0) { why = "nocell"; return false; }
            ZapOdds o = PreviewZap(a.Hand, t);
            if (!o.InRange) { why = "range"; return false; }
            if (!o.Visible) { why = "sight"; return false; }
            if (dry) return true;
            actor.AP -= Cfg.CostAttack;
            Attacked();
            o = PreviewZap(a.Hand, t);
            actor.Facing = DirUtil.Toward(actor.Pos, t.Pos, actor.Facing);
            ShotVolley vol = RecordEvents ? new ShotVolley { Kind = VolleyKind.Zap, Round = Round, ShooterId = actor.Id, TargetId = t.Id, Gun = held.Weapon, Mode = FireMode.Single } : null;
            ShotReport rep = ShotReport.Add(vol, t.Id, new HitOdds { A = o.Chance, P = o.Chance }, 0);
            if (rep != null) rep.Zap = o;
            int ev0 = Events.Count;
            bool hit = _rng.Percent(o.Chance);
            int roll = _rng.LastPercentRoll;
            if (rep != null) rep.Rolled(roll, -1, hit);
            if (!hit)
            {
                Emit(EventType.ZapMiss, actor.Id, t.Id, 0, o.From, t.Pos);
                StampRoll(roll, o.Chance);
                if (rep != null) rep.Attach(Events, ev0);

                if (Cfg.Stealth && !t.Pest && t.Mood == Mood.Unaware) { if (!_missedUnaware.Contains(t.Id)) _missedUnaware.Add(t.Id); }
                else OnPlayerAttacked(t);
                return true;
            }
            held.Loaded--;
            Stats.ZapsUsed++;
            Emit(EventType.ZapHit, actor.Id, t.Id, 0, o.From, t.Pos);
            StampRoll(roll, o.Chance);
            int crit = RollCrit(o.CritPermille, actor, t, 0);
            DamageCalc raw = DamageCalc.Of(held.Weapon.Damage).Pct(crit);
            int dmg = ArmorCut(raw, t);
            if (rep != null)
            {
                rep.Attach(Events, ev0);
                rep.Before(t);
                rep.Base = held.Weapon.Damage;
                rep.CritPct = crit; rep.CritPermille = o.CritPermille; rep.Raw = raw.Ceil();
            }
            int hev = Events.Count;
            Hurt(t, dmg, WeaponClass.Shock, false, Absorbed(raw, t));
            if (rep != null) rep.After(t, Events, hev);
            OnPlayerAttacked(t);
            return true;
        }
    }
}
