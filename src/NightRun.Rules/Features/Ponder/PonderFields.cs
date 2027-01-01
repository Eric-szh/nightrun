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
        private static readonly AmmoKind[] AmmoKinds = (AmmoKind[])Enum.GetValues(typeof(AmmoKind));


        private static readonly Dictionary<string, string[]> Tags = new Dictionary<string, string[]>(StringComparer.Ordinal)
        {
            { "item", null }, { "gun_class", GunClassDef.Names }, { "ammo", ModStats.RoundNames }, { "kind", new[] { "gun", "armor", "melee", "ammo" } },
            { "button", null }, { "foe", null }, { "card", null }, { "state", null }, { "cell", new[] { "box", "door", "wall", "crate" } }, { "bar", new[] { "alert", "ap", "pain" } },
        };
        internal const string Intent = "intent";


        private static readonly string[] Parts = { "guard", "eff", "dur", "hp", "armor", "ammo", "accuracy", "tag", "state", "pain", "intent" };
        private static readonly string[] Places = new[] { "button:move", "button:undo", "button:intents", "button:end", "alert", "pack", "menu", "menu.1", "menu.2", "ap", "stamina", "vitals", "fed", "water", "pain", "chips", "hand", "hand.name", "hand.mag", "hand.ammo", "hand.spare", "hand.recoil", "hand.mode", "button:fire", "button:aim", "button:charge", "button:reload", "button:ammo", "button:mode", "button:bolt" }.Concat(ModStats.RoundNames.Select(x => "menu:" + x)).ToArray();

        private static readonly FieldTable<PonderDef> Table = new FieldTable<PonderDef>(
            FieldRows<PonderDef>.Must("title", "标题，字表键", "Localization key of the title", (d, v) => Text(v, x => d.Title = x)),
            FieldRows<PonderDef>.Opt("group", "目录和手册里归哪一类，一个或一串（手册列在头一个下面）：" + string.Join("、", PonderGroups.Names) + "，或你自己的字表键；不写归到你的模组那一类", "Category in the Ponder directory and handbook, one or a list (the handbook lists it under the first): " + string.Join(", ", PonderGroups.Names) + ", or your own localization key; your mod's own category if left out", (d, v) => (d.Groups = Names(v) ?? d.Groups) == null || Names(v) == null ? "要一个词或一串" : null),
            FieldRows<PonderDef>.Opt("on", "指着什么会开它，一串：item:物品 ID、gun_class:类别、ammo:弹种、kind:gun（armor、melee、ammo）、button:按钮、foe:敌人、intent、card:意图卡、state:状态、cell:box（door、wall、crate）、bar:alert（ap、pain）。不写就只在手册里有",
                "What opens it when pointed at, a list: item:item ID, gun_class:class, ammo:round, kind:gun (armor, melee, ammo), button:button, foe:enemy, intent, card:intent card, state:state, cell:box (door, wall, crate), bar:alert (ap, pain). Only in the handbook if left out", On),
            FieldRows<PonderDef>.Opt("order", "同一样东西有好几段时，小的在前；不写照登记先后", "Lower comes first when one thing has several; registration order if left out", (d, v) => Int(v, 0, 9999, n => d.Order = n)),
            FieldRows<PonderDef>.Opt("icon", "这一段左上角的图：一个物品 ID，或长夜的图标名（nr_icon_ 开头）；不写用 on 里第一件物品的图，没有就用《夜行手册》的", "Picture at the top left of this one: an item ID, or the name of one of the game's icons (nr_icon_...); if left out, the first item in on, else the Night Handbook's", (d, v) => Text(v, x => d.Icon = x)),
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
            FieldRows<PonderSide>.Key("other", "另一只手：flashlight（手电）、近战武器或第二把枪的物品 ID", "The other hand: flashlight, or the item ID of a melee weapon or a second gun", (s, v) => Text(v, x => s.Other = x)),
            FieldRows<PonderSide>.Key("parts", "枪上装的配件，物品 ID，一个或一串", "Attachments on the gun, item IDs, one or a list", (s, v) => (s.Parts = Names(v)) == null ? "要物品 ID，一个或一串" : null),
            FieldRows<PonderSide>.Key("firepower", "枪的火力按这个数算，不写照枪", "Work out the gun with this Firepower; the gun's own if left out", (s, v) => Int(v, 0, 999, n => s.Firepower = n)),
            FieldRows<PonderSide>.Key("items", "身上带的东西，名字 → 几件：food、water、bandage、wire、crowbar", "What the hero carries, name → count: food, water, bandage, wire, crowbar", Items),
            FieldRows<PonderSide>.Key("care", "枪的保养度 0–100；不写是 100", "The gun's condition 0–100; 100 if left out", (s, v) => Int(v, 0, 100, n => s.Care = n)),
            FieldRows<PonderSide>.Key("slot", "辅助格里放的一件，物品 ID（flashlight、match_barrel 这些在格子里有效果的）。只认开头的 you", "One item in the utility slot, by item ID (something with an effect there, such as flashlight or match_barrel). Only read from the opening you", (s, v) => Text(v, x => s.Slot = x)),
            FieldRows<PonderSide>.Key("carried", "你的按钮用 carried、use_item 看得到的东西，物品 ID → 几件，或 { uses = 几次 } 是一件还能用几次的；不写就是没有（看不到玩家真身上的）。只认开头的 you", "What your buttons see through carried and use_item, item ID → count, or { uses = n } for one item with n uses left; nothing if left out (the player's real belongings are never seen). Only read from the opening you", Carried),
            FieldRows<PonderSide>.Key("cash", "你的按钮看得到的钱，不写是 0。只认开头的 you", "The money your buttons see, 0 if left out. Only read from the opening you", (s, v) => Int(v, 0, Deals.MostMoney, n => s.Cash = n)),
            FieldRows<PonderSide>.Key("packs", "辅助格里带着的能放出去的东西（register_ally_item 登记过的），一串 { item = 物品 ID, states = …, hp = …, energy = 千焦 }；states、hp 写法同那一种的 read。只认开头的 you", "Deployable items in the utility slots (registered with register_ally_item): a list of { item = item ID, states = …, hp = …, energy = kJ }; states and hp are written as your read returns them. Only read from the opening you", Packs),
            FieldRows<PonderSide>.Key("hp", "开场的生命；不写是满的。只认开头的 you", "Starting HP, full if left out. Only read from the opening you", (s, v) => Int(v, 1, 9999, n => s.Hp = n)),
            FieldRows<PonderSide>.Key("fed", "开场的饱食；写了 fed 或 water 就画右栏的几根条。只认开头的 you", "Starting Satiety; writing fed or water shows the side bars. Only read from the opening you", (s, v) => Int(v, 0, 9999, n => s.Fed = n)),
            FieldRows<PonderSide>.Key("water", "开场的水分。只认开头的 you", "Starting Hydration. Only read from the opening you", (s, v) => Int(v, 0, 9999, n => s.Water = n)),
            FieldRows<PonderSide>.Key("pain", "开场的疼痛。只认开头的 you", "Starting Pain. Only read from the opening you", (s, v) => Int(v, 0, 100, n => s.Pain = n)),
            FieldRows<PonderSide>.Key("scarf", "戴着头巾进房，写它还剩几点耐久。只认开头的 you", "Wearing a headscarf, with this much durability left. Only read from the opening you", (s, v) => Int(v, 1, 999, n => s.Scarf = n)),
            Armor());

        private static readonly FieldTable<PonderSide> Foe = new FieldTable<PonderSide>(
            FieldRows<PonderSide>.Must("at", "站哪一格，{ x, y }", "Tile, { x, y }", (s, v) => Cell(v, c => s.At = c)),
            FieldRows<PonderSide>.Key("hp", "生命，不写照这种敌人", "HP, that enemy's own if left out", (s, v) => Int(v, 1, 9999, n => s.Hp = n)),
            FieldRows<PonderSide>.Key("gun", "他拿的枪的物品 ID；步子里写 foe = \"shoot\" 时要有", "Item ID of their gun; needed for a foe = \"shoot\" step", (s, v) => Text(v, x => s.Gun = x)),
            FieldRows<PonderSide>.Key("care", "他那把枪的保养度 0–100；不写是 100", "Their gun's condition 0–100; 100 if left out", (s, v) => Int(v, 0, 100, n => s.Care = n)),
            FieldRows<PonderSide>.Key("look", "是哪一种敌人：布局里写的名字，或你登过的；不写是 thief", "Which enemy: a name used in layouts or one you registered; thief if left out", (s, v) => Text(v, x => s.Look = x)),
            FieldRows<PonderSide>.Key("mood", "hostile 会动手、亮意图；unaware 还没发现你；challenge 在喝问你、trade 在交易房里等着换东西。不写是不动的靶子", "hostile acts and shows intents; unaware has not spotted you; challenge is challenging you; trade waits to deal in a trade room. A still target if left out", (s, v) => Word(v, PonderStage.Moods, x => s.Mood = x)),
            FieldRows<PonderSide>.Key("face", "脸朝哪：left、right、up、down", "Which way they face: left, right, up, down", (s, v) => Word(v, PonderStage.Faces, x => s.Face = x)),
            FieldRows<PonderSide>.Key("turn", "没发现你的人这一回合行动后要朝哪（地上出下回合视野的小点）", "Which way someone who has not spotted you will face after acting (draws next-turn sight dots)", (s, v) => Word(v, PonderStage.Faces, x => s.Turn = x)),
            FieldRows<PonderSide>.Key("card","mood 是 hostile 时亮哪张意图卡（内置卡的名字）；不写他自己抽", "Which intent card to show when mood is hostile (a built-in card name); drawn normally if left out", Card),
            Armor());

        private static AuthorField<PonderSide> Armor()
        {
            return FieldRows<PonderSide>.Key("armor", "穿的护甲，长夜的护甲物品 ID，一件或一串；不写没穿，hold 里写空单子是脱掉", "Armor worn, item IDs of the game's armor, one or a list; none if left out, an empty list in hold takes it off", (s, v) => (s.Armor = v is string[] && ((string[])v).Length == 0 ? new string[0] : Names(v)) == null ? "要物品 ID，一个或一串" : null);
        }


        private sealed class Draft { internal PonderDef Of; internal PonderStep Step = new PonderStep(); internal int Kinds; }

        private static readonly FieldTable<Draft> Step = new FieldTable<Draft>(
            Verb("hover", "鼠标指着：foes 里的名字或一格 { x, y }，照战斗里指着它画；空字符串移开", "Point the mouse at a name from foes or a tile { x, y } and draw what battle shows there; empty string moves away", PonderKind.Hover, (d, v) => v as string == "" ? Set(() => d.Step.What = "") : v is int[] ? Cell(v, c => d.Step.Cell = c) : Who(d, v)),
            Verb("select", "选中这个敌人（出准心和牌子），或一格 { x, y }（待走的路）；空字符串取消", "Select this enemy (reticle and tag) or a tile { x, y } (the pending move); empty string cancels", PonderKind.Select, (d, v) => v as string == "" ? Set(() => d.Step.What = "") : v is int[] ? Cell(v, c => d.Step.Cell = c) : Who(d, v)),
            Verb("intents", "true 打开预告（所有人的威胁范围），false 关上", "true turns Intents on (everyone's threat zone), false off", PonderKind.Intents, (d, v) => v is bool ? Set(() => d.Step.On = (bool)v) : "要 true 或 false"),
            Verb("menu", "点这个人弹出的小菜单；一格 { x, y } 是那一格上锁的门弹出的；空字符串收掉", "The small menu that opens when you click this person; a tile { x, y } opens the one of the locked door there; empty string closes", PonderKind.Menu, (d, v) => v as string == "" ? Set(() => d.Step.What = "") : v is int[] ? Cell(v, c => d.Step.Cell = c) : Who(d, v)),
            Verb("pack", "打开背包亮出一样东西：food、water、bandage；空字符串收掉", "Open the backpack on one item: food, water, bandage; empty string closes", PonderKind.Pack, (d, v) => v as string == "" ? Set(() => d.Step.What = "") : Word(v, new[] { "food", "water", "bandage" }, x => d.Step.What = x)),
            Verb("reset", "true：房间回到开头（人归位、警觉条清空，请上场的人撤下）", "true: the room goes back to how it began (everyone in place, alert bar empty, shown people gone)", PonderKind.Reset, (d, v) => v is bool && (bool)v ? null : "要 true"),
            Verb("point", "假鼠标点一下：foes 里的名字、一格 { x, y } 或界面上的一处", "The mouse pointer clicks a name from foes, a tile { x, y } or a place on screen", PonderKind.Point, (d, v) => v is int[] ? Cell(v, c => d.Step.Cell = c) : Place(d, v)),
            FieldRows<Draft>.Flag("right", "point 按的是右键", "point uses the right button", (d, x) => d.Step.Right = x),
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
            Verb("hold", "主角换上手里的东西和护甲，写法同 you.", "The hero swaps what they hold and wear, written like you.", PonderKind.Hold, (d, v) =>
            {
                d.Step.Side = new PonderSide();
                return Side(d.Of, d.Step.Side, You, v, "hold.");
            }),
            Verb("put", "在 cell 那一格放下 box（箱子）、wall（墙）、alarm（报警器）或 floor（清掉）", "Put a box, a wall, an alarm or plain floor (removes) on the tile in cell", PonderKind.Put, (d, v) => Word(v, new[] { "box", "wall", "floor", "alarm" }, x => d.Step.What = x)),
            Verb("foe", "敌人朝主角开一枪（写 shoot），谁开写 by", "An enemy takes a shot at the hero (write shoot); say who in by", PonderKind.Foe, (d, v) => Word(v, new[] { "shoot" }, x => d.Step.What = x)),
            Verb("tag", "这个人头上出命中牌子（主角现在这一下打他的命中和伤害），跟着局面变；空字符串收掉", "Show the hit tag over this person (the hero's current attack on them), kept up to date; empty string removes it", PonderKind.Tag, (d, v) => v as string == "" ? Set(() => d.Step.What = "") : Who(d, v)),
            Verb("tiles", "地上亮出几格：dodge（贴身闪避的范围）、range（这把枪的射程）、charge（冲得到的格子）、noise（撬那扇锁着的门传多远）；空字符串收掉", "Light up tiles: dodge (where targets may dodge), range (the gun's range), charge (where a charge can reach), noise (how far prying the locked door carries); empty string removes", PonderKind.Tiles, (d, v) => v as string == "" ? Set(() => d.Step.What = "") : Word(v, new[] { "dodge", "range", "charge", "noise" }, x => d.Step.What = x)),
            Key("by", "foe 写 shoot 时谁开枪，写 foes 里的名字", "Who shoots when the step is foe = shoot, a name from foes", (d, v) => Person(d.Of, v, x => d.Step.By = x)),
            Key("cell2", "do 写 band 时线的另一头，{ x, y }", "The other end of the line when do is band, { x, y }", (d, v) => Cell(v, c => d.Step.Cell2 = c)),
            Key("item", "eat、drink、ingest 用的那一件，一个字典：吃的写 kcal；喝的写 ml、grade（Pure、HighQuality、Base、Ghost、Rust、Gutter）、microbe、toxic、alcohol（瓶里各有几毫升）；药和酒写 kind（DreamDust、Oxymo、FantaPill、Caffeine、Liquid）和 booze、layers；fx 是词条名一串",
                "The thing eat, drink or ingest uses: food has kcal; drink has ml, grade (Pure, HighQuality, Base, Ghost, Rust, Gutter), microbe, toxic, alcohol (ml of each in the bottle); drugs and booze have kind (DreamDust, Oxymo, FantaPill, Caffeine, Liquid) and booze, layers; fx is a list of food traits", (d, v) => Item(d, v)),
            Key("need", "do 的这一下还得出现什么：bleed（流血）、jam（卡壳）、stray:名字（流弹打中他）、end:x,y（有一发停在这一格）", "What this do must also produce: bleed, jam, stray:name (a stray hits them), end:x,y (a bullet stops on that tile)", (d, v) => Need(d, v)),
            Key("at", "say 的线指着哪：you、foes 里的名字，后面能接 ." + string.Join("、.", Parts) + "；一格 { x, y }；或界面上的 " + string.Join("、", Places),
                "What the line of a say points at: you or a name from foes, optionally followed by ." + string.Join(", .", Parts) + "; a tile { x, y }; or on screen " + string.Join(", ", Places), (d, v) =>
                {
                    if (v is int[]) return Cell(v, c => d.Step.Cell = c);
                    return Spot(d.Of, v, x => d.Step.At = x);
                }),
            Key("sec", "say 停几秒，不写照字数算", "Seconds a say stays, by length if left out", (d, v) => Seconds(v, n => d.Step.Ms = n)),
            Key("to", "do 对谁，写 foes 里的名字", "Who the do is aimed at, a name from foes", (d, v) => Person(d.Of, v, x => d.Step.To = x)),
            Key("cell", "do 走到、冲到、按钮点的那一格，{ x, y }；冲锋不写就挑头一格", "Tile to walk to, charge to or press the button on, { x, y }; a charge picks the first one if left out", (d, v) => Cell(v, c => d.Step.Cell = c)),
            Key("times", "do 做几次，或 hurt（做到护甲挡不住）、down（做到他倒下），这两种要有 to；弹匣空了、点不够了自己换弹、结束回合，每次都要打中（写了 want 照 want）", "How many times, or hurt (until armor no longer stops it all) or down (until they fall), both of which need to; reloads and ends turns on its own, every shot hits unless want says otherwise", Times),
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
            string wrong = Wrong(d);
            if (wrong != null) { ModRegistry.Say(d.What, wrong + "，整条不收"); return null; }
            foreach (PonderSide f in d.Foes.Values)
                if (f.At.X < 0 || f.At.Y < 0 || f.At.Y >= d.Map.Length || f.At.X >= d.Map[0].Length || d.Map[f.At.Y][f.At.X] != '.') { ModRegistry.Say(d.What, "foes 有人站的格 " + f.At + " 不是空地，整条不收"); return null; }
            return d;
        }


        private static string Wrong(PonderDef d)
        {
            var shown = new HashSet<string>(d.Steps.Where(s => s.Kind == PonderKind.Show).Select(s => s.What));
            var away = new HashSet<string>(shown);
            bool gun = d.Hero.Gun != null || d.Steps.Any(s => s.Kind == PonderKind.Hold && s.Side.Gun != null);
            for (int i = 0; i < d.Steps.Length; i++)
            {
                PonderStep s = d.Steps[i];
                string here = "steps[" + i + "] ", who = null;
                switch (s.Kind)
                {
                    case PonderKind.Show: away.Remove(s.What); continue;
                    case PonderKind.Hide: away.Add(s.What); continue;
                    case PonderKind.Reset: away = new HashSet<string>(shown); continue;
                    case PonderKind.Hover: case PonderKind.Select: case PonderKind.Menu: case PonderKind.Tag: who = s.What; break;
                    case PonderKind.Do: who = s.To; break;
                    case PonderKind.Foe: who = s.By; break;
                }
                if (who != null && away.Contains(who)) return here + who + " 不在场上";
                if (s.Slow > 0 && s.Click && !s.Off && s.Kind == PonderKind.Do && s.What == "ammo" && d.Steps.Skip(i + 1).Count(x => x.Kind == PonderKind.Say && !x.Off) < s.Slow)
                    return here + "的 slow 是 " + s.Slow + "，后面的 say 不够这么多句";
                if (!gun && (s.At == PonderDef.You + ".ammo" || s.At == PonderDef.You + ".accuracy")) return here + "指着 " + s.At + "，可主角没有枪";
            }
            return null;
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

        private static string Card(PonderSide s, object v)
        {
            var name = v as string;
            if (name == null || !Enum.IsDefined(typeof(CardKind), name)) return "没有这张卡";
            s.Card = name;
            return null;
        }

        private static string Packs(PonderSide s, object v)
        {
            var rows = v is string || v is IDictionary ? null : v as IEnumerable;
            if (rows == null) return "要一串字典";
            foreach (object o in rows)
            {
                Row row = ModRegistry.Table(o);
                object id;
                if (row == null || !row.TryGetValue("item", out id) || !(id is string)) return "每一件要写 item = 物品 ID";
                s.Packs.Add(SiteFields.Copy(row) as Row);
            }
            return null;
        }

        private static string Items(PonderSide s, object v)
        {
            Row row = ModRegistry.Table(v);
            if (row == null) return "要一张“名字 → 几件”的表";
            foreach (KeyValuePair<string, object> kv in row)
            {
                if (Array.IndexOf(PonderStage.Carried, kv.Key) < 0) return "只收 " + string.Join("、", PonderStage.Carried);
                string why = Int(kv.Value, 0, 99, n => s.Items[kv.Key] = n);
                if (why != null) return why;
            }
            return null;
        }

        private static string Carried(PonderSide s, object v)
        {
            const string shape = "要一张“物品 ID → 几件，或 { uses = 几次 }”的表";
            Row row = ModRegistry.Table(v);
            if (row == null) return shape;
            foreach (KeyValuePair<string, object> kv in row)
            {
                var t = new PocketThing { No = s.Pockets.Count + 1, Id = kv.Key, Where = NightRun.Rules.Spot.Backpack };
                Row by = ModRegistry.Table(kv.Value);
                object uses = null;
                string why = by == null ? Int(kv.Value, 1, 999, n => t.Count = n)
                    : by.Count == 1 && by.TryGetValue("uses", out uses) ? Int(uses, 1, 9999, n => t.Uses = t.Full = n) : shape;
                if (why != null) return why;
                s.Pockets.Add(t);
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
                if (draft.Kinds != 1) return here + " 要正好写 say、do、click、show、hide、focus、glow、wait、hold、put、foe、tag、tiles、hover、select、intents、menu、pack、point 里的一样";
                if (s.Kind == PonderKind.Put && s.Cell == null) return here + " 的 put 要写 cell";
                if (s.Kind == PonderKind.Foe && s.By == null) return here + " 的 foe 要写 by";
                if (s.Kind == PonderKind.Do && PonderMoves.Consumes(s.What) && s.Item == null) return here + " 的 " + s.What + " 要写 item";
                if (s.Kind == PonderKind.Do && PonderMoves.Of(s.What).Aimed && s.To == null) return here + " 的 " + s.What + " 要写 to";
                if (s.Kind == PonderKind.Do && s.What == "band" && (s.Cell == null || s.Cell2 == null)) return here + " 的 band 要写 cell 和 cell2";
                if (s.Repeats && s.Until != PonderUntil.Times && s.To == null) return here + " 的 times 写 hurt、down 要有 to";
                if (s.As != null && !names.Add(s.As)) return here + " 的 as 和前面重名";
                l.Add(s);
            }
            if (l.Count == 0) return "一步都没有";
            d.Steps = l.ToArray();
            return null;
        }

        private static string Item(Draft d, object v)
        {
            Row row = ModRegistry.Table(v);
            if (row == null) return "要一张表";
            var it = new PonderItem();
            var drug = ItemKind.Liquid;
            int booze = 0, layers = 0, microbe = 0, toxic = 0, alcohol = 0;
            foreach (KeyValuePair<string, object> kv in row)
            {
                string why;
                switch (kv.Key)
                {
                    case "kcal": why = Int(kv.Value, 0, 9999, n => it.Kcal = n); break;
                    case "ml": why = Int(kv.Value, 1, 9999, n => it.Ml = n); break;
                    case "microbe": why = Int(kv.Value, 0, 9999, n => microbe = n); break;
                    case "toxic": why = Int(kv.Value, 0, 9999, n => toxic = n); break;
                    case "alcohol": why = Int(kv.Value, 0, 9999, n => alcohol = n); break;
                    case "booze": why = Int(kv.Value, 1, 9, n => booze = n); break;
                    case "layers": why = Int(kv.Value, 1, 9, n => layers = n); break;
                    case "grade":
                        WaterGrade g;
                        why = Enum.TryParse(kv.Value as string, out g) ? null : "没有这一档水质";
                        it.Grade = (int)g;
                        break;
                    case "kind":
                        why = Enum.TryParse(kv.Value as string, out drug) ? null : "没有这种东西";
                        break;
                    case "fx":
                        why = null;
                        foreach (string name in Names(kv.Value) ?? new string[0])
                        {
                            var field = Array.Find(FxNames, x => x.Key == name);
                            if (field.Key == null) why = "fx 只收 " + string.Join("、", FxNames.Select(x => x.Key));
                            else field.Value(ref it.Fx);
                        }
                        break;
                    default: why = "不认识 " + kv.Key; break;
                }
                if (why != null) return kv.Key + " " + why;
            }
            if (toxic > 0 || microbe > 0 || alcohol > 0)
                it.Harm = new Harm { Set = true, TotalUl = it.Ml * 1000, MicrobeUl = microbe * 1000, ToxicUl = toxic * 1000, AlcoholUl = alcohol * 1000 };
            it.Dose = new Dose
            {
                Item = drug, Ml = drug == ItemKind.Liquid ? it.Ml : 0, Emptied = true, Booze = booze, Alcohol = booze,
                DreamDust = drug == ItemKind.DreamDust ? layers : 0, Oxymo = drug == ItemKind.Oxymo ? layers : 0,
                Fanta = drug == ItemKind.FantaPill ? layers : 0, Caffeine = drug == ItemKind.Caffeine ? layers : 0,
                Nomore = drug == ItemKind.Nomore ? layers : 0, Kcal = drug == ItemKind.Liquid ? it.Kcal : 0,
            };
            d.Step.Item = it;
            return null;
        }

        private delegate void SetFx(ref FoodFx fx);
        private static readonly KeyValuePair<string, SetFx>[] FxNames =
        {
            new KeyValuePair<string, SetFx>("sweet", (ref FoodFx f) => f.Sweet = true),
            new KeyValuePair<string, SetFx>("warm", (ref FoodFx f) => f.Warm = true),
            new KeyValuePair<string, SetFx>("salty", (ref FoodFx f) => f.Salty = true),
            new KeyValuePair<string, SetFx>("greasy", (ref FoodFx f) => f.Greasy = true),
            new KeyValuePair<string, SetFx>("luxury", (ref FoodFx f) => f.Luxury = true),
            new KeyValuePair<string, SetFx>("delicious", (ref FoodFx f) => f.Delicious = true),
            new KeyValuePair<string, SetFx>("unappetizing", (ref FoodFx f) => f.Unappetizing = true),
            new KeyValuePair<string, SetFx>("chilled", (ref FoodFx f) => f.Chilled = true),
            new KeyValuePair<string, SetFx>("frozen", (ref FoodFx f) => f.Frozen = true),
        };

        private static string Need(Draft d, object v)
        {
            var s = v as string ?? "";
            string[] at = s.StartsWith("end:", StringComparison.Ordinal) ? s.Substring("end:".Length).Split(',') : null;
            int n;
            bool ok = s == "bleed" || s == "jam" || s.StartsWith("stray:", StringComparison.Ordinal) && d.Of.Foes.ContainsKey(s.Substring("stray:".Length))
                || at != null && at.Length == 2 && int.TryParse(at[0], out n) && int.TryParse(at[1], out n);
            if (!ok) return "只收 bleed、jam、stray:（foes 里的名字）、end:x,y";
            d.Step.Need = s;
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

        private static string Word(object v, string[] words, Action<string> put)
        {
            var s = v as string;
            if (s == null || Array.IndexOf(words, s) < 0) return "只收 " + string.Join("、", words);
            put(s);
            return null;
        }

        private static string Set(Action put) { put(); return null; }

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
