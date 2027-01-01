using System;
using System.Collections.Generic;

namespace NightRun.Rules
{

    internal sealed partial class AttackResolver
    {

        private sealed class Shot
        {
            internal readonly Battle B;
            internal readonly AttackSpec Spec;
            internal readonly Pull Pull;

            internal AttackRule Rule;
            internal readonly HeldItem Held;
            internal readonly WeaponSpec W;

            internal readonly Unit T;

            internal Unit Now;

            internal int Planned, Shots;

            internal int JamAt = -1, Dud = -1;

            internal bool Jam;

            internal int Kept, Duds;

            internal int First;

            internal int SureAt = -1;

            private readonly Dictionary<int, int> _crits = new Dictionary<int, int>();
            internal void FixCrits()
            {
                foreach (Unit u in B.Units) _crits[u.Id] = CritOf(this, u);
            }

            internal int Crit(AttackRule r, Unit u)
            {
                int p;
                return r.Crit == CritWhen.PerTarget && _crits.TryGetValue(u.Id, out p) ? p : 0;
            }
            internal bool Sneak;

            internal bool Suppresses;

            internal readonly Dictionary<int, int> SupHits = new Dictionary<int, int>(), SupHalves = new Dictionary<int, int>();

            internal readonly List<Unit> AimedAt = new List<Unit>();

            internal readonly List<Unit> Angered = new List<Unit>();

            internal readonly Dictionary<Unit, int[]> PartLost = new Dictionary<Unit, int[]>();

            internal readonly Dictionary<int, ShotVolley> LineVolleys = new Dictionary<int, ShotVolley>();
            internal readonly Dictionary<int, ShotPreview> LineRows = new Dictionary<int, ShotPreview>();


            internal bool Aimed;



            internal bool Lead;

            internal bool Accepted;

            internal Unit[] Plan;

            internal bool WasFull;
            internal int KillsBefore;

            internal bool CalmBefore, HoldsClear, HoldsShout;

            internal int Index;
            internal Unit Last;
            internal int Can { get { return Rule.Shape == AttackShape.Bullets ? Shots : 0; } }

            internal List<Unit> Foes;
            internal Dictionary<Unit, Unit> Swaps;

            internal ShotVolley Vol;


            internal List<Unit> Hushed;
            internal bool Hushes(Unit u) { return Hushed != null && Hushed.Contains(u); }


            internal bool AimedLanded;
            internal void NoteLanded(Unit u) { if (u == Main) AimedLanded = true; Struck.Add(u); }

            internal Unit Main;

            internal readonly List<Unit> Struck = new List<Unit>();

            internal int Per = 1, HitAdd, DmgPct = 100;


            private int _shown;

            internal void PegRounds() { _shown = Held.Loaded; B.Tape?.Peg(Held, _shown); }

            internal void Out(int n)
            {
                _shown = Math.Max(0, _shown - n * Per);
                B.Tape?.Peg(Held, _shown);
            }

            internal Unit By { get { return Spec.By; } }
            internal Unit Credit { get { return Spec.Credit; } }

            internal readonly Hitter H;

            internal int HitCut { get { return -Spec.Hit - HitAdd; } }
            internal AmmoKind Rounds { get { return Battle.RoundsOf(By, Held); } }
            internal ArmorStrike Strike { get { return B.StrikeOf(W, Rounds); } }
            internal int SneakMul { get { return Sneak ? Battle.RangedSneakMulOf(B.Cfg) : 1; } }

            internal Shot(Battle b, AttackSpec s, Pull p, int shots)
            {
                B = b; Spec = s; Pull = p; Rule = p.Rule; Held = p.Held; W = p.Held.Weapon; T = Main = p.Target; Planned = Shots = shots; H = s.Hits(b.Cfg);
                Aimed = p.Aimed; Sneak = p.Sneak;
            }
        }


