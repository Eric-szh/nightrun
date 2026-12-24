using System;

namespace NightRun.Rules
{

    public sealed class StateDef
    {
        public readonly string Id;

        public readonly Func<BattleState> New;
        public readonly Type Type;
        public readonly Ends Ends;

        public readonly bool Room;




        public readonly bool OldKeys;

        public StateDef(Func<BattleState> make, bool oldKeys)
        {
            New = make;
            OldKeys = oldKeys;
            BattleState s = make();
            Id = s.Id; Type = s.GetType(); Ends = s.Ends; Room = s is RoomState;
        }
    }


    public static class StateDefs
    {
        public static readonly StateDef[] All =
        {
            new StateDef(() => new BleedState(false, 0), true),
            new StateDef(() => new SaltsState(false), true),
            new StateDef(() => new SuppressedState(0, 0, 0), true),
            new StateDef(() => new DazzledState(false, 0), true),
            new StateDef(() => new EliteHandsState(0), true),
            new StateDef(() => new AshedState(0), true),
            new StateDef(() => new LocalsState(null), false),
            new StateDef(() => new PoolsState(), false),
        };


        public static int IndexOf(string id)
        {
            for (int i = 0; i < All.Length; i++) if (All[i].Id == id) return i;
            return -1;
        }

        internal static bool OldKeys(BattleState s)
        {
            int i = IndexOf(s.Id);
            return i >= 0 && All[i].OldKeys;
        }

        internal static T New<T>() where T : BattleState
        {
            foreach (StateDef d in All) if (d.Type == typeof(T)) return (T)d.New();
            throw new InvalidOperationException("状态没登记：" + typeof(T).Name);
        }
    }
}
