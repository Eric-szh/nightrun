using System;
using System.Collections;
using System.Collections.Generic;

namespace NightRun.Rules
{
    using Row = Dictionary<string, object>;
    using static NightRun.Rules.FieldRows<NightRun.Rules.AllyDef>;
    using static NightRun.Rules.FieldRead;





    internal static class AllyFields
    {
        private const int MostHp = 1000000, MostAp = 1000, MostMove = 99;


        internal const string Pain = "pain", Bleed = StateNames.Bleed, Stun = StateNames.Stun, Hobble = "hobble", Trip = "trip", Hold = "hold", Suppress = StateNames.Suppress, Flash = "flash", Ash = "ash", Powder = "powder";
        internal static readonly string[] OwnStates = { Pain, Bleed, Stun, Hobble, Trip, Hold, Suppress, Flash, Ash, Powder };


        public const string Place = "place", Back = "back", Hurt = "hurt", Fall = "down", Walk = "move";
        private static readonly string[] SoundNames = { Place, Back, Hurt, Fall, Walk };

        private static readonly string[] ControlNames = { "none", "player", "self" };
        private static readonly AllyControl[] Controls = { AllyControl.None, AllyControl.Player, AllyControl.Self };

        private static readonly FieldTable<AllyDef> Table = new FieldTable<AllyDef>(
            Must("name", "名字，字表键", "Name, a localization key", (d, v) => Text(v, s => d.NameKey = s)),
            Must("picture", "战场上的图，写法同 register_enemy 的 picture；能写成函数，按他的状态换一张", "Battle picture, same format as picture in register_enemy; may be a function",
                (d, v) => Value("picture", v, IsText, false, "要一张图的名字" + OrAsk, x => d.Picture = x)),
            Opt("body", "会动的人：register_body 登记过的名字，写了就不看 picture，手里的武器长夜来画；能写成函数，给它 gun 手里有没有枪、weapon 哪一类武器、plate 穿没穿板，上场时和手里、身上的东西、picture 变了时问；另有 who、hero，同 picture",
                "An animated figure: the name of a body from register_body; picture is then ignored and The Long Night draws the weapon. May be a function given gun (holds a gun), weapon (its kind) and plate (wears a plate), asked when placed and when those or picture change; also gets who and hero, as picture does",
                (d, v) => FigureBook.ReadBody(v, x => d.Body = x)),
            Opt("desc", "说明，字表键；能写成函数", "Description, a localization key; may be a function", (d, v) => Value("desc", v, Lines, false, "要字表键" + OrAsk, x => d.Desc = x)),
            Opt("icon", "底栏的小图；不写拿 picture 缩小。picture 用不了时战场上也画它", "Small picture for the bottom bar; defaults to picture scaled down. Also drawn on the battlefield when picture is unusable", (d, v) => Text(v, s => d.Icon = s)),
            Opt("body_width", "身子多宽，百分之几格，尾巴、手里的东西不算；准星的圈、掩体、流弹都照它算。不写和人一样，56", "Body width in hundredths of a cell, without tail or held items; used for the aiming circle, cover and stray bullets; defaults to a person, 56", (d, v) => FieldRead.Int(v, 10, 300, n => d.BodyWidth = n)),
            Opt("body_height", "身子多高，百分之几格；比 125 高的蹲在箱子后面时是 125，箱子高 80。不写和人一样，170", "Body height in hundredths of a cell; taller than 125 crouches to 125 beside a box, and a box is 80 high; defaults to a person, 170", (d, v) => FieldRead.Int(v, 10, 300, n => d.BodyHeight = n)),
            Num("hp", "生命，不写是 10；函数在上场那一刻算一次", "HP, defaults to 10; a function is asked once, when placed", 1, MostHp, (d, x) => d.Hp = x),
            Opt("armor", "穿着哪几件护甲，一件或一串：light、standard、special、heavy、old、lining，或自己写数 { prot 防护, eff 效率百分数, dur 耐久, max 满耐久, temp 临时生命 }；函数在上场那一刻算一次",
                "Armor worn, one or a list: light, standard, special, heavy, old, lining, or your own { prot, eff (percent), dur, max, temp }; a function is asked once, when placed",
                (d, v) => Value("armor", v, Pieces, false, "要护甲的名字或写着数的表" + OrAsk, x => d.Armor = x)),
            Flag("armor_plain", "写 true：护甲只挡伤害，不看重量档、不给中甲的临时生命、不改命中和闪避", "true: armor only blocks damage; no weight class, no medium-armor temporary HP, no change to hit chance or dodge", (d, b) => d.ArmorPlain = b),
            Num("dodge", "平时的闪避，百分点，不写是 0", "Constant dodge in points, defaults to 0", -100, 100, (d, x) => d.Dodge = x),
            Num("ap", "每回合给几点行动点，不写和主角一样", "AP given each turn, defaults to the same as the hero", 0, MostAp, (d, x) => d.Ap = x),
            Opt("ap_keep", "写 true：没用完的行动点留到下回合；不写是清掉", "true: unspent AP carries over; cleared by default", (d, v) => Value("ap_keep", v, x => x is bool ? x : null, false, "要true 或 false" + OrAsk, x => d.ApKeep = x)),
            Num("ap_max", "最多攒几点，不写是 99", "Most AP it can hold, defaults to 99", 0, MostAp, (d, x) => d.ApMax = x),
            Num("ap_start", "上场那一回合有几点，不写照 ap", "AP on the turn it is placed, defaults to ap", 0, MostAp, (d, x) => d.ApStart = x),
            Flag("stun_keeps", "写 true：被震晕时剩的行动点留着，只是那一回合不给；不写是清掉", "true: keeps its remaining AP when stunned and only skips that turn's income; cleared by default", (d, b) => d.StunKeeps = b),
            Num("move", "走一次几格，0 是不会走，不写是 0", "Cells per move; 0, the default, cannot move", 0, MostMove, (d, x) => d.Move = x),
            Opt("head", "头顶那行小字：字表键，或 [字表键, 数…]；能写成函数", "Small line above its head: a localization key, or [key, numbers...]; may be a function",
                (d, v) => Value("head", v, Lines, false, "要字表键，或 [字表键, 数…]" + OrAsk, x => d.Head = x)),
            Opt("down_head", "倒下以后身上那行小字，写法同 head；不写没有", "Small line over it while it is down, same format as head; none if omitted",
                (d, v) => Value("down_head", v, Lines, false, "要字表键，或 [字表键, 数…]" + OrAsk, x => d.DownHead = x)),
            Opt("tip", "说明框里接着写的几行：写法同 head，几行就给一串；能写成函数", "Extra tooltip lines: same as head, or a list of those; may be a function",
                (d, v) => Value("tip", v, Lines, false, "要字表键，或 [字表键, 数…]，或一串这样的" + OrAsk, x => d.Tip = x)),
            Opt("eats", "只吃这几样状态：" + string.Join("、", OwnStates) + "，或 \"模组id:状态名\"。eats、eats_not 都不写是一样都不吃；你自己登的状态总是挂得上",
                "The only states that affect it: " + string.Join(", ", OwnStates) + ", or \"mod_id:state\". With neither eats nor eats_not, none do; your own states always can", (d, v) => States(d, v, false)),
            Opt("eats_not", "除了这几样都吃；不能和 eats 一起写", "Every state affects it except these; cannot be combined with eats", (d, v) => States(d, v, true)),
            Fn<Func<Row, Row>>(OwnHurtAsk.Field, "挨打自己算掉几点血，一个函数，护甲算完、扣血之前叫，预告也叫，只许算。给它 who 它自己、hits 一串伤害（一发一个数，一把霰弹几颗几个数）、area 是不是打一片、pellets 是不是铅弹、from 来头（gun、melee、blast、hole、mod、wound）、by 谁打的、heal 是不是回血、hero、round、room。交回 lose 总共掉几点（回血写 gain 加几点）；选填 states 状态改成什么（写 null 是去掉）、gone 写 true 当场下场不算倒下、say 战斗记录接着写的一句（写法同 head）、sound 一个声音的名字。不写照平常扣",
                "A function that works out the HP it loses, called after armor and before the loss, previews included; compute only. Gets who (itself), hits (one number per bullet or pellet), area, pellets, from (gun, melee, blast, hole, mod, wound), by, heal, hero, round, room. Return lose (gain when heal is true); optional states (null removes one), gone (true: leaves at once without going down), say (log line, same as head), sound (a sound name). Normal damage when omitted",
                AskRow, (d, f) => d.OnHit = new OwnHurtAsk(f)),
            Opt("on_hit_when", "什么时候才问 on_hit：true 或 false，能写成函数；交回 false 的时候挨打、预告都照平常算。不写是总问", "When on_hit is asked: true or false, may be a function; while false, damage and previews work as normal. Always asked if omitted",
                (d, v) => Value("on_hit_when", v, x => x is bool ? x : null, false, "要true 或 false" + OrAsk, x => d.OnHitWhen = x)),
            Opt("opens_doors", "玩家操控它时能不能推开没锁的门：true 或 false，能写成函数；花的点和主角一样。不写是不能", "Whether it can push open unlocked doors while the player controls it, for the same AP as the player: true or false, may be a function. Cannot if omitted",
                (d, v) => Value("opens_doors", v, x => x is bool ? x : null, false, "要true 或 false" + OrAsk, x => d.OpensDoors = x)),
            Opt("control", "谁操控：none 都不是（不写是它）、player 玩家、self 自己行动（要另写 brain）；能写成函数", "Who controls it: none (default), player, or self (also needs brain); may be a function",
                (d, v) => Value("control", v, x => { object to = null; Pick(x, ControlNames, Controls, c => to = c); return to; }, false, "要none、player、self" + OrAsk, x => d.Control = x)),
            Fn<Func<Row, object>>("brain", "自己行动时下一步做什么，一个函数：玩家结束回合以后、敌人行动以前叫，做完一步拿新的局面再叫，一回合最多 " + AllyTurns.Most + " 次。给它 who 它自己、hero 主角、room、ap、stamina、moves 走得到的格（move、steps 走几步、ap）、acts 现在能按的按钮，和指挥敌人时一样的 units、map、smoke、pools、foe_traps、round、site、boss、difficulty，step 第几次问，later 要联网时用（写法同指挥敌人的那一个）。所有友方的每一步合起来，一回合最多等 10 秒；没等到、玩家点了跳过，它这回合就不动了，点了跳过别的友方也不再等。交回一步：moves、acts 里挑一条原样交回，或自己写 { move = {x, y} }、{ act = 按钮名, target / cell / dir }；交回 null 是这回合不动了。做不了的那一步不做，轮到下一个",
                "Next step when it acts by itself: a function called after the player ends the turn and before enemies act, again after each step, at most " + AllyTurns.Most + " times a turn. Gets who, hero, room, ap, stamina, moves (reachable cells: move, steps, ap), acts (usable actions), the same units, map, smoke, pools, foe_traps, round, site, boss, difficulty as register_commander, step (how many times it has been asked) and later (used as in register_commander). All waits of all allies share 10 seconds a turn; with no answer in time, or when the player skips, it does nothing more this turn, and a skip also ends waiting for the others. Return one entry of moves or acts, or your own { move = {x, y} } or { act = name, target / cell / dir }; null ends its turn. A step that cannot be done is skipped and the next ally goes",
                AskAny, (d, f) => d.Brain = f),
            Fn<Func<Row, object>>("plan", "自己行动的，玩家回合开始时头顶写它打算干什么：一个函数，收的和 brain 一样（没有 step、later），交回字表键或 [字表键, 数…]，null 是不写",
                "For allies that act by themselves: text above its head at the start of the player's turn. Gets the same as brain without step and later; returns a localization key, [key, numbers...], or null",
                AskAny, (d, f) => d.Plan = f),
            Opt("down", "倒下以后：stay 停在原地不挡路（不写是它）、gone 当场没了", "After it goes down: stay (default) or gone", (d, v) => Pick(v, new[] { "stay", "gone" }, new[] { AllyDown.Stay, AllyDown.Gone }, x => d.WhenDown = x)),
            Flag("robbable", "写 true：能被偷、被夺；不写是不能", "true: can be robbed or disarmed; not by default", (d, b) => d.Robbable = b),
            Opt("sounds", "他自己的声音：一张表，place 放下、back 收回、hurt 挨打掉血、down 倒下、move 走一趟，值是你模组里一个声音的名字；没写的照平常的（放下、收回、走路没有声音）",
                "Its own sounds: a table with place, back, hurt, down and move; each value is the name of a sound in your mod. Anything missing sounds as usual (nothing for place, back and move)", Sounds),
            Opt("pin_name", "它拖住敌人时，被拖的人身上那个状态小块叫什么，字表键，{0} 填还要几回合才脱身；不写用长夜的", "Name of the status shown on an enemy it pins, a localization key; {0} is the turns left. Defaults to the built-in one", (d, v) => Text(v, s => d.PinNameKey = s)),
            Opt("pin_desc", "那个状态小块的说明，字表键，{0} 同上；不写用长夜的", "Description of that status, a localization key; {0} as above. Defaults to the built-in one", (d, v) => Text(v, s => d.PinDescKey = s)),
            Opt("pin_icon", "那个状态小块的图标；不写用长夜的", "Icon of that status; defaults to the built-in one", (d, v) => Text(v, s => d.PinIcon = s)),
            Opt("pin_picture", "盖在被拖的人脚上的图；不写用长夜的", "Picture drawn over the pinned enemy's feet; defaults to the built-in one", (d, v) => Text(v, s => d.PinPicture = s)),
            Opt("unseen", "没人发现你时敌人看见它：you 当发现了你（不写是它）、look 过来看看、ignore 不理", "When enemies see it while you are hidden: you (default), look (one of them walks over, looks and returns) or ignore",
                (d, v) => Pick(v, new[] { "you", "look", "ignore" }, new[] { AllyUnseen.You, AllyUnseen.Look, AllyUnseen.Ignore }, x => d.Unseen = x)),

            Opt("leave", "你离开房间时：gone 没了（不写是它）、follow 跟着走（倒了的留下）、stay 留在那间房，过道里算 follow", "When you leave the room: gone (default), follow (stays behind if down) or stay (follow in corridors)",
                (d, v) => Pick(v, new[] { "gone", "follow", "stay" }, new[] { AllyLeave.Gone, AllyLeave.Follow, AllyLeave.Stay }, x => d.Leave = x)));