        private AttackRule PullTrigger(Battle b, AttackSpec s, Pull p, bool calm, out bool landed)
        {
            landed = false;
            if (p.Blast != null) { b.LoudShots++; Explode(b, s, p.Rule, null, AmmoKind.Standard, p.Aim, p.Blast); return p.Rule; }
            if (!s.By.IsAlly) { FoePull(b, s, p, calm); return p.Rule; }
            if (p.Rule.Announce == PullEvent.DualShot) b.Emit(EventType.DualShot, s.By.Id, p.Target.Id, p.Hand, s.By.Pos, p.Target.Pos);
            WeaponSpec w = p.Held.Weapon;
            FireMode was = w.Mode;
            bool other = b.ModeOf(w).Mode != p.Mode;
            if (other) b.Tape?.PegMode(p.Held, was);
            if (other) w.Mode = p.Mode;
            try
            {
                int again = p.Line == null ? b.AgainPct(s.By, w, p.Target) : 0;
                var f = new Firing(b, s, p);
                Fire(f);
                landed = f.Landed;
                return again > 0 && CanAgain(f) && AgainDice(b).Percent(again) ? FireAgain(f) : f.Rule;
            }
            finally
            {
                if (other)
                {
                    w.Mode = was;
                    b.Tape?.UnpegMode(p.Held);
                }
            }
        }


        private Rng _again;
        private Rng AgainDice(Battle b) { return _again ?? (_again = AgainDiceOf(b.Rng.State)); }
        private static Rng AgainDiceOf(ulong seed) { return new Rng(seed ^ 0xBB67AE8584CAA73BUL); }


        private static bool CanAgain(Firing f)
        {
            Battle b = f.B;
            Unit t = f.Pull.Target;
            Pos origin;
            string why;
            if (f.Accepted == 0 || f.Stuck || b.Guns.IsOff(f.Def) || f.Over || f.By.Down || t.Down || !FireModes.CanFireOnce(f.Pull.Held, f.Def)) return false;
            if (IsShell(f.Pull.Rule) && !b.GrenadeReach(f.By.Pos, t.Pos, Battle.GrenadeKindOf(f.Pull.Held), out why)) return false;
            return !b.BipodBlocks(f.By, t) && b.CanAimAt(f.By, t.Pos, out origin);
        }


        private AttackRule FireAgain(Firing first)
        {
            Battle b = first.B;
            Pull p = first.Pull;
            b.Emit(EventType.FiredAgain, first.By.Id, p.Target.Id, p.Hand, first.By.Pos, p.Target.Pos);
            var f = new Firing(b, first.Spec, AttackSpecs.Again(b, first.By, p, p.Target, p.Target.Pos));
            Fire(f);
            return f.Rule;
        }


        private void FoePull(Battle b, AttackSpec s, Pull p, bool calm)
        {
            Unit by = s.By;
            var x = new Shot(b, s, p, p.Shots);
            WeaponSpec w = x.W;
            AttackRule r = x.Rule;
            if (!Reaches(x)) return;
            if (r.ShotRound == ShotRoundUse.Always) by.ShotRound = b.Round;
            if (r.Shape == AttackShape.Line) LineReports(x);
            if (!FoeJams(x)) return;
            if (IsShell(r))
            {
                FireShell(x, calm);
                if (b.Dummies && r.Refill == RangeRefill.Refills) x.Held.Loaded = w.Magazine;
                return;
            }
            if (r.Ammo == AmmoUse.AllAtOnce)
            {
                x.PegRounds();
                TakeRounds(x);
            }
            Spent(x, true, x.Shots - (x.Dud >= 0 ? 1 : 0));
            x.FixCrits();
            if (r.Ammo == AmmoUse.PerBlast) x.Shots = FireBlasts(x);
            else Fly(x);
            x.Held.Loaded += x.Kept;
            b.Tape?.Unpeg(x.Held);
            Spent(x, false, x.Shots - x.Kept - x.Duds);
            SettleSuppress(x);
            b.MakeNoise(w.Noise, by.Pos, NoiseKind.Gunshot, calm);
            if (w.Suppressed <= 0) b.Flash(by.Pos);
            Unit t = x.Now ?? x.T;
            if (x.JamAt > 0) EnemyJam(b, by, x.Held, t.Id, t.Pos);
            if (b.Dummies && r.Refill == RangeRefill.Refills) x.Held.Loaded = w.Magazine;
        }


