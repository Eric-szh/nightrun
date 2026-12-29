using System;
using System.Collections.Generic;

namespace NightRun.Rules
{
    using Row = Dictionary<string, object>;


    public static partial class SiteFields
    {
        internal static readonly SiteSection Job = Sec("job", "一件委托", "One job",
            Must("source", "", "你的模组 id，照 manifest.xml 里的原样写", "Your mod id, exactly as in manifest.xml", (d, v, at) => { }),
            Must("who", "", "谁托：register_person 登记的人的 id，一个或一串；从在场的里面挑", "Who gives it: ids of people registered with register_person, one or a list; one who is present is picked", (d, v, at) =>
            {
                if (v is string) d.Job.Who = new[] { (string)v }; else Texts(d, v, at, x => d.Job.Who = x);
                if (d.Job.Who.Length == 0) d.Fail(at + "：至少写一个人");
            }),
            Must("name", "", "这件叫什么，字表键：他的对话框里那个按钮上的字", "What the job is called, a localization key: the words on the button in the dialog", (d, v, at) => JobLine(d, v, at, x => d.Job.Name = x)),
            Must("lines", "", "他说的话，一个字典：offer 开口托你、busy 手上还没办完、ready 来交差，各写一句或一串字表键；写了 wants 的不用 ready", "What is said, a dictionary: offer when asking you, busy while unfinished, ready when handing in, each a localization key or a list of them; no ready needed with wants", (d, v, at) =>
            {
                Row r = Row(d, v, at);
                if (r == null) return;
                object s;
                d.Job.Offer = r.TryGetValue("offer", out s) ? Homed(d.Job.Source, s) : null;
                d.Job.Busy = r.TryGetValue("busy", out s) ? Homed(d.Job.Source, s) : null;
                d.Job.Ready = r.TryGetValue("ready", out s) ? Homed(d.Job.Source, s) : null;
            }),
            Must("line", "", "路线图右栏那一行，字表键；{0} 是办到几，{1} 是要办几次", "The line in the route map's right column, a localization key; {0} is the progress, {1} the goal", (d, v, at) => Text(d, v, at, x => d.Job.Line = (string)Homed(d.Job.Source, x))),
            Must("reward", "", "函数 Action<Dictionary<string, object>>：交差时叫一次，给什么写在里面。能做的和当时的函数一样，另有 job（同 job_info）和 job_end(word, lines)：word 给这次收场记一个词，下次 hello 读得到；lines 是交差对话框里另写的几句（给的东西和钱自动列出）", "An Action<Dictionary<string, object>>: called once when handed in, and gives the reward. Can do what other functions can at that point, plus job (same as job_info) and job_end(word, lines): word keeps a note on how it ended for hello to read later; lines are extra lines in the hand-in dialog (items and money are listed by itself)",
                (d, v, at) => Fn<Action<Row>>(d, v, at, x => d.Job.Reward = x)),
            Opt("pay", "", "写在接下、交付按钮上的报酬，字表键，或 [键, 数…]；不写就没有", "The reward shown on the accept and hand-in buttons, a localization key or [key, numbers...]; none if left out", (d, v, at) => JobLine(d, v, at, x => d.Job.Pay = x)),
            Opt("goal", "", "要办几次，1 到 100，不写是 1；办成一次叫一次动作 job_step", "How many times it has to be done, 1 to 100, default 1; call the job_step action each time", (d, v, at) => Int(d, v, at, 1, SiteJobs.MostGoal, x => d.Job.Goal = x)),
            Opt("wants", "", "要东西的：一个字典，写法同 open_handover（who、look、lines 不写用他的），或者函数 Func<Dictionary<string, object>, object> 交回这样一个字典。写了就不用 goal、job_step，交成了就算办完", "For jobs that want goods: a dictionary with the parameters of open_handover (who, look and lines default to his), or a Func<Dictionary<string, object>, object> returning one. No goal or job_step then; handing the goods over completes it",
                (d, v, at) => { if (RowOrAsk(d, v, at)) d.Job.Wants = v; }),
            Opt("hand_in", "", "怎么交：back 回去找他（不写就是），now 办完当场交", "How it is handed in: back to go back to him (default), now for right when it is done", (d, v, at) => Word(d, v, at, x => d.Job.OnSpot = x == "now", new[] { "back", "now" })),
            Opt("weight", "", "多常见，1 到 1000，不写是 1；同一个人的几件比着抽", "How common it is, 1 to 1000, default 1; weighed against other jobs of the same person", (d, v, at) => Int(d, v, at, 1, 1000, x => d.Job.Weight = x)),
            Opt("when", "", "函数 Func<Dictionary<string, object>, bool>：出发时问一次，这一趟开不开口；拿到的值和 depart 一样。不写就是开口", "A Func<Dictionary<string, object>, bool>: asked once on departure, whether it can be offered on this trip; gets the same values as depart. Always if left out",
                (d, v, at) => Fn<Func<Row, bool>>(d, v, at, x => d.Job.When = x)),
            Opt("slot", "", "占不占挂着的位置，不写是占；全游戏一共 3 个", "Whether it takes a slot, default true; there are 3 in the whole game", (d, v, at) => Bool(d, v, at, x => d.Job.Slot = x)),
            Opt("extra", "", "写真：不算在今晚几个人开口里，人在、条件合就另外托；不写是假", "true: offered on top of tonight's number whenever the person is there and it fits; default false", (d, v, at) => Bool(d, v, at, x => d.Job.Extra = x)),
            Opt("taken", "", "函数 Action<Dictionary<string, object>>：接下时叫一次，比如借出工具", "An Action<Dictionary<string, object>>: called once when accepted, for example to lend a tool", (d, v, at) => Fn<Action<Row>>(d, v, at, x => d.Job.Taken = x)),
            Opt("dropped", "", "函数 Action<Dictionary<string, object>>：放弃时叫一次，比如收回工具", "An Action<Dictionary<string, object>>: called once when given up, for example to take the tool back", (d, v, at) => Fn<Action<Row>>(d, v, at, x => d.Job.Dropped = x)));


