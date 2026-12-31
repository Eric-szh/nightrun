using System;
using System.Collections.Generic;
using System.Text;
using NightRun.Rules;
using UnityEngine;

namespace NightRun
{

    internal sealed class FigureCel
    {
        internal readonly FigureShot Shot;
        internal readonly Sprite Sprite;
        private Sprite _rim;

        internal FigureCel(FigureShot shot) { Shot = shot; Sprite = shot.Pix.ToSprite(false); }


        internal Sprite Rim { get { Rimmed(); return _rim; } }
        internal void Rimmed() { if (_rim == null) _rim = HeldDownscale.Halo(Shot.Pix, 1).ToSprite(false); }

        internal void Drop()
        {
            foreach (Sprite s in new[] { Sprite, _rim }) if (s != null) { UnityEngine.Object.Destroy(s.texture); UnityEngine.Object.Destroy(s); }
        }
    }





    internal sealed class FigureLook
    {

        internal const int CellPixels = 48, Sole = 4;

        internal readonly FigureParts Parts;
        internal readonly MotionDef Stand;

        internal readonly float Tall;

        internal readonly float Scale;
        private readonly FigureBook _book;
        private readonly FigureItem _main, _two;

        private readonly int _hand;
        private readonly bool _auto;
        private readonly Dictionary<string, FigureCel> _cels = new Dictionary<string, FigureCel>(StringComparer.Ordinal), _same = new Dictionary<string, FigureCel>(StringComparer.Ordinal);


        internal FigureLook(FigureBook book, FigureParts parts, FigureItem main, FigureItem two, bool left, bool auto)
        {
            _book = book; Parts = parts; _main = main; _two = two; _hand = left ? 0 : 1; _auto = auto;
            Stand = book.Motion(parts.Body, "idle_" + Kind);
            if (Stand == null) throw new FormatException("骨架 " + parts.Bones.Id + " 没有 idle_" + Kind + " 这个动作");
            Scale = (parts.Body.Scale ?? 100) / 100f;
            Tall = TallAs(default(FigurePosture));
        }


        internal float TallAs(FigurePosture posture) { return (Figure.Ground - Cel(Stand, 0, new FigureView(0), -1, null, posture).Shot.Y) * Scale / CellPixels; }


        internal FigurePosture In3D(FigurePosture p, bool crouch)
        {
            p.Crouch = crouch &= p.Keep < 1f;
            p.Low = crouch ? Math.Max(1, (int)Math.Round((1 - p.Keep) * Tall * CellPixels / Scale) - 1) : 0;
            if (crouch) p.Lean = false;
            return p;
        }


        internal string Held { get { return (_main?.Key + " " + _two?.Key).Trim(); } }

        private string Kind { get { return _main != null ? _main.Kind : MotionSlots.Melee; } }


        internal MotionDef Motion(string slot) { return _book.Motion(Parts.Body, slot); }
        internal MotionDef Named(string id) { return _book.Named(Parts.Body, id); }
        internal MotionDef Walk { get { return Motion("walk_" + Kind); } }
        internal MotionDef Reload { get { return Motion("reload_" + Kind); } }
        internal MotionDef Fire { get { return Motion(Kind == MotionSlots.Hand ? "fire_hand" : _auto ? "fire_auto" : "fire_heavy"); } }

        internal int Striker(int hand)
        {
            bool gun = _main != null && _main.Kind != MotionSlots.Melee, blade = _two != null && _two.Kind == MotionSlots.Melee;
            return _two == null && Second(hand) || blade && (gun || Second(hand)) ? 1 - _hand : _hand;
        }

        internal MotionDef Strike(bool miss, int hand, bool light, bool shock, out bool quick)
        {
            quick = false;
            if (shock) return Motion(miss ? "stab_miss" : MotionSlots.Shock);

            string slot = (!Slams(hand) ? "stab" : (Second(hand) ? _two : _main) == null ? "punch" : "swing") + (miss ? "_miss" : "");
            MotionDef m = light ? _book.Lighter(Parts.Body, slot) : null;
            quick = m != null;
            return m ?? Motion(slot);
        }


        internal MotionDef Hit(bool quick) { return (quick ? _book.Lighter(Parts.Body, MotionSlots.Hit) : null) ?? Motion(MotionSlots.Hit); }


        internal bool Quick(int hand, bool light) { bool quick; Strike(false, hand, light, false, out quick); return quick; }