        private static void TakeRounds(Shot x)
        {
            HeldItem g = x.Held;
            ChamberUse use = x.Rule.Chamber;
            if (use != ChamberUse.Skips && g.Loaded >= g.Capacity) g.FullMag = true;
            x.SureAt = LastRoundAt(x);
            g.Loaded = Math.Max(0, g.Loaded - x.Shots * x.Per);
            if (x.SureAt >= 0 && g.Loaded > 0) g.FullMag = false;
        }


        private static void Cycle(Shot x) { if (x.Rule.Chamber == ChamberUse.Cycles) BoltAction.AfterShot(x.W); }


        private static int LastRoundAt(Shot x) { return LastRoundAt(x.B, x.Rule, x.By, x.Held, x.Held.Loaded, x.Held.FullMag, x.Shots, x.Per); }


        internal static int LastRoundAt(Battle b, AttackRule r, Unit by, HeldItem g, int shots) { return LastRoundAt(b, r, by, g, g.Loaded, g.FullMag, shots); }




        internal static int LastRoundAt(Battle b, AttackRule r, Unit by, HeldItem g, int loaded, bool fullMag, int shots, int per = 1)
        {
            int rest = loaded - shots * per;
            bool empties = (fullMag || loaded >= g.Capacity) && rest >= 0 && rest < per;
            return r.LastRound == LastRoundUse.Honors && r.Chamber != ChamberUse.Skips && (g.Weapon.Special & GunSpecial.LastRound) != 0 && empties && (by.IsAlly || !b.Dummies) ? shots - 1 : -1;
        }


        private static void TakeUnder(Shot x)
        {
            if (x.By.IsAlly) x.W.UnderLoaded = Math.Max(0, x.W.UnderLoaded - 1);
            else x.By.UnderLoaded--;
        }


        private static bool Reaches(Shot x)
        {
            string why;
            return !IsShell(x.Rule) || x.B.GrenadeReach(x.By.Pos, x.Pull.Aim, ShellKind(x), out why);
        }

        private static bool IsShell(AttackRule r) { return r.Shape == AttackShape.Shell || r.Shape == AttackShape.UnderShell; }


        private static AmmoKind ShellKind(Shot x)
        {
            if (x.Rule.Shape == AttackShape.Shell) return x.Held.Rounds;
            return x.By.IsAlly ? x.W.UnderKind : Battle.EnemyUnderKind;
        }





        private void FireShell(Shot x, bool calm)
        {
            Battle b = x.B;
            Unit by = x.By;
            Pull p = x.Pull;
            bool under = x.Rule.Shape == AttackShape.UnderShell, yours = by.IsAlly;
            AmmoKind kind = ShellKind(x);
            if (!under) TakeRounds(x);
            else TakeUnder(x);
            Spent(x, true, x.Shots);
            Pos c = RollLanding(b, by, x.W, yours && x.Aimed ? Battle.AimLayersOf(by) : 0, p.Origin, p.Aim);
            if (yours)
            {
                calm = b.AnyoneCalmNear(c);
                b.StatsOf(by).BulletsFired++;
                b.LoudShots++;
            }
            List<GrenadeHit> hits = b.GrenadeTargets(kind, c, b.GrenadePctOf(by, x.W));
            hits.RemoveAll(h => h.Shielded);
            foreach (GrenadeHit h in hits) if (!h.U.Down) x.Struck.Add(h.U);
            EmitBlast(b, by.Id, under ? 2 : 1, hits.Count, p.Origin, c, kind);
            if (_gun != null) { _gun.Went++; _gun.Blast(b.GrenadeCells(kind, c)); }
            Explode(b, x.Spec, x.Rule, x.W, kind, c, hits);
            b.ShuttersCaughtByShell(by, kind, c, b.GrenadePctOf(by, x.W));
            SpendAim(x);
            b.MakeNoise(b.Cfg.GrenadeNoise, c, NoiseKind.Bang, calm);
            if (under || x.W.Suppressed <= 0) b.Flash(by.Pos);
        }

