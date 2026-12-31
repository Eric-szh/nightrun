using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace NightRun.Rules
{
    using Row = Dictionary<string, object>;
    using static NightRun.Rules.FieldRead;


    internal static class FigureRead
    {

        internal static string Nums(object v, int least, int most, Action<double[]> put)
        {
            double[] a = Numbers(v);
            if (a == null || a.Length < least || most > 0 && a.Length > most) return "要 " + (most == least ? least.ToString() : most > 0 ? least + " 到 " + most : "至少 " + least) + " 个数";
            put(a);
            return null;
        }


        internal static string Line(object v, Action<double[]> put)
        {
            double[] got = null;
            string why = Nums(v, 6, 0, a => got = a) ?? (got.Length % 2 != 0 ? "x、y 要成对" : null);
            if (why == null) put(got);
            return why;
        }


        internal static string Color(object v, Action<string> put)
        {
            var s = v as string;
            if (string.IsNullOrEmpty(s) || s[0] == '#' && !IsColor(s)) return "要 #RRGGBB 或 colors 里的名字";
            put(s);
            return null;
        }

        private static double[] Numbers(object v)
        {
            var all = v is string ? null : v as IEnumerable;
            if (all == null) { double? one = Real(v); return one != null ? new[] { one.Value } : null; }
            var l = new List<double>();
            foreach (object o in all) { double? x = Real(o); if (x == null) return null; l.Add(x.Value); }
            return l.ToArray();
        }

        internal static double? Real(object v)
        {
            if (v is bool) return (bool)v ? 1 : 0;
            if (!(v is int || v is long || v is float || v is double)) return null;
            double d = Convert.ToDouble(v, CultureInfo.InvariantCulture);
            return d >= -100000 && d <= 100000 ? d : (double?)null;
        }

        internal static bool IsColor(string s) { return GroundKind.Rgb(s) >= 0; }


        internal static string Name(object v, string what, Action<string> put)
        {
            var s = v as string;
            int at = s != null ? s.IndexOf(':') : -1;
            if (at <= 0 || at == s.Length - 1) return "要一个登记过的" + what + "，写成 \"模组 id:名字\"";
            put(s);
            return null;
        }


        internal static void Each<D>(object v, string at, FieldLog log, Func<D> make, FieldTable<D> table, Action<string, D> put)
        {
            var row = v as Row;
            if (row == null) { log.Drop(at, "要一张表（Dictionary<string, object>）" + FieldLog.Got(v)); return; }
            foreach (KeyValuePair<string, object> kv in row)
            {
                var one = kv.Value as Row;
                string here = at + "." + kv.Key;
                if (one == null) { log.Drop(here, "要一张表" + FieldLog.Got(kv.Value)); continue; }
                D d = make();
                if (table.Read(d, one, log, here + ".")) put(kv.Key, d);
            }
        }


        internal static void ByFacing(object v, string at, FieldLog log, Action<int, object, string> read)
        {
            var row = v as Row;
            if (row == null) { log.Drop(at, "要一张表，收 side、front、back" + FieldLog.Got(v)); return; }
            foreach (KeyValuePair<string, object> kv in row)
            {
                int f = Array.IndexOf(Facings.Names, kv.Key);
                if (f < 0) log.Drop(at + "." + kv.Key, "只收 side、front、back");
                else read(f, kv.Value, at + "." + kv.Key);
            }
        }


        internal static void Motions(object v, string at, FieldLog log, Dictionary<string, string> into)
        {
            var row = v as Row;
            if (row == null) { log.Drop(at, "要一张表（哪一下 → 动作的名字）" + FieldLog.Got(v)); return; }
            foreach (KeyValuePair<string, object> kv in row)
            {
                string why = Array.IndexOf(MotionSlots.All, kv.Key) < 0 ? "没有这一下，只收 " + string.Join("、", MotionSlots.All) : Name(kv.Value, "动作", s => into[kv.Key] = s);
                if (why != null) log.Drop(at + "." + kv.Key, why);
            }
        }


        internal static void Pictures(object v, string at, FieldLog log, Dictionary<string, string> into)
        {
            string only = string.Join("、", BodyDef.PictureNames) + "、" + BodyDef.Near + "、" + Arms;
            var row = v as Row;
            if (row == null) { log.Drop(at, "要一张表，收 " + only + FieldLog.Got(v)); return; }
            foreach (KeyValuePair<string, object> kv in row)
            {
                string why = kv.Key == Arms ? NearArms(kv.Value, into)
                    : kv.Key != BodyDef.Near && Array.IndexOf(BodyDef.PictureNames, kv.Key) < 0 ? "只收 " + only : Text(kv.Value, s => into[kv.Key] = s);
                if (why != null) log.Drop(at + "." + kv.Key, why);
            }
        }

        internal const string Arms = "shoulder_arms";


        internal static string NearArms(object v, Dictionary<string, string> into)
        {
            string[] a = null;
            if (Texts(v, x => a = x) != null || a.Length != BodyDef.NearArms.Length || Array.Exists(a, string.IsNullOrEmpty)) return "要三张图名：拿长枪、拿手枪、两手各一把";
            for (int i = 0; i < a.Length; i++) into[BodyDef.NearArms[i]] = a[i];
            return null;
        }
    }


    internal static class BodyFields
    {
        private const string Sheet = "写法同 register_enemy 的 picture，原大小或放大 3 倍都认", SheetEn = "same format as picture in register_enemy; original size or scaled up 3 times";

        private sealed class Draft { internal readonly BodyDef Of = new BodyDef(); internal FieldLog Log; }

        internal static readonly FieldTable<FigurePart> Part = new FieldTable<FigurePart>(
            FieldRows<FigurePart>.Opt("src", "从哪张底图切：" + string.Join("、", BodyDef.PictureNames), "Which picture to cut from: " + string.Join(", ", BodyDef.PictureNames), (p, v) => Pick(v, BodyDef.PictureNames, BodyDef.PictureNames, s => p.Src = s)),
            FieldRows<FigurePart>.Opt("poly", "切割线，底图上的点一个接一个：[x, y, x, y…]，至少三个点", "Outline to cut along, points on the picture: [x, y, x, y...], at least three", (p, v) => FigureRead.Line(v, a => p.Poly = a)),
            FieldRows<FigurePart>.Opt("a", "靠身子那头的关节在底图上的位置 [x, y]；贴一整块的就这一个", "Joint nearer the body, on the picture, [x, y]; the only one for a piece that is just stuck on", (p, v) => FigureRead.Nums(v, 2, 2, a => p.A = a)),
            FieldRows<FigurePart>.Opt("b", "另一头的关节", "The other joint", (p, v) => FigureRead.Nums(v, 2, 2, a => p.B = a)),
            FieldRows<FigurePart>.Opt("at", "a 放在身上哪一点 [x, y]，从胯量起；不写照骨架", "Where a goes on the body, [x, y] from the hips; from the skeleton if left out", (p, v) => FigureRead.Nums(v, 2, 2, a => p.At = a)),
            FieldRows<FigurePart>.Opt("fill", "切完再补的颜色，一串 [x0, y0, x1, y1, 颜色]：右下角不含，颜色写 #RRGGBB 或 colors 里的名字", "Color added after cutting, a list of [x0, y0, x1, y1, color]; the lower right corner is excluded, color is #RRGGBB or a name from colors", (p, v) => Fills(p, v)),
            FieldRows<FigurePart>.Flag("dark", "块里的深色线留着；不写是去掉", "Keep dark lines inside the piece; removed by default", (p, b) => p.Dark = b),
            FieldRows<FigurePart>.Opt("soft", "块里的深色线换成哪种颜色的暗调，写 colors 里的名字", "Turn dark lines inside the piece into a darker shade of this color, a name from colors", (p, v) => FigureRead.Color(v, s => p.Soft = s)),
            FieldRows<FigurePart>.Flag("mirror", "照图中线翻过来用：只画了一边的腿写它", "Use it flipped around the middle of the picture, for legs drawn on one side only", (p, b) => p.Mirror = b));

        private static readonly FieldTable<Draft> Table = new FieldTable<Draft>(
            FieldRows<Draft>.Must("like", "照哪个登记过的人抄，没写的栏全跟他；长夜自己的是 nightrun:man、nightrun:rat、nightrun:dog。写自己的名字是一副全新的身子，不跟任何人，这样写要同时写 skeleton", "Which registered body to copy; every field left out follows it. The built-in ones are nightrun:man, nightrun:rat and nightrun:dog. Naming itself starts a new body that follows nobody, and then skeleton must be written too", (d, v) => FigureRead.Name(v, "人", s => d.Of.Like = s)),
            Picture("side", "侧面：64×64，两臂向右平伸，腿叉开，空手", "Side view: 64x64, both arms straight out to the right, legs apart, empty hands"),
            Picture("front_back", "正面和背面：128×64，左边正面、右边背面，两臂平伸", "Front and back: 128x64, front on the left, back on the right, arms straight out"),
            Picture("step_front", "正面迈一步：64×64", "Front view taking a step: 64x64"),
            Picture("step_back", "背面迈一步：64×64", "Back view taking a step: 64x64"),
            Picture("kneel_front", "正面蹲着的腿：64×64，只看胯以下，外圈描边用 #292234（那个颜色不看）。不写照 like 那副换成他的颜色", "Legs kneeling, front view: 64x64, only below the hips is used, outlined in #292234 (that color is skipped). If left out, the copied body's in this body's colors"),
            Picture("kneel_back", "背面蹲着的腿，同上", "Legs kneeling, back view, as above"),
            FieldRows<Draft>.Opt(BodyDef.Near, "近景：镜头停在肩后时画的上半身，128×128，不画手臂，关键色画法和底图一样；不跟 like。不写就用背面的小人放大", "Close-up of the upper body seen over the shoulder, 128x128, no arms, same key colors as the other pictures; not copied from like. The small back view is enlarged if left out", (d, v) => Text(v, s => d.Of.Pictures[BodyDef.Near] = s)),
            FieldRows<Draft>.Opt(FigureRead.Arms, "近景的手臂，一串三张图名：拿长枪、拿手枪、两手各一把，大小同 shoulder", "Arms for the close-up, three picture names: long gun, handgun, one in each hand; same size as shoulder", (d, v) => FigureRead.NearArms(v, d.Of.Pictures)),
            FieldRows<Draft>.Opt("parts", "哪一块怎么切：side、front、back 各一张表，块名 → " + string.Join("、", Part.Fields.Select(f => f.Name)) + "，只写要改的；块名见骨架的 limbs、fixed",
                "How each piece is cut: a table each for side, front and back, piece name to " + string.Join(", ", Part.Fields.Select(f => f.Name)) + "; only what differs. Piece names are in limbs and fixed of the skeleton",
                (Draft d, object v, string at) => Parts(v, at, d.Log, d.Of.Parts)),
            FieldRows<Draft>.Opt("bones", "手脚名 → [靠身子那节, 另一节] 各多长", "Limb name to [upper length, lower length]", (Draft d, object v, string at) => FigureLists.Numbers(v, at, d.Log, 1, 2, d.Of.Bones)),
            FieldRows<Draft>.Opt("colors", "补洞的颜色：sleeve 袖子、pants 裤子、shin 小腿、skin 手、vest 衣服，写成 #RRGGBB；多写一种 skirt 就画大衣下摆。不写从底图里自动取",
                "Colors for gaps: sleeve, pants, shin, skin (hands), vest, as #RRGGBB; also writing skirt draws the lower part of a long coat. Taken from the pictures if left out", (Draft d, object v, string at) => Colors(d, v, at)),
            FieldRows<Draft>.Opt("scale", "画多大，百分数，60 到 200", "Size in percent, 60 to 200", (Draft d, object v, string at) => d.Log.Int(at, v, 60, 200, n => d.Of.Scale = n)),
            FieldRows<Draft>.Opt("carry", "没翻脸的时候手里拿的那件，一张图名；原大小照画，翻脸以后换成武器", "Something held while not hostile, a picture name; drawn at its own size and replaced by the weapon once hostile", (d, v) => Text(v, s => d.Of.Carry = s)),
            FieldRows<Draft>.Opt("carry_grip", "手握在 carry 那张图的哪一点 [x, y]，单手提着；不写是两手抱着（motions 的 idle_long、walk_long 换成 nightrun:carry_idle、nightrun:carry_walk）", "The point [x, y] of the carry picture held in one hand; if left out it is held in both arms (set motions idle_long and walk_long to nightrun:carry_idle and nightrun:carry_walk)", (d, v) => FigureRead.Nums(v, 2, 2, a => d.Of.CarryGrip = a)),
            FieldRows<Draft>.Opt("skeleton", "用哪副骨架；不写跟 like", "Which skeleton to use; follows like if left out", (d, v) => FigureRead.Name(v, "骨架", s => d.Of.Skeleton = s)),
            FieldRows<Draft>.Opt("motions", "哪几下换成别的动作，哪一下 → 动作的名字：" + string.Join("、", MotionSlots.All), "Motions to replace, slot to motion name: " + string.Join(", ", MotionSlots.All),
                (Draft d, object v, string at) => FigureRead.Motions(v, at, d.Log, d.Of.Motions)));

        private static AuthorField<Draft> Picture(string name, string zh, string en) { return FieldRows<Draft>.Opt(name, zh + "；" + Sheet, en + "; " + SheetEn, (d, v) => Text(v, s => d.Of.Pictures[name] = s)); }

        internal static Dictionary<string, string> Help()
        {
            Dictionary<string, string> d = Table.Help();
            Part.Tell(d, "parts.");
            return d;
        }

        internal static BodyDef Read(string source, string name, Row row)
        {
            var d = new Draft();
            d.Of.Id = source + ":" + name; d.Of.What = source + " 的人 " + name;
            d.Log = FieldLog.Say(source, d.Of.What);
            return Table.Read(d, row ?? new Row(), d.Log) ? d.Of : null;
        }

        internal static void Parts(object v, string at, FieldLog log, Dictionary<string, FigurePart>[] into)
        {
            FigureRead.ByFacing(v, at, log, (f, x, here) => FigureRead.Each(x, here, log, () => new FigurePart(), Part, (n, p) => into[f][n] = p));
        }

        private static string Fills(FigurePart p, object v)
        {
            var l = new List<PartFill>();
            var all = v is string ? null : v as IEnumerable;
            if (all != null) foreach (object o in all)
            {
                object[] f = FigureLists.Items(o);
                double?[] n = f != null && f.Length == 5 ? f.Take(4).Select(FigureRead.Real).ToArray() : null;
                if (n == null || n.Contains(null) || FigureRead.Color(f[4], s => { }) != null) { all = null; break; }
                l.Add(new PartFill { X0 = (int)n[0], Y0 = (int)n[1], X1 = (int)n[2], Y1 = (int)n[3], Color = (string)f[4] });
            }
            if (all == null) return "要一串 [x0, y0, x1, y1, 颜色]";
            p.Fill = l.ToArray();
            return null;
        }

        private static void Colors(Draft d, object v, string at)
        {
            var row = v as Row;
            if (row == null) { d.Log.Drop(at, "要一张表（名字 → #RRGGBB）" + FieldLog.Got(v)); return; }
            foreach (KeyValuePair<string, object> kv in row)
                if (!FigureRead.IsColor(kv.Value as string)) d.Log.Drop(at + "." + kv.Key, "要 #RRGGBB" + FieldLog.Got(kv.Value));
                else d.Of.Colors[kv.Key] = (string)kv.Value;
        }
    }


    internal static class FigureLists
    {
        internal static object[] Items(object v) { return v is string ? null : (v as IEnumerable)?.Cast<object>().ToArray(); }


        internal static void Numbers(object v, string at, FieldLog log, int least, int most, Dictionary<string, double[]> into)
        {
            var row = v as Row;
            if (row == null) { log.Drop(at, "要一张表（名字 → 几个数）" + FieldLog.Got(v)); return; }
            foreach (KeyValuePair<string, object> kv in row) { string why = FigureRead.Nums(kv.Value, least, most, a => into[kv.Key] = a); if (why != null) log.Drop(at + "." + kv.Key, why + FieldLog.Got(kv.Value)); }
        }
    }


    internal static class MotionFields
    {
        private const int MostFrames = 250;

        private sealed class Draft { internal readonly MotionDef Of = new MotionDef(); internal FieldLog Log; }


        private sealed class Item
        {
            internal readonly string Name, Zh, En; internal readonly int Least, Most; internal readonly bool Steps;
            internal Item(string name, int least, int most, string zh, string en, bool steps = false) { Name = name; Least = least; Most = most; Zh = zh; En = en; Steps = steps; }
        }

        private static readonly Item[] Items =
        {
            new Item("bob", 1, 1, "胯往下几格", "hips down"),
            new Item("lean", 1, 1, "上身前倾几格；正面、背面是往右晃", "upper body forward; sideways in front and back views"),
            new Item("head", 2, 2, "头再挪 [x, y]", "head offset [x, y]"),
            new Item("hand", 2, 4, "握武器的手离肩膀 [x, y]；正面、背面后面可以再写肘 [x, y, 肘 x, 肘 y]", "weapon hand from its shoulder [x, y]; front and back may add the elbow [x, y, elbow x, elbow y]"),
            new Item("off", 2, 4, "另一只手，写法同 hand", "the other hand, like hand"),
            new Item("wang", 1, 1, "武器的角度，0 朝前，90 朝下", "weapon angle, 0 forward, 90 down"),
            new Item("arm", 3, 3, "握武器那条胳膊的三个角度：[上臂朝哪, 肘弯多少, 武器比小臂多转多少]，写了就不写 hand、wang", "three angles of the weapon arm: [upper arm, elbow bend, weapon past the forearm]; replaces hand and wang"),
            new Item("out", 3, 3, "arm 那三节往身子外侧张开几度，转成正面、背面时用", "how far those three open outward, used when turned to front or back"),
            new Item("turn", 1, 2, "枪口上下偏一度，arm 的上臂、武器各跟着转几成；不写是 [1, 0]", "how much the upper arm and the weapon follow the aim angle; defaults to [1, 0]"),
            new Item("chest", 1, 1, "转成正面时几成是横在胸前的拿法，0 到 1", "in front view, share of the held-across-the-chest pose, 0 to 1"),
            new Item("kick", 1, 1, "后坐几格", "recoil"),
            new Item("jerk", 1, 1, "枪口上跳几度，往上是负数", "muzzle climb in degrees, negative is up"),
            new Item("low", 1, 1, "枪低垂几格", "gun lowered"),
            new Item("reach", 1, 1, "侧面手枪伸出去多远", "how far a pistol is held out in side view"),
            new Item("point", 1, 1, "正面、背面手枪伸出去指着目标几成，0 到 1", "front and back: how far a pistol is pointed at the target, 0 to 1"),
            new Item("carry", 1, 1, "不瞄，抱着走：侧面写枪口的角度；正面、背面写 1", "carried, not aimed: the muzzle angle in side view, 1 in front and back"),
            new Item("swing", 1, 1, "正面、背面走路时手臂前后摆几格", "arm swing while walking, front and back"),
            new Item("coat", 1, 1, "会晃的那块摆几度", "swing of the loose piece in degrees"),
            new Item("rot", 1, 1, "整个人绕脚转几度，往后倒是负数", "whole body rotation around the feet, negative falls backward"),
            new Item("move", 2, 2, "整个人挪 [x, y]", "whole body offset [x, y]"),
            new Item("drop", 3, 3, "武器脱手后在哪、转了几度 [x, y, 角度]；写了手里就不画", "where the dropped weapon lies [x, y, angle]; not drawn in hand then"),
            new Item("empty", 1, 1, "true：手里不画东西", "true: nothing in hand", true),
            new Item("mag", 1, 1, "true：另一只手捏着弹匣", "true: the other hand holds a magazine", true),
            new Item("kneel", 1, 1, "true：正面、背面换成蹲着的腿", "true: kneeling legs in front and back views", true),
        };
        private const string FeetZh = "手脚名 → 脚的位置 [x, y, 脚尖角度]；正面、背面是 [x, y, 抬没抬]", FeetEn = "limb name to foot position [x, y, toe angle]; in front and back views [x, y, lifted]";

        private const string PartsZh = "块名或手脚名 → 单独挪它 [x, y, 再转几度, 换不换]，后两个可以不写；手脚挪的是根部，不转；第四个是 1 时这一块改用骨架里写的 alt", PartsEn = "piece or limb name to [x, y, extra angle, swap] to move it alone; the last two are optional; limbs move at the root and do not turn; swap 1 uses the piece named by alt in the skeleton";

        private static readonly FieldTable<Draft> Table = new FieldTable<Draft>(
            FieldRows<Draft>.Must("frames", "一共几帧，一帧 40 毫秒，1 到 " + MostFrames, "How many frames, 40 ms each, 1 to " + MostFrames, (d, v) => { int? n = ModRegistry.Whole(v); if (n == null || n < 1 || n > MostFrames) return "要整数，1 到 " + MostFrames; d.Of.Frames = n.Value; return null; }),
            FieldRows<Draft>.Must("side", "侧面的关键帧：[第几帧, 姿势] 一串，姿势见 pose.", "Key frames in side view: a list of [frame, pose]; see pose.", (d, v) => Keys(d, "side", v)),
            FieldRows<Draft>.Opt("front", "正面的关键帧。不写：侧面写了 arm 的转过来看，没写 arm 的整个转成侧面做", "Key frames in front view. If left out, a side view with arm is turned; without arm the whole motion is played in side view", (d, v) => Keys(d, "front", v)),
            FieldRows<Draft>.Opt("back", "背面的关键帧，同上", "Key frames in back view, as above", (d, v) => Keys(d, "back", v)),
            FieldRows<Draft>.Opt("skeleton", "给哪副骨架用；不写是 nightrun:man", "Which skeleton it is for; defaults to nightrun:man", (d, v) => FigureRead.Name(v, "骨架", s => d.Of.Skeleton = s)),
            FieldRows<Draft>.Flag("loop", "写 true：放完接着从头放，走路这样写。一圈走几格看 `frames` 和骨架的 `cell`：人走一格 0.13 秒，16 帧一圈走约 5 格", "true: starts over at the end, as a walk does. How many cells one round covers depends on `frames` and the skeleton's `cell`: a person takes 0.13 seconds per cell, so a 16-frame round covers about 5 cells", (d, b) => d.Of.Loop = b),
            FieldRows<Draft>.Flag("add", "写 true：数加在站着的姿势上，不是换掉它", "true: numbers are added to the standing pose instead of replacing it", (d, b) => d.Of.Adds = b),
            FieldRows<Draft>.Opt("flash", "哪几帧枪口有火光，一串帧号", "Frames with a muzzle flash, a list of frame numbers", (d, v) => FigureRead.Nums(v, 1, 0, a => d.Of.Flash = a.Select(x => (int)x).ToArray())));

        internal static Dictionary<string, string> Help()
        {
            Dictionary<string, string> d = Table.Help();
            foreach (Item i in Items) d["pose." + i.Name] = i.Zh + " | " + i.En;
            d["pose.feet"] = FeetZh + " | " + FeetEn;
            d["pose.parts"] = PartsZh + " | " + PartsEn;
            return d;
        }

        internal static MotionDef Read(string source, string name, Row row)
        {
            var d = new Draft();
            d.Of.Id = source + ":" + name; d.Of.What = source + " 的动作 " + name;
            d.Log = FieldLog.Say(source, d.Of.What);
            return Table.Read(d, row ?? new Row(), d.Log) ? d.Of : null;
        }


        private static string Keys(Draft d, string facing, object v)
        {
            object[] all = FigureLists.Items(v);
            if (all == null || all.Length == 0) return "要一串 [第几帧, 姿势]";
            var tracks = new List<PoseTrack>();
            int last = -1;
            for (int i = 0; i < all.Length; i++)
            {
                object[] key = FigureLists.Items(all[i]);
                int? at = key != null && key.Length == 2 ? ModRegistry.Whole(key[0]) : null;
                var pose = at != null ? key[1] as Row : null;
                if (pose == null) return "第 " + (i + 1) + " 个要 [第几帧, 姿势]";
                if (at <= last) return "第 " + (i + 1) + " 个的帧号 " + at + " 没有比前一个大";
                last = at.Value;
                foreach (KeyValuePair<string, object> kv in pose) Put(d, tracks, last, facing + "[" + i + "]." + kv.Key, kv.Key, kv.Value);
            }
            if (tracks.Exists(t => t.Name == "arm") && tracks.Exists(t => t.Name == "hand" || t.Name == "wang")) return "写了 arm 就不能再写 hand、wang";
            d.Of.Tracks[Array.IndexOf(Facings.Names, facing)] = tracks;
            return null;
        }

        private static void Put(Draft d, List<PoseTrack> tracks, int frame, string at, string name, object v)
        {
            if (name == "feet" || name == "legs")
            {
                var feet = new Dictionary<string, double[]>();
                FigureLists.Numbers(v, at, d.Log, 2, 3, feet);
                foreach (KeyValuePair<string, double[]> kv in feet) Track(tracks, FigurePose.Feet + kv.Key, false).Add(frame, kv.Value);
                return;
            }
            if (name == "parts")
            {
                var moved = new Dictionary<string, double[]>();
                FigureLists.Numbers(v, at, d.Log, 2, 4, moved);
                foreach (KeyValuePair<string, double[]> kv in moved) Track(tracks, FigurePose.Part + kv.Key, false).Add(frame, kv.Value);
                return;
            }
            Item item = Array.Find(Items, i => i.Name == name);
            if (item == null) { d.Log.Note("没有 " + at + " 这一项，不看它"); return; }
            string why = FigureRead.Nums(v, item.Least, item.Most, a => Track(tracks, name, item.Steps).Add(frame, a));
            if (why != null) d.Log.Drop(at, why + FieldLog.Got(v));
        }

        private static PoseTrack Track(List<PoseTrack> tracks, string name, bool steps)
        {
            PoseTrack t = tracks.Find(x => x.Name == name);
            if (t == null) tracks.Add(t = new PoseTrack(name, steps));
            return t;
        }
    }


    internal static class SkeletonFields
    {
        private sealed class Draft { internal readonly SkeletonDef Of = new SkeletonDef(); internal FieldLog Log; internal FrameDef At(int f) { return Of.Frames[f] ?? (Of.Frames[f] = new FrameDef()); } }

        private static AuthorField<D> Vec<D>(string name, string zh, string en, int least, int most, Action<D, double[]> put) { return FieldRows<D>.Opt(name, zh, en, (d, v) => FigureRead.Nums(v, least, most, a => put(d, a))); }

        private static readonly FieldTable<LimbDef> Limb = new FieldTable<LimbDef>(
            FieldRows<LimbDef>.Must("from", "从身上哪一点长出来 [x, y]", "Where it grows from [x, y]", (l, v) => FigureRead.Nums(v, 2, 2, a => l.From = a)),
            FieldRows<LimbDef>.Must("parts", "两节各用哪一块，靠身子的在前；只写一块就是一整条不弯的", "Pieces for the two halves, the one nearer the body first; a single piece never bends", (l, v) => Texts(v, a => l.Parts = a) ?? (l.Parts.Length < 1 || l.Parts.Length > 2 ? "要一块或两块" : null)),
            Vec<LimbDef>("bones", "两节各多长；写了两块就要写", "Length of the two halves; required with two pieces", 2, 2, (l, a) => l.Bones = a),
            Vec<LimbDef>("joints", "根部、关节补的圆多大", "Radius of the discs at the root and the joint", 1, 2, (l, a) => l.Joints = a),
            FieldRows<LimbDef>.Opt("colors", "joints、middle 那几个圆的颜色，colors 里的名字；写了它们就要写", "Colors of the joints and middle discs, names from colors; required with them", (l, v) => Texts(v, a => l.Colors = a)),
            Vec<LimbDef>("rest", "脚的位置从哪一点量起 [x, y]；手不写，从肩膀量", "Point the foot position is measured from [x, y]; leave out for hands, which use the shoulder", 2, 2, (l, a) => l.Rest = a),
            Vec<LimbDef>("rest_up", "抬着脚时从哪一点量起", "The same for a lifted foot", 2, 2, (l, a) => l.RestUp = a),
            FieldRows<LimbDef>.Opt("end", "末端贴哪一块；写两块是踩着的、抬着的", "Piece at the end; two are planted and lifted", (l, v) => Texts(v, a => l.End = a)),
            FieldRows<LimbDef>.Opt("pad", "关节上盖哪一块", "Piece over the joint", (l, v) => Text(v, s => l.Pad = s)),
            FieldRows<LimbDef>.Opt("bend", "关节往哪边弯：1 或 -1", "Which way the joint bends: 1 or -1", (l, v) => { int? n = ModRegistry.Whole(v); if (n != 1 && n != -1) return "要 1 或 -1"; l.Bend = n.Value; return null; }),
            FieldRows<LimbDef>.Flag("upper", "写 true：跟着上身前倾、后坐，手都是", "true: moves with the upper body; all arms do", (l, b) => l.Upper = b),
            FieldRows<LimbDef>.Flag("root_on_top", "写 true：靠身子那节盖在另一节上面", "true: the half nearer the body is drawn over the other", (l, b) => l.RootOnTop = b),
            Vec<LimbDef>("middle", "两腿中间补的圆多大", "Radius of the disc between the legs", 1, 1, (l, a) => l.Middle = a[0]),
            FieldRows<LimbDef>.Opt("like", "正面、背面写：它是侧面的哪一条，侧面的动作转过来时照它", "Front and back: which side-view limb this is, used when a side motion is turned", (l, v) => Text(v, s => l.Like = s)));

        private static readonly FieldTable<FixedDef> Fixed = new FieldTable<FixedDef>(
            Vec<FixedDef>("at", "贴在身上哪一点 [x, y]", "Where it goes [x, y]", 2, 2, (f, a) => f.At = a),
            FieldRows<FixedDef>.Opt("part", "用哪一块；不写就是同名的", "Which piece; the one with the same name if left out", (f, v) => Text(v, s => f.Part = s)),
            FieldRows<FixedDef>.Opt("alt", "姿势的 parts 叫换时改用哪一块（张嘴的头）", "Piece used when parts in the pose asks to swap, such as an open mouth", (f, v) => Text(v, s => f.Alt = s)),
            FieldRows<FixedDef>.Flag("upper", "写 false：不跟着上身前倾", "false: does not lean with the upper body", (f, b) => f.Upper = b),
            FieldRows<FixedDef>.Flag("head", "写 true：是头，跟着姿势的 head 挪", "true: this is the head and follows head in the pose", (f, b) => f.Head = b),
            Vec<FixedDef>("swing", "跟着姿势的 coat 摆几成", "Share of coat in the pose it swings by", 1, 1, (f, a) => f.Swing = a[0]));

        private static readonly FieldTable<HoldDef> Hold = new FieldTable<HoldDef>(
            FieldRows<HoldDef>.Must("main", "握武器的是哪条", "Limb that holds the weapon", (h, v) => Text(v, s => h.Main = s)),
            FieldRows<HoldDef>.Must("off", "另一只手是哪条", "The other hand", (h, v) => Text(v, s => h.Off = s)),
            Vec<HoldDef>("butt", "长枪枪尾顶在哪 [x, y]：侧面从肩膀量，正面、背面从胯量", "Where the butt of a long gun rests [x, y]: from the shoulder in side view, from the hips otherwise", 2, 2, (h, a) => h.Butt = a),
            Vec<HoldDef>("shift", "正面、背面枪口偏一档，枪尾挪几格", "Front and back: how far the butt moves per aim step", 1, 1, (h, a) => h.Shift = a[0]));

        private static readonly FieldTable<Draft> Table = new FieldTable<Draft>(
            FieldRows<Draft>.Must("limbs", "手脚：side、front、back 各一张表，手脚名 → " + Names(Limb) + "。只写 side 的，朝哪边都画侧面", "Limbs: a table each for side, front and back, limb name to " + NamesEn(Limb) + ". With side only, side view is drawn whichever way it faces",
                (Draft d, object v, string at) => FigureRead.ByFacing(v, at, d.Log, (f, x, here) => FigureRead.Each(x, here, d.Log, () => new LimbDef(), Limb, (n, l) => d.At(f).Limbs[n] = l))),
            FieldRows<Draft>.Opt("fixed", "直接贴在身上的块，同样分三张表，名字 → " + Names(Fixed), "Pieces stuck on the body, again three tables, name to " + NamesEn(Fixed),
                (Draft d, object v, string at) => FigureRead.ByFacing(v, at, d.Log, (f, x, here) => FigureRead.Each(x, here, d.Log, () => new FixedDef(), Fixed, (n, p) => { p.Part = p.Part ?? n; d.At(f).Fixed[n] = p; }))),
            FieldRows<Draft>.Must("order", "各朝向从后往前画什么，一串：手脚名、块名；空格隔开的几样一起描一圈边；竖线隔开的几样，离镜头远的先画；写成 [名字, 百分数] 压暗。hands 是拿武器的两只手和武器，hands_behind 是其中被身子挡住的，skirt 是大衣下摆",
                "What each view draws, back to front: limb or piece names; several separated by spaces share one outline; several joined with a vertical bar are drawn farthest first; [name, percent] darkens. hands is both hands with the weapon, hands_behind the part hidden by the body, skirt the lower part of a coat",
                (Draft d, object v, string at) => FigureRead.ByFacing(v, at, d.Log, (f, x, here) => Order(d, f, x, here))),
            FieldRows<Draft>.Opt("hold", "哪两只手拿武器，同样分三张表：" + Names(Hold) + "；不写就不画武器", "Which hands hold the weapon, again three tables: " + NamesEn(Hold) + "; no weapon is drawn if left out",
                (Draft d, object v, string at) => FigureRead.ByFacing(v, at, d.Log, (f, x, here) =>
                {
                    var h = new HoldDef();
                    var row = x as Row;
                    if (row == null) d.Log.Drop(here, "要一张表" + FieldLog.Got(x)); else if (Hold.Read(h, row, d.Log, here + ".")) d.At(f).Hold = h;
                })),
            FieldRows<Draft>.Opt("colors", "补洞的颜色从哪一块取，同样分三张表：名字 → 块名，或 [块名, 切割线]", "Which piece each gap color is taken from, again three tables: name to piece, or [piece, outline]",
                (Draft d, object v, string at) => FigureRead.ByFacing(v, at, d.Log, (f, x, here) => Colors(d, f, x, here))),
            FieldRows<Draft>.Opt("skirt", "大衣下摆，同样分三张表：[腰左, 腰右, 腰高, 下沿左, 下沿右, 下沿高, 缝宽]", "Lower part of a coat, again three tables: [waist left, waist right, waist y, hem left, hem right, hem y, gap]",
                (Draft d, object v, string at) => FigureRead.ByFacing(v, at, d.Log, (f, x, here) =>
                {
                    string why = FigureRead.Nums(x, 7, 7, a => d.At(f).Skirt = new SkirtDef { X0 = a[0], X1 = a[1], Top = a[2], X2 = a[3], X3 = a[4], Bottom = a[5], Gap = a[6] });
                    if (why != null) d.Log.Drop(here, why);
                })),
            FieldRows<Draft>.Opt("cell", "走一格多少秒，0.05 到 2；不写是 0.13", "Seconds to walk one cell, 0.05 to 2; defaults to 0.13", (d, v) => { double? n = FigureRead.Real(v); if (!(n >= 0.05 && n <= 2)) return "要 0.05 到 2"; d.Of.Cell = n.Value; return null; }),
            FieldRows<Draft>.Must("motions", "哪一下用哪个动作，至少写 idle_melee：" + string.Join("、", MotionSlots.All), "Which motion each slot uses, idle_melee at least: " + string.Join(", ", MotionSlots.All),
                (Draft d, object v, string at) => FigureRead.Motions(v, at, d.Log, d.Of.Motions)));

        private static string Names<D>(FieldTable<D> t) { return string.Join("、", t.Fields.Select(f => f.Name + " " + f.Zh)); }
        private static string NamesEn<D>(FieldTable<D> t) { return string.Join(", ", t.Fields.Select(f => f.Name + " (" + f.En + ")")); }

        internal static Dictionary<string, string> Help()
        {
            Dictionary<string, string> d = Table.Help();
            Limb.Tell(d, "limbs.");
            Fixed.Tell(d, "fixed.");
            Hold.Tell(d, "hold.");
            return d;
        }

        internal static SkeletonDef Read(string source, string name, Row row)
        {
            var d = new Draft();
            d.Of.Id = source + ":" + name; d.Of.What = source + " 的骨架 " + name;
            d.Log = FieldLog.Say(source, d.Of.What);
            if (!Table.Read(d, row ?? new Row(), d.Log)) return null;
            if (d.Of.Frames[Facings.Side] == null || !d.Of.Motions.ContainsKey("idle_melee")) { d.Log.Note((d.Of.Motions.ContainsKey("idle_melee") ? "limbs 里没有 side" : "motions 里没有 idle_melee") + "，整条不收"); return null; }
            for (int f = 0; f < Facings.Count; f++) if (!Fits(d, f)) return null;
            return d.Of;
        }


        private static bool Fits(Draft d, int f)
        {
            FrameDef at = d.Of.Frames[f];
            if (at == null) return true;
            foreach (KeyValuePair<string, LimbDef> l in at.Limbs)
            {
                string lacks = l.Value.Parts.Length == 2 && l.Value.Bones == null ? "写了两块就要写 bones" : (l.Value.Joints != null || l.Value.Middle > 0) && l.Value.Colors == null ? "写了 joints、middle 就要写 colors" : null;
                if (lacks != null) { d.Log.Note("limbs." + Facings.Names[f] + "." + l.Key + "：" + lacks + "，整条不收"); return false; }
            }
            HoldDef h = at.Hold;
            if (h != null && !new[] { h.Main, h.Off }.All(n => at.Limbs.ContainsKey(n) && at.Limbs[n].Parts.Length == 2)) { d.Log.Drop("hold." + Facings.Names[f], "limbs 里没有 " + h.Main + "、" + h.Off + " 这两条两节的"); at.Hold = null; }
            foreach (OrderStep s in at.Order)
                foreach (string n in s.Names)
                    if (!at.Limbs.ContainsKey(n) && !at.Fixed.ContainsKey(n) && Array.IndexOf(Words, n) < 0) { d.Log.Note("order." + Facings.Names[f] + "：没有 " + n + " 这一样，整条不收"); return false; }
            return true;
        }
        internal const string Hands = "hands", HandsBehind = "hands_behind", Skirt = "skirt";
        private static readonly string[] Words = { Hands, HandsBehind, Skirt };

        private static void Order(Draft d, int f, object v, string at)
        {
            object[] all = FigureLists.Items(v);
            if (all == null) { d.Log.Drop(at, "要一串名字" + FieldLog.Got(v)); return; }
            var l = new List<OrderStep>();
            foreach (object o in all)
            {
                object[] two = FigureLists.Items(o);
                var s = (two != null && two.Length == 2 ? two[0] : o) as string;
                double? dark = two != null && two.Length == 2 ? FigureRead.Real(two[1]) : 100;
                if (string.IsNullOrEmpty(s) || dark == null) { d.Log.Drop(at, "要名字，或 [名字, 百分数]" + FieldLog.Got(o)); continue; }
                bool pick = s.IndexOf('|') >= 0;
                l.Add(new OrderStep { Names = s.Split(pick ? '|' : ' '), Pick = pick, Dark = dark.Value / 100 });
            }
            d.At(f).Order = l.ToArray();
        }

        private static void Colors(Draft d, int f, object v, string at)
        {
            var row = v as Row;
            if (row == null) { d.Log.Drop(at, "要一张表" + FieldLog.Got(v)); return; }
            foreach (KeyValuePair<string, object> kv in row)
            {
                object[] two = FigureLists.Items(kv.Value);
                var part = (two != null && two.Length == 2 ? two[0] : kv.Value) as string;
                double[] poly = null;
                if (part == null || two != null && FigureRead.Line(two[1], a => poly = a) != null) d.Log.Drop(at + "." + kv.Key, "要块名，或 [块名, 切割线]");
                else d.At(f).Colors[kv.Key] = new KeyValuePair<string, double[]>(part, poly);
            }
        }
    }


    internal static class LookFields
    {
        private sealed class Draft { internal readonly LookDef Of = new LookDef(); internal FieldLog Log; }

        private static readonly FieldTable<Draft> Table = new FieldTable<Draft>(
            FieldRows<Draft>.Must("slot", "outfit 衣服，hair 发型", "outfit or hair", (d, v) => Pick(v, new[] { "outfit", "hair" }, new[] { false, true }, h => d.Of.Hair = h)),
            FieldRows<Draft>.Must("name", "名字，字表键", "Name, a localization key", (d, v) => Text(v, s => d.Of.NameKey = s)),
            Body("m", 0, "男身体的四张底图", "Pictures for the male body"),
            Body("f", 1, "女身体的四张底图", "Pictures for the female body"),
            FieldRows<Draft>.Opt("parts", "切法和平常不一样的、多出来的块，写法同 register_body 的 parts", "Pieces cut differently or added, same format as parts in register_body", (Draft d, object v, string at) => BodyFields.Parts(v, at, d.Log, d.Of.Parts)));

        private static AuthorField<Draft> Body(string name, int sex, string zh, string en)
        {
            return FieldRows<Draft>.Opt(name, zh + "，一张表：side、front_back、step_front、step_back，写法同 register_body；发型只画头。近景写 shoulder，衣服还能写 shoulder_arms，衣服和发型都画了才用。不写就不出现在这种身体上。要跟着玩家换色的地方画成长夜的关键色",
                en + ", a table with side, front_back, step_front and step_back as in register_body; hair draws only the head. shoulder is the close-up, outfits may add shoulder_arms; it is used only when both the outfit and the hair have one. Not offered for this body if left out. Paint what should follow the player's colors in The Long Night's key colors",
                (Draft d, object v, string at) => { var p = new Dictionary<string, string>(StringComparer.Ordinal); FigureRead.Pictures(v, at, d.Log, p); if (p.Count > 0) d.Of.Pictures[sex] = p; });
        }

        internal static Dictionary<string, string> Help() { return Table.Help(); }

        internal static LookDef Read(string source, string name, Row row)
        {
            var d = new Draft();
            d.Of.Id = source + ":" + name; d.Of.What = source + " 的外观 " + name;
            d.Log = FieldLog.Say(source, d.Of.What);
            if (!Table.Read(d, row ?? new Row(), d.Log)) return null;
            if (d.Of.Pictures[0] == null && d.Of.Pictures[1] == null) { d.Log.Note("m、f 至少写一样，整条不收"); return null; }
            return d.Of;
        }
    }
}
