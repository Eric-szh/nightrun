using System;
using System.Collections.Generic;

namespace NightRun.Rules
{

    internal sealed partial class AttackResolver
    {

        private TargetResult Impact(Battle b, Unit credit, Unit t, Blow h)
        {
            int before = t.Hp;
            TargetResult r = ImpactOne(b, credit, t, h);
            if (credit != null && !t.IsAlly && r.ToHp > 0) PassLink(b, credit, t, Math.Min(before, r.ToHp));
            return r;
        }


        private void PassLink(Battle b, Unit credit, Unit t, int lost)
        {
            Unit o = LinkedState.Other(b, credit, t);
            int n = lost * b.Cfg.LinkPct / 100;
            if (o != null && n > 0)
            {
                AttackSpec s = AttackSpecs.LinkPass(b, credit, o, t.Pos, n);
#if !NR_RELEASE
                DevTape.Now(s.First.Rule);
#endif
                ImpactOne(b, credit, o, SureBlow(b, s, s.First));
            }
            LinkedState.Check(b, credit);
        }


        private TargetResult ImpactOne(Battle b, Unit credit, Unit t, Blow h)
        {
            TargetResult cheat;
            if ((b.CheatGod || b.CheatOneShot) && CheatImpact(b, credit, t, h, out cheat)) return cheat;
            DefenseSheet d = DefenseSheets.Of(b, credit, t);
            BlowPlan p = Plan(b, t, h, d, true);
            if (LuckDodge(b, t, p.ToHp)) return default(TargetResult);
            Commit(b, credit, t, h, d, p);
            return new TargetResult { Struck = true, ToHp = p.ToHp };
        }




        private static BlowPlan Plan(Battle b, Unit t, Blow h, DefenseSheet d, bool real) { return OwnHurt.Asks(b, t) ? Asked(b, t, h, d, real) : AttackMath.Compute(b.Cfg, h, d); }

        private static BlowPlan Asked(Battle b, Unit t, Blow h, DefenseSheet d, bool real)
        {
            HurtTold told = null;
            BlowPlan p = AttackMath.Compute(b.Cfg, h, d, n => { told = OwnHurt.Ask(b, t, n, h.Cause, false, real); return told != null ? told.Points : n; });
            p.Told = told;
            return p;
        }


