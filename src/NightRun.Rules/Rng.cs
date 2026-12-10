namespace NightRun.Rules
{





    public sealed class Rng
    {
        private ulong _state;

        public Rng(ulong seed) { _state = seed; }


        public ulong State { get { return _state; } }


        internal void SetState(ulong s) { _state = s; }

        public ulong NextU64()
        {
            unchecked
            {
                _state += 0x9E3779B97F4A7C15UL;
                ulong z = _state;
                z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
                z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
                return z ^ (z >> 31);
            }
        }


        public int Next(int n)
        {
            if (n <= 1) return 0;
            return (int)((NextU64() >> 11) % (ulong)n);
        }


        public bool Percent(int p) { LastPercentRoll = Next(100); return LastPercentRoll < p; }


        public int LastPercentRoll;


        public bool Permille(int p) { return Next(1000) < p; }
    }
}
