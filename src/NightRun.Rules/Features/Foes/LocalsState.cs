namespace NightRun.Rules
{

    public sealed class LocalsState : RoomState
    {
        public string Chars { get; private set; }

        public LocalsState(string chars) { Chars = chars; }

        public override string Id { get { return "locals"; } }
        public override Ends Ends { get { return Ends.Room; } }
        public override bool Blank { get { return string.IsNullOrEmpty(Chars); } }
        public override BattleState Copy() { return new LocalsState(Chars); }
        public override void Visit(RecVisitor v) { Chars = v.S("Chars", Chars); }

        internal static void Set(Battle b, string chars) { if (!string.IsNullOrEmpty(chars)) b.States.Put(new LocalsState(chars)); }


        internal static Unit Make(Battle b, int id, Pos p)
        {
            LocalsState s = b.States.Get<LocalsState>();
            return s == null ? null : Named(b, s.Chars[(int)(b.GunSeedFor(id) % (ulong)s.Chars.Length)], id, p);
        }


        internal static Unit Named(Battle b, char ch, int id, Pos p)
        {
            int radio = b.RadioId;
            Unit u = MapFoes.At(ch).Make(new FoePlacing(b, null), id, p);
            b.RadioId = radio;
            return u;
        }
    }
}