        private void Commit(Battle b, Unit credit, Unit t, Blow h, DefenseSheet d, BlowPlan p)
        {
            var host = (IAttackHost)b;
#if !NR_RELEASE
            DevTape.Damage(b, t, p.ToHp, p.Blocked - h.Absorbed + p.Soak, p.PainTo - t.Pain, p.Stun != StunKind.None && p.Stun != StunKind.Shrugged ? p.StunTurns : 0);
#endif
            if (p.GuardBlocked >= 0)
            {
                ApLedger.Adjust(b, t, 0, -b.Cfg.GuardStaminaPerHit, 0, ApWhy.Guard);
                b.Emit(EventType.Guarded, t.Id, b.Cfg.GuardStaminaPerHit, p.GuardBlocked, t.Pos, t.Pos);
            }
            host.LastLethal = Lethal(h);
            bool ours = credit != null;
            if (ours && !t.IsAlly) { host.MarkAttack(t); t.HurtByPlayer = true; }
            SoakTemp(b, t, p.Soak);
            b.Tape?.Hold(b, t, HeldPart.Hurt);
            if (p.ToHp > 0)
            {
                t.Hp -= p.ToHp;
                OwnHurt.Struck(t, credit, GunRef.Of(h.Weapon));
                if (!t.IsAlly) t.LastHitByPlayer = ours;
                if (d.Dummy == DummyKind.You && t.Hp < 1) t.Hp = b.Cfg.SaltsHp;
                if (d.Dummy == DummyKind.GunDummy && t.Hp < 1) t.Hp = t.MaxHp;
                if (!t.IsAlly)
                {
                    if (credit != null)
                    {
                        BattleStats mine = b.StatsOf(credit);
                        mine.DamageDealt += p.ToHp;
                        mine.TopHit = System.Math.Max(mine.TopHit, p.ToHp);
                    }
                    b.Tape?.Hold(b, t, HeldPart.Aim);
                    t.Aimed = false;
                }
                else
                {
                    if (!d.KeepAimHurt) HurtAim(b, t);
                    if (t.Watching) host.LoseStance(t, 0, 0);
                    b.StatsOf(t).DamageTaken += p.ToHp;
                    if (b.IsYou(t)) WearHeadscarf(b, t);
                }
            }
            t.Pain = p.PainTo;
            if (p.Stun != StunKind.None) Shock(b, credit, t, p);
            if (p.LinerShare > 0) t.Pain -= LinerSoakPain(b, t, p.LinerShare);
            if (b.IsYou(t) && t.Pain > b.Stats.PeakPain) b.Stats.PeakPain = t.Pain;
            TearArmor(b, t, h.Strike.Tear);
            b.Tape?.Release(t, HeldPart.Hurt | HeldPart.Aim | HeldPart.Mask);
            b.Emit(EventType.Damaged, t.Id, p.Blocked, p.ToHp, t.Pos, t.Pos);
            OwnHurt.Settle(b, t, p.Told);
            bool gone = p.Told != null && p.Told.Gone;
            if (!gone) host.AfterHpLoss(t);
            NoteDown(b, credit, t, h.Weapon);
            if (_gun != null) _gun.Hit(t, h.Cause.Pellets, p.ToHp);
            if (p.ToHp > 0)
            {
                if (d.BleedOnHurt && !t.Down) StartBleed(b, t);
                if (!h.HoldShout) host.Shout(t, h.Cls, h.Silent, credit);
                if (!gone) HurtNews.Tell(b, t, p.ToHp, h.Cause, h.Weapon);
            }
            if (!gone) StruckNews.Tell(b, t, p.ToHp, h);
        }


        private static bool Lethal(Blow h)
        {
            return !h.NonLethal && (h.Cls == WeaponClass.Blade || h.Cls == WeaponClass.HeavyBlade || h.Cls == WeaponClass.Gun);
        }


        private bool CheatImpact(Battle b, Unit credit, Unit t, Blow h, out TargetResult r)
        {
            r = default(TargetResult);
            if (b.CheatGod && b.IsYou(t))
            {
                b.Emit(EventType.Damaged, t.Id, h.Dmg, 0, t.Pos, t.Pos);
                return true;
            }
            if (!b.CheatOneShot || t.IsAlly || credit == null || t.Down) return false;
            var host = (IAttackHost)b;
            host.LastLethal = Lethal(h);
            host.MarkAttack(t);
            t.HurtByPlayer = true;
            t.LastHitByPlayer = true;
            r.Struck = true;
            r.ToHp = t.Hp;
            t.Hp = 0;
            t.Aimed = false;
            b.Emit(EventType.Damaged, t.Id, 0, r.ToHp, t.Pos, t.Pos);
            host.AfterHpLoss(t);
            NoteDown(b, credit, t, h.Weapon);
            return true;
        }


        private static void NoteDown(Battle b, Unit credit, Unit t, WeaponSpec w)
        {
            if (credit != null && w != null && t.Down && !t.IsAlly && b.DownedWith != null) b.DownedWith(t, w);
        }




        private static bool LuckDodge(Battle b, Unit t, int dmg)
        {
            if (!b.IsYou(t) || b.Dummies || dmg <= 0) return false;
            bool saved = Luck.RollSave(t.Luck, t.LuckSaves, b.Rng, b.Cfg);
#if !NR_RELEASE
            if (Luck.CanSave(t.Luck, t.LuckSaves, b.Cfg)) DevTape.Roll(b, TapeKind.Luck, t.Luck, 100, saved, t);
#endif
            if (!saved) return false;
            t.LuckSaves++;
            b.Stats.LuckSaves++;
            b.Emit(EventType.LuckSaved, t.Id, 0, dmg, t.Pos, t.Pos);
            return true;
        }




