using System;
using System.Collections.Generic;

namespace NightRun.Rules
{
    using Row = Dictionary<string, object>;
    using static NightRun.Rules.FieldRead;
    using static NightRun.Rules.FieldRows<NightRun.Rules.GroundKind>;




    internal static class GroundFields
    {
        private static readonly FieldTable<GroundKind> Table = new FieldTable<GroundKind>(
            Must("name", "字表键，玩家看到的名字", "Localization key, the name players see", (k, v) => (k.Name = v as string) == null ? "缺 name，不收" : null),
            Opt("desc", "试用，item、cover、tall 能写。字表键，鼠标指着它时说明框里多一行", "Trial, item, cover and tall only. Localization key of an extra line in the box shown when the mouse is over it",
                (k, v) => (k.Desc = v as string) == null ? "要字表键" : null),
            Key("form", "patch 地上一片（不写就是）；item 地上一件；cover 半人高，挡路、挡子弹、不挡视线；tall（试用）一人高，视线也挡", "patch, an area on the floor (default); item, an object on the floor; cover, waist high, blocks the way and bullets but not sight; tall (trial), taller than a person, blocks sight too",
                (k, v) => Pick(v, new[] { "patch", "item", "cover", "tall" }, new[] { GroundForm.Patch, GroundForm.Item, GroundForm.Cover, GroundForm.Tall }, x => k.Form = x) == null ? null : "form 只收 patch、item、cover、tall，不收这一条"),
            Opt("picture", "图名。先找你模组的图，再找长夜现成的；写成 item:物品 ID 就用那件物品的图。patch 也能写（试用）：照原大小铺在地上，48 像素一格；连成一片的另备 47 张拼图，图名后面接 _ 和邻格的数，上 1、右上 2、右 4、右下 8、下 16、左下 32、左 64、左上 128 加起来，斜的只在两边都有时才算。试用：也能写一组图名（new[] { \"scrap_a\", \"scrap_b\" }），照格子位置挑一张，同一格每次一样；给四张以上，挨着的不重样。写了一组的不拼片。不写画一个小方块，patch 只涂颜色",
                "Picture name. Your mod's pictures are searched first, then The Long Night's; item:item ID uses the picture of that item. A patch can have one too (trial): it is laid on the floor at its own size, 48 pixels to a tile; for patches that join up, add 47 pictures named with _ and the sum of the neighbours: up 1, up right 2, right 4, down right 8, down 16, down left 32, left 64, up left 128, where a diagonal only counts when both tiles beside it are there. Trial: it can also be a list of names (new[] { \"scrap_a\", \"scrap_b\" }); one is picked by the tile position, the same one every time, and with four or more no two neighbouring tiles look alike. A list is never joined up. A small square if left out; a patch is only coloured",
                Picture),
            Opt("color", "一片的颜色，写成 #7FBF3F，不写是淡绿。patch 只写了 picture 时不涂", "Colour of a patch, written like #7FBF3F, pale green if left out. Not painted when a patch has only a picture", (k, v) => { k.Color = GroundKind.Rgb(v as string); return k.Color < 0 ? "要写成 #7FBF3F 这样" : null; }),
            Flag("bleed", "试用。写真：挨了的人流血", "Trial. true: whoever is hurt bleeds", (k, x) => k.Bleed = x),
            Opt("side", "谁走上去、站着会触发：any（不写就是）、foe、ours、none", "Who triggers it by walking in or standing there: any (default), foe, ours, none",
                (k, v) => Pick(v, new[] { "any", "foe", "ours", "none" }, new[] { GroundSide.Any, GroundSide.Foe, GroundSide.Ours, GroundSide.None }, x => k.Side = x)),
            Flag("once", "写真：触发一次就没了；不写一直在", "true: gone after it triggers once; it stays if left out", (k, x) => k.Once = x),
            Num("damage", "触发一次掉多少生命，不写不掉", "HP lost per trigger, none if left out", 0, 9999, (k, n) => k.Damage = n),
            Num("pain", "触发一次加多少疼痛，不写不加", "Pain added per trigger, none if left out", 0, 9999, (k, n) => k.Ache = n),
            Num("radius", "0 到 2。写了就炸开这么多圈，和 strike_blast 一样算；不写只算踩到的人", "0 to 2. Blasts this many rings, worked out like strike_blast; only whoever stepped on it if left out", 0, 2, (k, n) => k.Radius = n),
            Untold(Num("hp", "耐久，cover、tall 能写；不写打不坏", "Durability, cover and tall only; cannot be broken if left out", 0, 9999, (k, n) => k.Durability = n)),
            Opt("spare", "炸开时谁不挨：hero、ours；不写敌我都挨", "Who the blast leaves out: hero, ours; everyone is hit if left out", (k, v) => { if (GroundKind.SpareNo(v as string) == 0) return "只收 hero、ours"; k.Spare = (string)v; return null; }),
            Opt("leave", "你离开这间房时：gone 没了（不写就是）；stay 留着，回来还在", "When you leave the room: gone, it disappears (default); stay, it is still there when you return",
                (k, v) => Pick(v, new[] { "gone", "stay" }, new[] { GroundLeave.Gone, GroundLeave.Stay }, x => k.Leave = x)),
            Flag("avoid", "试用，只有 patch 能写。写真：会伤着的敌人绕着它走，没有别的路才踩；不写敌人不管它，直接走过去", "Trial, patch only. true: enemies it would hurt walk around it and step in only when there is no other way; they ignore it and walk through if left out", (k, x) => k.Avoid = x),
            Flag("stands", "试用，只有 patch 能写。写真：这张图是立着的东西（椅子、路灯、牌子），画它时带影子；不写是铺在地上的（地毯、木板），没有影子。cover、tall 一律有影子", "Trial, patch only. true: the picture is something standing up (a chair, a lamp post, a sign) and is drawn with a shadow; if left out it lies flat on the floor (a rug, a pallet) and has none. cover and tall always have one", (k, x) => k.Upright = x),
            Num("width", "试用，cover、tall 能写。左右占几格宽，1（不写就是）或 2，见下面“占两格的掩体”", "Trial, cover and tall only. How many tiles wide it is, 1 (default) or 2, see \"Cover two tiles wide\" below", 1, 2, (k, n) => k.Width = n),
            Flag("sturdy", "试用，只有 cover 能写。写真：敌人的“轰掩体”轰不掉它，和箱子一样，能搜的东西写上；不写一轰就没", "Trial, cover only. true: the enemy card that blasts cover away cannot remove it, same as crates, use it for things that can be searched; one blast removes it if left out", (k, x) => k.Sturdy = x),
            Opt("topple", "试用，只有 tall 能写。推得倒、打得倒，一个字典，见下面“推得倒的东西”；不写推不倒", "Trial, tall only. It can be pushed or shot over, a dictionary, see \"Things that topple\" below; it cannot topple if left out", (k, v) =>
            {
                var row = v as Row;
                if (row == null) return "要一张表";
                k.Topple = new Topple();
                FieldLog log = Log(k);
                log.Unknown = (at, x) => at.Replace("topple.", "topple 没有 ") + " 这一栏，不看它";
                Topples.Read(k, row, log, "topple.");
                return null;
            }),
            Fn<Action<Row>>("enter", "函数：有人触发了它时叫", "Function: called when someone triggers it", Act, (k, f) => k.Enter = f),
            Fn<Action<Row>>("gone", "函数：它没了时叫，ctx 的 why 是 time、used、broken、lifted 或 toppled（推倒了）", "Function: called when it is gone; why in ctx is time, used, broken, lifted or toppled", Act, (k, f) => k.Gone = f));