        private void Fly(Shot x)
        {
            switch (x.Rule.Shape)
            {
                case AttackShape.Runaway: FlyRunaway(x); break;
                case AttackShape.Line: FlyLine(x); break;
                case AttackShape.Spray: FlySpray(x); break;
                case AttackShape.Slug: FlySlug(x); break;
                default: FlyBullets(x); break;
            }
        }

        private static bool HoldsClear(AttackRule r, int n) { return r.HoldClear == HoldClear.Holds || (r.HoldClear == HoldClear.IfMany && n > 1); }
        private static bool HoldsShout(AttackRule r, int n) { return r.Hold == HoldShout.Always || (r.Hold == HoldShout.IfMany && n > 1); }


        private static void NoteAware(Shot x)
        {
            Unit t = x.T;
            if (t != null && !t.IsAlly && t.Mood != Mood.Unaware) x.B.HitAware = true;
            if (x.Pull.Line == null) return;
            foreach (BandVictim v in x.Pull.Line.Victims)
            {
                Unit u = x.B.Find(v.UnitId);
                if (!u.IsAlly && u.Mood != Mood.Unaware) x.B.HitAware = true;
            }
        }





        private bool Jams(Shot x)
        {
            Battle b = x.B;
            HeldItem held = x.Held;
            WeaponSpec w = x.W;
            if (x.Rule.Jam == JamRoll.PerBarrel)
            {
                int dry = BarrelDuds(b, x.By, held, x.Planned);
                if (!Battle.AllBarrelsNow(held)) held.BarrelRound = b.Round;
                int full = held.Loaded;
                held.Loaded -= dry;
                x.Planned -= dry;
                x.Shots = x.Planned;
                for (int i = 0; i < dry; i++)
                {
                    b.Tape?.Peg(held, full - i - 1);
                    YouMisfire(b, x.By, x.T, x.Pull.Aim);
                }
                b.Tape?.Unpeg(held);
                return x.Planned > 0;
            }
            if (x.Rule.Jam == JamRoll.Never || !GunJam(b, x.By, held, b.JamChance(w))) return true;
            if (x.Rule.JamThen == JamThen.ByGunOrRunaway && w.Runaway && x.T != null && held.Loaded > 0)
            {

                x.Rule = AttackRules.RunawayOf(x.Rule);
                x.Shots = held.Loaded / x.Per;
                x.Sneak = false;
                return true;
            }
            if (SticksMidway(x)) return true;
            YouJam(b, x.By, held, x.T, x.Pull.Aim, x.Per);
            return false;
        }


        private static bool SticksMidway(Shot x)
        {
            int at = x.Rule.JamShot == JamShot.Rolled ? JamShotAt(x.B, x.W, x.Planned) : 0;
            if (x.W.RevolverFeed && x.Rule.JamThen != JamThen.Stops && x.Planned > 1) { x.Dud = at; return true; }
            if (at == 0) return false;
            x.JamAt = x.Shots = at;
            return true;
        }


