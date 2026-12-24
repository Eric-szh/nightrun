using System.Collections.Generic;

namespace NightRun.Rules
{





    public sealed partial class Battle
    {
        private Streaks _you = new Streaks();
        private Dictionary<int, int> _foeHit = new Dictionary<int, int>();
        private Dictionary<int, int> _foeJam = new Dictionary<int, int>();


        public Streaks YourStreaks { get { return _you; } }


        public int FoeHitDebt(int id) { int d; return _foeHit.TryGetValue(id, out d) ? d : 0; }

        private void StreakInit(Loadout lo)
        {
            _you = lo != null && lo.Streaks != null ? lo.Streaks.Clone() : new Streaks();
        }

        private void StreakCopy(Battle o)
        {
            _you = o._you.Clone();
            _foeHit = new Dictionary<int, int>(o._foeHit);
            _foeJam = new Dictionary<int, int>(o._foeJam);
        }


        private void VisitStreaks(RecVisitor v)
        {
            if (!v.BeginObj("streak", false)) return;
            _you.Hit = v.I("hit", _you.Hit);
            var keys = new List<string>(_you.Jam.Keys);
            keys.Sort(System.StringComparer.Ordinal);
            string[] ks = v.SA("jamK", keys.ToArray());
            int[] vs = new int[keys.Count];
            for (int i = 0; i < keys.Count; i++) vs[i] = _you.Jam[keys[i]];
            vs = v.IA("jamV", vs);
            _foeHit = v.IMap("foeHit", _foeHit);
            _foeJam = v.IMap("foeJam", _foeJam);
            v.EndObj();
            if (!v.Reading) return;
            _you.Jam = new Dictionary<string, int>();
            if (ks != null && vs != null)
                for (int i = 0; i < ks.Length && i < vs.Length; i++) _you.Jam[ks[i]] = vs[i];
            if (_foeHit == null) _foeHit = new Dictionary<int, int>();
            if (_foeJam == null) _foeJam = new Dictionary<int, int>();
        }
    }
}
