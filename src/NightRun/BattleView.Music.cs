using System;
using NightRun.Rules;

namespace NightRun
{




    internal static partial class BattleView
    {

        internal static bool MusicPlaybackFor(Battle b) { return b != null && PlayScreen.Truth == b && _playing; }


        internal static int MusicPlayedEvents
        {
            get
            {
                Battle _b = PlayScreen.Truth;
                if (_b == null) return 0;
                int pending = Math.Max(0, _queue.Count - _queueAt);
                return Math.Max(0, Math.Min(_b.Events.Count, _eventsShown - pending));
            }
        }
    }
}
