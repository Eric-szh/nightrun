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


    internal static class StateNames { internal const string Bleed = "bleed", Stun = "stun", Suppress = "suppress"; }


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
            new StateDef(() => new PowderedState(), true),
            new StateDef(() => new LocalsState(null), false),
            new StateDef(() => new PoolsState(), false),
            new StateDef(() => new OrderState(), false),
            new StateDef(() => new GuardState(), false),
            new StateDef(() => new CommandState(), false),
            new StateDef(() => new ChallengedState(Battle.HeroId), false),
            new StateDef(() => new AllyPlacedState(0), false),
            new StateDef(() => new AimState(), false),
            new StateDef(() => new LookedState(), false),
            new StateDef(() => new CalledState(), false),
            new StateDef(() => new StruckState(), false),
            new StateDef(() => new PinnedState(), false),
            new StateDef(() => new ReckonState(0), false),
            new StateDef(() => new OwnGearState(0, 0), false),
            new StateDef(() => new AllyTurnState(), false),
            new StateDef(() => new AllyPlanState(), false),
            new StateDef(() => new AllyPacksState(), false),
            new StateDef(() => new AllyItemState(0), false),
            new StateDef(() => new AllyStaysState(), false),
            new StateDef(() => new SantaHatState(), false),
            new StateDef(() => new HookedState(Battle.HeroId), false),
            new StateDef(() => new NonShotState(), false),
            new StateDef(() => new SkillUsesState(), false),
            new StateDef(AttackBreakState.Empty, false),
            new StateDef(() => new GunStatesState(), false),
            new StateDef(() => new RoomClearedState(), false),
            new StateDef(() => new ClearSaidState(), false),
            new StateDef(() => new RoomRulesState(), false),
            new StateDef(() => new LockedBoxState(), false),
            new StateDef(() => new SceneMarksState(), false),
            new StateDef(() => new AlertSpillState(0), false),
            new StateDef(StrodeState.Empty, false),
            new StateDef(() => new FearState(0, 0), false),
            new StateDef(() => new LinkedState(), false),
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