        private static void SoakTemp(Battle b, Unit t, int soak)
        {
            if (soak <= 0) return;
            SoakTempOn(t, soak);
            b.Emit(EventType.TempSoak, t.Id, Battle.TempOf(t), soak, t.Pos, t.Pos);
        }


        private static void SoakTempOn(Unit t, int soak)
        {
            int left = soak;
            if (Battle.ArmorTempOf(t) > 0)
            {
                ArmorKit k = t.Kit.Clone();
                left -= k.SoakTemp(left);
                t.Kit = k;
            }
            if (left > 0 && t.Dressing != null)
            {
                Dressing d = t.Dressing.Clone();
                d.Temp -= left;
                t.Dressing = d;
            }
        }


        private static void TearArmor(Battle b, Unit t, int tear)
        {
            if (t.Kit == null || tear <= 0) return;
            int guardsBefore = GuardingPieces(t.Kit);
            int torn = TearOn(t, tear);
            if (torn <= 0) return;
            b.Emit(EventType.ArmorHit, t.Id, t.Kit.Dur, torn, t.Pos, t.Pos);
            NoteWorn(b, t, guardsBefore);
        }


        private static int TearOn(Unit t, int tear)
        {
            if (t.Kit == null || tear <= 0) return 0;
            ArmorKit k = t.Kit.Clone();
            int torn = k.Tear(tear);
            if (torn > 0) t.Kit = k;
            return torn;
        }





        internal static int StrikeGhost(Battle b, Unit credit, Unit g, Blow h)
        {
            if (ReferenceEquals(b.Find(g.Id), g)) throw new InvalidOperationException("StrikeGhost 只改替身，不改对局里的人");
            if (g.Hp <= 0) return 0;
            DefenseSheet d = DefenseSheets.Of(b, credit, g);
            BlowPlan p = Plan(b, g, h, d, false);
            StrikeGhost(g, p.ToHp, p.Soak, h.Strike.Tear, p.GuardBlocked >= 0 ? b.Cfg.GuardStaminaPerHit : 0);
            if (d.Dummy == DummyKind.You && g.Hp < 1) g.Hp = b.Cfg.SaltsHp;
            if (d.Dummy == DummyKind.GunDummy && g.Hp < 1) g.Hp = g.MaxHp;
            g.Pain = p.PainTo;
            if (p.LinerShare > 0) g.Pain -= LinerOn(b, g, p.LinerShare);
            OwnHurt.Put(b, g, p.Told);
            if (p.Told != null && p.Told.Gone) g.Hp = 0;
            return p.ToHp;
        }


        internal static void StrikeGhost(Unit g, int toHp, int soak, int tear, int tired)
        {
            g.Stamina -= tired;
            if (soak > 0) SoakTempOn(g, soak);
            g.Hp -= toHp;
            if (tear > 0) TearOn(g, tear);
        }





        internal static Unit GhostAfter(Battle b, Unit by, Unit t, int d, int tear, bool guarded, int pellets)
        {
            Unit g = t.Clone();
            int toHp = b.LandedLoss(g, d);
            HurtTold told = OwnHurt.Ask(b, t, toHp, new HitSource(by, HitFrom.Gun, false, pellets), false, false);
            OwnHurt.Put(b, g, told);
            StrikeGhost(g, told != null ? told.Gone ? g.Hp : told.Points : toHp, b.LandedSoak(g, d), tear, guarded ? b.Cfg.GuardStaminaPerHit : 0);
            return g;
        }


        private static int LinerSoakPain(Battle b, Unit t, int share)
        {
            if (!b.IsYou(t) || t.Kit == null || t.Kit.LinerDur <= 0) return 0;
            int guardsBefore = GuardingPieces(t.Kit);
            int soaked = LinerOn(b, t, share);
#if !NR_RELEASE
            DevTape.Extra(b, t, -soaked, 0);
#endif
            b.Emit(EventType.LinerSoak, t.Id, t.Kit.Dur, soaked, t.Pos, t.Pos);
            NoteWorn(b, t, guardsBefore);
            return soaked;
        }


