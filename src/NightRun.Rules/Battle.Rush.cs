using System.Collections.Generic;

namespace NightRun.Rules
{





    public sealed partial class Battle
    {
        internal void RushNewHostiles(bool foesMoving = false)
        {
            if (!EnemyFirst) return;
            bool again = true;
            while (again && !IsOver)
            {
                again = false;
                for (int i = 0; i < Units.Count && !IsOver; i++)
                {
                    Unit u = Units[i];
                    if (u.IsAlly || u.Down || u.Rushed || u.Mood != Mood.Hostile) continue;
                    u.Rushed = true;
                    again = true;
                    Rush(u, foesMoving);
                }
            }
        }


        private static bool Acting(IntentKind k)
        {
            return k != IntentKind.None && k != IntentKind.Stunned && k != IntentKind.Wait && k != IntentKind.Challenge;
        }


        private bool WillRush(Unit u)
        {
            if (u.Brain == null || u.Panicked || u.StunTurns > 0 || (u.FeelsPain && u.Pain >= Cfg.PainMax)) return false;

            return u.Id != AlarmRunnerId;
        }


        internal bool GoesFirst(Unit u) { return EnemyFirst && !IsOver && !u.IsAlly && !u.Down && !u.Rushed && u.Mood == Mood.Hostile && WillRush(u); }





        private void Rush(Unit u, bool foesMoving)
        {
            if (!WillRush(u)) return;
            bool planned = Acting(u.Intent.Kind);

            _rushBase = true;
            try { IntentPlan.Make(this, u, PlanWhen.Rush, new HashSet<int>(_claimed)); }
            finally { _rushBase = false; }
            Emit(EventType.EnemyFirst, u.Id, TargetFor(u).Id, 0, u.Pos, TargetFor(u).Pos);
            { Unit w = WatcherFor(u); if (w != null) React(w, u); }
            if (!IsOver && !u.Down)
            {
                int acting = _actingUnitId;
                _actingUnitId = u.Id;
                if (PinActs(u)) { }
                else if (u.Id == AlarmRunnerId && (u.Intent.Kind == IntentKind.AlarmRun || u.Intent.Kind == IntentKind.AlarmPull)) ActAlarm(u);
                else u.Brain.Act(this, u);
                _actingUnitId = acting;
            }
            u.Intent = new Intent();
            if (IsOver) return;
            if (planned && !u.Down)
            {
                IntentPlan.Make(this, u, PlanWhen.Rush, _claimed);
                EmitIntent(u);
            }
            Notice(foesMoving);
        }
    }
}
