using System;
using System.Collections.Generic;

namespace NightRun.Rules
{
    using static NightRun.Rules.FieldRows<NightRun.Rules.SiteDraft>;


    public static partial class SiteFields
    {

        private static readonly Action<SiteDraft, object, string> ByDialog = (d, v, at) => { };

        internal static readonly SiteSection Choice = Sec("choices", "一个选项", "One choice",
            Must("text", "", "按钮上的字，字表键；带数的写 new object[] { 键, 数 }", "The text on the button, a localization key; with numbers, new object[] { key, number }", ByDialog),
            Opt("pays", "", "好处或代价，写在按钮的字后面；不写就没有", "The reward or cost, shown after the button text; none if left out", ByDialog),
            Opt("can", "", "假，选不了的原因（字表键），或者函数 Func<Dictionary<string, object>, string>：玩家走到了再问，选不了就交回原因，能选交回 null。不写就是能选", "False, the reason it cannot be chosen (a localization key), or a Func<Dictionary<string, object>, string> asked when the player gets there: return the reason, or null if it can be chosen. Always available if left out", ByDialog),
            Opt("act", "", "函数 Action<Dictionary<string, object>>：选了以后叫一次，能做的和 arrive 一样。不写就是什么都不做", "An Action<Dictionary<string, object>>: called once when chosen, can do everything arrive can. Nothing happens if left out", ByDialog));

        internal static readonly SiteSection Event = Sec("event", "一件路上的事", "One event",
            Must("source", "", "你的模组 id，照 manifest.xml 里的原样写", "Your mod id, exactly as in manifest.xml", (d, v, at) => Text(d, v, at, x => d.Event.Source = x)),
            Opt("sites", "", "在哪些地点出，地点 id 一串，长夜的、别的模组的都行；不写就是所有放了事件站的地点", "Which sites it can appear at, a list of site ids, from The Long Night or any mod; every site with event stations if left out", (d, v, at) => Texts(d, v, at, x => d.Event.Sites = x)),
            Opt("weight", "", "多常见，1 到 1000，不写是 1；和这个地点别的事比着抽", "How common it is, 1 to 1000, default 1; weighed against the other events at the site", (d, v, at) => Int(d, v, at, 1, 1000, x => d.Event.Weight = x)),
            Opt("when", "", "函数 Func<Dictionary<string, object>, bool>：出发时问一次，这一趟出不出得来；拿到的值和 depart 一样。不写就是出得来", "A Func<Dictionary<string, object>, bool>: asked once on departure, whether it can appear on this trip; gets the same values as depart. Always possible if left out",
                (d, v, at) => Fn<Func<Dictionary<string, object>, bool>>(d, v, at, x => d.Event.When = x)),
            Opt("still", "", "函数 Func<Dictionary<string, object>, bool>：玩家走到了再问，还成不成立，不成立就换下一件；拿到的值和 arrive 一样。不写就是成立", "A Func<Dictionary<string, object>, bool>: asked when the player gets there, whether it still holds, otherwise the next event takes its place; gets the same values as arrive. Always holds if left out",
                (d, v, at) => Fn<Func<Dictionary<string, object>, bool>>(d, v, at, x => d.Event.Still = x)),
            Opt("look", "", "立绘：你模组的一张图，或者原版顾客立绘的名字，比如 maleScav1", "The portrait: an image of your mod, or the name of a base game customer portrait such as maleScav1", ByDialog),
            Opt("who", "", "说话的人叫什么，字表键", "Name of the speaker, a localization key", ByDialog),
            Must("lines", "", "说的话，字表键一串，一句一页", "What is said, a list of localization keys, one page each", ByDialog),
            Must("choices", "", "选项，一个一个字典，1 到 5 个；末尾总会多一个“离开”", "The choices, one dictionary each, 1 to 5; a \"Leave\" is always added at the end", (d, v, at) =>
            {
                List<KeyValuePair<string, Dictionary<string, object>>> rows = Rows(d, v, at);
                foreach (KeyValuePair<string, Dictionary<string, object>> r in rows) Choice.Read(d, r.Value, r.Key + ".");
                if (rows.Count == 0) d.Fail(at + "：至少一个选项");
            }));

        private static void Fn<T>(SiteDraft d, object v, string at, Action<T> put) where T : class
        {
            var f = v as T;
            if (f == null) d.Fail(at + "：函数的类型不对，看 event_fields 里写的"); else put(f);
        }


        internal static Dictionary<string, string> EventHelp()
        {
            Dictionary<string, string> d = Event.Help();
            Choice.Tell(d, "choices.");
            return d;
        }


        internal static SiteEvent ReadEvent(string id, Dictionary<string, object> row, List<string> bad, List<string> notes)
        {
            var d = new SiteDraft { Event = new SiteEvent { Id = id } };
            Event.Read(d, row, "");
            if (d.Bad.Count == 0) d.Event.Talk = DialogDef.Read(d.Event.Source, row, d.Fail, true);
            bad.AddRange(d.Bad);
            notes.AddRange(d.Notes);
            return bad.Count == 0 ? d.Event : null;
        }
    }
}