        private static int LinerOn(Battle b, Unit t, int share)
        {
            if (!b.IsYou(t) || t.Kit == null || t.Kit.LinerDur <= 0) return 0;
            ArmorKit k = t.Kit.Clone();
            int soaked = k.SoakPain(share);
            t.Kit = k;
            return soaked;
        }

        private static void NoteWorn(Battle b, Unit t, int guardsBefore)
        {
            int after = GuardingPieces(t.Kit);
            if (after < guardsBefore) b.Emit(EventType.ArmorWorn, t.Id, 0, after, t.Pos, t.Pos);
        }

        private static int GuardingPieces(ArmorKit k) { int n = 0; foreach (var p in k.Pieces) if (p.Guards) n++; return n; }





        private static void WearHeadscarf(Battle b, Unit t)
        {
            if (b.MaskDur < 0 || b.Cfg.HeadscarfHitDur <= 0) return;
            int before = b.MaskDur;
            if (before > b.Cfg.HeadscarfHitDur) b.Tape?.Hold(b, t, HeldPart.Mask);
            b.MaskDur = Math.Max(0, b.MaskDur - b.Cfg.HeadscarfHitDur);
            if (before > 0 && b.MaskDur == 0) b.Emit(EventType.MaskBroken, t.Id, 0, 0, t.Pos, t.Pos);
        }


        private static void HurtAim(Battle b, Unit p)
        {
            if (!p.Aimed) return;
            HeldItem h = p.AimedHand >= 0 && p.AimedHand < p.Hands.Length ? p.Hands[p.AimedHand] : null;
            int lose = h != null && h.Weapon != null && h.Weapon.IsGun ? b.Cfg.Class(h.Weapon.Kind).AimLostOnHurt : 0;
            if (lose > 0 && p.AimStacks > lose)
            {
                b.Tape?.Hold(b, p, HeldPart.Aim);
                p.AimStacks -= lose;
            }
            else b.DropAim(p);
        }




        internal static bool Stunnable(Battle b, Unit t) { return b.Guns.Mods.AllyTakes(t, StateNames.Stun); }


        private static bool Stun(Battle b, Unit t, int turns, bool later = false)
        {
            if (!Stunnable(b, t)) return false;
            if (later) b.Tape?.Hold(b, t, HeldPart.Stun);
            t.StunTurns = Math.Max(t.StunTurns, turns);
            return true;
        }


        private static void Shock(Battle b, Unit credit, Unit t, BlowPlan p)
        {
            if (p.Stun == StunKind.Shrugged)
            {
                b.Emit(EventType.StunShrugged, t.Id, 0, 0, t.Pos, t.Pos);
                return;
            }
            if (!Stun(b, t, p.StunTurns)) return;
            t.ShockStunned = true;

            bool foe = !t.IsAlly;
            if (credit != null && foe && !t.Pest && b.SneakOn(credit, t)) t.ZapDazed = true;
            b.Emit(EventType.Stunned, t.Id, 0, 0, t.Pos, t.Pos);
            if (foe) Daze(b, t, p.StunTurns);
        }


        private static void Bleeds(Battle b, AttackRule r, Unit t, int toHp, int pct)
        {
            if (r.Swing.Bleed != BleedRoll.Never) RollBleed(b, t, toHp, pct);
        }

        private static void RollBleed(Battle b, Unit t, int toHp, int pct)
        {
            if (toHp <= 0 || t.Down || pct <= 0) return;
            bool won = b.Rng.Percent(pct);
#if !NR_RELEASE
            DevTape.Roll(b, TapeKind.Bleed, pct, 100, won, t);
#endif
            if (won) StartBleed(b, t);
        }


        private static bool StartBleed(Battle b, Unit t) { BleedState.Start(b, t); return BleedState.Now(t.States); }


