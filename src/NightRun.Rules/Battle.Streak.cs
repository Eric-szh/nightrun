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





        internal int GunRoll(Unit shooter, int chance)
        {
            int raw = _rng.Next(100);
            int cap = Cfg.StreakDebtCap;
            int roll;
            if (shooter == null || shooter.IsAlly)
                roll = Streaks.Roll(raw, chance, 100, Cfg.StreakPct, cap, ref _you.Hit);
            else
            {
                int d = FoeHitDebt(shooter.Id);
                roll = Streaks.Roll(raw, chance, 100, Cfg.StreakPct, cap, ref d);
                _foeHit[shooter.Id] = d;
            }
            _rng.LastPercentRoll = roll;
            return roll;
        }


        internal bool GunJam(Unit shooter, HeldItem g, int permille)
        {
            int raw = _rng.Next(1000);
            int cap = Cfg.StreakDebtCap * 10;
            int roll;
            if (shooter == null || shooter.IsAlly)
            {
                string key = g != null && g.Weapon != null ? g.Weapon.Id ?? "" : "";
                int d;
                _you.Jam.TryGetValue(key, out d);
                roll = Streaks.Roll(raw, permille, 1000, Cfg.StreakPct, cap, ref d);
                _you.Jam[key] = d;
            }
            else
            {
                int key = shooter.Id * 2 + (g != null && g == shooter.Gun2 ? 1 : 0);
                int d;
                _foeJam.TryGetValue(key, out d);
                roll = Streaks.Roll(raw, permille, 1000, Cfg.StreakPct, cap, ref d);
                _foeJam[key] = d;
            }
            return roll < permille;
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
