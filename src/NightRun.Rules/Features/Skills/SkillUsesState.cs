using System.Collections.Generic;

namespace NightRun.Rules
{

    public sealed class SkillUsesState : UnitState
    {

        private Dictionary<int, int> _times = new Dictionary<int, int>();

        public override string Id { get { return "skill_uses"; } }
        public override Ends Ends { get { return Ends.Round; } }
        public override bool Blank { get { return _times.Count == 0; } }
        public override BattleState Copy() { return new SkillUsesState { _times = new Dictionary<int, int>(_times) }; }
        public override void Visit(RecVisitor v) { _times = v.IMap("times", _times) ?? new Dictionary<int, int>(); }


        internal static int Extra(RulesConfig c, Unit u, ActionType t)
        {
            SkillUsesState s = u.State<SkillUsesState>();
            int n;
            return s != null && s._times.TryGetValue((int)t, out n) ? n * c.SkillRepeatStamina : 0;
        }


        public static void Count(Unit u, ActionType t)
        {
            if (u.State<SkillUsesState>() == null) u.States.Put(new SkillUsesState());
            SkillUsesState s = u.State<SkillUsesState>();
            int n;
            s._times.TryGetValue((int)t, out n);
            s._times[(int)t] = n + 1;
        }
    }
}
