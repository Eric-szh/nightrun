using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

namespace NightRun.Rules
{
    using Row = Dictionary<string, object>;
    using static NightRun.Rules.FieldRead;


    internal static class PonderFields
    {

        internal static readonly string[] Groups = { "armor", "shooting", "guns", "melee", "foes", "stealth", "controls" };
        private static readonly AmmoKind[] AmmoKinds = (AmmoKind[])Enum.GetValues(typeof(AmmoKind));


        private static readonly Dictionary<string, string[]> Tags = new Dictionary<string, string[]>(StringComparer.Ordinal)
        {
            { "item", null }, { "gun_class", GunClassDef.Names }, { "ammo", ModStats.RoundNames }, { "kind", new[] { "gun", "armor", "melee", "ammo" } },
            { "button", null }, { "foe", null }, { "card", null }, { "state", null }, { "cell", new[] { "box", "door", "wall" } }, { "bar", new[] { "alert", "ap" } },
        };
        internal const string Intent = "intent";


        private static readonly string[] Parts = { "guard", "eff", "dur", "hp", "armor", "ammo" };
        private static readonly string[] Places = new[] { "ap", "hand", "hand.mag", "hand.ammo", "hand.spare", "hand.recoil", "hand.mode", "button:reload", "button:ammo", "button:mode" }.Concat(ModStats.RoundNames.Select(x => "menu:" + x)).ToArray();

        private static readonly FieldTable<PonderDef> Table = new FieldTable<PonderDef>(
            FieldRows<PonderDef>.Must("title", "标题，字表键", "Localization key of the title", (d, v) => Text(v, x => d.Title = x)),
            FieldRows<PonderDef>.Opt("group", "手册“思索”一章里归哪一类：" + string.Join("、", Groups) + "，或你自己的字表键；不写归到你的模组那一类", "Section in the handbook's Ponder chapter: " + string.Join(", ", Groups) + ", or your own localization key; your mod's own section if left out", (d, v) => Text(v, x => d.Group = x)),
            FieldRows<PonderDef>.Opt("on", "指着什么会开它，一串：item:物品 ID、gun_class:类别、ammo:弹种、kind:gun（armor、melee、ammo）、button:按钮、foe:敌人、intent、card:意图卡、state:状态、cell:box（door、wall）、bar:alert（ap）。不写就只在手册里有",
                "What opens it when pointed at, a list: item:item ID, gun_class:class, ammo:round, kind:gun (armor, melee, ammo), button:button, foe:enemy, intent, card:intent card, state:state, cell:box (door, wall), bar:alert (ap). Only in the handbook if left out", On),
            FieldRows<PonderDef>.Opt("order", "同一样东西有好几段时，小的在前；不写照登记先后", "Lower comes first when one thing has several; registration order if left out", (d, v) => Int(v, 0, 9999, n => d.Order = n)),
            FieldRows<PonderDef>.Key("map", "小房间，一串字，画法和地点的房间一样，不画人，P 正好一个，最多 7 格宽、3 格高；不写是空地", "A small room, a list of strings drawn like site rooms, no people, exactly one P, at most 7 wide and 3 high; an empty floor if left out", Map),
            FieldRows<PonderDef>.Key("you", "主角拿什么，一个字典，见 you.；不写是空手", "What the hero carries, a dictionary, see you.; empty hands if left out", (d, v) => Side(d, d.Hero, You, v, "you.")),
            FieldRows<PonderDef>.Key("foes", "场上的人，名字 → 一个字典，见 foes.；不写是一个没穿甲的小偷，名字叫 foe", "People in the room, name → a dictionary, see foes.; one unarmored thief named foe if left out", Foes),
            FieldRows<PonderDef>.Must("steps", "一步一步，一串字典，见 steps.", "Step by step, a list of dictionaries, see steps.", Steps));

