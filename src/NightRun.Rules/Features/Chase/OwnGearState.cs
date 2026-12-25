namespace NightRun.Rules
{




    public sealed class OwnGearState : UnitState
    {
        public ulong Seed { get; private set; }
        public int Zone { get; private set; }

        public OwnGearState(ulong seed, int zone) { Seed = seed; Zone = zone; }


        internal static void Hang(Unit u, ulong seed, int zone) { if (zone != 0) u.States.Put(new OwnGearState(seed, zone)); }

        public override string Id { get { return "own_gear"; } }
        public override Ends Ends { get { return Ends.Room; } }
        public override bool Blank { get { return Zone == 0; } }
        public override BattleState Copy() { return new OwnGearState(Seed, Zone); }
        public override void Visit(RecVisitor v)
        {
            Seed = v.U("GearSeed", Seed);
            Zone = v.I("GearZone", Zone);
        }
    }
}
