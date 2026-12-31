using System;
using System.Collections;
using System.Collections.Generic;

namespace NightRun.Rules
{
    using Row = Dictionary<string, object>;
    using static NightRun.Rules.FieldRows<NightRun.Rules.ActDef>;
    using static NightRun.Rules.FieldRead;





    internal static class ActFields
    {
        internal const int MostAp = 99, MostStamina = 999, MostRange = 99, MostNoise = 4;
        private const string AskedZh = "能写成函数，收 actor、hero、controlled、target、cell、dir、round、room、ap、stamina、look；同一个局面只问一次，只许看、不许改", AskedEn = "may be a function of actor, hero, controlled, target, cell, dir, round, room, ap, stamina and look; asked once per situation, read-only";

        private const string OnlyAsk = "要一个函数（" + AskAny + "）";

        private static readonly FieldTable<ActDef> Table = new FieldTable<ActDef>(
            Must("name", "名字，字表键", "Name, a localization key", (d, v) => Text(v, s => d.NameKey = s)),
            Opt("desc", "说明：字表键，或 [字表键, 数…]；" + AskedZh, "Description: a localization key, or [key, numbers...]; " + AskedEn,
                (d, v) => Value("desc", v, x => AllyFields.Line(x), false, "要字表键，或 [字表键, 数…]" + OrAsk, x => d.Desc = x)),
            Opt("icon", "按钮上的图；不写就写名字", "Button picture; the name is shown if missing", (d, v) => Text(v, s => d.Icon = s)),
            Key("who", "谁有这个按钮：hero 主角、ally 每种友方、友方的登记名；几样就给一串。不写是 hero", "Who has it: hero (default), ally, or an ally name; or a list", Who),
            Key("state", "身上（或房间里）有这个状态才有这个按钮：状态名，或 [状态名, 变量, 等于几]", "Only while this state is on: a state name, or [name, variable, value]", (d, v) => d.State.Read(v) ? null : "要状态名，或 [状态名, 变量, 等于几]"),
            Key("items", "手上拿着、辅助格里放着其中一件才有这个按钮：物品 id 的一串。辅助格认长夜收的和 register_slot_item 登记的，给 dazzle 的也算手电、给 pry 的也算撬棍；同一类弹匣、穿甲弹不分是哪一种；背包、口袋里的不算", "Only while holding or slotting one of these item ids. Slots know what this mod accepts and what register_slot_item adds; anything giving dazzle also counts as a flashlight, pry as a crowbar. They do not tell magazines or piercing rounds of one kind apart; the backpack does not count", Items),
            Key("from_item", "从 register_ally_item 登记过的哪几种物品放：物品 id 的一串。身上带着一件才有这个按钮；带着几件时先让玩家选哪一件，函数里是 ctx 的 item，交给 place。收 item 的还有 can、ap 这些写成函数的栏", "Item ids from register_ally_item to deploy. The button shows only while one is carried; with several, the player picks one first. The chosen one is ctx.item, to be passed to place; functions such as can and ap get it too", (d, v) => { string[] l = Names(v); if (l == null) return "要物品 id 的一串"; d.Packs = new HashSet<string>(l, StringComparer.Ordinal); return null; }),
            Key("pick", "按下去以后选什么：none 不用选（不写是它）、unit 一个人、near 挨着的一个空格、cell 一格、dir 上下左右一个方向、dir8 八个方向里的一个（加四个斜的）、thing 格子上的一件东西、一格或一个人（不占底栏，只出现在点它弹出的小菜单里，要写 on）", "What to pick: none (default), unit, near (an empty adjacent cell), cell, dir (four directions), dir8 (eight, diagonals included) or thing (something on a cell, a cell or a unit: no bar button, it shows in the small menu when it is clicked; needs on)",
                (d, v) => Pick(v, new[] { "none", "unit", "near", "cell", "dir", "dir8", "thing" }, new[] { ActPick.None, ActPick.Unit, ActPick.Near, ActPick.Cell, ActPick.Dir, ActPick.Dir8, ActPick.Thing }, x => d.Pick = x)),
            Key("on", "pick 写 thing 时认哪几种：cover、mine、自己登记的种类名（别的模组的写 \"模组id:名字\"）、box（长夜的箱子）、cell（at 写的那几格，墙也行）或 unit（一个人，照 side、fallen）；几样就给一串", "With pick = thing, which kinds: cover, mine, your own ground kind names (\"modid:name\" for another mod's) box (this mod's containers), cell (the cells written in at, walls included) or unit (a person, filtered by side and fallen); or a list", On),
            Opt("at", "on 里有 cell 时认哪几格：一串 {x, y}，或交回一串的函数；" + AskedZh, "With cell in on, which cells: a list of {x, y}, or a function returning one; " + AskedEn,
                (d, v) => Value("at", v, Cells, false, "要一串 {x, y}" + OrAsk, x => d.At = x)),
            Flag("others", "写 true：pick 写 thing 时，别的模组布的东西上也出现；不写只出现在自己布的上。box 不用写", "true: with pick = thing, also show on things other mods laid; by default only on your own. Not needed for box", (d, b) => d.Others = b),
            Opt("side", "选人时（和 on 写 unit 时）选得到谁：foe 敌人（不写是它）、ally 友方、ours 主角和友方、any 都行", "Who can be picked (also with unit in on): foe (default), ally, ours or any",
                (d, v) => Pick(v, new[] { "foe", "ally", "ours", "any" }, new[] { ActSide.Foe, ActSide.Ally, ActSide.Ours, ActSide.Any }, x => d.Side = x)),
            Num("range", "选人、选格子最远几格，不写是不限；pick 写 thing 时不写是要挨着（斜着也算）", "Farthest pick in cells; unlimited by default, except with pick = thing, which then needs to be adjacent (diagonals included)", MostRange, (d, x) => d.Range = x),
            Flag("sight", "写 false：看不见的人和格子也选得到；不写是要看得见", "false: can pick what is out of sight", (d, b) => d.Sight = b),
            Flag("fallen", "写 true：倒在地上的也选得到（停机的友方、投降的人）；不写是不能", "true: can also pick the fallen", (d, b) => d.Fallen = b),
            Num("ap", "花几点行动点，不写是 1", "AP cost, defaults to 1", MostAp, (d, x) => d.ApCost = x),
            Num("stamina", "花几点体力，不写是 0；只有主角有体力，友方的按钮别写", "Stamina cost, defaults to 0; only the hero has stamina, leave it out of an ally's button", MostStamina, (d, x) => d.StaminaCost = x),
            Opt("can", "现在能不能按：一个函数，交回 null 或 true 是能，false 是不能，交回字表键或 [字表键, 数…] 是不能、这句是原因。还没选好时也会问，那时没有 target、cell、dir；" + AskedZh,
                "Function: null or true if usable now, false if not, or a localization key (or [key, numbers...]) for the reason. Also asked before anything is picked; " + AskedEn,
                (d, v) => Value("can", v, x => x is bool ? x : AllyFields.Line(x), true, OnlyAsk, x => d.Can = x)),
            Opt("cells", "指着时涂红哪几格：一个函数，交回一串 {x, y}，再写 soft = true 的涂淡色（只是够得着的范围，不是打得到的）；" + AskedZh, "Function returning the {x, y} cells to mark while aiming; add soft = true for a pale mark (within range rather than hit); " + AskedEn,
                (d, v) => Value("cells", v, Cells, true, OnlyAsk, x => d.Cells = x)),
            Num("noise", "多响，同 sound 的 noise：0 没声音（不写是它）、1 小声、2 和 3 大声、4 整间房", "Noise, as in sound: 0 (default) silent, 1 quiet, 2-3 loud, 4 whole room", MostNoise, (d, x) => d.Noise = x),
            Opt("group", "组名，字表键：同一个模组里组名一样的按钮收成一个，点开是小菜单；不写就单独一个按钮", "Group name, a localization key: buttons of one mod with the same group share one button that opens a small menu", (d, v) => Text(v, s => d.Group = s)),
            Opt("group_icon", "这一组按钮上的图（只放图、不写名字）；写在组里头一个按钮上；不写是长夜自带的", "Picture of the group button (no text); write it on the first button of the group; a built-in one by default", (d, v) => Text(v, s => d.GroupIcon = s)),
            Opt("camera", "按下去选好人以后切到哪种镜头，不写是 none；只有 pick 写 unit 的能写：" + StrikeCameras.Zh + "。shoulder 和 high 要手里有枪", "Camera once someone is picked, none by default; only with pick = unit. " + StrikeCameras.En + ". shoulder and high need a gun in hand",
                (d, v) => StrikeCameras.Read(v, c => d.Camera = c)),
            Flag("keeps_target", "写 true：按了以后（只有 pick 写 none 的能写），之前点中的敌人还是选中的，像换弹那样；不写会取消选中", "true (only with pick = none): the enemy already selected stays selected afterwards, as when reloading; by default the selection is dropped", (d, b) => d.KeepsTarget = b),
            Opt("place", "试用。摆在哪：left 左下（“离开”那一列右边）、middle 中下（不写是它）、right 右下（撤销那一列左边），主角和友方的按钮都能选；一组照头一个按钮的。leave 同 left",
                "Trial. Where it sits: left (right of the Leave column), middle (default), right (left of the Undo column), for hero and ally buttons; a group follows its first button. leave is the same as left",
                (d, v) => Pick(v, new[] { "left", "middle", "right", "leave" }, new[] { ActPlace.Left, ActPlace.Middle, ActPlace.Right, ActPlace.Left }, x => d.Place = x)));