        private static void CutUnconscious(Battle b, SwingRule r, Unit t, int dmg, int tear, int bleedPct)
        {
            TearArmor(b, t, tear);
            b.Emit(EventType.Damaged, t.Id, 0, dmg, t.Pos, t.Pos);
            if (dmg <= 0 || r.Bleed == BleedRoll.Never || bleedPct <= 0) return;
            bool won = b.Rng.Percent(bleedPct);
#if !NR_RELEASE
            DevTape.Roll(b, TapeKind.Bleed, bleedPct, 100, won, t);
#endif
            if (!won) return;
            t.Body = BodyState.Bleeding;
            t.BleedOutLeft = b.Cfg.BleedOutTurns;
            b.Emit(EventType.DownBleeding, t.Id, 0, t.BleedOutLeft, t.Pos, t.Pos);
        }




        private void SureLands(Battle b, AttackSpec s, Pull p)
        {
            SureRule r = p.Rule.Sure;
            SureHit h = p.Sure;
            Unit t = p.Target;
            if (h.Strikes) Impact(b, s.Credit, t, SureBlow(b, s, p));
            else AddPain(b, r, s.By, t, h.Pain, h.OtherId);
            if (h.Bleeds) StartBleed(b, t);
            if (r.Stun == StunHow.Flash) FlashStun(b, s.By, t, p.Origin, h.StunTurns);
            else if (r.Stun == StunHow.Slam) SlamStun(b, t, h.StunTurns);
            if (p.Rule.Anger == AngerWhen.AtOnce) b.OnPlayerAttacked(t, s.Seen);
        }

        private static Blow SureBlow(Battle b, AttackSpec s, Pull p)
        {
            SureHit h = p.Sure;
            bool cuts = p.Rule.Sure.Armor == ArmorUse.Cuts;
            ArmorStrike strike = h.With != null ? b.StrikeOf(h.With, AmmoKind.Standard) : cuts ? ArmorDefs.MeleeClassStrike(h.Cls, b.Cfg) : default(ArmorStrike);
            if (h.Wear > 0) strike = ArmorStrike.Of(strike.Pierce, strike.Tear + h.Wear, strike.Ap);
            DamageCalc raw = h.With != null ? h.Raw : DamageCalc.Of(h.Dmg).Pct(s.DmgPct);
            ArmorCutResult cut = cuts ? AttackMath.Cut(b, p.Rule.Guard, p.Target, raw, strike, null, AttackMath.NotPellets) : new ArmorCutResult(h.Dmg, 0, -1);
            return new Blow(cut, h.Cls, false, false, 1, h.Quiet, strike, false, h.With, new HitSource(s.By, h.From, h.Area, 0), 100);
        }


        private static int PainAfter(Battle b, SureRule r, Unit t, int before, int n)
        {
            if (!Hurts(b, t)) return before;
            if (r.Heavy == HeavyPain.Halves && Battle.IsHeavy(t)) n /= 2;
            if (r.Scale == PainScale.Discounts) n = DefenseSheets.PainPct(b, t).Each(n);
            return Math.Min(b.Cfg.PainMax, before + n);
        }


        private static void AddPain(Battle b, SureRule r, Unit by, Unit t, int n, int otherId)
        {
            bool hurts = Hurts(b, t);
            if (r.Event == PainEvent.CrashedIfFelt && (t.Down || !hurts)) return;
            if (r.Mark == PainMark.Attacked) ((IAttackHost)b).MarkAttack(t);
            if (r.Mark != PainMark.Never) t.HurtByPlayer = true;
            int before = t.Pain;
            t.Pain = PainAfter(b, r, t, before, n);
#if !NR_RELEASE
            DevTape.Extra(b, t, t.Pain - before, 0);
#endif
            if (r.Event == PainEvent.Never && r != ModHurt) b.Tape?.Retake(b);
            if (r.Peak == PeakPain.Records && b.IsYou(t) && t.Pain > b.Stats.PeakPain) b.Stats.PeakPain = t.Pain;
            if (r.Event == PainEvent.Poured) b.Emit(EventType.Poured, by.Id, t.Id, t.Pain - before, by.Pos, t.Pos);
            else if (r.Event == PainEvent.Arced) b.Emit(EventType.ArcShocked, t.Id, otherId, t.Pain - before, b.Find(otherId).Pos, t.Pos);
            else if (r.Event == PainEvent.Ached) { if (t.Pain > before) b.Emit(EventType.Ached, t.Id, -1, t.Pain - before, t.Pos, t.Pos); }
            else if (r.Event != PainEvent.Never) b.Emit(EventType.Crashed, t.Id, otherId, t.Pain - before, t.Pos, t.Pos);
        }