        private static readonly FieldTable<PonderSide> You = new FieldTable<PonderSide>(
            FieldRows<PonderSide>.Key("gun", "枪的物品 ID", "Item ID of the gun", (s, v) => Text(v, x => s.Gun = x)),
            FieldRows<PonderSide>.Key("ammo", "弹匣里装的弹种：" + string.Join("、", ModStats.RoundNames) + "；不写是普通弹", "Rounds in the magazine: " + string.Join(", ", ModStats.RoundNames) + "; standard if left out", (s, v) => Pick(v, ModStats.RoundNames, AmmoKinds, x => s.Ammo = x)),
            FieldRows<PonderSide>.Key("loaded", "弹匣里几发，不写是满的", "Rounds in the magazine, full if left out", (s, v) => Int(v, 0, GunFields.MaxShots, n => s.Loaded = n)),
            FieldRows<PonderSide>.Key("spare", "备弹，弹种 → 几发的一张表，不写没有", "Spare rounds, a table of round → count, none if left out", Spare),
            FieldRows<PonderSide>.Key("mode", "射击模式：长夜的名字（Single、Burst、Sweep、Triple、Band），或你登过的 id；不写照枪", "Fire mode: one of the game's (Single, Burst, Sweep, Triple, Band) or an id you registered; the gun's own if left out", (s, v) => Text(v, x => s.Mode = x)),
            FieldRows<PonderSide>.Key("melee", "近战武器的物品 ID", "Item ID of a melee weapon", (s, v) => Text(v, x => s.Melee = x)),
            Armor());

        private static readonly FieldTable<PonderSide> Foe = new FieldTable<PonderSide>(
            FieldRows<PonderSide>.Must("at", "站哪一格，{ x, y }", "Tile, { x, y }", (s, v) => Cell(v, c => s.At = c)),
            FieldRows<PonderSide>.Key("hp", "生命，不写照这种敌人", "HP, that enemy's own if left out", (s, v) => Int(v, 1, 9999, n => s.Hp = n)),
            FieldRows<PonderSide>.Key("look", "是哪一种敌人：布局里写的名字，或你登过的；不写是 thief", "Which enemy: a name used in layouts or one you registered; thief if left out", (s, v) => Text(v, x => s.Look = x)),
            Armor());

        private static AuthorField<PonderSide> Armor()
        {
            return FieldRows<PonderSide>.Key("armor", "穿的护甲，长夜的护甲物品 ID，一件或一串；不写没穿", "Armor worn, item IDs of the game's armor, one or a list; none if left out", (s, v) => (s.Armor = Names(v)) == null ? "要物品 ID，一个或一串" : null);
        }


        private sealed class Draft { internal PonderDef Of; internal PonderStep Step = new PonderStep(); internal int Kinds; }

