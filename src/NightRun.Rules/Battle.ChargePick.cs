using System;
using System.Collections.Generic;

namespace NightRun.Rules
{

    public struct ChargePreview
    {
        public bool Ok;
        public MeleeOdds Odds;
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
            int steps;
            List<Pos> path = PathTo(a.Cell, ChargeCellsOf(Player), out steps);
            r.Alert = PreviewParts(path == null ? null : MoveAlertParts(path, a.TargetId));
            Battle sim = Clone(1UL);
            Unit st = sim.Find(a.TargetId);
            if (st == null || !sim.WalkTo(sim.Player, a.Cell, sim.ChargeCellsOf(sim.Player), false)) return r;
            sim._swingCost = Cfg.CostCharge;
            r.Odds = sim.PreviewMelee(st, a.Hand);
            sim.Notice();
            for (int i = 0; i < Units.Count && i < sim.Units.Count; i++)
                if (!Units[i].IsAlly && Units[i].Mood == Mood.Unaware && sim.Units[i].Mood != Mood.Unaware) r.Spotted.Add(Units[i].Id);
            r.Ok = true;
            return r;
        }
    }
}
