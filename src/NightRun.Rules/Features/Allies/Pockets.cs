using System;
using System.Collections.Generic;

namespace NightRun.Rules
{
    using Row = Dictionary<string, object>;


    public sealed class PocketThing
    {

        public long No;
        public string Id;
        public Spot Where;

        public string Grid = "";
        public int Count = 1;

        public int Uses = -1, Full = 1;

        public bool Stays;

        public bool Holds;

        public ItemKind? Kind;
        public int AmmoKey = -1;

        public object Thing;

        public Func<string, int> UnitsFor;


        internal int Rounds { get { return Uses >= 0 ? Uses : Count * Full; } }

        public PocketThing Copy() { return (PocketThing)MemberwiseClone(); }


        internal int Hand { get { return Where == Spot.LeftHand ? 0 : Where == Spot.RightHand ? 1 : -1; } }


        public void Take(PocketCut cut)
        {
            if (cut.Uses > 0)
            {
                Uses = Math.Max(0, Uses - cut.Uses);
                Count = Math.Max(Stays ? 1 : 0, (Uses + Full - 1) / Full);
                return;
            }
            Count = Math.Max(0, Count - cut.Count);
            if (Uses >= 0) Uses = Count == 0 ? 0 : Uses - cut.Count * Full;
        }


        internal string Why(PocketCut cut)
        {
            if (cut.Uses > 0 && Uses < 0) return "uses";
            if (cut.Uses > 0 ? Uses < cut.Uses : Count < cut.Count) return "few";
            return cut.Left().Count == 0 && Holds ? "holds" : null;
        }

        internal Row Told()
        {
            return new Row(6) { { "no", No }, { "id", Id }, { "count", Count }, { "uses", Uses }, { "where", WhereWord(Where) }, { "grid", Grid } };
        }


        private static string WhereWord(Spot at)
        {
            switch (at)
            {
                case Spot.LeftHand: return "left";
                case Spot.RightHand: return "right";
                case Spot.Utility: return "utility";
                case Spot.Backpack: return "backpack";
                case Spot.Ground: return "ground";
                default: return "pocket";
            }
        }
    }


    public sealed class PocketCut
    {
        public PocketThing Of;
        public int Count, Uses;

        public bool Done;


        internal PocketThing Left() { PocketThing t = Of.Copy(); t.Take(this); return t; }
    }


    public sealed class PocketEye
    {

        public static Func<List<PocketThing>> Host;

        private List<PocketThing> _seen;

        private readonly List<PocketThing> _written;
        internal PocketEye() { }
        internal PocketEye(List<PocketThing> written) { _written = written; }
        private ulong _sum;


        internal int Version { get; private set; }


        public bool Look()
        {
            if (_seen == null) return false;
            return Read();
        }

        internal List<PocketThing> Seen(bool now)
        {
            if (now || _seen == null) Read();
            return _seen;
        }

        private bool Read()
        {
            _seen = _written ?? (Host != null ? Host() : new List<PocketThing>());
            ulong h = 1469598103934665603UL;
            foreach (PocketThing t in _seen) { ActMemo.Mix(ref h, (int)t.No); ActMemo.Mix(ref h, t.Count); ActMemo.Mix(ref h, t.Uses); ActMemo.Mix(ref h, (int)t.Where); foreach (char c in t.Grid) ActMemo.Mix(ref h, c); }
            if (h == _sum) return false;
            _sum = h;
            Version++;
            return true;
        }
    }





    public sealed class Pockets
    {
        public readonly PocketEye Eye;
        private readonly List<PocketCut> _owed;

        internal Pockets() { Eye = new PocketEye(); _owed = new List<PocketCut>(); }
        internal Pockets(List<PocketThing> written) { Eye = new PocketEye(written); _owed = new List<PocketCut>(); }
        private Pockets(Pockets o) { Eye = o.Eye; _owed = new List<PocketCut>(o._owed); }
        internal Pockets Copy() { return new Pockets(this); }


        public PocketCut Next() { return _owed.Find(x => !x.Done); }

        internal void Mix(ref ulong h) { ActMemo.Mix(ref h, Eye.Version); ActMemo.Mix(ref h, _owed.Count); }


        public int Owes(long no)
        {
            int n = 0;
            foreach (PocketCut c in _owed) if (!c.Done && c.Of.No == no) n += c.Of.Count - c.Left().Count;
            return n;
        }


        public int OwesRounds(int key)
        {
            int n = 0;
            foreach (PocketCut c in _owed) if (!c.Done && c.Of.AmmoKey == key) n += c.Of.Rounds - c.Left().Rounds;
            return n;
        }





        public List<PocketThing> Things(Battle b, bool ground = false)
        {
            var l = new List<PocketThing>();
            int[] items = (int[])b.Hero.Items.Clone();
            var ammo = new Dictionary<int, int>(b.Hero.Ammo);
            foreach (PocketThing seen in Eye.Seen(b.Guns.Busy && !b.IsCopy))
            {
                if (!ground && seen.Where == Spot.Ground || seen.Hand >= 0 && b.Hero.Hands[seen.Hand] == null) continue;
                PocketThing t = seen.Copy();
                foreach (PocketCut c in _owed) if (!c.Done && c.Of.No == t.No) t.Take(c);
                if (t.Kind != null)
                {
                    int k = (int)t.Kind.Value;
                    if (t.Count > items[k]) t.Take(new PocketCut { Count = t.Count - items[k] });
                    items[k] -= t.Count;
                }
                else if (t.AmmoKey >= 0)
                {
                    int have, over;
                    ammo.TryGetValue(t.AmmoKey, out have);
                    over = t.Rounds - have;
                    if (over > 0) t.Take(t.Uses >= 0 ? new PocketCut { Uses = over } : new PocketCut { Count = (over + t.Full - 1) / t.Full });
                    ammo[t.AmmoKey] = have - t.Rounds;
                }
                if (t.Count > 0) l.Add(t);
            }
            return l;
        }




        internal string Use(Battle b, PocketCut cut)
        {
            string why = cut.Of.Why(cut);
            if (why != null) return why;
            PocketThing left = cut.Left();
            Unit u = b.Hero;
            if (cut.Of.Kind != null) u.Items[(int)cut.Of.Kind.Value] -= cut.Of.Count - left.Count;
            if (cut.Of.AmmoKey >= 0) u.Ammo[cut.Of.AmmoKey] -= cut.Of.Rounds - left.Rounds;
            _owed.Add(cut);
            int hand = left.Count == 0 ? cut.Of.Hand : -1;
            if (hand >= 0) b.EmptyHand(u, hand, u.Aimed && b.AimHand(u) == hand);
            if (!b.Rehearsing) b.Emit(EventType.PocketUsed, u.Id, -1, cut.Uses > 0 ? cut.Uses : cut.Count, u.Pos, u.Pos);
            return null;
        }
    }
}
