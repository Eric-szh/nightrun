using System.Collections.Generic;

namespace NightRun.Rules
{




    public struct BlowForecast
    {

        public int Damage, Absorbed;

        public int GuardBlocked;

        public int Blocked;

        public int Soak, ToHp;

        public int Pain;

        public int StunTurns;
        public bool Shrugged;
    }


    public struct PartForecast
    {
        public BodyPart Part;
        public double Odds;
        public BlowForecast Plain, Crit;
    }


    public sealed class HitForecast
    {

        public string Rule;

        public int Attack, Pull, Shot = -1;

        public bool After;

        public int OnId, ForId;

        public int First = -1, Dodge;

        public double Odds;

        public int CritPermille;

        public BlowForecast Plain, Crit;




        public BodyPart On;
        public List<PartForecast> ByPart;

        public BlowForecast Dodged;

        public int BleedPct;

        public bool Breaks;

        public double[] PelletOdds;
        public BlowForecast[] ByPellets;




        public int GuardId = -1;
        public double GuardGone;




        public double[] Landing;
        public double LandingDamage;

        public int Most
        {
            get
            {
                int k = ByPellets.Length - 1;
                if (Landing != null) while (k > 1 && Landing[k] < 1e-9) k--;
                return k;
            }
        }





        public int InRow, InRowCrit, InRowAll;



        public double Any;

        public bool SameBullet;


        internal static double AnyOf(List<HitForecast> his)
        {
            double miss = 1.0;
            foreach (HitForecast h in his)
            {
                HitForecast whole = his.Find(o => o.Any > 0 && o.Attack == h.Attack && o.Pull == h.Pull);
                if (whole == null) miss *= 1.0 - h.Odds;
                else if (whole == h) miss *= 1.0 - h.Any;
            }
            return 1.0 - miss;
        }

        public bool Depends, Chancy;

        public List<HitGives> Gives;
    }


    public struct HitGives
    {
        public int OnId, StunTurns;
        public bool Bleed, Depends, Chancy;
        public ModStateDef State;
    }


    public struct PartWoundForecast
    {
        public int OnId;
        public BodyPart Part;
        public int Tiers;
    }


    public sealed class ActionForecast
    {
        public readonly ActionQuote Quote;
        public readonly List<HitForecast> Hits = new List<HitForecast>();

        public readonly List<ShotPreview> Guns = new List<ShotPreview>();

        public readonly List<MeleeOdds> Blades = new List<MeleeOdds>();

        public BandPlan Band;

        public readonly List<PartWoundForecast> Wounds = new List<PartWoundForecast>();


        public PopperPlan Popper;


        public CanePull Cane;


        public readonly List<ActEffect> Effects = new List<ActEffect>();
        public bool Chancy;

        public readonly List<int> Noticed = new List<int>();

        public readonly List<int> Looking = new List<int>();

        public readonly List<Unit> Reshown = new List<Unit>();

        public Battle.AlertPreview Alert;


        internal readonly Ghosts Ghosts = new Ghosts();





        public Dictionary<int, double> PelletLost { get { return Ghosts.PelletLost; } }

        public ActionForecast(ActionQuote quote) { Quote = quote; }
    }





    internal static class Forecaster
    {
        internal static ActionForecast Of(Battle b, BattleAction a)
        {
            if (a.Type == ActionType.Registered) return ActRules.Forecast(b, a);
            IActionHost h = b;
            bool stand = ActionTraits.Of(a.Type).Captives == CaptiveUse.Always;
            List<Unit> up = stand ? h.StandCaptives() : null;
            try
            {
                var f = new ActionForecast(ActionDesk.Quote(b, a));
                if (f.Quote.Allowed) Fill(b, f, b.ActorOf(a), b.CaffeineNthAfter(b.ActorOf(a), f.Quote.Ap));
                return f;
            }
            finally { if (stand) h.SeatCaptives(up); }
        }