        private static void FlashStun(Battle b, Unit by, Unit t, Pos c, int turns)
        {
            if ((!t.IsAlly && b.EliteShrugsStun(t)) || !Stun(b, t, turns, true)) return;
#if !NR_RELEASE
            DevTape.Extra(b, t, 0, turns);
#endif
            if (t.IsAlly)
            {
                var host = (IAttackHost)b;
                for (int kind = 0; kind < 3; kind++) host.LoseStance(t, kind, 3);
                b.DropAim(t);
            }
            else
            {
                t.Intent = new Intent { Kind = IntentKind.Stunned };
                t.Aimed = false;
            }
            b.Tape?.Release(t, HeldPart.Stun);
            b.Emit(EventType.Flashed, t.Id, by.Id, turns, c, t.Pos);
        }


        private static void SlamStun(Battle b, Unit t, int turns)
        {
            if ((!t.IsAlly && b.EliteShrugsStun(t)) || !Stun(b, t, turns)) return;
#if !NR_RELEASE
            DevTape.Extra(b, t, 0, turns);
#endif
            if (t.IsAlly)
            {
                b.Tape?.Retake(b);
                b.DropAim(t);
                return;
            }
            Daze(b, t, turns);
        }


        internal static void Daze(Battle b, Unit t, int turns)
        {
            if (!Stun(b, t, turns)) return;
            t.Aimed = false;
            t.Intent = new Intent { Kind = IntentKind.Stunned };
            b.Tape?.Retake(b);
        }




        private static bool Hurts(Battle b, Unit t) { return t.FeelsPain && !b.PainLocked(t) && !b.IsNumb(t); }




        private static bool SpendZap(Battle b, Unit by, WeaponSpec w, int hand, bool light)
        {
            if (!WillZap(b, by, w, hand, light)) return false;
            b.ZapHeldFor(by, w, hand).Loaded--;
            b.StatsOf(by).ZapsUsed++;
            return true;
        }

        private static bool WillZap(Battle b, Unit by, WeaponSpec w, int hand, bool light)
        {
            if (w.Zap == ZapKind.Baton && (light || w.ModeNow == FireMode.Harm)) return false;
            return Battle.ZapCharged(b.ZapHeldFor(by, w, hand));
        }





        private static bool SpendPowerShock(Battle b, Unit by, WeaponSpec w, int hand)
        {
            if (b.PowerShockBlock(by, w, hand) != null) return false;
            HeldItem h = b.ZapHeldFor(by, w, hand);
            int left = EnergyCells.EnergyLeft(h) - b.PowerShockEnergy(h);
            CellCharge at = h.CellAt;
            h.CellAt = new CellCharge(EnergyCells.Shots(left, at.PerShot), at.Cap, at.Type, left, at.MaxEnergy, at.PerShot);
            h.Loaded = h.CellAtLoaded = EnergyCells.Shots(left, w.CellUse);
            b.StatsOf(by).ZapsUsed++;
            return true;
        }




        private static List<Unit> ArcTargets(Battle b, Unit t)
        {
            var list = new List<Unit>();
            foreach (Unit u in b.Units)
                if (u != t && !u.IsAlly && !u.Down && u.Mood == Mood.Hostile
                    && b.Grid.Adjacent(t.Pos, u.Pos))
                    list.Add(u);
            return list;
        }
    }
}