        private bool FoeJams(Shot x)
        {
            Battle b = x.B;
            if (b.Dummies || x.Rule.Jam == JamRoll.Never) return true;
            if (x.Rule.JamThen == JamThen.ByGun)
            {
                if (!GunJam(b, x.By, x.Held, b.JamChance(x.W)) || SticksMidway(x)) return true;
                EnemyJam(b, x.By, x.Held, x.T.Id, x.T.Pos);
                return false;
            }
            bool each = x.Rule.Jam == JamRoll.PerBarrel;
            int dry = each ? BarrelDuds(b, x.By, x.Held, x.Planned) : GunJam(b, x.By, x.Held, b.JamChance(x.W)) ? 1 : 0;
            for (int i = 0; i < dry; i++) EnemyJam(b, x.By, x.Held, x.T.Id, IsShell(x.Rule) ? x.Pull.Aim : x.T.Pos);
            if (dry == 0) return true;
            if (x.Rule.JamThen == JamThen.Stops) return false;
            x.Shots = x.Planned - dry;
            if (!each) x.Shots = Math.Min(x.Shots, x.Held.Loaded);
            return x.Shots > 0;
        }


        private static void Spent(Shot x, bool before, int fired)
        {
            Battle b = x.B;
            AttackRule r = x.Rule;
            bool yours = x.By.IsAlly;
            KeepWater(x, before, fired);
            if (r.Kick == (before ? KickUse.SettlesEarly : KickUse.Settles)) AddKick(b, x.By, x.Held, fired);
            if (r.Wear == (before ? WearWhen.BeforeLanding : WearWhen.After) && (yours || !b.Dummies)) x.W.Care = Math.Max(0, x.W.Care - Worn(x, fired));
            if (r.Case == (before ? CaseWhen.Before : CaseWhen.After)) b.EjectCasings(x.By, x.W, fired * x.Per);
        }


        private static int Worn(Shot x, int fired)
        {
            var pcts = new PctList();
            StatLines.Pcts(Stat.Wear, new StatAsk(x.B, Ways.None, x.By, null) { W = x.W }, ref pcts);
            return pcts.Each(fired * Weapons.CareLossPerShot(x.W, x.B.Cfg));
        }


        private static void KeepWater(Shot x, bool before, int fired)
        {
            AttackRule r = x.Rule;
            if (!(before ? r.Recoil == RecoilWhen.BeforeAlways : r.Recoil == RecoilWhen.AfterAlways || r.Recoil == RecoilWhen.AfterIfFits && Recoil.Applies(x.W))) return;
            int pull = r.RecoilPull == RecoilPull.Planned ? x.Planned : x.Shots;
            x.B.KeepRecoil(x.Held, x.B.KickWater(x.By, x.W, pull), fired, pull);
        }


        private static void SpendAim(Shot x)
        {
            Unit by = x.By;
            switch (x.Rule.Aim)
            {
                case AimUse.Untouched: return;
                case AimUse.Clears:
                    if (x.Aimed) { by.Aimed = false; by.AimStacks = 0; by.AimOnId = 0; }
                    else x.B.DropAim(by);
                    return;
                case AimUse.ClearsKeepsLock:
                    if (x.Aimed) { by.Aimed = false; by.AimStacks = 0; }
                    else x.B.DropAim(by);
                    return;

                default: GunParts.AfterAim(x.B, by, x.W, x.T, x.Aimed, x.Rule.Aim == AimUse.MayKeepOneSpareOther); return;
            }
        }




        private bool GunJam(Battle b, Unit shooter, HeldItem g, int permille)
        {
            var host = (IAttackHost)b;
            int raw = b.Rng.Next(1000);
            int cap = b.Cfg.StreakDebtCap * 10;
            int roll, d;
            if (shooter == null || b.IsYou(shooter))
            {
                string key = g != null && g.Weapon != null ? g.Weapon.Id ?? "" : "";
                Streaks you = host.You;
                you.Jam.TryGetValue(key, out d);
                roll = Streaks.Roll(raw, permille, 1000, b.Cfg.StreakPct, cap, ref d);
                you.Jam[key] = d;
            }
            else if (shooter.IsAlly) roll = raw;
            else
            {
                int key = shooter.Id * 2 + (g != null && g == shooter.Gun2 ? 1 : 0);
                host.FoeJam.TryGetValue(key, out d);
                roll = Streaks.Roll(raw, permille, 1000, b.Cfg.StreakPct, cap, ref d);
                host.FoeJam[key] = d;
            }
#if !NR_RELEASE
            DevTape.Roll(b, TapeKind.Jam, permille, 1000, roll < permille);
#endif
            return roll < permille;
        }


