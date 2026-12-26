using NightRun.Rules;

namespace NightRun
{




    internal static partial class BattleView
    {




        private static BattleAction Mine(BattleAction a)
        {
            if (_b != null && _b.Player != null) a.ActorId = HeroOnly(a.Type) ? Battle.HeroId : _b.Player.Id;
            return a;
        }


        private static bool HeroOnly(ActionType t)
        {
            switch (t)
            {
                case ActionType.UseItem: case ActionType.Eat: case ActionType.Drink: case ActionType.Ingest: case ActionType.Pour:
                case ActionType.Give: case ActionType.Rescue: case ActionType.Throw: case ActionType.Popper: case ActionType.CandyCane: case ActionType.OpenGift:
                case ActionType.Equip: case ActionType.CellIn: case ActionType.FixArmor: case ActionType.Shed:
                case ActionType.EndTurn: case ActionType.Leave: return true;
            }
            return false;
        }


        private static bool CanDo(BattleAction a, out string why) { return PlayScreen.Asked.CanApply(Mine(a), out why); }

        private static bool RecApply(BattleAction a)
        {
            Battle _b = PlayScreen.Truth;
            a = Mine(a);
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