        private static void BandWounds(Battle b, ActionForecast f, Unit by, int from)
        {
            var seen = new HashSet<int>();
            foreach (BandVictim v in f.Band.Victims)
            {
                Unit u = b.Find(v.UnitId);
                if (u == null || u.Down || !seen.Add(u.Id)) continue;
                BodyPart part = BodyPart.None;
                int all = 0, lost = 0;
                for (int i = from; i < f.Hits.Count; i++)
                {
                    HitForecast h = f.Hits[i];
                    if (h.OnId != u.Id) continue;
                    all += h.InRow;
                    if (h.On == BodyPart.None) continue;
                    part = h.On; lost += h.InRow;
                }
                bool dummy = DefenseSheets.Of(b, by, u).Dummy == DummyKind.GunDummy;
                if (part == BodyPart.None || !dummy && all >= u.Hp) continue;
                f.Wounds.Add(new PartWoundForecast { OnId = u.Id, Part = part, Tiers = BodyParts.Tiers(b.Cfg, lost) });
            }
        }

        private static void Fill(Battle b, ActionForecast f, Unit by, int nth)
        {
            ActionPlan p = f.Quote.Plan;
            BattleAction a = p.Do;
            switch (a.Type)
            {
                case ActionType.Shoot: case ActionType.ShootAt: case ActionType.Volley:
                {
                    AttackSpec s = p.Grenade ? AttackSpecs.Grenade(b, by, a.Hand, p.Cell, nth) : AttackSpecs.Of(b, by, a, nth);
                    Pull g = s.First;
                    f.Guns.Add(g.Target != null ? b.GunCard(s.Hits(b.Cfg), g.Hand, g.Target, -s.Hit) : b.PreviewShotAt(by, g.Hand, g.Aim));
                    if (s.Second != null) AttackResolver.AfterFirst(b, by, g.Hand, g.Target, () => f.Guns.Add(b.GunCard(s.Hits(b.Cfg), s.Second.Hand, s.Second.Target, -s.Hit)));
                    Tell(b, f, s, 1);
                    break;
                }
                case ActionType.Band:
                {
                    f.Band = p.Band;
                    int from = f.Hits.Count;
                    Tell(b, f, AttackSpecs.Band(b, by, a.Hand, p.Band, nth), 1);
                    BandWounds(b, f, by, from);
                    break;
                }
                case ActionType.Melee: case ActionType.LightMelee: case ActionType.KnockMelee: case ActionType.PowerShock:
                {
                    bool light = a.Type == ActionType.LightMelee, knock = a.Type == ActionType.KnockMelee, power = a.Type == ActionType.PowerShock;
                    Tell(b, f, AttackSpecs.Melee(b, by, b.WeaponInHand(by, a.Hand), p.Target, a.Hand, light, power, knock, nth), 1);
                    break;
                }
                case ActionType.TwinStrike:
                    Tell(b, f, AttackSpecs.Twin(b, by, p.Target, p.Hand, nth), 1);
                    Tell(b, f, AttackSpecs.Twin(b, by, p.Target2, p.Hand2, nth), 2);
                    break;
                case ActionType.Charge: case ActionType.Cqb: WalkIn(b, f, p, nth); break;
                case ActionType.Zap: Tell(b, f, AttackSpecs.Zap(b, by, p.Target, a.Hand, nth), 1); break;
                case ActionType.HandShot: Tell(b, f, AttackSpecs.HandShot(b, by, p.Target, nth), 1); break;
                case ActionType.Pry:
                {
                    Pos dest;
                    Unit bumped;
                    if (!b.PryCrashes(by, p.Target, out dest, out bumped)) break;
                    Tell(b, f, AttackSpecs.Shove(b, by, p.Target, b.Cfg.PryCrashPain, bumped != null ? bumped.Id : -1), 1);
                    if (bumped != null) Tell(b, f, AttackSpecs.Shove(b, by, bumped, b.Cfg.PryBumpPain, p.Target.Id), 2);
                    break;
                }
                case ActionType.Pour: Tell(b, f, AttackSpecs.Pour(b, by, p.Target), 1); break;
                case ActionType.TipShelf:
                {
                    int n = 0;
                    foreach (Unit u in b.TipHits(p.Cells)) Tell(b, f, AttackSpecs.Shelf(b, by, u, b.ToppleAt(a.Cell)), ++n);
                    break;
                }
                case ActionType.Popper:
                {
                    int n = 0;
                    f.Popper = Popper.Ask(b, by, a.Cell);
                    foreach (AttackSpec s in Popper.Attacks(b, by, f.Popper)) Tell(b, f, s, ++n);
                    break;
                }
                case ActionType.CandyCane:
                    f.Cane = CandyCane.Ask(b, by, p.Target);
                    Tell(b, f, AttackSpecs.Cane(b, by, p.Target), 1);
                    break;
                case ActionType.Throw:
                {
                    int n = 0;
                    ThrowableDef def = Throwables.Of(a.Item);
                    var x = new ThrowCtx { B = b, Def = def, Thrower = by, Center = a.Cell };
                    foreach (ThrowEffect e in def.Effects) foreach (AttackSpec s in e.Attacks(x)) Tell(b, f, s, ++n);
                    break;
                }
            }
        }