        private static readonly FieldTable<GroundKind> Topples = new FieldTable<GroundKind>(
            Num("cells", "倒下压几格，1 到 3，不写是 2", "Tiles it lands on, 1 to 3, default 2", 1, 3, (k, n) => k.Topple.Cells = n),
            Num("pain", "被压住的人加多少疼痛，0 到 100，不写是 0", "Pain added to anyone under it, 0 to 100, default 0", 0, 100, (k, n) => k.Topple.Pain = n),
            Num("stun", "被压住的人眩晕几回合，0 到 3，不写是 0", "Rounds anyone under it is stunned, 0 to 3, default 0", 0, 3, (k, n) => k.Topple.Stun = n),
            Num("ap", "推一下花几点行动点，0 到 9，不写是 1", "AP to push it, 0 to 9, default 1", 0, 9, (k, n) => k.Topple.Ap = n),
            Flag("hit", "挨了子弹、爆炸会不会倒，不写是真", "Whether bullets and explosions knock it over, default true", (k, x) => k.Topple.Hit = x),
            Opt("into", "倒下以后，压住的格子变成哪一种东西：cover（不写就是），或你登记过的名字。一格一件", "What the tiles it lands on become: cover (default), or a name you registered. One piece per tile", (k, v) => Kind(k, v, x => k.Topple.Into = x)),
            Opt("into_wide", "往左右倒、压住的两格都空时，变成哪一种占两格的东西，写你登记过的名字。往上下倒，或者有一格放不下，照 into；不写都照 into", "What it becomes when it falls sideways onto two free tiles: the name of something you registered with width 2. When it falls up or down, or one of the tiles is taken, into is used; always into if left out", (k, v) => Kind(k, v, x => k.Topple.IntoWide = x)));

