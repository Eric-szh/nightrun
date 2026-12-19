using NightRun.Rules;

namespace NightRun
{




    internal static partial class BattleView
    {




        private static BattleAction Mine(BattleAction a)
        {
            if (_b != null && _b.Player != null) a.ActorId = _b.Player.Id;
            return a;
        }


        private static bool CanDo(BattleAction a, out string why) { return _b.CanApply(Mine(a), out why); }

        private static bool RecApply(BattleAction a)
        {
            if (!NRD.DirectorHost.Native) return RecApplyBase(a);
            NRD.AccessCard.Payment accessCardState = default;
            bool outcome = default;
            bool runBase = NRD.AccessCard.Allow(_b, a, ref outcome, out accessCardState);
            if (runBase) outcome = RecApplyBase(a);
            NRD.AccessCard.After(_b, outcome, accessCardState);
            NRD.PatientReward.After(_b, a, outcome);
            return outcome;
        }

        private static bool RecApplyBase(BattleAction a)
        {
            a = Mine(a);
            RoomRecorder r = RunSession.Rec;


            long t0 = Hitch.Now();
            int killHand = -1;
            System.Collections.Generic.HashSet<int> standing = null;
            try { standing = WeaponKills.Before(_b, a, out killHand); } catch (System.Exception) { }
            try
            {
                bool ok = r != null ? r.Apply(_b, a) : _b.Apply(a);
                if (ok) ProbeLog.Try("记武器击杀", () => WeaponKills.After(_b, standing, killHand));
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
