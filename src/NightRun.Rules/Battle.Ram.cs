using System;
using System.Collections.Generic;

namespace NightRun.Rules
{

    public struct RamPush { public int Id; public Pos From, To; public bool Stuck; public int Pain; }


    public sealed class RamPreview
    {
        public List<Pos> Cone;
        public bool Tips;
        public List<RamPush> Pushes;
    }

    public sealed partial class Battle
    {



        internal int RamBonus(WeaponSpec w, Unit who)
        {
            return w != null && w.Has(MeleeFx.Ram) ? StepsThisRound(who) * Cfg.RamDamagePerCell : 0;
        }




        public bool Rammable(Pos stand, Pos at)
        {
            if (Math.Abs(at.X - stand.X) + Math.Abs(at.Y - stand.Y) != 1 || !Grid.InBounds(at)) return false;
            List<Pos> fall;
            return this.ToppleAt(at) != null ? this.TipCells(stand, at, out fall) : Blastable(at);
        }




        public List<BattleAction> RamTries(int hand, Pos at)
        {
            var list = new List<BattleAction>();
            WeaponSpec w = WeaponInHand(hand);
            Unit doer = MyDoer(ActionType.Charge);
            if (w == null || !w.Has(MeleeFx.Ram) || !Grid.InBounds(at) || Grid.RangeCells(doer.Pos, at) < Cfg.ChargeRunupCells) return list;
            foreach (Pos c in new[] { new Pos(at.X - 1, at.Y), new Pos(at.X + 1, at.Y), new Pos(at.X, at.Y - 1), new Pos(at.X, at.Y + 1) })
            {
                if (!Grid.InBounds(c) || !Rammable(c, at)) continue;
                BattleAction a = BattleAction.Ram(hand, c, at);
                a.ActorId = doer.Id;
                list.Add(a);
            }
            return list;
        }


        public List<BattleAction> RamActions(int hand, Pos at)
        {
            string why;
            return RamTries(hand, at).FindAll(a => CanApply(a, out why));
        }


        public bool RamTips(Pos at) { return this.ToppleAt(at) != null; }


        public List<Pos> RamCone(Pos stand, Pos at)
        {
            var d = new Pos(at.X - stand.X, at.Y - stand.Y);
            var side = new Pos(d.Y, d.X);
            Pos near = at + d, far = near + d;
            var cells = new List<Pos>();
            foreach (Pos c in new[] { near, far, far + side, new Pos(far.X - side.X, far.Y - side.Y) })
            {
                if (!Grid.InBounds(c) || Grid.Get(c) == Terrain.FullCover || Grid.Get(c) == Terrain.Void) continue;
                if (Grid.LineOfSight(at, c, ClosedDoorAt)) cells.Add(c);
            }
            return cells;
        }




        public RamPreview PreviewRam(BattleAction a)
        {
            string why;
            if (!CanApply(a, out why)) return null;
            var r = new RamPreview { Cone = RamCone(a.Cell, a.Cell2), Tips = RamTips(a.Cell2), Pushes = new List<RamPush>() };
            int dmgPct = ChargeDamagePct(MyDoer(ActionType.Charge).Pos, a.Cell2);
            Unit by, none;
            Battle sim = WalkedIn(a, out by, out none);
            if (sim == null || !sim.RamLands(by, a)) return r;
            Battle real = sim.Clone(1UL);
            real.RamCrash(real.ActorOf(a), a.Cell2, real.WeaponInHand(a.Hand), dmgPct, r.Pushes);
            return r;
        }


        internal bool RamLands(Unit by, BattleAction a)
        {
            return !by.Down && !IsOver && by.Pos == a.Cell && Rammable(by.Pos, a.Cell2);
        }


        private void RamBreak(Unit by, Pos at)
        {
            List<Pos> fall;
            if (RamTips(at)) { this.TipCells(by.Pos, at, out fall); this.TipDown(by, at, fall); return; }
            if (by.IsAlly) Packs.Stir(this);
            BlastCover(by, at);
            MakeNoise(Cfg.RamNoise, by.Pos, NoiseKind.Thud, AnyoneCalmNear(by.Pos));
        }


        private List<Unit> RamVictims(Pos from, List<Pos> cells)
        {
            List<Unit> hit = this.TipHits(cells);
            hit.Sort((a, b) =>
            {
                int far = Grid.Distance(from, b.Pos).CompareTo(Grid.Distance(from, a.Pos));
                return far != 0 ? far : a.Id.CompareTo(b.Id);
            });
            return hit;
        }





        internal void RamCrash(Unit by, Pos at, WeaponSpec w, int dmgPct, List<RamPush> pushes = null)
        {
            var d = new Pos(at.X - by.Pos.X, at.Y - by.Pos.Y);
            List<Pos> cone = RamCone(by.Pos, at);
            by.Facing = DirUtil.Toward(by.Pos, at, by.Facing);
            StatsOf(by).MeleeSwings++;
            RamBreak(by, at);
            List<Unit> hit = RamVictims(by.Pos, cone);
            if (by.IsAlly) foreach (Unit v in hit) if (!v.IsAlly && v.Mood != Mood.Unaware) HitAware = true;
            if (hit.Count > 0) StatsOf(by).MeleeHits++;
            foreach (Unit v in hit) ResolveAttack(AttackSpecs.RamCrash(this, by, v, w, dmgPct));
            if (by.IsAlly) foreach (Unit v in hit) if (!v.IsAlly) Provoke(v, by);
            foreach (Unit v in hit)
            {
                if (v.Down || IsOver) continue;
                Pos from = v.Pos;
                int pain = v.Pain;
                KnockBack(by, v, d);
                if (pushes != null) pushes.Add(new RamPush { Id = v.Id, From = from, To = v.Pos, Stuck = v.Pos == from, Pain = v.Pain - pain });
            }
        }
    }
}