        private static AuthorField<AllyDef> Num(string name, string zh, string en, int min, int max, Action<AllyDef, AllyValue> put)
        {
            return Opt(name, zh + "；能写成函数", en + "; may be a function", (d, v) => Number(name, v, min, max, x => put(d, x)));
        }


        internal static Dictionary<string, string> Help() { return Table.Help(); }


        internal static AllyDef Read(string source, string name, Row row)
        {
            var d = new AllyDef(source, name);
            FieldLog log = FieldLog.Say(source, d.What);
            if (name == AllyRules.Any) { log.Note(AllyRules.Any + " 是“哪种友方都算”的意思，不能当名字，不收"); return null; }
            row = row ?? new Row();
            if (row.ContainsKey("eats") && row.ContainsKey("eats_not")) { log.Note("eats 和 eats_not 只能写一样，两栏都不算"); row = new Row(row); row.Remove("eats"); row.Remove("eats_not"); }
            bool ok = Table.Read(d, row, log);
            if (ok && (d.Brain != null || d.Plan != null) && d.Control == null) log.Note("写了 " + (d.Brain != null ? "brain" : "plan") + "，没写 control = \"self\"：不会叫它，他只会站着");
            if (ok && d.Brain == null && d.Control != null && Equals(d.Control.Fixed, AllyControl.Self)) log.Note("control 写了 self，没写 brain：他只会站着");
            return ok ? d : null;
        }



