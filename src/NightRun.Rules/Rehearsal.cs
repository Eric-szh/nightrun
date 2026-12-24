using System;
using System.Collections.Generic;

namespace NightRun.Rules
{

    public sealed class RehearsedAttack
    {

        public int ById = -1;

        public string Rule;

        public int AtId = -1;
        public Pos At;
        public readonly List<HitForecast> Hits = new List<HitForecast>();
    }





    internal sealed class Rehearsal
    {
        internal readonly List<RehearsedAttack> Attacks = new List<RehearsedAttack>();
    }





    internal static class FoeRehearsal
    {
        internal static List<RehearsedAttack> Of(Battle b, Unit u)
        {
            if (b.IsOver || u == null || u.IsAlly || u.Down || u.Brain == null || u.StunTurns > 0 || u.Panicked || b.PainStuck(u)) return new List<RehearsedAttack>();
            if (b.PainBreaks(u) && !b.IsNumb(u)) return new List<RehearsedAttack>();
            Battle sim = b.Clone(1UL, true);
            ulong dice = sim.RngSig();
            Unit he = sim.Find(u.Id);
            he.Brain.Act(sim, he);
            DevTape.Rehearsed(sim, dice);
            return sim.Rehearsed.FindAll(a => a.ById == u.Id);
        }
    }
}
