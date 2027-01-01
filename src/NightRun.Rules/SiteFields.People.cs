using System;
using System.Collections.Generic;

namespace NightRun.Rules
{
    using static NightRun.Rules.FieldRows<NightRun.Rules.SiteDraft>;


    public static partial class SiteFields
    {
        internal static readonly SiteSection Person = Sec("person", "一个站上的人", "One person",
            Must("source", "", "你的模组 id，照 manifest.xml 里的原样写", "Your mod id, exactly as in manifest.xml", (d, v, at) => { }),
            Must("group", "", "属于哪一组：站上的 people、布局的 people_at 照组名找人", "Which group: people on a station and people_at in a layout find people by group name", (d, v, at) => Text(d, v, at, x => d.Person.Group = x)),
            Must("name", "", "名字，字表键", "Name, a localization key", (d, v, at) => Text(d, v, at, x => d.Person.NameKey = x)),
            Must("enemy", "", "动起手来是哪一种敌人：长夜敌人的名字（登记敌人时 like 能写的那些，老鼠不行），或你自己登记的敌人 id。态度不管写了什么都当不敌对", "Which enemy he fights as: an enemy name of The Long Night (as in like when registering an enemy, not rats) or an enemy id you registered yourself. He is always neutral, whatever that enemy's attitude", (d, v, at) => Text(d, v, at, x => ReadEnemy(d, x, at))),
            Must("hello", "", "这一趟头一次点他说的话：字表键、[键, 数…]、一串，或者函数 Func<Dictionary<string, object>, object> 交回这样的", "What he says the first time you click him on a trip: a localization key, [key, numbers...], a list of them, or a Func<Dictionary<string, object>, object> returning one", (d, v, at) => d.Person.Hello = v),
            Opt("again", "", "同一趟再点他说的话，写法一样；不写照 hello", "What he says when clicked again on the same trip, same format; hello if left out", (d, v, at) => d.Person.Again = v),
            Opt("refuse", "", "函数 Func<Dictionary<string, object>, object>：交回一句话（写法同 hello）就是不搭理你，一个按钮都不出；交回 null 照常", "A Func<Dictionary<string, object>, object>: return a line (same format as hello) and he only says that, with no buttons; null as usual",
                (d, v, at) => Fn<Func<Dictionary<string, object>, object>>(d, v, at, x => d.Person.Refuse = x)),
            Opt("trade", "", "和他买卖：一个字典，写法同 open_trade（name、who、look 不写就用他自己的），另外能写 text（按钮上的字，不写是“交易”）；或者函数 Func<Dictionary<string, object>, object>，每次点他时叫，交回这样一个字典，交回 null 就没有这个按钮", "Trade with him: a dictionary with the parameters of open_trade (name, who and look default to his own), plus text (words on the button, Trade if left out); or a Func<Dictionary<string, object>, object> called on every click that returns one, null for no button", (d, v, at) => d.Person.Trade = ReadCounterOf(d, v, at, true)),
            Opt("swap", "", "拿东西和他换：写法同 trade，里面照 open_handover 写，另外能写 times（一趟换几次，不写是 1）；按钮不写 text 是“交换”", "Swap goods with him: same as trade, with the parameters of open_handover, plus times (how many swaps per trip, default 1); the button says Swap without text", (d, v, at) => d.Person.Swap = ReadCounterOf(d, v, at, false)),
            Opt("options", "", "对话框里的按钮，一个一个字典，最多 5 个，写法同 register_event 的 choices，另外能写 first（写真：排在“交易”“交换”前面）；或者函数 Func<Dictionary<string, object>, object>，每次点他时叫，交回一串这样的字典，交回 null 就没有", "Buttons in the dialog, one dictionary each, at most 5, same format as choices in register_event, plus first (true puts it before Trade and Swap); or a Func<Dictionary<string, object>, object> called on every click that returns a list of them, null for none", (d, v, at) =>
            {
                if (v is Func<Dictionary<string, object>, object>) return;
                foreach (KeyValuePair<string, Dictionary<string, object>> r in Rows(d, v, at)) Choice.Read(d, WithoutFirst(r.Value), r.Key + ".");
            }),
            Opt("look", "", "立绘：你模组的一张图，或者原版顾客立绘的名字，比如 maleScav1", "The portrait: an image of your mod, or the name of a base game customer portrait such as maleScav1", (d, v, at) => Text(d, v, at, x => d.Person.Look = x)),
            Opt("piece", "", "战场上的图，写成 \"模组 id:图名\"，放在你模组的 Textures/Items 里；不写照 enemy 的样子", "Battle picture as \"mod_id:picture\", from Textures/Items in your mod; looks like enemy if left out", (d, v, at) => Text(d, v, at, x => d.Person.Piece = x)),
            Opt("body", "", "会动的人，写法同 register_enemy 的 body；写了就不看 piece。不写照 enemy 的", "An animated figure, same format as body in register_enemy; piece is then ignored. Follows enemy if left out",
                (d, v, at) => { string why = FigureBook.ReadBody(v, x => d.Person.Body = x); if (why != null) d.Fail(at + "：" + why + FieldLog.Got(v)); }),
            Opt("sites", "", "在哪些地点来，地点 id 一串；不写就是哪里都来", "Which sites he can come to, a list of site ids; every site if left out", (d, v, at) => Texts(d, v, at, x => d.Person.Sites = x)),
            Opt("jobs_a_trip", "", "一趟里替他交得了几件委托，1 到 10，不写是 1；交够了这一趟不再开口", "How many jobs can be handed in to him per trip, 1 to 10, default 1; after that he offers no more on this trip", (d, v, at) => Int(d, v, at, 1, 10, x => d.Person.JobsATrip = x)),
            Opt("weight", "", "多常见，1 到 1000，不写是 1；和同一组别的人比着抽", "How common he is, 1 to 1000, default 1; weighed against others of the group", (d, v, at) => Int(d, v, at, 1, 1000, x => d.Person.Weight = x)),
            Flag("always", "", "写真：这一组来人时他固定在，不占站上写的那个数；不写是假", "true: he is always there when his group comes, on top of the number on the station; default false", (d, x) => d.Person.Always = x),
            Opt("when", "", "函数 Func<Dictionary<string, object>, bool>：出发时问一次，这一趟来不来；拿到的值和 depart 一样。不写就是来", "A Func<Dictionary<string, object>, bool>: asked once on departure, whether he can come on this trip; gets the same values as depart. Always if left out",
                (d, v, at) => Fn<Func<Dictionary<string, object>, bool>>(d, v, at, x => d.Person.When = x)));


