using System.Collections.Generic;

namespace NightRun.Rules
{





    public sealed partial class Battle
    {
        private void RushNewHostiles()
        {
            if (!EnemyFirst) return;
            bool again = true;
            while (again && !IsOver)
            {
                again = false;
                for (int i = 0; i < Units.Count && !IsOver; i++)
                {
                    Unit u = Units[i];
                    if (u.IsAlly || Incapacitated(u) || u.Rushed || u.Mood != Mood.Hostile) continue;
                    u.Rushed = true;
                    again = true;
                    Rush(u);
                }
            }
        }


        private static bool Acting(IntentKind k)
        {
            return k != IntentKind.None && k != IntentKind.Stunned && k != IntentKind.Wait && k != IntentKind.Challenge;
        }

        private void PlanOne(Unit u, HashSet<int> claimed)
        {
            u.Intent = new Intent();
            if (u.Panicked) PlanPanic(u, claimed);
            else if (u.Id == AlarmRunnerId) PlanAlarm(u, claimed);
            else u.Brain.Plan(this, u, claimed);
        }





        private void Rush(Unit u)
        {
            if (u.Brain == null || u.Panicked || u.StunTurns > 0 || (u.FeelsPain && u.Pain >= Cfg.PainMax)) return;

            if (u.Id == AlarmRunnerId) return;
            bool planned = Acting(u.Intent.Kind);

            _rushBase = true;
            try { PlanOne(u, new HashSet<int>(_claimed)); }
            finally { _rushBase = false; }
            Emit(EventType.EnemyFirst, u.Id, TargetFor(u).Id, 0, u.Pos, TargetFor(u).Pos);
            { Unit w = WatcherFor(u); if (w != null) React(w, u); }
            if (!IsOver && !u.Down)
            {
                int acting = _actingUnitId;
                _actingUnitId = u.Id;
                if (u.Id == AlarmRunnerId && (u.Intent.Kind == IntentKind.AlarmRun || u.Intent.Kind == IntentKind.AlarmPull)) ActAlarm(u);
                else u.Brain.Act(this, u);
                _actingUnitId = acting;
            }
            u.Intent = new Intent();
            if (IsOver) return;
            if (planned && !u.Down)
            {
                PlanOne(u, _claimed);
                Emit(EventType.Intent, u.Id, u.Intent.TargetId, (int)u.Intent.Kind, u.Pos, u.Intent.Dest);
            }
            Notice();
        }
    }
}