        private static AuthorField<GroundKind> Num(string name, string zh, string en, int lo, int hi, Action<GroundKind, int> put) { return Kept(name, zh, en, lo, hi, k => k.What, put); }

        private static string Picture(GroundKind k, object v)
        {
            k.Pictures = v is string ? null : FieldRead.Names(v);
            k.Picture = k.Pictures != null ? k.Pictures[0] : v as string;
            return k.Picture == null ? "要图名，或一组" : null;
        }

        private static string Kind(GroundKind k, object v, Action<string> put)
        {
            if (!(v is string)) return "要名字";
            put(GroundKinds.FullId(k.Source, (string)v));
            return null;
        }

        private static FieldLog Log(GroundKind k)
        {
            return FieldLog.Say(k.Source, k.What, (at, why, v, refuse) => refuse ? why : at + " 写错了，当没写");
        }


        internal static Dictionary<string, string> Help()
        {
            Dictionary<string, string> d = Table.Help();
            Topples.Tell(d, "topple.");
            return d;
        }


        internal static GroundKind Read(string source, string label, Row options)
        {
            var k = new GroundKind { Id = source + ":" + label, Source = source, Label = label };
            FieldLog log = Log(k);
            if (Array.IndexOf(GroundKinds.Reserved, label) >= 0) { log.Bad(label + " 是长夜占着的名字，不收"); return null; }
            if (!Table.Read(k, options ?? new Row(), log)) return null;
            if (GroundKinds.HpRefused(k.Form, k.Durability > 0, log.Note)) k.Durability = 0;
            if (k.Avoid && k.Form != GroundForm.Patch) { log.Note("avoid 只有 patch 能写，当没写"); k.Avoid = false; }
            if (k.Upright && k.Form != GroundForm.Patch) { log.Note("stands 只有 patch 能写，当没写"); k.Upright = false; }
            if (k.Desc != null && k.Form == GroundForm.Patch) { log.Note("desc 只有 item、cover、tall 能写，当没写"); k.Desc = null; }
            if (k.Topple != null && k.Form != GroundForm.Tall) { log.Note("topple 只有 tall 能写，当没写"); k.Topple = null; }
            if (k.Sturdy && k.Form != GroundForm.Cover) { log.Note("sturdy 只有 cover 能写，当没写"); k.Sturdy = false; }
            if (k.Width > 1 && !k.Solid) { log.Note("width 只有 cover、tall 能写 2，当成 1"); k.Width = 1; }
            if (k.Width > 1 && k.Topple != null) { log.Note("推得倒的立着只占一格，width 当成 1"); k.Width = 1; }
            if (k.Topple != null && k.Topple.Hit && k.Durability == 0) k.Durability = 1;
            return k;
        }
    }
}