        private static Dictionary<string, object> WithoutFirst(Dictionary<string, object> row)
        {
            object v;
            if (!row.TryGetValue("first", out v) || !(v is bool)) return row;
            var d = new Dictionary<string, object>(row);
            d.Remove("first");
            return d;
        }


        internal static Dictionary<string, string> PersonHelp()
        {
            Dictionary<string, string> d = Person.Help();
            Choice.Tell(d, "options.");
            return d;
        }



        private static bool RowOrAsk(SiteDraft d, object v, string at)
        {
            bool ok = v is Dictionary<string, object> || v is Func<Dictionary<string, object>, object>;
            if (!ok) d.Fail(at + "：要一个字典，或 Func<Dictionary<string, object>, object>");
            return ok;
        }

        private static object ReadCounterOf(SiteDraft d, object v, string at, bool trade)
        {
            var row = v as Dictionary<string, object>;
            if (RowOrAsk(d, v, at) && row != null) d.Person.ReadCounter(row, trade, null, why => d.Fail(at + "：" + why));
            return v;
        }

        private static void ReadEnemy(SiteDraft d, string name, string at)
        {
            MapFoe own = MapFoes.Named(name);
            AuthorFoe theirs = ModFoes.Of(name);
            if (own != null ? !own.Copy || own.Def.Pest : theirs == null || theirs.Source != d.Person.Source || theirs.Like.Def.Pest)
                d.Fail(at + "：要长夜敌人的名字（老鼠、只许放在难关房的不行），或你自己登记、收下了的敌人 id，给的是 " + Show(name));
            else d.Person.Foe = AuthorFoe.Neutral(d.Person.Id, d.Person.Source, own, theirs);
        }


        internal static SitePerson ReadPerson(string id, Dictionary<string, object> row, List<string> bad, List<string> notes)
        {
            var d = new SiteDraft { Person = new SitePerson(id, (string)row["source"]) };
            SitePerson p = d.Person;
            Person.Read(d, row, "");
            if (ModFoes.Of(id) != null) d.Fail("id：和你登记的敌人 " + id + " 重名");
            if (d.Bad.Count == 0)
            {
                p.Foe.NameKey = p.NameKey;
                p.Foe.Picture = p.Piece ?? p.Foe.Picture;
                p.Foe.Body = p.Body ?? (p.Piece == null ? p.Foe.Body : null);
                object options;
                row.TryGetValue("options", out options);
                p.Options = new Dictionary<string, object> { { "who", p.NameKey }, { "look", p.Look }, { "choices", options } };
                foreach (object line in new[] { p.Hello, p.Again })
                    if (line != null) DialogDef.Read(p.Source, new Dictionary<string, object>(p.Options) { ["lines"] = line is Delegate ? "x" : line, ["choices"] = options is Delegate ? null : options }, d.Fail, true);
                foreach (object line in new[] { p.Hello, p.Again })
                    if (line is Delegate && !(line is Func<Dictionary<string, object>, object>)) d.Fail("hello、again：函数的类型不对，看 person_fields 里写的");
            }
            bad.AddRange(d.Bad);
            notes.AddRange(d.Notes);
            return bad.Count == 0 ? p : null;
        }


        private static void ReadAsks(SiteDraft d, object v, string at)
        {
            var l = new List<PeopleAsk>();
            Counts(d, v, at, 0, (g, n) => { if (n > StandingPeople.Most) d.Fail(at + "." + g + "：最多 " + StandingPeople.Most); l.Add(new PeopleAsk { Group = g, N = n }); });
            if (!d.Own) l.Sort((a, b) => string.CompareOrdinal(a.Group, b.Group));
            if (l.Count > 0) d.Station.People = l.ToArray();
        }


        private static void ReadSpots(SiteDraft d, object v, string at)
        {
            Dictionary<string, object> rows = Row(d, v, at);
            if (rows == null) return;
            foreach (KeyValuePair<string, object> kv in rows)
                Ints(d, kv.Value, at + "." + kv.Key, 2, a => d.LayoutPeople.Add(new PeopleSpots { Group = kv.Key, At = Array.ConvertAll(a, p => new Pos(p[0], p[1])) }));
        }

        private static void CheckSpots(SiteDraft d, string at)
        {
            var used = new HashSet<Pos>();
            foreach (PeopleSpots s in d.LayoutPeople)
                foreach (Pos p in s.At)
                    if (p.Y < 0 || p.Y >= d.LayoutMap.Length || p.X < 0 || p.X >= d.LayoutMap[p.Y].Length || d.LayoutMap[p.Y][p.X] != '.' || !used.Add(p)
                        || d.LayoutGround.Exists(g => g.Pos == p))
                        d.Fail(at + ".people_at." + s.Group + "：(" + p.X + "," + p.Y + ") 要是空地，一格只标一次");
        }
    }
}