        private static readonly FieldTable<Draft> Step = new FieldTable<Draft>(
            Verb("say", "出一句话，写字表键。字里 {s1.damage} 换成 as 叫 s1 的那一步算出来的数，{SweepMaxTargets} 这样单写一个配置名换成那项配置", "Show a line, a localization key. {s1.damage} becomes a number worked out by the step named s1; a config name alone, like {SweepMaxTargets}, becomes that setting",
                PonderKind.Say, (d, v) => Text(v, x => d.Step.What = x)),
            Verb("do", "真的做一下：" + string.Join("、", PonderMoves.Names) + "，或 button:你登的按钮", "Really do it: " + string.Join(", ", PonderMoves.Names) + ", or button:a button you registered", PonderKind.Do, (d, v) => Move(d, v)),
            Verb("click", "同 do，只收 " + string.Join("、", PonderMoves.Clickable) + "：先演假鼠标去点那个真按钮", "Like do, only " + string.Join(", ", PonderMoves.Clickable) + ": a mouse pointer is shown pressing the real button first", PonderKind.Do, (d, v) =>
            {
                d.Step.Click = true;
                return Array.IndexOf(PonderMoves.Clickable, v as string) < 0 ? "只收 " + string.Join("、", PonderMoves.Clickable) : Move(d, v);
            }),
            Verb("show", "谁落下来，写 foes 里的名字；写了 show 的人开头不在场，每次都是新的一个", "Who drops in, a name from foes; anyone with a show step starts off stage and is fresh every time", PonderKind.Show, Who),
            Verb("hide", "谁收走", "Who is taken away", PonderKind.Hide, Who),
            Verb("focus", "先放缩小的战斗画面亮出这一处，再放大", "Show a small battle screen with this part lit, then zoom in", PonderKind.Focus, Place),
            Verb("glow", "这一处闪一下框", "Flash a frame around this", PonderKind.Glow, Place),
            Verb("wait", "停几秒", "Wait this many seconds", PonderKind.Wait, (d, v) => Seconds(v, n => d.Step.Ms = n)),
            Key("at", "say 的线指着哪：you、foes 里的名字，后面能接 ." + string.Join("、.", Parts) + "；一格 { x, y }；或界面上的 " + string.Join("、", Places),
                "What the line of a say points at: you or a name from foes, optionally followed by ." + string.Join(", .", Parts) + "; a tile { x, y }; or on screen " + string.Join(", ", Places), (d, v) =>
                {
                    if (v is int[]) return Cell(v, c => d.Step.Cell = c);
                    return Spot(d.Of, v, x => d.Step.At = x);
                }),
            Key("sec", "say 停几秒，不写照字数算", "Seconds a say stays, by length if left out", (d, v) => Seconds(v, n => d.Step.Ms = n)),
            Key("to", "do 对谁，写 foes 里的名字", "Who the do is aimed at, a name from foes", (d, v) => Person(d.Of, v, x => d.Step.To = x)),
            Key("cell", "do 走到、冲到、按钮点的那一格，{ x, y }；冲锋不写就挑头一格", "Tile to walk to, charge to or press the button on, { x, y }; a charge picks the first one if left out", (d, v) => Cell(v, c => d.Step.Cell = c)),
            Key("times", "do 做几次，或 hurt（做到护甲挡不住）、down（做到他倒下）；弹匣空了、点不够了自己换弹、结束回合，每次都要打中（写了 want 照 want）", "How many times, or hurt (until armor no longer stops it all) or down (until they fall); reloads and ends turns on its own, every shot hits unless want says otherwise", Times),
            Key("want", "哪几发要中，1 中 0 不中，\"100100\"；不写不挑", "Which shots hit, 1 or 0, \"100100\"; not chosen if left out", (d, v) =>
            {
                var s = v as string;
                if (string.IsNullOrEmpty(s) || s.Trim('0', '1') != "") return "要 1 和 0 的一串字";
                d.Step.Want = s;
                return null;
            }),
            Key("rounds", "do 写 ammo 时换哪种弹：" + string.Join("、", ModStats.RoundNames), "Rounds to load when do is ammo: " + string.Join(", ", ModStats.RoundNames), (d, v) => Pick(v, ModStats.RoundNames, AmmoKinds, x => d.Step.Rounds = x)),
            Key("mode", "do 写 mode 时换哪一档，写法同 you.mode", "Fire mode to switch to when do is mode, same as you.mode", (d, v) => Text(v, x => d.Step.Mode = x)),
            Key("as", "给这一步起个名字，字里取数用", "Name this step so lines can use its numbers", (d, v) => Text(v, x => d.Step.As = x)),
            FieldRows<Draft>.Flag("off", "写真：不演，只为了字里取它的数", "true: not shown, only for its numbers", (d, x) => d.Step.Off = x),
            Key("slow", "do 的第一发停在他面前，后面几句说完才落", "The first shot hangs in front of the target until this many following lines are said", (d, v) => Int(v, 1, 9, n => d.Step.Slow = n)));

