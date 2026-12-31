using System;
using System.Collections;
using System.Collections.Generic;

namespace NightRun.Rules
{
    using Row = Dictionary<string, object>;
    using static NightRun.Rules.FieldRead;
    using static NightRun.Rules.FieldRows<NightRun.Rules.SolidDef>;


    public enum SolidShape { Box, Round, Board }





    public sealed class SolidDef
    {

        public struct Part { public int X, Y, W, H; }

        public string Source, Picture;
        private string What { get { return "register_solid " + Picture; } }
        public SolidShape Shape;
        public Part Front;

        public Part? Top, Side;

        public Part? Rise;

        public int High = 80, Wide = 90, Deep = 90;

        public bool Glow;

        private static readonly FieldTable<SolidDef> Table = new FieldTable<SolidDef>(
            Opt("shape", "立成什么：box 方块（不写就是），round 八面的桶，board 朝向固定的薄板", "What it stands up as: box (default), round for an eight-sided barrel, board for a thin panel that keeps its direction",
                (d, v) => Pick(v, new[] { "box", "round", "board" }, new[] { SolidShape.Box, SolidShape.Round, SolidShape.Board }, x => d.Shape = x)),
            Must("front", "图上哪一块是正面：[左, 上, 宽, 高]，像素照 48 像素一格的原大小算，放大过再存的图按缩回去的算", "Which part of the picture is the front: [left, top, width, height] in pixels at the original size of 48 per cell; if you saved it enlarged, count as if shrunk back", (d, v) => Area(v, p => d.Front = p)),
            Opt("top", "哪一块是顶面，写法同 front；round 写圆口那一块，board 不用写。不写就用正面最上一行的颜色铺", "Which part is the top, same format; the round opening for round, not used by board. Filled with the colors of the front's top row if left out", (d, v) => Area(v, p => d.Top = p)),
            Opt("side", "哪一块是侧面，写法同 front，只有 box 用；不写就用正面", "Which part is the side, same format, box only; the front is used if left out", (d, v) => Area(v, p => d.Side = p)),
            Opt("rise", "顶上还立着的那块，写法同 front，board 不用：round 的火、花一直朝着镜头，box 的尖顶、灯立在正面上沿", "What still stands on top, same format, not used by board: flames or a plant on round always face the camera, a crest or lamp on box stands along the front edge", (d, v) => Area(v, p => d.Rise = p)),
            Kept("high", "多高，百分之几格，5 到 300，不写是 80；挡子弹的半人高格子上不看它，照规则画", "Height in percent of a cell, 5 to 300, default 80; ignored on waist-high cells that stop bullets, which follow the rules", 5, 300, d => d.What, (d, n) => d.High = n),
            Kept("wide", "多宽，百分之几格，5 到 300，不写是 90", "Width in percent of a cell, 5 to 300, default 90", 5, 300, d => d.What, (d, n) => d.Wide = n),
            Kept("deep", "多深，百分之几格，5 到 100，不写是 90；board 不用写", "Depth in percent of a cell, 5 to 100, default 90; not used by board", 5, 100, d => d.What, (d, n) => d.Deep = n),
            Flag("glow", "写 true：在暗处也一样亮，机器的灯、屏幕用", "true: stays bright in the dark, for lamps and screens", (d, x) => d.Glow = x));

        private static string Area(object v, Action<Part> put)
        {
            var n = new List<int>();
            var all = v is string ? null : v as IEnumerable;
            if (all != null) foreach (object o in all) n.Add(ModRegistry.Whole(o) ?? -1);
            if (n.Count != 4 || n[0] < 0 || n[1] < 0 || n[2] < 1 || n[3] < 1) return "要 [左, 上, 宽, 高] 四个整数，宽、高至少 1";
            put(new Part { X = n[0], Y = n[1], W = n[2], H = n[3] });
            return null;
        }

        internal static SolidDef Read(string source, string picture, Row row)
        {
            var d = new SolidDef { Source = source, Picture = picture };
            return Table.Read(d, row ?? new Row(), FieldLog.Say(source, d.What)) ? d : null;
        }

        internal static Dictionary<string, string> Help() { return Table.Help(); }


        public static List<SolidDef> All() { return ModRegistry.Listed(RegKinds.Solids); }
    }
}