        private static AuthorField<ActDef> Num(string name, string zh, string en, int max, Action<ActDef, AllyValue> put)
        {
            return Opt(name, zh + "；" + AskedZh, en + "; " + AskedEn, (d, v) => Number(name, v, 0, max, x => put(d, x)));
        }


        internal static Dictionary<string, string> Help() { return Table.Help(); }


        internal static ActDef Read(string source, string name, Row row, Action<Row> act)
        {
            var d = new ActDef(source, name, act);
            FieldLog log = FieldLog.Say(source, d.What);
            log.Missing = null;
            if (act == null) { log.Note("没给函数，不收"); return null; }
            bool ok = Table.Read(d, row ?? new Row(), log);
            if (ok && d.Pick == ActPick.Thing && d.On == null) { log.Note("pick 写 thing 要写 on，整条不收"); return null; }
            if (ok && d.Pick == ActPick.Thing && d.At == null && Array.IndexOf(d.On, "cell") >= 0) { log.Note("on 写 cell 要写 at，整条不收"); return null; }
            if (d.Camera != StrikeCamera.None && d.Pick != ActPick.Unit) { log.Note("camera 只有 pick 写 unit 的能写，当 none"); d.Camera = StrikeCamera.None; }
            if (d.KeepsTarget && d.Pick != ActPick.None) { log.Note("keeps_target 只有 pick 写 none 的能写，不收"); d.KeepsTarget = false; }
            return ok ? d : null;
        }