        internal static Dictionary<string, string> JobHelp()
        {
            var d = new Dictionary<string, string>(StringComparer.Ordinal);
            Tell(d, Job, "");
            return d;
        }


        internal static object Homed(string source, object v)
        {
            var s = v as string;
            if (s != null) return s.IndexOf(':') > 0 ? s : source + ":" + s;
            object[] many = AllyFields.Many(v);
            return many == null ? v : Array.ConvertAll(many, x => Homed(source, x));
        }

        private static void JobLine(SiteDraft d, object v, string at, Action<AllyText> put)
        {
            AllyText t = AllyFields.Line(Homed(d.Job.Source, v));
            if (t == null) d.Fail(at + "：要字表键，或 [字表键, 数…]"); else put(t);
        }

        internal static SiteJob ReadJob(string id, Dictionary<string, object> row, List<string> bad, List<string> notes)
        {
            var d = new SiteDraft { Job = new SiteJob { Id = id, Source = (string)row["source"] } };
            SiteJob j = d.Job;
            Job.Read(d, row, "");
            if (d.Bad.Count == 0)
            {
                foreach (string who in j.Who) if (StandingPeople.Of(who) == null) d.Note("who：现在没有登记过 " + who + " 这个人，他不在就没人托");
                foreach (object line in new[] { j.Offer, j.Busy, j.Wants != null ? j.Busy : j.Ready })
                    DialogDef.Read(j.Source, new Row { { "lines", line } }, why => d.Fail("lines 的 offer、busy、ready：" + why), true);
                var wants = j.Wants as Row;
                if (wants != null) new SitePerson(id, j.Source) { NameKey = j.Line }.ReadWants(j, wants, why => d.Fail("wants：" + why));
            }
            bad.AddRange(d.Bad);
            notes.AddRange(d.Notes);
            return bad.Count == 0 ? j : null;
        }
    }
}
