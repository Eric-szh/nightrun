using System;
using System.Collections.Generic;

namespace NightRun.Rules
{

    public static class Facings
    {
        public const int Side = 0, Front = 1, Back = 2, Count = 3;
        internal static readonly string[] Names = { "side", "front", "back" };
    }


    public sealed class PartFill { public int X0, Y0, X1, Y1; public string Color; }


    public sealed class FigurePart
    {

        public string Src;

        public double[] Poly;

        public double[] A, B;

        public double[] At;
        public PartFill[] Fill;

        public bool? Dark;

        public string Soft;

        public bool? Mirror;


        internal static FigurePart Over(FigurePart top, FigurePart low)
        {
            if (low == null || top == null) return top ?? low;
            return new FigurePart
            {
                Src = top.Src ?? low.Src, Poly = top.Poly ?? low.Poly, A = top.A ?? low.A, B = top.B ?? low.B, At = top.At ?? low.At,
                Fill = top.Fill ?? low.Fill, Dark = top.Dark ?? low.Dark, Soft = top.Soft ?? low.Soft, Mirror = top.Mirror ?? low.Mirror,
            };
        }
    }


    public sealed class BodyDef
    {
        public string Id, What, Like, Skeleton;

        public readonly Dictionary<string, string> Pictures = new Dictionary<string, string>(StringComparer.Ordinal);

        public readonly Dictionary<string, FigurePart>[] Parts = { New(), New(), New() };

        public readonly Dictionary<string, double[]> Bones = new Dictionary<string, double[]>(StringComparer.Ordinal);

        public readonly Dictionary<string, string> Colors = new Dictionary<string, string>(StringComparer.Ordinal);
        public int? Scale;

        public string Carry;
        public double[] CarryGrip;

        public readonly Dictionary<string, string> Motions = new Dictionary<string, string>(StringComparer.Ordinal);

        public readonly string[] KneelStep = new string[Facings.Count];
        private static Dictionary<string, FigurePart> New() { return new Dictionary<string, FigurePart>(StringComparer.Ordinal); }

        internal static readonly string[] PictureNames = { "side", "front_back", "step_front", "step_back", "kneel_front", "kneel_back" };


        public const string Near = "shoulder";
        public static readonly string[] NearArms = { "shoulder_long", "shoulder_pistol", "shoulder_both" };


        internal void Lay(BodyDef top)
        {
            Skeleton = top.Skeleton ?? Skeleton;
            Scale = top.Scale ?? Scale;
            Carry = top.Carry ?? Carry; CarryGrip = top.CarryGrip ?? CarryGrip;
            LayPictures(top.Pictures); Put(Bones, top.Bones); Put(Colors, top.Colors); Put(Motions, top.Motions);
            for (int f = 0; f < Facings.Count; f++) { LayParts(f, top.Parts[f]); KneelStep[f] = top.KneelStep[f] ?? KneelStep[f]; }
        }

        internal void LayPictures(Dictionary<string, string> top)
        {
            Put(Pictures, top);
            if (top.ContainsKey("kneel_front")) Pictures.TryGetValue("step_front", out KneelStep[Facings.Front]);
            if (top.ContainsKey("kneel_back")) Pictures.TryGetValue("step_back", out KneelStep[Facings.Back]);
        }

        internal void LayParts(int facing, Dictionary<string, FigurePart> top)
        {
            foreach (KeyValuePair<string, FigurePart> kv in top)
            {
                FigurePart low;
                Parts[facing].TryGetValue(kv.Key, out low);
                Parts[facing][kv.Key] = FigurePart.Over(kv.Value, low);
            }
        }

        internal static void Put<T>(Dictionary<string, T> into, Dictionary<string, T> from) { foreach (KeyValuePair<string, T> kv in from) into[kv.Key] = kv.Value; }
    }


    public sealed class LimbDef
    {
        public double[] From, Bones, Joints, Rest, RestUp;

        public string[] Parts, Colors, End;
        public string Pad;

        public int Bend = 1;

        public bool Upper;

        public bool RootOnTop;

        public double Middle;

        public string Like;
    }


    public sealed class FixedDef
    {
        public string Part;

        public string Alt;
        public double[] At = { 0, 0 };
        public bool Upper = true, Head;

        public double Swing;
    }


    public sealed class OrderStep { public string[] Names; public bool Pick; public double Dark = 1; }


    public sealed class HoldDef
    {
        public string Main, Off;

        public double[] Butt = { 0, 0 };
        public double Shift;
    }


    public sealed class SkirtDef { public double X0, X1, Top, X2, X3, Bottom, Gap; }


    public sealed class FrameDef
    {
        public readonly Dictionary<string, LimbDef> Limbs = new Dictionary<string, LimbDef>(StringComparer.Ordinal);
        public readonly Dictionary<string, FixedDef> Fixed = new Dictionary<string, FixedDef>(StringComparer.Ordinal);
        public OrderStep[] Order = new OrderStep[0];
        public HoldDef Hold;
        public SkirtDef Skirt;

        public readonly Dictionary<string, KeyValuePair<string, double[]>> Colors = new Dictionary<string, KeyValuePair<string, double[]>>(StringComparer.Ordinal);
    }


    public sealed class SkeletonDef
    {
        public string Id, What;
        public readonly FrameDef[] Frames = new FrameDef[Facings.Count];

        public double Cell = 0.13;
        public readonly Dictionary<string, string> Motions = new Dictionary<string, string>(StringComparer.Ordinal);
    }


    public sealed class LookDef
    {
        public string Id, What, NameKey;
        public bool Hair;

        public readonly Dictionary<string, string>[] Pictures = { null, null };
        public readonly Dictionary<string, FigurePart>[] Parts = { new Dictionary<string, FigurePart>(), new Dictionary<string, FigurePart>(), new Dictionary<string, FigurePart>() };
    }
}