        private static string Sounds(AllyDef d, object v)
        {
            var row = v as Row;
            if (row == null) return "要一张表，收 " + string.Join("、", SoundNames);
            foreach (KeyValuePair<string, object> kv in row)
                if (Array.IndexOf(SoundNames, kv.Key) < 0 || IsText(kv.Value) == null) ModRegistry.Say(d.What, "sounds 的 " + kv.Key + " 不看：只收 " + string.Join("、", SoundNames) + "，值要声音的名字");
                else d.Sounds[kv.Key] = (string)kv.Value;
            return null;
        }

        private static object IsText(object v) { var s = v as string; return string.IsNullOrEmpty(s) ? null : s; }

        private static string States(AllyDef d, object v, bool but)
        {
            var all = v as string[];
            if (all == null) return "要一串字符串";
            var l = new List<string>();
            foreach (string s in all)
                if (s != null && (Array.IndexOf(OwnStates, s) >= 0 || s.IndexOf(':') > 0)) l.Add(s);
                else ModRegistry.Say(d.What, "没有 " + (s ?? "null") + " 这种状态，丢掉；别的模组的写成 \"模组id:状态名\"");
            d.Listed = l.ToArray();
            d.ButThese = but;
            return null;
        }


        private static object Lines(object v)
        {
            var l = new List<AllyText>();
            var rows = v as object[][];
            var keys = v as string[];
            if (keys != null) foreach (string k in keys) l.Add(Line(k));
            else if (rows != null) foreach (object[] r in rows) l.Add(Line(r));
            else l.Add(Line(v));
            return l.Contains(null) ? null : l.ToArray();
        }