        private static void WalkIn(Battle b, ActionForecast f, ActionPlan p, int nth)
        {
            BattleAction a = p.Do;
            if (a.TargetId < 0) { Ram(b, f, a, nth); return; }
            int dmgPct = b.ChargeDamagePct(b.ActorOf(a).Pos, b.Find(a.TargetId).Pos);
            Unit by, t;
            Battle sim = b.WalkedIn(a, out by, out t);
            if (sim == null || !ActionDesk.Strikes(sim, by, a, t)) return;
            ((IActionHost)sim).StandCaptives();
            if (a.Type == ActionType.Charge) { Tell(sim, f, AttackSpecs.Charge(sim, by, sim.WeaponInHand(by, a.Hand), t, a.Hand, dmgPct, nth), 1); return; }
            Tell(sim, f, AttackSpecs.Cut(sim, by, t, p.Hand2, nth), 1);
            AttackSpec s = AttackSpecs.Second(sim, by, p.Hand, t, nth);
            f.Guns.Add(sim.GunCard(s.Hits(sim.Cfg), p.Hand, t, 0));
            Tell(sim, f, s, 2);
        }


        private static void Ram(Battle b, ActionForecast f, BattleAction a, int nth)
        {
            int dmgPct = b.ChargeDamagePct(b.ActorOf(a).Pos, a.Cell2), n = 0;
            Unit by, none;
            Battle sim = b.WalkedIn(a, out by, out none);
            if (sim == null || !sim.RamLands(by, a)) return;
            List<Pos> fall;
            if (sim.RamTips(a.Cell2) && sim.TipCells(by.Pos, a.Cell2, out fall))
                foreach (Unit u in sim.TipHits(fall)) Tell(sim, f, AttackSpecs.Shelf(sim, by, u, sim.ToppleAt(a.Cell2)), ++n);
            WeaponSpec w = sim.WeaponInHand(by, a.Hand);
            foreach (Unit u in sim.TipHits(sim.RamCone(by.Pos, a.Cell2))) Tell(sim, f, AttackSpecs.RamCrash(sim, by, u, w, dmgPct), ++n);
        }

        private static void Tell(Battle b, ActionForecast f, AttackSpec s, int attack)
        {
            Pull p = s.First;
            if (s.By.IsAlly && p.Rule.Shape == AttackShape.Melee)
                f.Blades.Add(b.PreviewMeleeWith(s.Hits(b.Cfg), p.Target, p.Hand, p.Swing.Weapon, p.Swing.Light, s.DmgPct));
            AttackResolver.Forecast(b, s, attack, f.Hits, f.Ghosts);
        }
    }
}