        private static AuthorField<Draft> Key(string name, string zh, string en, Func<Draft, object, string> read) { return FieldRows<Draft>.Key(name, zh, en, read); }
        private static AuthorField<Draft> Verb(string name, string zh, string en, PonderKind kind, Func<Draft, object, string> read)
        {
            return Key(name, zh, en, (d, v) => { d.Kinds++; d.Step.Kind = kind; return read(d, v); });
        }


        internal static Dictionary<string, string> Help()
        {
            Dictionary<string, string> d = Table.Help();
            You.Tell(d, "you.");
            Foe.Tell(d, "foes.");
            Step.Tell(d, "steps.");
            foreach (PonderNumber n in PonderNumbers.All) d["number." + n.Name] = n.Zh + " | " + n.En;
            return d;
        }


        internal static PonderDef Read(string source, string name, Row row)
        {
            var d = new PonderDef(source, name);
            if (!Table.Read(d, row ?? new Row(), FieldLog.Say(source, d.What))) return null;
            foreach (PonderSide f in d.Foes.Values)
                if (f.At.X < 0 || f.At.Y < 0 || f.At.Y >= d.Map.Length || f.At.X >= d.Map[0].Length || d.Map[f.At.Y][f.At.X] != '.') { ModRegistry.Say(d.What, "foes 有人站的格 " + f.At + " 不是空地，整条不收"); return null; }
            return d;
        }



        private static string On(PonderDef d, object v)
        {
            string[] l = Names(v);
            if (l == null) return "要一串字符串";
            foreach (string s in l)
            {
                if (s == Intent) continue;
                int at = s.IndexOf(':');
                string[] words;
                if (at <= 0 || at == s.Length - 1 || !Tags.TryGetValue(s.Substring(0, at), out words)) return "不认识 " + s;
                if (words != null && Array.IndexOf(words, s.Substring(at + 1)) < 0) return s.Substring(0, at) + ": 后面只收 " + string.Join("、", words);
            }
            d.On = l;
            return null;
        }

        private static string Map(PonderDef d, object v)
        {
            string[] map = null;
            string why = Texts(v, x => map = x);
            if (why != null) return why;
            int doors = 0;
            if (map.Length == 0 || map.Length > PonderDef.MostHigh || map[0].Length == 0 || map[0].Length > PonderDef.MostWide || !Array.TrueForAll(map, r => r.Length == map[0].Length)) return "要一样长的几行，最多 " + PonderDef.MostWide + " 格宽、" + PonderDef.MostHigh + " 格高";
            foreach (string r in map)
                foreach (char ch in r)
                {
                    SiteFields.MapChar c = SiteFields.CharOf(ch);
                    if (c == null || !c.Open || c.Person) return "“" + ch + "”不能画在这里";
                    if (ch == 'P') doors++;
                }
            if (doors != 1) return "P 要正好一个";
            d.Map = map;
            return null;
        }

        private static string Side(PonderDef d, PonderSide into, FieldTable<PonderSide> table, object v, string path)
        {
            var row = v as Row;
            if (row == null) return "要一张表";
            return table.Read(into, row, FieldLog.Say(d.Source, d.What), path) ? null : "里面有写错的";
        }

        private static string Foes(PonderDef d, object v)
        {
            var row = v as Row;
            if (row == null || row.Count == 0) return "要一张“名字 → 字典”的表";
            d.Foes.Clear();
            foreach (KeyValuePair<string, object> kv in row)
            {
                if (!SiteFields.Plain(kv.Key, false) || kv.Key == PonderDef.You || Array.Exists(Places, p => p.Split('.', ':')[0] == kv.Key)) return "名字 " + kv.Key + " 只收小写字母、数字、下划线，也不能是 you、ap、hand 这些";
                var f = new PonderSide();
                string why = Side(d, f, Foe, kv.Value, "foes." + kv.Key + ".");
                if (why != null) return kv.Key + " " + why;
                d.Foes[kv.Key] = f;
            }
            return null;
        }

