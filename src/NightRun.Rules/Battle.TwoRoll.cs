using System;
using System.Collections.Generic;

namespace NightRun.Rules
{




    public struct HitOdds
    {
        public int A, G, P;





        public static HitOdds Of(int open, double dodge, int lo, int hi)
        {
            var o = new HitOdds();
            int g = (int)Math.Round(dodge);
            o.A = Math.Max(lo, Math.Min(hi, open - Math.Min(0, g)));
            if (g > 0 && o.A > 0) o.G = Math.Max(0, Math.Min(g, 100 * (o.A - lo) / o.A));
            o.P = Both(o.A, o.G);
            return o;
        }


        public static int Both(int a, int g) { return (a * (100 - g) + 50) / 100; }
    }

    public sealed partial class Battle
    {
        internal HitOdds YourOdds(int open, double dodge) { return HitOdds.Of(open, dodge, Cfg.HitMin, Cfg.YourHitMax); }


        public int LuckHit { get { return LuckHitOf(Player); } }


        internal int LuckHitOf(Unit whose) { return Luck.HitMod(whose.Luck + (whose.Needs != null && whose.Needs.LuckRooms > 0 ? Cfg.LuxuryLuck : 0), Cfg); }


        private Hitter NowHitting { get { return NextHit(Player, Cfg.CostAttack); } }


        internal MeleeOdds PreviewMeleeWith(Unit target, int hand, WeaponSpec weapon, bool light, int dmgPct = 100)
        {
            Hitter h = NextHit(Player, light ? CostOf(Player, ActionType.LightMelee, hand).Ap : hand >= 0 ? MeleeCost(WeaponInHand(hand)) : Cfg.CostAttack);
            return PreviewMeleeWith(h, target, hand, weapon, light, dmgPct);
        }

        private HitOdds FoeOdds(int open, double dodge) { return HitOdds.Of(open, dodge, Cfg.HitMin, Cfg.HitMax); }


        private HitOdds OddsFor(Unit shooter, HitCalc h) { return h.Geo.Shut ? new HitOdds() : OddsFor(shooter, h.Open, h.Dodge); }
        private HitOdds OddsFor(Unit shooter, int open, double dodge) { return shooter.IsAlly ? YourOdds(open, dodge) : FoeOdds(open, dodge); }





        private static int ArmorOwed(Unit t, ref int dodge, List<StatRow> rows)
        {
            int owed = Math.Min(-ArmorDodge(t), -dodge);
            if (owed <= 0) return 0;
            dodge += owed;
            rows.Add(new StatRow { Id = "armor.them", Row = StatLines.TheirArmorRow, Source = StatLines.OwnSource, Value = owed });
            return owed;
        }


        private HitOdds ShotOddsAt(Unit shooter, Pos stand, WeaponSpec w, Unit target, Pos at, int layers, int all)
        {
            HitCalc h = HitCalcFor(shooter, stand, ShotOrigin(shooter, stand, at), w, target, at, layers, all);
            return OddsFor(shooter, h);
        }







        private StatAsk AskYourShot(Hitter h, WeaponSpec w, Unit target, int shot, int extra, int pull = 0)
        {
            return new StatAsk(this, Ways.Gun, h.By, target) { W = w, Stand = h.By.Pos, At = target.Pos, Shot = shot, Pull = pull, Caffeine = h.Caffeine, Extra = -extra };
        }


        private StatAsk AskFoeShot(Unit u, Unit t, WeaponSpec w, Pos stand, Pos at, int shot, int pull = 0)
        {
            return new StatAsk(this, Ways.Gun, u, t) { W = w, Stand = stand, At = at, Shot = shot, Pull = pull };
        }


        private StatAsk AskYourSwing(Hitter h, Unit target, int hand, WeaponSpec weapon, int extra = 0)
        {
            WeaponSpec w = weapon ?? WeaponInHand(h.By, hand);
            if (w == null || w.IsGun) w = _unarmed;
            return new StatAsk(this, Ways.Melee, h.By, target) { W = w, Hand = hand, Caffeine = h.Caffeine, Extra = extra };
        }


        private static int SwingHit(int hitBase, in StatAsk q, List<StatRow> rows = null) { return hitBase + StatLines.Add(Stat.Hit, q, rows) + StatLines.Late(Stat.Hit, q, rows); }


        internal int YourSwingHit(Hitter h, Unit target, int hand, WeaponSpec weapon, int extra) { return SwingHit(Cfg.MeleeHit, AskYourSwing(h, target, hand, weapon, extra)); }


        internal int MeleeAimHit(Unit by, int hand)
        {
            WeaponSpec w = hand >= 0 ? WeaponInHand(by, hand) : null;
            return MeleeAimed(by, w, hand) ? AimHitFor(by, w) : 0;
        }


        internal void MarkDodged(int dodgeRoll)
        {
            if (dodgeRoll >= 0) AmendLast((ref BattleEvent e) => e.Outcome = (int)ShotOutcome.Dodge);
        }


        internal void MarkSwing(bool light, int hand) { AmendLast((ref BattleEvent e) => { e.Light = light; e.Hand = hand; }); }

        private delegate void Amend(ref BattleEvent e);


        private void AmendLast(Amend change)
        {
            if (!RecordEvents || Events.Count == 0) return;
            BattleEvent e = Events[Events.Count - 1];
            change(ref e);
            Events[Events.Count - 1] = e;
        }

    }
}
