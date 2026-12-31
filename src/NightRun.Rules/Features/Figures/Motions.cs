using System;
using System.Collections.Generic;

namespace NightRun.Rules
{

    public sealed class FigurePose
    {
        internal const string Feet = "feet.";

        internal const string Part = "part.";
        public readonly Dictionary<string, double[]> Values = new Dictionary<string, double[]>(StringComparer.Ordinal);

        public bool Has(string name) { return Values.ContainsKey(name); }
        public double[] All(string name) { double[] v; return Values.TryGetValue(name, out v) ? v : null; }
        public double Get(string name, int i = 0) { double[] v = All(name); return v != null && i < v.Length ? v[i] : 0; }
        public bool On(string name) { return Get(name) != 0; }
        public double[] Foot(string limb) { return All(Feet + limb); }
        public double[] Moved(string name) { return All(Part + name); }
        public void Set(string name, params double[] v) { Values[name] = v; }
        internal void Drop(params string[] names) { foreach (string n in names) Values.Remove(n); }
    }


    internal sealed class PoseTrack
    {
        internal readonly string Name;

        internal readonly bool Steps;
        private readonly List<KeyValuePair<int, double[]>> _keys = new List<KeyValuePair<int, double[]>>();

        internal PoseTrack(string name, bool steps) { Name = name; Steps = steps; }
        internal int First { get { return _keys[0].Key; } }


        internal void Add(int frame, double[] v) { _keys.Add(new KeyValuePair<int, double[]>(frame, v)); }


        internal double[] At(int frame, double[] stand)
        {
            int n = _keys.FindLastIndex(k => k.Key <= frame);
            if (n < 0 && Steps) return stand ?? new double[_keys[0].Value.Length];
            if (n < 0 && stand == null || n == _keys.Count - 1) return _keys[Math.Max(0, n)].Value;
            int from = n < 0 ? 0 : _keys[n].Key;
            double[] a = n < 0 ? stand : _keys[n].Value, b = _keys[n + 1].Value;
            if (Steps || frame == from) return a;
            double t = (frame - from) / (double)(_keys[n + 1].Key - from);
            var r = new double[Math.Max(a.Length, b.Length)];
            for (int i = 0; i < r.Length; i++)
            {
                double x = i < a.Length ? a[i] : 0, y = i < b.Length ? b[i] : 0;
                r[i] = x + (y - x) * t;
            }
            return r;
        }
    }


    public sealed class MotionDef
    {
        public const float FrameTime = 0.04f;
        public string Id, What, Skeleton = "nightrun:man";
        public int Frames;
        public bool Loop;

        public bool Adds;

        public int[] Flash = new int[0];
        internal readonly List<PoseTrack>[] Tracks = new List<PoseTrack>[Facings.Count];


        public bool Drawn(int facing) { return Tracks[facing] != null; }


        private static readonly string[] ByHand = { "hand", "wang" }, ByAngle = { "arm", "out", "turn" };


        public FigurePose At(int facing, int frame, MotionDef stand)
        {
            var p = new FigurePose();
            List<PoseTrack> mine = Tracks[facing], rest = stand != null && stand != this && !Adds ? stand.Tracks[facing] : null;
            if (rest != null)
            {
                foreach (PoseTrack t in rest) p.Values[t.Name] = t.At(0, null);
                if (mine.Exists(t => t.Name == "arm")) p.Drop(ByHand);
                if (mine.Exists(t => Array.IndexOf(ByHand, t.Name) >= 0)) p.Drop(ByAngle);
            }
            foreach (PoseTrack t in mine) p.Values[t.Name] = t.At(frame, p.All(t.Name));
            return p;
        }


        public float Seconds { get { return Frames * FrameTime; } }


        public int Empties { get { PoseTrack t = Tracks[Facings.Side].Find(x => x.Name == "empty"); return t != null ? t.First : 0; } }


        public int FrameAt(float seconds)
        {
            int f = Math.Max(0, (int)(seconds / FrameTime + 1e-4f));
            return Loop ? f % Frames : Math.Min(f, Frames - 1);
        }
    }





    public struct FigureStill
    {
        public int Facing;
        public FigurePose Pose, Add;


        public static FigureStill Of(SkeletonDef bones, MotionDef motion, int frame, MotionDef stand, int facing)
        {
            if (bones.Frames[facing] == null) facing = Facings.Side;
            if (motion.Adds)
            {
                FigureStill s = Of(bones, stand, 0, stand, facing);
                s.Add = motion.At(motion.Drawn(s.Facing) ? s.Facing : Facings.Side, frame, null);
                return s;
            }
            if (motion.Drawn(facing)) return new FigureStill { Facing = facing, Pose = motion.At(facing, frame, stand) };
            FigurePose side = motion.At(Facings.Side, frame, stand);
            return new FigureStill { Facing = side.Has("arm") ? facing : Facings.Side, Pose = side };
        }
    }


    public static class MotionSlots
    {
        public const string Long = "long", Hand = "hand", Melee = "melee";
        public const string Throw = "throw", Search = "search", Hit = "hit", Fall = "fall", Shock = "shock", Shocked = "shocked";
        public const string FallBlast = "fall_blast", FallSlash = "fall_slash", FallFlip = "fall_flip";
        internal static readonly string[] All =
        {
            "idle_long", "idle_hand", "idle_melee", "walk_long", "walk_hand", "walk_melee", "fire_auto", "fire_heavy", "fire_hand",
            "swing", "stab", "swing_miss", "stab_miss", Throw, Search, Hit, Fall, FallBlast, FallSlash, FallFlip, "reload_long", "reload_hand",
            "swing_light", "stab_light", "swing_miss_light", "stab_miss_light", "hit_light", "punch_light", "punch_miss_light", Shock, Shocked,
        };
        private static readonly Dictionary<string, string> Else = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            { "idle_long", "idle_melee" }, { "idle_hand", "idle_melee" }, { "walk_long", "walk_melee" }, { "walk_hand", "walk_melee" },
            { "fire_heavy", "fire_auto" }, { "fire_hand", "fire_auto" }, { "swing_miss", "swing" }, { "stab_miss", "stab" }, { "stab", "swing" }, { Shock, "stab" }, { Shocked, Hit }, { "punch", "swing" }, { "punch_miss", "swing_miss" }, { "reload_hand", "reload_long" }, { FallBlast, Fall }, { FallSlash, Fall }, { FallFlip, Fall },
        };

        internal static string Light(string slot) { return slot + "_light"; }
        internal static string Next(string slot) { string s; return Else.TryGetValue(slot, out s) ? s : null; }
    }
}
