using System;
using System.Collections.Generic;

namespace NightRun.Rules
{
    using Row = Dictionary<string, object>;
    using static NightRun.Rules.FieldRows<NightRun.Rules.ChallengeButton>;
    using static NightRun.Rules.FieldRead;


    public sealed class ChallengeButton
    {
        public readonly string Source, Name;
        public string NameKey, DescKey;

        public string[] Sites;
        internal readonly Action<Row> Clicked;
        internal Action<Row> Changed, Closed;
        internal string What { get { return Source + " 的 " + Name; } }
        internal ChallengeButton(string source, string name, Action<Row> clicked) { Source = source; Name = name; Clicked = clicked; }
    }





    public static class ChallengeButtons
    {
        private static readonly FieldTable<ChallengeButton> Table = new FieldTable<ChallengeButton>(
            Must("name", "按钮上的字，字表键", "Text on the button, a localization key", (d, v) => Text(v, s => d.NameKey = s)),
            Key("sites", "在哪几个地点出现：地点 ID，一个或一串；不写是每个地点都有", "Which locations: a site ID or a list of them; every location if missing",
                (d, v) => { d.Sites = Names(v); return d.Sites != null ? null : "要地点 ID，或一串这样的"; }),
            Opt("desc", "说明框里的说明，字表键", "Description in the tooltip, a localization key", (d, v) => Text(v, s => d.DescKey = s)),
            Fn<Action<Row>>("changed", "玩家在窗口里换了难度时叫", "Called when the player switches difficulty in the window", Act, (d, f) => d.Changed = f),
            Fn<Action<Row>>("closed", "挑战窗口关了时叫，ctx 多一项 confirmed", "Called when the challenge window closes; ctx also has confirmed", Act, (d, f) => d.Closed = f));


        internal static Dictionary<string, string> Help() { return Table.Help(); }


        internal static ChallengeButton Read(string source, string name, Row row, Action<Row> clicked)
        {
            var d = new ChallengeButton(source, name, clicked);
            FieldLog log = FieldLog.Say(source, d.What);
            if (clicked == null) { log.Note("没给函数，不收"); return null; }
            return Table.Read(d, row ?? new Row(), log) ? d : null;
        }


        public static List<ChallengeButton> At(string site)
        {
            return ModRegistry.Listed(RegKinds.ChallengeButtons).FindAll(d => d.Sites == null || Array.IndexOf(d.Sites, site) >= 0);
        }


        public static void Click(ChallengeButton d, string site, RunDifficulty difficulty) { Call(d, "点击函数", d.Clicked, Facts(site, difficulty)); }


        public static void Changed(string site, RunDifficulty difficulty)
        {
            foreach (ChallengeButton d in At(site)) Call(d, "changed 函数", d.Changed, Facts(site, difficulty));
        }


        public static void Closed(string site, RunDifficulty difficulty, bool confirmed)
        {
            foreach (ChallengeButton d in At(site))
            {
                Row ctx = Facts(site, difficulty);
                ctx["confirmed"] = confirmed;
                Call(d, "closed 函数", d.Closed, ctx);
            }
        }

        private static Row Facts(string site, RunDifficulty difficulty)
        {
            return new Row { { "site", site }, { "difficulty", ModStats.Snake(difficulty.ToString()) } };
        }

        private static void Call(ChallengeButton d, string which, Action<Row> fn, Row ctx)
        {
            if (fn == null) return;
            try { fn(ctx); }
            catch (Exception e) { ModRegistry.Say(d.What, "挑战窗口按钮的 " + which + "出错：" + e.GetType().Name + ": " + e.Message); }
        }
    }
}
