using System.Collections.Generic;

namespace NightRun.Rules
{
    using Row = Dictionary<string, object>;


    internal abstract partial class UnitCalls
    {
        private void FillHolds(Row ctx)
        {
            Fill(ctx, "hold", Hold);
            Fill(ctx, "release", Release);
        }





        private Row Hold(Row a)
        {
            Unit by = Striker(a), t = Target(a);
            if (B.IsOver) return No("over");
            if (by == null || by.StunTurns > 0 || by.Id == Battle.HeroId) return No("by");
            if (t == null || t.IsAlly || t.Down || t.Escaped) return No("target");
            if (!B.Grid.Adjacent(by.Pos, t.Pos)) return No("reach");
            if (B.Running.Stepping.Contains(t.Id)) { Say("走到一半的人拖不住，没拖"); return No("walking"); }
            int turns = Clamp(Num(a, "turns", 1), 1, PinRules.MostTurns);
            by.Facing = DirUtil.Toward(by.Pos, t.Pos, by.Facing);
            PinRules.Put(B, by, t, turns);
            Note("hold", t, turns);
            return Ok(true);
        }


        private Row Release(Row a)
        {
            object v;
            Unit by = a.TryGetValue("by", out v) ? Person(v) : Doer;
            if (B.IsOver || by == null) return Ok(false);
            foreach (Unit u in B.Units)
                if (PinRules.Let(B, u, by.Id)) { Note("release", u); return Ok(true); }
            return Ok(false);
        }
    }
}
