using System;
using System.Collections.Generic;

namespace NightRun.Rules
{

    public struct WalkInPreview
    {
        public bool Ok;
        public MeleeOdds Odds;
        public ShotPreview Gun;
        public KickPreview Kick;
        public bool Runup;
        public List<int> Spotted;
        public Battle.AlertPreview Alert;
    }

    public sealed partial class Battle
    {





        public WalkInPreview PreviewWalkIn(BattleAction a)
        {
            var r = new WalkInPreview { Spotted = new List<int>() };
            string why;
            if (!CanApply(a, out why)) return r;
            bool charge = a.Type == ActionType.Charge, ram = charge && a.TargetId < 0;
            Pos aim = ram ? a.Cell2 : Find(a.TargetId).Pos;
            int dmgPct = charge ? ChargeDamagePct(Player.Pos, aim) : 100;
            r.Runup = dmgPct != 100;
            Unit by, st;
            Battle sim = WalkedIn(a, out by, out st);
            if (sim == null) return r;
            bool walks = ActionTraits.WalksIn(a, Player);
            if (walks) r.Alert = sim.RehearsedAlert(sim.Player);
            if (ram ? !sim.RamLands(by, a) : !ActionDesk.Strikes(sim, by, a, st)) return r;
            if (ram) { }
            else if (!charge)
            {
                int gun, blade;
                CqbHands(out gun, out blade);
                r.Odds = sim.PreviewDualMelee(st, blade); r.Gun = sim.PreviewCqbShot(gun, st); r.Kick = sim.PreviewKick(gun, st.Pos, sim.CostOf(ActionType.Cqb).Ap);
            }
            else r.Odds = sim.PreviewMeleeWith(sim.NextHit(sim.Player, Cfg.CostCharge), st, a.Hand, null, false, dmgPct);
            if (walks) sim.Notice();
            for (int i = 0; i < Units.Count && i < sim.Units.Count; i++)
                if (!Units[i].IsAlly && Units[i].Mood == Mood.Unaware && sim.Units[i].Mood != Mood.Unaware) r.Spotted.Add(Units[i].Id);
            r.Ok = true;
            return r;
        }





        internal Battle WalkedIn(BattleAction a, out Unit by, out Unit t)
        {
            Battle sim = Clone(1UL, true);
            by = sim.ActorOf(a); t = sim.Find(a.TargetId);
            return ActionDesk.WalkIn(sim, sim, by, a) ? sim : null;
        }


        public int WalkInCells(Unit u, ActionType t) { return t == ActionType.Cqb ? StepCells(u, Cfg.CqbStepCells) : ChargeCellsOf(u); }


        public int StepCells(Unit u, int cells) { return CellsOf(u, Ways.MyStep, cells); }


        public int MyCqbAwayCells { get { return StepCells(Player, Cfg.CqbAwayCells); } }


        internal int ChargeDamagePct(Pos from, Pos target)
        {
            return Grid.RangeCells(from, target) >= Cfg.ChargeRunupCells ? 100 + Cfg.ChargeRunupPct : 100;
        }


        public string ChargeBarred { get { return BothHandsOnGun ? "twohand" : MySkillUsedUp(ActionType.Charge) ? "used" : null; } }





        public List<BattleAction> ChargeActions(int hand, Unit t) { return LandingActions(t, c => BattleAction.Charge(hand, t.Id, c)); }


        public List<BattleAction> CqbActions(Unit t) { return LandingActions(t, c => BattleAction.Cqb(t.Id, c)); }


        public List<BattleAction> LandingActions(Unit t, Func<Pos, BattleAction> to)
        {
            var list = new List<BattleAction>();
            if (t == null) return list;
            string why;
            foreach (Pos c in LandingsAround(t.Pos))
            {
                BattleAction a = to(c), mine = a;
                mine.ActorId = MyDoer(a.Type).Id;
                if (CanApply(mine, out why)) list.Add(a);
            }
            return list;
        }


        public IEnumerable<Pos> LandingsAround(Pos p)
        {
            var seen = new HashSet<Pos> { p };
            foreach (Pos step in Grid.Steps)
                if (seen.Add(p + step)) yield return p + step;
            for (int r = 1; r <= 2; r++)
                for (int dy = -r; dy <= r; dy++)
                    for (int dx = -r; dx <= r; dx++)
                    {
                        var c = new Pos(p.X + dx, p.Y + dy);
                        if (Grid.InBounds(c) && seen.Add(c)) yield return c;
                    }
        }
    }
}
