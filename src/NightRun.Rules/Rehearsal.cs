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

        public bool Pool;
        public readonly List<HitForecast> Hits = new List<HitForecast>();
    }





    internal sealed class Rehearsal
    {
        internal readonly List<RehearsedAttack> Attacks = new List<RehearsedAttack>();

        internal readonly Ghosts Ghosts = new Ghosts();


        internal readonly List<ActEffect> Effects = new List<ActEffect>();

        internal bool Chancy;

        internal int AlertFrom = -1, AlertFromSpill;
        internal long AlertSlack;

        internal AllyText Says;


        internal List<Battle.AlertPart> AlertParts()
        {
            var l = new List<Battle.AlertPart>();
            long ways = 1;
            foreach (ActEffect e in Effects)
            {
                if (e.What != "alert") continue;
                int wide = e.Hi - e.Lo + 1, mid = (e.Lo + e.Hi) / 2;
                bool many = ways > 1000000000000L / wide;
                if (!many) ways *= wide;
                l.Add(new Battle.AlertPart { Lo = many ? mid : e.Lo, Hi = many ? mid : e.Hi, Source = AlertSource.Author });
            }
            return l;
        }
    }





    internal enum GhostKind { Plain, Crit, Stays, Aimed }

    internal sealed class Ghosts
    {
        private sealed class Row { internal Unit Plain, Crit, Stays, Aimed; internal int Walked; }
        private readonly Dictionary<int, Row> _rows = new Dictionary<int, Row>();

        internal readonly Dictionary<int, double> PelletLost = new Dictionary<int, double>();

        internal PelletWalk Pellets;

        internal bool SameAct;

        internal bool Struck { get { return _rows.Count > 0; } }

        private const int Deep = 1000000;

        internal static int HpOf(Unit u) { return u.Hp > Deep / 2 ? Math.Max(1, u.Hp - Deep) : u.Hp; }


        internal Unit Of(Unit u, GhostKind kind = GhostKind.Plain)
        {
            Row r;
            if (!_rows.TryGetValue(u.Id, out r)) { _rows[u.Id] = r = new Row { Plain = u.Clone(), Crit = u.Clone(), Stays = u.Clone(), Aimed = u.Clone(), Walked = u.Stamina }; AttackResolver.StrikeGhost(r.Stays, -Deep, 0, 0, 0); }
            foreach (Unit g in new[] { r.Plain, r.Crit, r.Stays, r.Aimed })
            {
                g.Pos = u.Pos; g.Facing = u.Facing; g.Guarding = u.Guarding;
                AttackResolver.StrikeGhost(g, 0, 0, 0, r.Walked - u.Stamina);
            }
            r.Walked = u.Stamina;
            return kind == GhostKind.Crit ? r.Crit : kind == GhostKind.Stays ? r.Stays : kind == GhostKind.Aimed ? r.Aimed : r.Plain;
        }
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