        private static string Spare(PonderSide s, object v)
        {
            Row row = ModRegistry.Table(v);
            if (row == null) return "要一张“弹种 → 几发”的表";
            foreach (KeyValuePair<string, object> kv in row)
            {
                int kind = Array.IndexOf(ModStats.RoundNames, kv.Key);
                if (kind < 0) return "弹种只收 " + string.Join("、", ModStats.RoundNames);
                string why = Int(kv.Value, 0, 9999, n => s.Spare[kind] = n);
                if (why != null) return why;
            }
            return null;
        }

        private static string Steps(PonderDef d, object v)
        {
            var rows = v is string || v is IDictionary ? null : v as IEnumerable;
            if (rows == null) return "要一串字典";
            var l = new List<PonderStep>();
            var names = new HashSet<string>(StringComparer.Ordinal);
            FieldLog log = FieldLog.Say(d.Source, d.What);
            foreach (object o in rows)
            {
                string here = "steps[" + l.Count + "]";
                var row = o as Row;
                var draft = new Draft { Of = d };
                if (row == null) return here + " 要一张表";
                if (!Step.Read(draft, row, log, here + ".")) return here + " 有写错的";
                PonderStep s = draft.Step;
                if (draft.Kinds != 1) return here + " 要正好写 say、do、click、show、hide、focus、glow、wait 里的一样";
                if (s.Kind == PonderKind.Do && PonderMoves.Of(s.What).Aimed && s.To == null) return here + " 的 " + s.What + " 要写 to";
                if (s.As != null && !names.Add(s.As)) return here + " 的 as 和前面重名";
                l.Add(s);
            }
            if (l.Count == 0) return "一步都没有";
            d.Steps = l.ToArray();
            return null;
        }

        private static string Move(Draft d, object v)
        {
            var s = v as string;
            if (s == null || PonderMoves.Of(s) == null) return "不认识这个动作";
            d.Step.What = s.StartsWith(PonderMoves.Button, StringComparison.Ordinal) ? PonderMoves.Button + AllyDef.Full(d.Of.Source, s.Substring(PonderMoves.Button.Length)) : s;
            return null;
        }

        private static string Times(Draft d, object v)
        {
            d.Step.Repeats = true;
            if (v is string) return Pick(v, new[] { "hurt", "down" }, new[] { PonderUntil.Hurt, PonderUntil.Down }, x => d.Step.Until = x);
            return Int(v, 1, PonderStage.MostTimes, n => d.Step.Times = n);
        }

        private static string Who(Draft d, object v)
        {
            return Person(d.Of, v, x => d.Step.What = x);
        }

        private static string Person(PonderDef d, object v, Action<string> put)
        {
            var s = v as string;
            if (s == null || !d.Foes.ContainsKey(s)) return "要 foes 里的名字";
            put(s);
            return null;
        }

        private static string Place(Draft d, object v) { return Spot(d.Of, v, x => d.Step.What = x); }

        private static string Spot(PonderDef d, object v, Action<string> put)
        {
            var s = v as string;
            if (s == null) return "要一处的名字";
            int dot = s.IndexOf('.');
            bool on = Array.IndexOf(Places, s) >= 0 || (dot < 0 ? d.Knows(s) : d.Knows(s.Substring(0, dot)) && Array.IndexOf(Parts, s.Substring(dot + 1)) >= 0);
            if (!on) return "没有这一处";
            put(s);
            return null;
        }

        private static string Cell(object v, Action<Pos> put)
        {
            var c = v as int[];
            if (c == null || c.Length != 2) return "要两个整数 { x, y }";
            put(new Pos(c[0], c[1]));
            return null;
        }


        private static string Seconds(object v, Action<int> put)
        {
            double sec = v is int ? (int)v : v is float ? (float)v : v is double ? (double)v : -1;
            if (!(sec > 0 && sec <= 60)) return "要大于 0、最多 60 的秒数";
            put((int)Math.Round(sec * 1000));
            return null;
        }
    }
}