        private int BarrelDuds(Battle b, Unit shooter, HeldItem g, int barrels)
        {
            int n = 0;
            for (int i = 0; i < barrels; i++) if (GunJam(b, shooter, g, b.JamChance(g.Weapon))) n++;
            return n;
        }


        private static int JamShotAt(Battle b, WeaponSpec w, int shots) { return w.Shotgun || w.Grenade || shots <= 1 ? 0 : b.Rng.Next(shots); }


        private static void YouMisfire(Battle b, Unit by, Unit t, Pos aim)
        {
            b.StatsOf(by).Jams++;
            b.Emit(EventType.Misfire, by.Id, t != null ? t.Id : 0, 0, by.Pos, aim);
        }

        private static void YouJam(Battle b, Unit by, HeldItem held, Unit t, Pos aim, int per = 1)
        {

            if (held.Weapon.RevolverFeed) { held.Loaded = Math.Max(0, held.Loaded - per); YouMisfire(b, by, t, aim); return; }
            int ejected = StickGun(b, held);
            b.StatsOf(by).Jams++;
            b.Emit(EventType.Jammed, by.Id, t != null ? t.Id : 0, ejected, by.Pos, aim);
        }


        private static void EnemyJam(Battle b, Unit u, HeldItem g, int targetId, Pos to)
        {
            if (g.Weapon.RevolverFeed)
            {
                g.Loaded = Math.Max(0, g.Loaded - 1);
                b.Emit(EventType.EnemyMisfire, u.Id, targetId, 0, u.Pos, to);
                return;
            }
            int ejected = StickGun(b, g);
            b.Emit(EventType.EnemyJammed, u.Id, targetId, ejected, u.Pos, to);
        }


        private static int StickGun(Battle b, HeldItem g)
        {
            g.Jammed = true;
            int n = Math.Min(g.Loaded, Weapons.JamEject(g.Weapon, b.Cfg));
            g.Loaded -= n;
            return n;
        }




        private static void AddKick(Battle b, Unit u, HeldItem g, int shots)
        {
            if (shots <= 0 || !KickCells.Has(g.Weapon)) return;
            KickCells.Set(g, u.KickClock, b.KickNow(u, g) + shots * KickCells.PerShot(b.Cfg, g.Weapon));
        }






        private static bool SettleKick(Battle b, Unit u, Pos aim, bool ownTurn, HeldItem g1, HeldItem g2)
        {
            bool over = false;
            foreach (HeldItem g in new[] { g1, g2 })
                if (b.Overloaded(u, g)) { KickCells.Set(g, u.KickClock, 0); over = true; }
            if (!over || u.Down || b.IsOver) return over;
            Pos to;
            bool moved = b.KickDest(u, aim, out to);
            bool debt = u.IsAlly && (!ownTurn || u.AP <= 0);
            if (debt) u.KickDebt = true;
            else if (u.IsAlly) ApLedger.Adjust(b, u, -u.AP, 0, 0, ApWhy.Kick);
            if (moved) b.Displace(u, to, EventType.KickedBack, u.Id, 0, debt ? 2 : 0);
            else b.Emit(EventType.KickedBack, u.Id, 0, debt ? 3 : 1, u.Pos, to);
            return true;
        }




        private static void NoteSuppressHit(Shot x, Unit u)
        {
            if (!x.Suppresses || u == null || u.IsAlly) return;
            int n; x.SupHits.TryGetValue(u.Id, out n); x.SupHits[u.Id] = n + 1;
        }





