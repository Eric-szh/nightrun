using System;
using System.Collections.Generic;

namespace NightRun.Rules
{




    public sealed class PinnedState : UnitState
    {
        private int[] _by = new int[0], _left = new int[0];

        private int _wasRound;
        private Intent _was;
        private CardState _wasCards;
        private PowderedState.Keys _wasPowder;
        private AimState _wasAim;
        private int _wasFacing;

        private bool _shown;
        private Intent _show;
        private int _showAim = -1;


        internal bool Touched { get; private set; }

        public override string Id { get { return "pinned_by"; } }
        public override Ends Ends { get { return Ends.Room; } }
        public override bool Blank { get { return _by.Length == 0; } }

        public override BattleState Copy()
        {
            var s = (PinnedState)MemberwiseClone();
            s._by = (int[])_by.Clone();
            s._left = (int[])_left.Clone();
            s._wasCards = _wasCards != null ? _wasCards.Clone() : null;
            s._wasPowder = _wasPowder != null ? _wasPowder.Copy() : null;
            s._wasAim = _wasAim != null ? (AimState)_wasAim.Copy() : null;
            return s;
        }

        public override void Visit(RecVisitor v)
        {
            _by = v.IA("By", _by) ?? new int[0];
            _left = v.IA("Left", _left) ?? new int[0];
            if (_by.Length != _left.Length) throw new FormatException("拖住他的人和还要甩几回合对不上");
            _wasRound = v.I("WasRound", _wasRound);
            _was = v.V("Was", _was, RecCodec.Intent);
            PowderedState.Keys powder = _wasPowder ?? new PowderedState.Keys();
            _wasCards = v.O("WasCards", _wasCards, (x, s) => RecCodec.Cards(x, s, powder));
            _wasPowder = powder.Blank ? null : powder;
            _wasAim = v.O("WasAim", _wasAim, (x, s) => s.Visit(x));
            _wasFacing = v.I("WasFacing", _wasFacing);
            _shown = v.B("Shown", _shown);
            _show = v.V("Show", _show, RecCodec.Intent);
            _showAim = v.I("ShowAim1", _showAim + 1) - 1;
            Touched = v.B("Touched", Touched);
        }




        public List<int> By { get { return new List<int>(_by); } }

        public int Left { get { int n = 0; foreach (int x in _left) n = Math.Max(n, x); return n; } }
        internal int LeftOf(int by) { int i = Array.IndexOf(_by, by); return i < 0 ? 0 : _left[i]; }


        internal void Mix(ref ulong h) { for (int i = 0; i < _by.Length; i++) { ActMemo.Mix(ref h, _by[i]); ActMemo.Mix(ref h, _left[i]); } }


        internal void Add(int by, int turns)
        {
            int i = Array.IndexOf(_by, by);
            if (i < 0)
            {
                i = _by.Length;
                Array.Resize(ref _by, i + 1);
                Array.Resize(ref _left, i + 1);
                _by[i] = by;
            }
            _left[i] = turns;
        }

        internal bool Remove(int by)
        {
            int i = Array.IndexOf(_by, by);
            if (i < 0) return false;
            var b = new List<int>(_by); b.RemoveAt(i); _by = b.ToArray();
            var l = new List<int>(_left); l.RemoveAt(i); _left = l.ToArray();
            return true;
        }


        internal void Shake()
        {
            for (int i = _by.Length - 1; i >= 0; i--) if (--_left[i] <= 0) Remove(_by[i]);
        }





        internal static PinnedState Before(Battle b, Unit u, bool calm)
        {
            AimState aim = u.State<AimState>();
            return new PinnedState
            {
                _wasRound = b.Round, _was = calm ? new Intent() : u.Intent, _wasCards = u.Cards != null ? u.Cards.Clone() : null,
                _wasPowder = u.Cards != null ? PowderedState.Keys.Of(b, u.Id) : null,
                _wasAim = aim != null ? (AimState)aim.Copy() : null, _wasFacing = (int)u.Facing
            };
        }


        internal void Forget() { _wasRound = -1; _was = new Intent(); _wasCards = null; _wasPowder = null; _wasAim = null; Touched = _shown = false; }

        internal void Untouch() { Touched = false; }


        internal void Show(Battle b, Unit u)
        {
            if (_wasRound != b.Round) Forget();
            else Touched = true;
            if (!_shown) _showAim = AimOf(u);
            _shown = true;
            _show = u.Intent;
        }


        internal bool Showing(Unit u) { return _shown && _show.Kind == u.Intent.Kind && _show.Card == u.Intent.Card; }

        internal bool CanReturn(Battle b) { return _wasRound == b.Round; }

        internal static int AimOf(Unit u) { AimState a = u.State<AimState>(); return a != null ? a.Who : -1; }


        internal static void Rechosen(Unit u, int was)
        {
            PinnedState s = u.State<PinnedState>();
            if (s != null && s._shown && s._showAim == was) s._showAim = AimOf(u);
        }


        internal bool Return(Unit u)
        {
            if (u.Cards != null && _wasCards != null && u.Cards.Deck == _wasCards.Deck) Hand(u.Cards, _wasCards);
            u.Intent = _was;
            u.Facing = (Dir)_wasFacing;
            if (AimOf(u) != _showAim) return true;
            if (_wasAim != null) AimState.On(u, (AimState)_wasAim.Copy()); else AimState.Off(u);
            return false;
        }


        private static void Hand(CardState s, CardState was)
        {
            if (was.Pile.Count > 0 || s.Flees == was.Flees)
            {
                var pile = new List<int>(was.Pile);
                for (int i = was.Flees; i < s.Flees; i++) pile.Add((int)CardKind.Flee);
                s.Pile = pile;
            }
            s.Drawn = was.Drawn; s.DrawnRound = was.DrawnRound;
            s.WindUp = was.WindUp; s.WindUpRound = was.WindUpRound; s.WindUpAt = was.WindUpAt;
            s.WindUpCells = was.WindUpCells != null ? new List<Pos>(was.WindUpCells) : null;
            s.Line2 = was.Line2 != null ? new List<Pos>(was.Line2) : null;
            s.PinAt = was.PinAt; s.GrenadeAt = was.GrenadeAt; s.GrenadeRound = was.GrenadeRound;
        }



        internal static void On(Unit u, PinnedState s) { u.States.Put(s); }
        internal static void Off(Unit u) { u.States.Drop<PinnedState>(); }
    }
}
