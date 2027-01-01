using System;
using System.Collections.Generic;

namespace NightRun.Rules
{
    using Row = Dictionary<string, object>;


    public sealed class DialogChoice
    {
        public readonly AllyText Text;

        public AllyText Pays { get; internal set; }

        public bool Can { get; internal set; } = true;
        public AllyText Why { get; internal set; }

        internal Func<Row, string> Ask;
        public bool Broken { get; internal set; }

        internal Action<Row> Act;

        public bool Ends { get; private set; }

        internal DialogChoice(AllyText text) { Text = text; }
        internal static DialogChoice End() { return new DialogChoice(new AllyText("nightrun.battle.btn_leave", new object[0])) { Ends = true }; }
    }





    public sealed class DialogDef : TalkDef
    {

        internal const int MostChoices = 5;


        public readonly List<DialogChoice> Choices = new List<DialogChoice>();

        internal override Action<Row>[] Acts { get { return Choices.ConvertAll(c => c.Act).ToArray(); } }

        private DialogDef(string source) : base(source) { }
        private DialogDef(DialogDef same) : base(same) { }


        internal static DialogDef Read(string source, Row a, Action<string> say, bool later = false)
        {
            var d = new DialogDef(source);
            string why = d.ReadHead(a);
            if (why != null) return Bad(say, why);
            List<object> all = Many(a, "choices", out why);
            if (all == null) return Bad(say, why);
            foreach (object o in all)
            {
                DialogChoice c = Choice(o as Row, later, out why);
                if (c == null) return Bad(say, "choices 里第 " + (d.Choices.Count + 1) + " 个：" + why);
                d.Choices.Add(c);
            }
            if (d.Choices.Count > MostChoices) return Bad(say, "choices 最多 " + MostChoices + " 个");
            if (!later && !d.Choices.Exists(c => c.Can)) d.Choices.Add(DialogChoice.End());
            return d;
        }




        internal DialogDef Asked(Func<int, Func<Row, string>, AskedCan> ask)
        {
            var d = new DialogDef(this);
            foreach (DialogChoice c in Choices)
            {
                var n = new DialogChoice(c.Text) { Pays = c.Pays, Can = c.Can, Why = c.Why, Act = c.Act };
                if (c.Ask != null)
                {
                    AskedCan got = ask(d.Choices.Count, c.Ask);
                    n.Broken = got.Broken;
                    n.Can = !got.Broken && string.IsNullOrEmpty(got.Why);
                    if (!string.IsNullOrEmpty(got.Why)) n.Why = new AllyText(got.Why, new object[0]);
                }
                d.Choices.Add(n);
            }
            d.Choices.Add(DialogChoice.End());
            return d;
        }

        internal struct AskedCan { internal bool Broken; internal string Why; }

        private static DialogDef Bad(Action<string> say, string why) { say(why); return null; }

        private static DialogChoice Choice(Row r, bool later, out string why)
        {
            object v;
            why = "要一张表";
            if (r == null) return null;
            why = "text 要字表键，或 [字表键, 数…]";
            AllyText text = r.TryGetValue("text", out v) ? AllyFields.ButtonLine(v) : null;
            if (text == null) return null;
            var c = new DialogChoice(text);
            why = "pays 要字表键，或 [字表键, 数…]";
            if (r.TryGetValue("pays", out v) && v != null && (c.Pays = AllyFields.ButtonLine(v)) == null) return null;
            why = "can 要真假，或选不了的原因（字表键）" + (later ? "，或 Func<Dictionary<string, object>, string>" : "");
            if (r.TryGetValue("can", out v) && v != null && (!later || (c.Ask = v as Func<Row, string>) == null))
            {
                c.Can = v is bool && (bool)v;
                if (!(v is bool) && (c.Why = AllyFields.Line(v)) == null) return null;
            }
            why = "act 要 Action<Dictionary<string, object>>";
            if (r.TryGetValue("act", out v) && v != null && (c.Act = v as Action<Row>) == null) return null;
            return c;
        }
    }


    public sealed class BattleTalk
    {
        public readonly TalkDef Def;
        internal readonly ActDef[] Acts;

        internal BattleTalk(TalkDef def, int no, int tell)
        {
            Def = def;
            Action<Row>[] acts = def.Acts;
            Acts = new ActDef[acts.Length];
            for (int i = 0; i < acts.Length; i++)
                if (acts[i] != null) Acts[i] = new ActDef(def.Source, "show_dialog#" + no + "." + i, acts[i]) { Kinds = new[] { AllyRules.Any }, TalkOf = tell, Person = def.Person, With = def.With };
        }


        public BattleAction? Pick(Battle b, int i) { return Acts[i] == null ? (BattleAction?)null : BattleAction.Registered(Acts[i].Id, b.Player.Id); }
    }


    public sealed class BattleTalks
    {
        private readonly List<BattleTalk> _all = new List<BattleTalk>();
        private int _shown;

        internal void Add(TalkDef d, int tell) { _all.Add(new BattleTalk(d, _all.Count, tell)); }

        public static BattleTalk Take(Battle b)
        {
            BattleTalks t = b.Running.Talks;
            return t != null && t._shown < t._all.Count ? t._all[t._shown++] : null;
        }


        public static bool Waiting(Battle b) { BattleTalks t = b.Running.Talks; return t != null && t._shown < t._all.Count; }

        internal ActDef ActOf(string id)
        {
            foreach (BattleTalk t in _all) foreach (ActDef d in t.Acts) if (d != null && d.Id == id) return d;
            return null;
        }
    }
}
