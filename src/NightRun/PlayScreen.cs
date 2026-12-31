using System;
using NightRun.Rules;

namespace NightRun
{





    internal static class PlayScreen
    {
        private static Battle _truth;
        private static readonly ShownMix _mix = new ShownMix();
        private static ShownOrder _order;
        private static bool _running;
        private static int _at;
        private static int _round;
        private static Battle _start;
        private static bool _before;
        private static Battle _now;
        private static Battle _other;


        internal static Battle Truth { get { return _truth; } }


        internal static bool Fighting { get { return _truth != null && !_truth.IsOver; } }


        internal static bool SameRound { get { return Now.Round == _round; } }


        internal static int Version { get; private set; }

        private static void Stale() { _now = _start = null; Version++; }


        internal static Battle Now
        {
            get
            {
                if (_other != null) return _other;
#if !NR_RELEASE
                if (DevLook != null) return _before && DevStart != null ? DevStart : DevLook;
#endif
                if (!_running) return _truth;
                if (_before && _truth.Tape.Start != null) return _start ?? (_start = _mix.Before(_truth.Tape.Start, _truth));
                return Frame();
            }
        }


        internal static ShowScope Show(Battle b)
        {
            var was = new ShowScope(_other);
            _other = b;
            return was;
        }

        internal struct ShowScope : IDisposable
        {
            private readonly Battle _was;
            internal ShowScope(Battle was) { _was = was; }
            public void Dispose() { _other = _was; }
        }


        internal static Battle Asked
        {
            get
            {
                Battle b = Now;
                return b == null || b == _truth ? b : b.Clone(1UL);
            }
        }


        internal static LookScope Before()
        {
            var was = new LookScope(_before);
            _before = true;
            return was;
        }


        internal static bool Taped
        {
            get
            {
#if !NR_RELEASE
                if (DevStart != null) return true;
#endif
                return _running && _truth.Tape.Start != null;
            }
        }

        internal struct LookScope : IDisposable
        {
            private readonly bool _was;
            internal LookScope(bool was) { _was = was; }
            public void Dispose() { _before = _was; }
        }

        private static Battle Frame()
        {
            if (_now != null) return _now;
            ShownTape tape = _truth.Tape;
            if (tape.Start == null) return _now = _truth;

            ProbeLog.Try("挑播放中该看的样子", () => _now = _mix.Over(tape, _order == null ? tape.Start : _order.Frame(tape, _at), _truth));
            if (_now == null) _now = _truth;
            return _now;
        }



        internal static void Open(Battle b)
        {
            Shut();
            _truth = b;
            if (b != null) b.Tape = new ShownTape();
        }

        internal static void Shut()
        {
            End();
            if (_truth != null) { _truth.Tape = null; _truth.StopWaiting(); }
            _truth = null;
        }




        internal static bool Preparing { get { return _running && _order == null; } }


        internal static void Begin()
        {
            End();
            if (_truth == null) return;
            _round = _truth.Round;
            _truth.Tape.Begin(_truth);
            _running = true;
        }


        internal static void Queue(ShownOrder order)
        {
            if (!_running) return;
            _truth.Tape.Close(_truth);
            _order = order;
            _at = 0;
            Stale();
        }


        internal static void Played(int at)
        {
            if (!_running || at <= _at) return;
            _at = at;
            Stale();
        }


        internal static void Later(float sec, int at, ShowPart part)
        {
            if (!_running || _order == null || at < 0 || at >= _order.Queue.Count) return;
            int ev = _order.Queue[at];
            _mix.Later(ev, part);
            Stale();
            BattleView.After(sec, () => { _mix.Landed(ev); Stale(); });
        }





        internal static void Outside(OutsidePart part)
        {
            if (!_running || _order == null) return;
            _mix.Outside(part);
            Stale();
        }


        internal static void End()
        {
            if (!_running) return;
            _running = false;

            if (_truth.Tape.Failed != null) ProbeLog.Line("!! [照相] 抛错，这一段画面看的是真局：" + _truth.Tape.Failed);
#if !NR_RELEASE
            if (DevKeep != null) DevKeep(_truth.Tape, _order);
#endif
            _truth.Tape.Clear();
            _mix.Clear();
            _order = null;
            _at = 0;
            Stale();
        }

#if !NR_RELEASE

        internal static Battle DevLook, DevStart;

        internal static Battle DevPicked { get { return _running && _order != null ? Frame() : null; } }

        internal static int DevAt { get { return _at; } }

        internal static bool DevMixed { get { return _mix.Any; } }

        internal static OutsidePart DevOutside { get { return _mix.Said; } }

        internal static System.Collections.Generic.IReadOnlyList<System.Collections.Generic.KeyValuePair<int, ShowPart>> DevWaiting { get { return _mix.Waiting; } }

        internal static Action<ShownTape, ShownOrder> DevKeep;
#endif
    }
}
