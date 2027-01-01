using System;
using System.Collections.Generic;

namespace NightRun.Rules
{

    public sealed class AllyTurnState : RoomState
    {
        internal int At { get; private set; }

        internal int Roster { get; private set; }
        internal int Asked { get; private set; }

        internal bool Did { get; private set; }

        internal string Given { get; set; }

        public AllyTurnState() { }
        internal AllyTurnState(int at, int roster, int asked, bool did) { At = at; Roster = roster; Asked = asked; Did = did; }


        internal static void Pause(Battle b, AllyTurnState at) { b.States.Put(at); }


        internal static AllyTurnState Take(Battle b)
        {
            AllyTurnState at = b.States.Get<AllyTurnState>();
            if (at != null) b.States.Drop<AllyTurnState>();
            return at;
        }

        public override string Id { get { return "ally_turn"; } }
        public override Ends Ends { get { return Ends.Room; } }
        public override bool Blank { get { return Roster == 0; } }
        public override BattleState Copy() { return new AllyTurnState(At, Roster, Asked, Did) { Given = Given }; }
        public override void Visit(RecVisitor v)
        {
            At = v.I("At", At);
            Roster = v.I("Roster", Roster);
            Asked = v.I("Asked", Asked);
            Did = v.B("Did", Did);
            Given = v.S("Given", Given);
        }
    }


    public sealed class AllyPlanState : UnitState
    {
        private string _key;
        private int[] _args = new int[0];

        public AllyPlanState() { }
        internal AllyPlanState(AllyText t) { _key = t.Key; _args = Array.ConvertAll(t.Args, x => (int)x); }


        internal static void Show(Unit u, AllyText t)
        {
            if (t != null) u.States.Put(new AllyPlanState(t));
            else if (u.State<AllyPlanState>() != null) u.States.Drop<AllyPlanState>();
        }

        internal AllyText Text { get { return new AllyText(_key, Array.ConvertAll(_args, x => (object)x)); } }

        public override string Id { get { return "ally_plan"; } }
        public override Ends Ends { get { return Ends.Room; } }
        public override bool Blank { get { return string.IsNullOrEmpty(_key); } }
        public override BattleState Copy() { return new AllyPlanState { _key = _key, _args = (int[])_args.Clone() }; }
        public override void Visit(RecVisitor v)
        {
            _key = v.S("Key", _key);
            _args = v.IA("Args", _args) ?? new int[0];
        }
    }






    internal static class AllyTurns
    {
        internal const int Most = 20;

        private const float MostWait = 10f;

        internal static bool Waiting(Battle b) { return b.States.Get<AllyTurnState>() != null; }


        internal static void Run(BattleCtx c)
        {
            Battle b = c.B;
            if (!b.Guns.Mods.HasMinds) return;
            AllyTurnState at = AllyTurnState.Take(b);
            if (b.IsCopy) return;
            string given = at != null ? at.Given : null;
            if (at == null) { at = new AllyTurnState(0, b.Units.Count, 0, false); b.Running.AllyWaited = 0f; }
            bool did = at.Did;
            int asked = at.Asked;
            for (int i = at.At; i < at.Roster && !b.IsOver; i++, asked = 0)
            {
                if (!Go(b, b.Units[i], given, ref asked, ref did)) { given = null; continue; }
                AllyTurnState.Pause(b, new AllyTurnState(i, at.Roster, asked, did));
                c.Stop = true;
                return;
            }
            foreach (Unit u in b.Units) AllyPlanState.Show(u, null);
            if (did && !b.IsOver) b.Emit(EventType.AlliesActed, Battle.RoomUnit, 0, 0, b.RoomEventPos, b.RoomEventPos);
            if (c.Hostile != null) foreach (Unit u in b.Units) if (!u.IsAlly && u.Mood == Mood.Hostile) c.Hostile.Add(u.Id);
            c.Stop = b.IsOver;
        }


        private static bool Go(Battle b, Unit u, string given, ref int asked, ref bool did)
        {
            AllyDef d = AllyRules.Of(b, u);
            if (d == null || d.Brain == null) return false;
            while (!b.IsOver && Battle.InPlay(u) && !b.Guns.IsOff(d.BrainLine) && AllyRules.ControlOf(b, u) == AllyControl.Self)
            {
                AllyStep s;
                if (given != null) { s = AllyStep.Parse(given); given = null; }
                else
                {
                    AllyMind.Choices can = AllyMind.Read(b, d, u);
                    if (can.None) return false;
                    if (asked >= Most) { Say(b, d.What + "：一回合问满 " + Most + " 次，轮到下一个"); return false; }
                    CommandState may = b.States.Get<CommandState>();
                    FoeReply wait;

                    wait = null;
                    s = b.Doorway(u.Pos) && can.Moves.Count > 0 ? AllyMind.StepOff(b, d, u, can) : AllyMind.Ask(b, d, u, can, ++asked, may != null && may.MayWait, out wait);
                    if (wait != null) { b.Running.Waits = new List<FoeReply> { wait }; return true; }
                }
                if (s == null) return false;
                BattleAction a = s.For(u);
                string why = b.Quote(a).Why;
                int had = b.Events.Count;
                bool ok = why == null && b.ActFor(a);
                did |= ok || b.Events.Count > had;
                if (!ok)
                {
                    if (Battle.InPlay(u)) Say(b, d.What + "：" + s.Name + " 做不了（" + (why ?? "没做成") + "），轮到下一个", "（" + u.Id + " 号，第 " + b.Round + " 回合）");
                    return false;
                }
            }
            return false;
        }




        internal static int Seconds(Battle b, int wants) { return Math.Max(0, Math.Min(wants, (int)(MostWait - b.Running.AllyWaited))); }


        internal static BattleAction? Answer(Battle b, List<FoeReply> slots, bool giveUp, float waited)
        {
            foreach (FoeReply r in slots) if (!r.Answered && !giveUp) return null;
            b.Running.AllyWaited += Math.Max(0f, waited);
            Unit u = b.Units[b.States.Get<AllyTurnState>().At];
            AllyDef d = AllyRules.Of(b, u);
            AllyStep s = null;
            foreach (FoeReply r in slots)
            {
                object back;
                if (r.Take(out back)) s = AllyMind.ReadStep(b, d, u, back);
                else Say(b, r.What + "：没等到回复，这回合不动了");
            }
            b.Running.Waits = null;
            return BattleAction.FoesDecide(AllyStep.Write(s));
        }


        internal static void Resume(Battle b, string step)
        {
            b.States.Get<AllyTurnState>().Given = step ?? "";
            ((IActionHost)b).EndTurn();
        }




        internal static void Plans(Battle b)
        {
            if (!b.Guns.Mods.HasMinds || b.IsCopy || b.IsOver) return;
            for (int i = 0; i < b.Units.Count; i++)
            {
                Unit u = b.Units[i];
                AllyDef d = AllyRules.Of(b, u);
                if (d == null) continue;
                AllyText t = d.Plan != null && Battle.InPlay(u) && AllyRules.ControlOf(b, u) == AllyControl.Self ? AllyMind.Plan(b, d, u) : null;
                AllyPlanState.Show(u, t);
            }
        }


        internal static void Say(Battle b, string line, string tail = "")
        {
            HashSet<string> said = b.Running.CommandSaid ?? (b.Running.CommandSaid = new HashSet<string>(StringComparer.Ordinal));
            if (said.Add(line)) GunRegistry.Say("[友方] " + line + tail);
        }
    }
}