        private static void NoteGraze(Shot x, Pos origin, double ex, double ey, Func<Unit, bool> struck)
        {
            if (!x.Suppresses) return;
            foreach (Unit u in x.B.Units)
            {
                if (u.IsAlly || u.Down || struck(u)) continue;
                int halves = Battle.GrazeHalves(x.B.Cfg, AttackMath.SegmentDistance(origin.X, origin.Y, ex, ey, u.Pos.X, u.Pos.Y) - x.B.SizeOf(u).Wider(x.B.Cfg));
                if (halves == 0) continue;
                int n; x.SupHalves.TryGetValue(u.Id, out n); x.SupHalves[u.Id] = n + halves;
            }
        }


        private static void SettleSuppress(Shot x)
        {
            Battle b = x.B;
            bool foes = x.Rule.Suppress == SuppressBy.LayersOrAp;
            if (foes || x.Rule.Suppress == SuppressBy.LayerPerRound)
            {
                int pinned = 0;
                foreach (BandVictim v in x.Pull.Line.Victims)
                {
                    Unit u = b.Find(v.UnitId);
                    int layers;
                    if (u.Down || !x.SupHits.TryGetValue(u.Id, out layers)) continue;
                    if (u.IsAlly && foes && SuppressedState.PinAp(b, u)) b.Emit(EventType.HardCardFx, x.By.Id, u.Id, x.Pull.Tag, x.By.Pos, u.Pos);
                    if (u.IsAlly || b.Cfg.SuppressCellsPerLayer <= 0 || (!foes && x.W.SuppressSet == 2)) continue;
                    Pin(x, u, layers, layers * Math.Max(0, b.Cfg.Class(x.W.Kind).BandCellsPerLayer - b.Cfg.SuppressCellsPerLayer));
                    pinned++;
                }
                b.Emit(EventType.BandDone, x.By.Id, 0, pinned, x.By.Pos, x.Pull.Aim);
                return;
            }
            if (!x.Suppresses) return;
            foreach (Unit u in b.Units)
            {
                if (u.IsAlly || u.Down) continue;
                int h, hv;
                x.SupHits.TryGetValue(u.Id, out h);
                x.SupHalves.TryGetValue(u.Id, out hv);
                int layers = Battle.SuppressLayersFor(h, hv);
                if (layers > 0) Pin(x, u, layers, 0);
            }
        }

        private static void Pin(Shot x, Unit u, int layers, int extra)
        {
            SuppressedState.Pin(u, layers, extra);
            x.B.Emit(EventType.Suppressed, x.By.Id, u.Id, layers, x.By.Pos, u.Pos);
            if (x.By.IsAlly) x.B.Replan(u);
        }






        internal void Resolve(Battle b, AttackSpec s, Door door, Pos at) { Telling(b, () => Batter(b, s, door, at)); }

        private void Batter(Battle b, AttackSpec s, Door door, Pos at)
        {
            Pull whole = s.First;
            var f = new Firing(b, s, whole) { Def = b.ModeOf(whole.Held.Weapon) };
            f.By.Facing = DirUtil.Toward(f.By.Pos, at, f.By.Facing);
            Note(f);
            b.Stats.ShootActions++;
            int fired = 0;
            try
            {
                Shot x = OpenPull(f, whole, whole.Shots, f.Def.RoundsOn(whole.Held.Weapon), true, null);
                if (x != null)
                {
                    Accept(f, x, true);
                    x.Index = x.Can;
                    if (x.Dud >= 0) { x.Duds++; YouMisfire(b, f.By, null, at); }
                    fired = x.Shots - x.Duds;
                    b.Stats.BulletsFired += fired;
                    if (_gun != null) _gun.Through(b, whole.Origin, at);
                }
            }
            finally
            {
                Close(f);
            }
            if (fired > 0 && f.Rule.Kick != KickUse.Never) SettleKick(b, f.By, at, f.Rule.Turn == TurnUse.Own, whole.Held, null);
            b.Smash(f.By, door, at, whole.Hand, whole.Held, fired);
        }
    }
}
