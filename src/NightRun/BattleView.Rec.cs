using NightRun.Rules;

namespace NightRun
{




    internal static partial class BattleView
    {




        private static BattleAction Mine(BattleAction a)
        {
            if (_b != null && _b.Player != null) a.ActorId = _b.MyDoer(a.Type).Id;
            if (a.Hand < 0) a.Picked = _hand + 1;
            return a;
        }


        private static bool CanDo(BattleAction a, out string why) { return PlayScreen.Asked.CanApply(Mine(a), out why); }

        private static ActionType _lastDid;

        private static bool RecApply(BattleAction a)
        {
            Battle _b = PlayScreen.Truth;
            a = Mine(a);
            _lastDid = a.Type;
            RoomRecorder r = RunSession.Rec;


            long t0 = Hitch.Now();
            System.Collections.Generic.Dictionary<Unit, WeaponSpec> downed = WeaponKills.Before(_b);
            try
            {
                bool ok = r != null ? r.Apply(_b, a) : _b.Apply(a);
                if (ok) ProbeLog.Try("记武器击杀", () => WeaponKills.After(_b, downed));
                return ok;
            }
            catch (System.Exception e)
            {
                string at = "";
                if (e.StackTrace != null)
                {
                    string[] fr = e.StackTrace.Split('\n');
                    for (int i = 0; i < fr.Length && i < 4; i++) at += " | " + fr[i].Trim();
                }
                ProbeLog.LastError = "出手 " + a.Type + " 失败: " + e.GetType().Name + ": " + e.Message;
                ProbeLog.Line("!! [战斗] " + ProbeLog.LastError + "（第 " + _b.Round + " 回合，" + _b.Outcome + "）" + at);
                return false;
            }
            finally { Hitch.Add(Hitch.Rules, t0); }
        }

        private static bool RecUndoMove()
        {
            RoomRecorder r = RunSession.Rec;
            return r != null ? r.UndoMove(_b) : _b.UndoMove();
        }

#if !NR_RELEASE

        internal static void DevUndo() { if (_playing) FinishPlayback(); Undo(); }
#endif
    }
}
