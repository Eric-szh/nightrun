using System;
using System.Collections.Generic;

namespace NightRun.Rules
{

    public struct ChargePreview
    {
        public bool Ok;
        public MeleeOdds Odds;
        public bool Runup;
        public List<int> Spotted;
        public Battle.AlertPreview Alert;
    }

    public sealed partial class Battle
    {





        public ChargePreview PreviewCharge(BattleAction a)
        {
            var r = new ChargePreview { Spotted = new List<int>() };
            string why;
            if (a.Type != ActionType.Charge || !CanApply(a, out why)) return r;
            Unit target = Find(a.TargetId);
            int dmgPct = ChargeDamagePct(Player.Pos, target.Pos);
            r.Runup = dmgPct != 100;
            Battle sim = Clone(1UL, true);
            Unit st = sim.Find(a.TargetId);
            if (st == null || !((IActionHost)sim).WalkTo(sim.Player, a.Cell, sim.ChargeCellsOf(sim.Player), a.TargetId)) return r;
            r.Alert = sim.RehearsedAlert(sim.Player);
            if (!ActionDesk.ChargeStrikes(sim, sim.Player, sim.WeaponInHand(sim.Player, a.Hand), st)) return r;
            r.Odds = sim.PreviewMeleeWith(sim.NextHit(sim.Player, Cfg.CostCharge), st, a.Hand, null, false, dmgPct);
            sim.Notice();
            for (int i = 0; i < Units.Count && i < sim.Units.Count; i++)
                if (!Units[i].IsAlly && Units[i].Mood == Mood.Unaware && sim.Units[i].Mood != Mood.Unaware) r.Spotted.Add(Units[i].Id);
            r.Ok = true;
            return r;
        }


        internal int ChargeDamagePct(Pos from, Pos target)
        {
            return Grid.RangeCells(from, target) >= Cfg.ChargeRunupCells ? 100 + Cfg.ChargeRunupPct : 100;
        }


        public string ChargeBarred { get { return BothHandsOnGun ? "twohand" : MySkillUsedUp(ActionType.Charge) ? "used" : null; } }





        public List<BattleAction> ChargeActions(int hand, Unit t)
        {
            var list = new List<BattleAction>();
            if (t == null) return list;
            string why;
            foreach (Pos c in ChargeAround(t.Pos))
            {
                BattleAction a = BattleAction.Charge(hand, t.Id, c);
                if (CanApply(a, out why)) list.Add(a);
            }
            return list;
        }


        public IEnumerable<Pos> ChargeAround(Pos p)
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