        private static string On(ActDef d, object v)
        {
            string[] l = Names(v);
            if (l == null) return "要种类名的一串";

            d.On = Array.ConvertAll(l, s => s == "box" || s == "cell" || s == "unit" ? s : GroundKinds.FullId(d.Source, s));
            return null;
        }



        private static string Who(ActDef d, object v)
        {
            string[] l = Names(v);
            if (l == null) return "要 hero、ally、友方的登记名，或一串这样的";
            d.Hero = Array.IndexOf(l, "hero") >= 0;
            d.Kinds = Array.ConvertAll(Array.FindAll(l, s => s != "hero"), s => s == AllyRules.Any ? s : AllyDef.Full(d.Source, s));
            return null;
        }

        private static string Items(ActDef d, object v)
        {
            string[] l = Names(v);
            if (l == null) return "要物品 id 的一串";
            d.Items = new HashSet<string>(l, StringComparer.Ordinal);
            return null;
        }

        private static object Cells(object v)
        {
            var many = v is string || v is IDictionary ? null : v as IEnumerable;
            if (many == null) return null;
            var l = new List<KeyValuePair<Pos, bool>>();
            foreach (object o in many)
            {
                Row p = ModRegistry.Table(o);
                object x, y, soft;
                if (p == null || !p.TryGetValue("x", out x) || !p.TryGetValue("y", out y) || ModRegistry.Whole(x) == null || ModRegistry.Whole(y) == null) return null;
                l.Add(new KeyValuePair<Pos, bool>(new Pos(ModRegistry.Whole(x).Value, ModRegistry.Whole(y).Value), p.TryGetValue("soft", out soft) && soft is bool && (bool)soft));
            }
            return l.ToArray();
        }
    }
}