        internal static object[] Many(object v)
        {
            var l = v as List<object>;
            return l != null ? l.ToArray() : v as object[];
        }

        internal static AllyText Line(object v) { return Line(v, false); }


        internal static AllyText ButtonLine(object v) { return Line(v, true); }

        private static AllyText Line(object v, bool items)
        {
            var a = Many(v);
            string key = IsText(a != null && a.Length > 0 ? a[0] : v) as string;
            if (key == null) return null;
            var args = new object[a != null ? a.Length - 1 : 0];
            for (int i = 0; i < args.Length; i++)
            {
                int? n = ModRegistry.Whole(a[i + 1]);
                var item = items ? ItemArg.Of(a[i + 1]) : null;
                if (item != null) { args[i] = item; continue; }
                if (n == null) return null;
                args[i] = n.Value;
            }
            return new AllyText(key, args);
        }

        private static readonly string[] PieceNames = { "light", "standard", "special", "heavy", "old", "lining" };
        private static readonly string[] PieceIds = { ArmorDefs.PlateLight, ArmorDefs.PlateStandard, ArmorDefs.PlateSpecial, ArmorDefs.PlateHeavy, ArmorDefs.PlateOld, ArmorDefs.Lining };

        internal static object Pieces(object v)
        {
            var l = new List<AllyPiece>();
            var many = v is string || v is IDictionary ? null : v as IEnumerable;
            if (many != null) foreach (object o in many) l.Add(Piece(o)); else l.Add(Piece(v));
            return l.Contains(null) ? null : l.ToArray();
        }

        private static AllyPiece Piece(object v)
        {
            Row row = ModRegistry.Table(v);
            if (row == null) { AllyPiece own = null; Pick(v, PieceNames, PieceIds, id => own = new AllyPiece { Id = id }); return own; }
            var p = new AllyPiece { Dur = -1, Max = -1 };
            foreach (KeyValuePair<string, object> kv in row)
            {
                int? n = ModRegistry.Whole(kv.Value);
                if (n == null || n < 0 || n > MostHp) return null;
                switch (kv.Key)
                {
                    case "prot": p.Prot = n.Value; break;
                    case "eff": p.EffPct = Math.Min(100, n.Value); break;
                    case "dur": p.Dur = n.Value; break;
                    case "max": p.Max = n.Value; break;
                    case "temp": p.Temp = n.Value; break;
                    default: return null;
                }
            }
            if (p.Max < 0) p.Max = p.Dur;
            if (p.Dur < 0) p.Dur = p.Max;
            return p.Max < 1 ? null : p;
        }
    }
}