        internal bool Slams(int hand)
        {
            FigureItem by = Second(hand) ? _two : _main;
            return by == null || by.Style != HeldPicture.Knife;
        }


        internal bool Second(int hand) { return hand >= 0 && hand != _hand; }




        internal FigureCel Cel(MotionDef m, int frame, FigureView view, int hand, FigureItem held, FigurePosture posture = default(FigurePosture), bool aiming = false)
        {
            bool second = Second(hand), swap = second && (_two == null || _two.Kind == MotionSlots.Melee);
            string turn = "|" + view.Aim + "|" + view.Flip + "|" + second + "|" + held?.Thrown + "|" + posture.Key + (aiming ? "a" : ""), key = m.Id + "|" + frame + "|" + view.Facing + turn;
            FigureCel c;
            if (_cels.TryGetValue(key, out c)) return c;
            FigureStill still = FigureStill.Of(Parts.Bones, m, frame, Stand, view.Facing);
            double aim = still.Facing == view.Facing ? view.Aim : 0;
            if (m == Stand || m.Adds) aim = posture.Apply(still, view, aim, aiming);
            else if (Falls(m))
            {
                float left = PostureLeft(m, frame);
                if (left > 0f) { posture.Ease(still, view, aim, left); StillHeld(still, posture, left); }
            }
            else if (m != Walk) posture.Onto(still, FigureStill.Of(Parts.Bones, Stand, 0, Stand, still.Facing), view, aim);
            string same = Print(still) + "|" + aim + turn;
            if (!_same.TryGetValue(same, out c)) _same[same] = c = new FigureCel(Figure.Draw(Parts, still, aim, held ?? (swap ? _two : _main), held != null ? null : swap ? _main : _two, swap || !second, second));
            return _cels[key] = c;
        }


        internal float PostureLeft(MotionDef m, int frame) { return frame < RiseFrames && Falls(m) ? 1f - frame / (float)RiseFrames : 0f; }
        private const int RiseFrames = 4;

        private bool Falls(MotionDef m) { return m == Motion(MotionSlots.Fall) || m == Motion(MotionSlots.FallSlash) || m == Motion(MotionSlots.FallBlast) || m == Motion(MotionSlots.FallFlip); }


        private void StillHeld(FigureStill still, FigurePosture posture, float w)
        {
            double[] drop = still.Pose.All("drop");
            if (drop == null || _main == null) return;
            double[] held = Cel(Stand, 0, new FigureView(0), -1, null, posture).Shot.Held;
            if (held == null) return;
            still.Pose.Set("drop", drop[0] + (held[0] - drop[0]) * w, drop[1] + (held[1] - drop[1]) * w, drop[2] + Mathf.DeltaAngle((float)drop[2], (float)held[2]) * w);
        }


        private static string Print(FigureStill s)
        {
            var b = new StringBuilder().Append(s.Facing);
            foreach (FigurePose p in new[] { s.Pose, s.Add })
            {
                b.Append('/');
                if (p != null) foreach (KeyValuePair<string, double[]> kv in p.Values) { b.Append(kv.Key); foreach (double v in kv.Value) b.Append(' ').Append(v.ToString("0.###")); }
            }
            return b.ToString();
        }

        internal void Drop() { foreach (FigureCel c in _same.Values) c.Drop(); }
    }


    internal struct FigureView
    {
        internal readonly int Facing;
        internal readonly double Aim;
        internal readonly bool Flip;


        internal FigureView(double angle)
        {
            double a = Math.Round(Mathf.DeltaAngle(0f, (float)angle) / 22.5) * 22.5, level = Math.Abs(a);
            Flip = level >= 135;
            Facing = level <= 45 || Flip ? Facings.Side : a > 0 ? Facings.Front : Facings.Back;
            Aim = Facing != Facings.Side ? a : Flip ? (a > 0 ? 180 - a : -180 - a) : a;
        }


        internal static List<FigureView> Between(double from, double to)
        {
            var all = new List<FigureView>();
            for (double a = Math.Round(from / 22.5); a <= Math.Round(to / 22.5); a++) all.Add(new FigureView(a * 22.5));
            return all;
        }

        internal static double Of(Dir d) { return d == Dir.Right ? 0 : d == Dir.Left ? 180 : d == Dir.Down ? 90 : -90; }

        internal static double Of(Vector2 v) { return Math.Atan2(v.y, v.x) * 180 / Math.PI; }
    }
}
