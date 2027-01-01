using System;
using System.Collections.Generic;
using System.Linq;
using NightRun.Rules;
using UnityEngine;

namespace NightRun
{

    internal sealed class FigureShot
    {
        internal Pix Pix;

        internal int X, Y;

        internal double[] Muzzle, Muzzle2;

        internal double[] Held;
    }





    internal sealed class Figure
    {

        internal const int Ground = 20;
        private const int W = 240, H = 150, Ox = 120, Oy = 100;

        private const double Tilt = 0.42;

        private static readonly uint[] _im = new uint[W * H], _px = new uint[W * H];
        private static List<int> _g = new List<int>();

        private readonly FigureParts _parts;
        private readonly FrameDef _frame;
        private readonly FigurePose _pose;
        private readonly int _f;
        private readonly bool _back, _side;
        private readonly FigureItem _main, _two;
        private readonly double _aim, _kick, _kick2, _low;
        private double _bob, _lean, _jerk, _coat, _wang;
        private double[] _head;

        private Dictionary<string, double[]> _feet;
        private readonly FigureShot _shot = new FigureShot();


        private HeldShape _gun = HeldShape.None, _gun2;
        private int _gx, _gy, _gx2, _gy2;
        private double[] _grip, _fore, _hand2, _foreMag;
        private double _bodyY;

        private Arms _arms;
        private bool _pistol, _hang;
        private Dictionary<string, double[]> _elbows = new Dictionary<string, double[]>();


        private sealed class Arms
        {
            internal double[] MainElbow, Main, OffElbow, Off, BladeK, BladeW;
            internal bool MainAhead = true, OffAhead = true, WeaponAhead = true;
        }





        internal static FigureShot Draw(FigureParts parts, FigureStill still, double aim, FigureItem main, FigureItem two = null, bool first = true, bool second = true)
        {
            if (still.Facing == Facings.Back && aim < -90 && !still.Pose.On("carry"))
            {
                FigureShot s = Draw(parts, still, -180 - aim, main, two, first, second);
                return new FigureShot { Pix = s.Pix.Flipped(), X = -s.X - s.Pix.W, Y = s.Y, Muzzle = Mirror(s.Muzzle), Muzzle2 = Mirror(s.Muzzle2) };
            }
            return new Figure(parts, still, aim, main, two, first, second).Compose();
        }
        private static double[] Mirror(double[] p) { return p == null ? null : new[] { -p[0], p[1] }; }

        private Figure(FigureParts parts, FigureStill still, double aim, FigureItem main, FigureItem two, bool first, bool second)
        {
            FigurePose pose = still.Pose, add = still.Add;
            int facing = still.Facing;
            _parts = parts; _frame = parts.Bones.Frames[facing]; _f = facing; _pose = pose;
            _side = facing == Facings.Side; _back = facing == Facings.Back;
            bool bare = pose.On("empty") || pose.Has("drop");
            _main = bare ? null : main; _two = bare ? null : two; _dropped = pose.Has("drop") ? main : null;
            _aim = _side && pose.Has("carry") ? pose.Get("carry") : aim;
            _bob = pose.Get("bob"); _lean = pose.Get("lean"); _jerk = pose.Get("jerk"); _low = pose.Get("low"); _coat = pose.Get("coat");
            _kick = first ? pose.Get("kick") : 0; _kick2 = second ? pose.Get("kick") : 0;
            _head = pose.All("head") ?? new double[2];
            _feet = new Dictionary<string, double[]>();
            foreach (string limb in _frame.Limbs.Keys) if (pose.Foot(limb) != null) _feet[limb] = pose.Foot(limb);
            if (!_side && pose.Has("arm") && _frame.Hold != null) _bob = Turned();
            else if (!_side) _arms = Written();
            if (add == null) return;

            _bob += add.Get("bob"); _lean += add.Get("lean"); _coat += add.Get("coat");
            _head = new[] { _head[0] + add.Get("head"), _head[1] + add.Get("head", 1) };
            if (_main != null && _main.Kind == MotionSlots.Melee) _wang = add.Get("wang"); else _jerk += add.Get("jerk");
        }



        private FigureShot Compose()
        {
            Array.Clear(_im, 0, _im.Length);
            _bodyY = _bob;
            if (_frame.Hold != null) { if (_side) HoldSide(); else HoldFront(); }
            foreach (OrderStep s in _frame.Order)
            {
                if (s.Pick) { foreach (string n in s.Names.OrderBy(n => Depth(n))) Limb(n, s.Dark); continue; }
                string one = s.Names.Length == 1 ? s.Names[0] : null;
                if (one == SkeletonFields.Hands) { if (_frame.Hold != null) { if (_side) HandsSide(); else HandsFront(); } }
                else if (one == SkeletonFields.HandsBehind) { if (_frame.Hold != null) HandsBehind(); }
                else if (one == SkeletonFields.Skirt) Skirt();
                else
                {
                    if (one != null && _side && _frame.Hold != null && one == _frame.Hold.Off) { if (_gun2 != null) Stick(_gun2, _gx2, _gy2); Reach(one, _fore); Seal(s.Dark); continue; }
                    foreach (string n in s.Names) { if (_frame.Limbs.ContainsKey(n)) DrawLimb(n); else DrawFixed(n); }
                    Seal(s.Dark);
                }
            }
            if (_pose.Has("drop") && _dropped != null)
            {
                HeldShape g = _dropped.Turn(_pose.Get("drop", 2));
                Stick(g, Round(Ox + _pose.Get("drop") - g.Pix.W / 2.0), Round(Oy + _pose.Get("drop", 1) - g.Pix.H / 2.0));
            }
            Cut();
            return _shot;
        }
        private readonly FigureItem _dropped;

        private static int Round(double v) { return (int)Math.Round(v); }
        private static int Floor(double v) { return (int)Math.Floor(v); }

        private void Cut()
        {
            int x0 = W, y0 = H, x1 = -1, y1 = -1;
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) if (_im[y * W + x] != 0) { x0 = Math.Min(x0, x); x1 = Math.Max(x1, x); y0 = Math.Min(y0, y); y1 = Math.Max(y1, y); }
            if (x1 < 0) { x0 = y0 = x1 = y1 = 0; }
            var p = new Pix(x1 - x0 + 1, y1 - y0 + 1);
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    uint c = _im[y * W + x];
                    if (c != 0) p.Set(x - x0, y - y0, new Color32((byte)(c >> 16 & 0xFF), (byte)(c >> 8 & 0xFF), (byte)(c & 0xFF), 255));
                }
            _shot.Pix = p; _shot.X = x0 - Ox; _shot.Y = y0 - Oy;
        }

        private static void Put(int x, int y, uint c)
        {
            if (x < 0 || y < 0 || x >= W || y >= H) return;
            int i = y * W + x;
            if (_px[i] == 0) _g.Add(i);
            _px[i] = c;
        }

        private static readonly int[] Near = { 1, -1, W, -W };
        private static readonly List<KeyValuePair<int, uint>> _add = new List<KeyValuePair<int, uint>>();
        private static readonly HashSet<int> _ring = new HashSet<int>();

        private static int Around(int i) { return (_px[i + 1] != 0 ? 1 : 0) + (_px[i - 1] != 0 ? 1 : 0) + (_px[i + W] != 0 ? 1 : 0) + (_px[i - W] != 0 ? 1 : 0); }
        private static bool Inner(int i) { int x = i % W; return x > 1 && x < W - 2 && i >= 2 * W && i < (H - 2) * W; }


        private void Seal(double dark)
        {
            if (_pose.Get("rot") != 0) Spin(_pose.Get("rot"), _pose.Get("move"), _pose.Get("move", 1));
            if (_g.Count > 12)
            {
                for (int k = 0; k < 2; k++)
                {
                    _add.Clear(); _ring.Clear();
                    foreach (int i in _g)
                        if (Inner(i))
                            foreach (int d in Near) if (_px[i + d] == 0 && Around(i + d) >= 3 && _ring.Add(i + d)) _add.Add(new KeyValuePair<int, uint>(i + d, _px[i]));
                    foreach (KeyValuePair<int, uint> a in _add) { _px[a.Key] = a.Value; _g.Add(a.Key); }
                }
                List<int> lone = _g.FindAll(i => Inner(i) && Around(i) <= 1);
                foreach (int i in lone) _px[i] = 0;
            }
            foreach (int i in _g) if (_px[i] != 0 && Inner(i)) foreach (int d in Near) if (_px[i + d] == 0) _im[i + d] = FigureParts.Ink;
            foreach (int i in _g)
            {
                uint c = _px[i];
                if (c == 0) continue;
                if (dark != 1) c = FigureParts.Rgb((int)((c >> 16 & 0xFF) * dark), (int)((c >> 8 & 0xFF) * dark), (int)((c & 0xFF) * (dark + (1 - dark) * 0.25)));
                _im[i] = c;
            }
            Wipe();
        }
        private static void Wipe() { foreach (int i in _g) _px[i] = 0; _g.Clear(); }


        private static void Spin(double rot, double mx, double my)
        {
            if (_g.Count == 0) return;
            double a = FigureItem.Radians(rot), ca = Math.Round(Math.Cos(a), 6), sa = Math.Round(Math.Sin(a), 6), px = Ox - 6, py = Oy + Ground;
            double x0 = double.MaxValue, y0 = double.MaxValue, x1 = double.MinValue, y1 = double.MinValue;
            var was = new Dictionary<int, uint>();
            foreach (int i in _g)
            {
                double x = i % W + 0.5 - px, y = i / W + 0.5 - py, u = x * ca - y * sa, v = x * sa + y * ca;
                x0 = Math.Min(x0, u); x1 = Math.Max(x1, u); y0 = Math.Min(y0, v); y1 = Math.Max(y1, v);
                was[i] = _px[i];
            }
            Wipe();
            int dx = Round(mx), dy = Round(my);
            for (int y = (int)(y0 + py) - 2; y < (int)(y1 + py) + 3; y++)
                for (int x = (int)(x0 + px) - 2; x < (int)(x1 + px) + 3; x++)
                {
                    double rx = x + 0.5 - px, ry = y + 0.5 - py;
                    int sx = Floor(px + rx * ca + ry * sa), sy = Floor(py - rx * sa + ry * ca);
                    uint c;
                    if (sx >= 0 && sx < W && sy >= 0 && sy < H && was.TryGetValue(sy * W + sx, out c)) Put(x + dx, y + dy, c);
                }
        }




        private static void Bone(FigureParts.Piece part, double[] p, double[] q)
        {
            const int pad = 9;
            double sl = Dist(part.A, part.B), dl = Dist(p, q);
            if (dl == 0) { q = new[] { p[0], p[1] + sl }; dl = sl; }
            double sux = (part.B[0] - part.A[0]) / sl, suy = (part.B[1] - part.A[1]) / sl, dux = (q[0] - p[0]) / dl, duy = (q[1] - p[1]) / dl, k = sl / dl;
            for (int y = (int)(Oy + Math.Min(p[1], q[1]) - pad); y <= (int)(Oy + Math.Max(p[1], q[1]) + pad); y++)
                for (int x = (int)(Ox + Math.Min(p[0], q[0]) - pad); x <= (int)(Ox + Math.Max(p[0], q[0]) + pad); x++)
                {
                    double rx = x + 0.5 - Ox - p[0], ry = y + 0.5 - Oy - p[1], t = rx * dux + ry * duy, s = rx * -duy + ry * dux;
                    if (t >= 0 && t <= dl) t *= k; else if (t > dl) t = sl + (t - dl);
                    uint c = part.Get(Floor(part.A[0] + sux * t + -suy * s), Floor(part.A[1] + suy * t + sux * s));
                    if (c != 0) Put(x, y, c);
                }
        }


        private static void Stamp(FigureParts.Piece part, double px, double py, double ang)
        {
            if (ang == 0)
            {
                double dx = Math.Round(px) + Ox - part.A[0], dy = Math.Round(py) + Oy - part.A[1];
                foreach (int i in part.Order) Put(Floor(i % part.W + dx), Floor(i / part.W + dy), part.Px[i]);
                return;
            }
            double a = FigureItem.Radians(ang), ca = Math.Cos(a), sa = Math.Sin(a);
            int r = (int)Math.Ceiling(Math.Sqrt((double)part.W * part.W + part.H * part.H));
            for (int y = Math.Max(0, Oy + (int)py - r); y < Math.Min(H, Oy + (int)py + r); y++)
                for (int x = Math.Max(0, Ox + (int)px - r); x < Math.Min(W, Ox + (int)px + r); x++)
                {
                    double rx = x + 0.5 - Ox - px, ry = y + 0.5 - Oy - py;
                    uint c = part.Get(Floor(part.A[0] + rx * ca + ry * sa), Floor(part.A[1] - rx * sa + ry * ca));
                    if (c != 0) Put(x, y, c);
                }
        }

        private static void Disc(double px, double py, double r, uint c)
        {
            for (int y = (int)(Oy + py - r) - 1; y < (int)(Oy + py + r) + 2; y++)
                for (int x = (int)(Ox + px - r) - 1; x < (int)(Ox + px + r) + 2; x++)
                {
                    double dx = x + 0.5 - Ox - px, dy = y + 0.5 - Oy - py;
                    if (dx * dx + dy * dy <= r * r) Put(x, y, c);
                }
        }


        private static void Stick(HeldShape s, int ox, int oy)
        {
            for (int y = 0; y < s.Pix.H; y++)
                for (int x = 0; x < s.Pix.W; x++)
                {
                    Color32 c = s.Pix.Get(x, y);
                    if (c.a > 0 && x + ox >= 0 && y + oy >= 0 && x + ox < W && y + oy < H) _im[(y + oy) * W + x + ox] = FigureParts.Pack(c);
                }
        }

        private static double Dist(double[] a, double[] b) { double x = b[0] - a[0], y = b[1] - a[1]; return Math.Sqrt(x * x + y * y); }


        private static void Ik(double[] a, double[] t, double l1, double l2, int side, out double[] joint, out double[] end)
        {
            double dx = t[0] - a[0], dy = t[1] - a[1], d = Math.Sqrt(dx * dx + dy * dy);
            if (d == 0) dy = d = 1e-6;
            double m = Math.Max(Math.Min(d, l1 + l2 - 0.05), Math.Abs(l1 - l2) + 0.05), ux = dx / d, uy = dy / d;
            double x = (l1 * l1 - l2 * l2 + m * m) / (2 * m), y = Math.Sqrt(Math.Max(0, l1 * l1 - x * x)) * side;
            joint = new[] { a[0] + ux * x - uy * y, a[1] + uy * x + ux * y };
            end = new[] { a[0] + ux * m, a[1] + uy * m };
        }



        private FigureParts.Piece Piece(string name) { return _parts.Of(_f, name); }
        private uint Ink(string color) { return _parts.Color(_f, color); }
        private double[] Lengths(string limb) { double[] b; return _parts.Body.Bones.TryGetValue(limb, out b) && b.Length == 2 ? b : _frame.Limbs[limb].Bones; }


        private double[] Root(string limb)
        {
            LimbDef l = _frame.Limbs[limb];
            double[] at;
            if (!_side) at = new[] { l.From[0] + _lean, l.From[1] + (l.Upper ? _bodyY : _bob) };
            else at = l.Upper ? new[] { l.From[0] + _lean - _kick * 0.5, l.From[1] + _bob } : new[] { l.From[0], l.From[1] + _bob };
            double[] moved = _pose.Moved(limb);
            if (moved != null) { at[0] += moved[0]; at[1] += moved[1]; }
            return at;
        }

        private double Depth(string limb) { double[] v; double y = _feet.TryGetValue(limb, out v) ? v[1] : 0; return _back ? -y : y; }
        private void Limb(string name, double dark) { DrawLimb(name); Seal(dark); }


        private void DrawLimb(string name)
        {
            LimbDef l = _frame.Limbs[name];
            double[] v, at = Root(name), rest = l.Rest ?? l.From;
            if (!_feet.TryGetValue(name, out v))
            {
                v = new double[3];
                if (l.Rest == null && l.Parts.Length == 2) { double[] hang = Lengths(name); v[1] = hang[0] + hang[1]; }
            }
            bool up = !_side && v.Length > 2 && v[2] != 0;
            if (up && l.RestUp != null) rest = l.RestUp;
            var end = new[] { rest[0] + v[0], rest[1] + v[1] };
            FigureParts.Piece boot = l.End == null ? null : Piece(l.End[up && l.End.Length > 1 ? 1 : 0]), pad = Piece(l.Pad);
            if (l.Parts.Length == 1)
            {
                double midX = (at[0] + end[0]) / 2, midY = (at[1] + end[1]) / 2 + 1;
                if (_pose.On("kneel") && !l.Upper && _parts.Kneel[_f] != null)
                {
                    FigureParts.Piece k = _parts.Kneel[_f];
                    if (name == _frame.Limbs.First(x => !x.Value.Upper).Key) foreach (int i in k.Order) Put(i % k.W - 32 + Ox, i / k.W - 44 + Oy, k.Px[i]);
                }
                else
                {
                    if (l.Joints != null) Disc(at[0], at[1], l.Joints[0], Ink(l.Colors[0]));
                    if (l.Middle > 0) Disc(_lean, at[1], l.Middle, Ink(l.Colors[0]));
                    if (Piece(l.Parts[0]) != null) Bone(Piece(l.Parts[0]), at, new[] { end[0], end[1] + 0.6 });
                    if (boot != null) Stamp(boot, end[0], end[1], 0);
                }
                if (pad != null) Stamp(pad, midX, midY, 0);
                return;
            }
            double[] knee, foot, len = Lengths(name);
            Ik(at, end, len[0], len[1], l.Bend, out knee, out foot);
            Jointed(name, l, at, knee, foot, () => { if (boot != null) Stamp(boot, foot[0], foot[1], _side && v.Length > 2 ? v[2] : 0); });
            if (pad != null) Stamp(pad, knee[0] - 0.5, knee[1], (Math.Atan2(foot[1] - at[1], foot[0] - at[0]) / FigureItem.Radians(1) - 90) * 0.8);
        }


        private void Jointed(string name, LimbDef l, double[] root, double[] joint, double[] end, Action tip)
        {
            if (l.Joints != null) for (int i = 0; i < 2; i++) { double[] p = i == 0 ? root : joint; Disc(p[0], p[1], l.Joints[Math.Min(i, l.Joints.Length - 1)], Ink(l.Colors[Math.Min(i, l.Colors.Length - 1)])); }
            FigureParts.Piece upper = Piece(l.Parts[0]), lower = Piece(l.Parts[1]);
            if (!l.RootOnTop && upper != null) Bone(upper, root, joint);
            if (lower != null) Bone(lower, joint, end);
            if (tip != null) tip();
            if (l.RootOnTop && upper != null) Bone(upper, root, joint);
        }


        private void Reach(string name, double[] to)
        {
            LimbDef l = _frame.Limbs[name];
            double[] sh = Root(name), el, end, len = Lengths(name);
            int bend = l.Bend, out_ = l.From[0] < 0 ? -1 : 1;
            if (!_side && !Long)
            {
                double[] other;
                Ik(sh, to, len[0], len[1], 1, out el, out end); Ik(sh, to, len[0], len[1], -1, out other, out end);
                bend = other[0] * out_ > el[0] * out_ ? -1 : 1;
            }
            Ik(sh, to, len[0], len[1], bend, out el, out end);
            if (_elbows.TryGetValue(name, out double[] given)) { el = given; end = to; }
            if (_back && _pose.On("carry") && Long)
            {
                el = new[] { sh[0] + 4.5 * out_, sh[1] + 6.5 };
                end = new[] { el[0] - 4 * out_, el[1] + 6.5 };
            }
            Jointed(name, l, sh, el, end, null);
        }

        private void DrawFixed(string name)
        {
            FixedDef d = _frame.Fixed[name];
            double[] moved = _pose.Moved(name);
            FigureParts.Piece p = Piece(moved != null && moved.Length > 3 && moved[3] >= 0.5 && d.Alt != null ? d.Alt : d.Part);
            if (p == null) return;
            double[] at = p.At ?? d.At;
            double x = at[0] + (d.Upper || !_side ? _lean : 0), y = at[1] + (_side ? _bob : _bodyY);
            if (d.Head) { x += _head[0] - (_side ? 2 * Up : 0); y += _head[1]; }
            double turn = d.Swing != 0 ? _coat * d.Swing : 0;
            if (moved != null) { x += moved[0]; y += moved[1]; if (moved.Length > 2) turn += moved[2]; }
            Stamp(p, x, y, turn);
        }


        private void Skirt()
        {
            SkirtDef s = _frame.Skirt;
            if (s == null || !_parts.Has(_f, "skirt")) return;
            double lean = _side ? _lean * 0.5 : _lean, back = _side ? -_coat * 0.12 : 0;
            double a0 = lean + s.X0, a1 = lean + s.X1, ya = _bob + s.Top, b0 = (_side ? 0 : _lean) + s.X2 + back, b1 = (_side ? 0 : _lean) + s.X3 + back * 0.5;
            double yb = Math.Min(_bob + s.Bottom, Ground - 3);
            var poly = new[] { a0, ya, a1, ya, b1, yb, b0, yb };
            uint color = Ink("skirt"), dk = FigureParts.Shade(color, 0.72);
            for (int py = (int)(Oy + ya) - 1; py < (int)(Oy + yb) + 2; py++)
                for (int px = (int)(Ox + Math.Min(a0, b0)) - 1; px < (int)(Ox + Math.Max(a1, b1)) + 2; px++)
                {
                    double x = px + 0.5 - Ox, y = py + 0.5 - Oy;
                    if (!FigureParts.Inside(x, y, poly) || s.Gap > 0 && y > ya + 3 && Math.Abs(x - (a0 + a1) / 2) < s.Gap) continue;
                    Put(px, py, x < a0 + (a1 - a0) * 0.3 || y > yb - 1.5 ? dk : color);
                }
            Seal(1);
        }


        private void Magazine(double[] p, uint skin, HeldShape gun)
        {
            int x = Round(Ox + p[0]), y = Round(Oy + p[1]);
            uint steel = FigureParts.Rgb(150, 158, 168);
            for (int j = y - 5; j <= y + 2; j++)
                for (int i = x - 2; i <= x + 2; i++)
                {
                    if (i < 0 || j < 0 || i >= W || j >= H) continue;
                    if (gun != null && gun.Pix.In(i - _gx, j - _gy) && gun.Pix.Get(i - _gx, j - _gy).a > 0) continue;
                    _im[j * W + i] = i > x - 2 && i < x + 2 && j > y - 5 && j < y + 2 ? steel : FigureParts.Ink;
                }
            Disc(p[0], p[1] + 1.5, 1.8, skin);
            Seal(1);
        }


        private void Fingers(double x, double y, uint skin)
        {
            uint dk = FigureParts.Shade(skin, 0.68);
            for (int j = 0; j < FingerRows.Length; j++)
                for (int i = 0; i < FingerRows[j].Length; i++)
                    if (FingerRows[j][i] != '.') Put(Round(Ox + x) - 3 + i, Round(Oy + y) - 1 + j, FingerRows[j][i] == 's' ? skin : dk);
            Seal(1);
        }
        private static readonly string[] FingerRows = { ".ssss.", "ssssss", "sddds.", "ssssss", ".sddd." };



        private bool Long { get { return _main == null ? !_pistol : _main.Kind == MotionSlots.Long; } }
        private double Up { get { return Math.Max(0, -(_aim + _jerk) / 45.0); } }
        private double[] At(double[] point) { return new[] { _gx + point[0] - Ox, _gy + point[1] - Oy }; }
        private void Hang(HeldShape s, double x, double y, double[] by, out int gx, out int gy) { gx = Round(Ox + x - by[0]); gy = Round(Oy + y - by[1]); }


        private void HoldSide()
        {
            HoldDef hold = _frame.Hold;
            double[] sh = Root(hold.Main), shf = Root(hold.Off), hand = _pose.All("hand"), off = _pose.All("off");
            double wang = _pose.Get("wang"), aim = _aim + _jerk, a = FigureItem.Radians(aim), a0 = FigureItem.Radians(_aim);
            if (_pose.Has("arm")) hand = Joint(Lengths(hold.Main), _aim, out wang);
            wang += _wang;
            if (_main != null) _gun = _main.Turn(hand != null && _main.Kind == MotionSlots.Melee ? wang : aim);
            double reach = (_pose.Has("reach") ? _pose.Get("reach") : 16.5) - _kick;
            double[] nh = hand ?? new[] { reach * Math.Cos(a0) + 2 * Up, reach * Math.Sin(a0) + _low + 2.5 };
            if (_main != null && Long && hand == null) Hang(_gun, sh[0] + hold.Butt[0] + 5 * Up - _kick * Math.Cos(a), sh[1] + hold.Butt[1] + _low + 5 * Up - _kick * Math.Sin(a), _gun.Butt, out _gx, out _gy);
            else Hang(_gun, sh[0] + nh[0], sh[1] + nh[1], _gun.Grip, out _gx, out _gy);
            bool pistol = _main != null && _main.Kind == MotionSlots.Hand;
            _grip = _main == null ? new[] { sh[0] + nh[0], sh[1] + nh[1] } : At(_gun.Grip);
            if (_two != null && off == null) off = new[] { 13 * Math.Cos(a0) - 1, 13 * Math.Sin(a0) + 2 };
            _hang = off == null;
            _fore = off != null ? new[] { shf[0] + off[0], shf[1] + off[1] } : pistol ? new[] { _grip[0] - 0.5, _grip[1] + 1 } : At(_gun.Fore);
            if (_main != null)
            {
                _shot.Muzzle = At(_gun.Muzzle);
                _shot.Held = new[] { _gx + _gun.Pix.W / 2.0 - Ox, _gy + _gun.Pix.H / 2.0 - Oy, hand != null && _main.Kind == MotionSlots.Melee ? wang : aim };
            }
            if (_two == null) return;
            _gun2 = _two.Turn(_two.Kind == MotionSlots.Melee ? 40 : aim);
            Hang(_gun2, _fore[0], _fore[1], _gun2.Grip, out _gx2, out _gy2);
            _shot.Muzzle2 = new[] { _gx2 + _gun2.Muzzle[0] - Ox, _gy2 + _gun2.Muzzle[1] - Oy };
        }

        private void HandsSide()
        {
            if (_pose.On("mag")) Magazine(_fore, Ink("skin"), null);
            if (_main != null) Stick(_gun, _gx, _gy);
            if (_main != null && Long && _hang) { double[] p = At(_gun.Fore); Disc(p[0], p[1] + 1.2, 1.7, Ink("skin")); Seal(1); }
            Reach(_frame.Hold.Main, _grip);
            Seal(1);
        }





        private double[] Joint(double[] len, double aim, out double wang)
        {
            double[] arm = _pose.All("arm"), turn = _pose.All("turn");
            double u = arm[0] + aim * (turn != null ? turn[0] : 1), f = u - arm[1], a = FigureItem.Radians(u), b = FigureItem.Radians(f);
            wang = f + arm[2] + aim * (turn != null && turn.Length > 1 ? turn[1] : 0);
            return new[] { len[0] * Math.Cos(a) + len[1] * Math.Cos(b), len[0] * Math.Sin(a) + len[1] * Math.Sin(b) };
        }






        private double Turned()
        {
            HoldDef hold = _frame.Hold;
            double g = _back ? -Tilt : Tilt;
            double[] arm = _pose.All("arm"), o = _pose.All("out") ?? new double[3], len = Lengths(hold.Main);
            double u = arm[0], f = u - arm[1], w = arm[2];
            if (_back) o = new[] { o[0] + 8, Math.Max(o[1], 8), o[2] };
            Func<double, double, double[]> way = (ang, open) =>
            {
                double a = FigureItem.Radians(ang), b = FigureItem.Radians(open);
                return new[] { Math.Sin(b), Math.Sin(a) * Math.Cos(b), Math.Cos(a) * Math.Cos(b) };
            };
            Func<double[], int, double[]> see = (v, side) => new[] { side * v[0], v[1] + g * v[2] };
            Func<double[], double[]> axis = v => new[] { -v[0], v[1] + g * v[2], v[2] * (_back ? -1 : 1) };
            double[] up = way(u, o[0]), fore = way(f, o[1]), blade = way(f + w, o[2]);
            double edge = FigureItem.Radians(f + w);
            var wide = new[] { 0, Math.Cos(edge), -Math.Sin(edge) };
            var el = new[] { len[0] * up[0], len[0] * up[1], len[0] * up[2] };
            var hd = new[] { el[0] + len[1] * fore[0], el[1] + len[1] * fore[1], el[2] + len[1] * fore[2] };
            double[] e2, h2;
            Ik(new double[2], _pose.All("off") ?? new double[] { 0, 14 }, len[0], len[1], 1, out e2, out h2);
            bool forward = h2[0] > 0;
            e2 = new[] { 2.5, e2[1], e2[0] }; h2 = new[] { forward ? 1 : 2.5, h2[1], h2[0] };
            _arms = new Arms
            {
                MainElbow = see(el, -1), Main = see(hd, -1), OffElbow = see(e2, 1), Off = see(h2, 1), MainAhead = hd[2] > 2, OffAhead = h2[2] > 2,
                BladeK = axis(blade), BladeW = axis(wide), WeaponAhead = blade[2] > 0,
            };
            double lean = _pose.Get("lean"), chest = _pose.Get("chest");
            if (!_back && chest > 0 && _main != null) Cradle(chest);
            _lean = lean > 1 ? Math.Round(lean * 0.25) : lean < 0 ? -1 : 0;
            _head = new[] { 0, Math.Round(g * lean * 0.4) };
            foreach (KeyValuePair<string, LimbDef> l in _frame.Limbs)
                if (!l.Value.Upper) _feet[l.Key] = new[] { l.Value.From[0] < 0 ? -6.0 : 6, Math.Round(g * 0.45 * _pose.Get(FigurePose.Feet + l.Value.Like)), 0 };
            return _pose.Get("bob") - 2 + g * lean * 0.6;
        }


        private void Cradle(double k)
        {
            HeldPicture.Chest c = HeldPicture.ChestOf(_main.Style);
            if (c == null) return;
            Func<double[], double[], double[]> mix = (a, b) => a == null ? b : a.Select((x, i) => x + (b[i] - x) * k).ToArray();
            _arms.MainElbow = mix(_arms.MainElbow, c.MainElbow); _arms.Main = mix(_arms.Main, c.Main);
            _arms.OffElbow = mix(_arms.OffElbow, c.OffElbow); _arms.Off = mix(_arms.Off, c.Off);
            _arms.BladeK = mix(_arms.BladeK, c.BladeK); _arms.BladeW = mix(_arms.BladeW, c.BladeW);
            if (k > 0.3) _arms.WeaponAhead = true;
        }


        private Arms Written()
        {
            if (_frame.Hold == null) return null;
            double[] hand = _pose.All("hand");
            if (hand != null)
            {
                double[] off = _pose.All("off") ?? new[] { 1.8, 13.8 };
                double a = FigureItem.Radians(_pose.Get("wang"));
                return new Arms
                {
                    Main = hand, MainElbow = Elbow(hand, _frame.Hold.Main), Off = off, OffElbow = Elbow(off, _frame.Hold.Off), WeaponAhead = _main != null,
                    BladeK = new[] { Math.Cos(a), Math.Sin(a), 0 }, BladeW = new[] { -Math.Sin(a), Math.Cos(a), 0 },
                };
            }
            if (_back || !_pose.On("chest") || _main == null || HeldPicture.ChestOf(_main.Style) == null) return null;
            _arms = new Arms();
            Cradle(1);
            if (HeldPicture.ChestOf(_main.Style).Loose) _arms.Off = new[] { _arms.Off[0], _arms.Off[1] - _pose.Get("swing") };
            return _arms;
        }

        private double[] Elbow(double[] hand, string limb)
        {
            if (hand.Length == 4) return new[] { hand[2], hand[3] };
            double[] el, end, len = Lengths(limb);
            int out_ = limb == _frame.Hold.Main ? -1 : 1;
            Ik(new double[2], hand, len[0], len[1], -out_, out el, out end);
            return el;
        }


        private double[][] Joints(string limb, double[] elbow, double[] hand)
        {
            LimbDef l = _frame.Limbs[limb];
            double x = l.From[0] + _lean, y = l.From[1] + _bob;
            int q = _back ? -1 : 1;
            return new[] { new[] { x, y }, new[] { x + elbow[0] * q, y + elbow[1] }, new[] { x + hand[0] * q, y + hand[1] } };
        }





        private HeldShape Pistol(FigureItem art, double t, int o, double kick, out double x, out double y)
        {
            bool front = !_back;
            if (t == 0)
            {
                x = front ? 13 * o : 14 * o; y = (front ? -4 : -12) + _bob;
                HeldShape s = art.Turn(front ? 58 : -62);
                x += _lean;
                return o < 0 ? s.Flip() : s;
            }
            Func<double[], double[]> unit = v => { double d = Math.Sqrt(v[0] * v[0] + v[1] * v[1] + v[2] * v[2]); return new[] { v[0] / d, v[1] / d, v[2] / d }; };
            Func<double[], double[], double[]> mix = (a, b) => new[] { a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t, a[2] + (b[2] - a[2]) * t };
            double[] m = unit(mix(front ? new[] { 0.53 * o, 0.85, 0 } : new[] { 0.47 * o, -0.88, 0 }, new double[] { 0, 0, front ? 1 : -1 }));
            double[] h = mix(front ? new[] { -0.85 * o, 0.53, 0 } : new[] { 0.88 * o, 0.47, 0 }, new double[] { 0, 1, 0 });
            double dot = h[0] * m[0] + h[1] * m[1] + h[2] * m[2];
            h = unit(new[] { h[0] - dot * m[0], h[1] - dot * m[1], h[2] - dot * m[2] });
            Func<double[], double[]> screen = v => new[] { v[0], v[1] + Tilt * v[2], v[2] - Tilt * v[1] };
            double x0 = front ? 13 * o : 14 * o, y0 = front ? -4 : -12, xt = front ? 4.5 * o : 10 * o, yt = front ? -7 : -15;
            x = _lean + x0 + (xt - x0) * t;
            y = y0 + (yt - y0) * t - kick * (front ? 0.6 : -0.2) + _bob;
            return art.Blade(screen(m), screen(h));
        }

        private void HoldFront()
        {
            HoldDef hold = _frame.Hold;
            int m = _back ? -1 : 1;
            bool carry = _pose.On("carry");
            _pistol = _main != null && _main.Kind == MotionSlots.Hand;
            if (_arms != null)
            {
                double[] hand = Joints(hold.Main, _arms.MainElbow, _arms.Main)[2];
                if (_main != null) { _gun = _main.Blade(_arms.BladeK, _arms.BladeW); if (_back) _gun = _gun.Flip(); }
                Hang(_gun, hand[0], hand[1], _gun.Grip, out _gx, out _gy);
                _hand2 = hand;
                if (_two != null)
                {
                    double[] other = Joints(hold.Off, _arms.OffElbow, _arms.Off)[2];
                    _gun2 = _two.Turn(58);
                    if (_back) _gun2 = _gun2.Flip();
                    Hang(_gun2, other[0], other[1], _gun2.Grip, out _gx2, out _gy2);
                    if (_two.Kind != MotionSlots.Melee) _shot.Muzzle2 = new[] { _gx2 + _gun2.Muzzle[0] - Ox, _gy2 + _gun2.Muzzle[1] - Oy };
                }
            }
            else if (_pistol && !carry)
            {
                int o = _back ? 1 : -1;
                double t = _pose.Get("point"), x, y, x2 = 0, y2 = 0;
                _gun = Pistol(_main, t, o, _kick, out x, out y);
                Hang(_gun, x, y, _gun.Grip, out _gx, out _gy);
                bool low = y - _bob > -5 || Math.Abs(x - _lean) > 8;
                if (_two != null)
                {
                    _gun2 = Pistol(_two, _two.Kind == MotionSlots.Hand ? t : 0, -o, _kick2, out x2, out y2);
                    Hang(_gun2, x2, y2, _gun2.Grip, out _gx2, out _gy2);
                    _shot.Muzzle2 = new[] { _gx2 + _gun2.Muzzle[0] - Ox, _gy2 + _gun2.Muzzle[1] - Oy };
                    _hand2 = _fore = new[] { x2, y2 };
                    _elbows[hold.Off] = HighElbow(hold.Off, x2, y2, m);
                }
                else _fore = low ? new[] { _lean + 12 * m, 0.5 + _bob } : new[] { At(_gun.Grip)[0] + 1.5 * m, At(_gun.Grip)[1] + 1 };
                _elbows[hold.Main] = HighElbow(hold.Main, x, y, -m);
            }
            else if (_main != null && _main.Kind == MotionSlots.Long)
            {
                double px, py, a = FigureItem.Radians(_aim), k = _kick + Math.Abs(_jerk) * 0.15;
                if (carry)
                {
                    _gun = _main.Turn(26, 0.8); px = _lean - 8 * m; py = hold.Butt[1] + _bob + (_back ? 2 : 0);
                    if (_back) _gun = _gun.Flip();
                }
                else
                {
                    _gun = _main.Toward(_aim);
                    px = hold.Butt[0] + hold.Shift * ((_aim - (_back ? -90 : 90)) / 22.5) - k * Math.Cos(a); py = hold.Butt[1] + _bob + _low - k * Math.Sin(a);
                }
                Hang(_gun, px, py, _gun.Butt, out _gx, out _gy);
                _fore = At(_gun.Fore);
                _bodyY = _bob - _kick * (_back ? -0.3 : 0.3);
            }
            else
            {
                double x = _lean - 12 * m, y = 0.5 + _bob + _pose.Get("swing");
                if (_main != null) _gun = Dangling(_main, _back);
                Hang(_gun, x, y, _gun.Grip, out _gx, out _gy);
                _fore = new[] { _lean + 12 * m, 0.5 + _bob - _pose.Get("swing") };
                if (_two != null)
                {
                    _gun2 = Dangling(_two, !_back);
                    Hang(_gun2, _fore[0], _fore[1], _gun2.Grip, out _gx2, out _gy2);
                }
            }
            double[] off = _pose.All("off");
            if (off != null && _arms == null)
            {
                LimbDef l = _frame.Limbs[hold.Off];
                _foreMag = new[] { l.From[0] + _lean + off[0] * m, l.From[1] + _bob + off[1] };
                _fore = new[] { _foreMag[0] - (_back ? 0 : 3.5), _foreMag[1] };
            }
            if (_main != null) _shot.Muzzle = At(_gun.Muzzle);
        }


        private HeldShape Dangling(FigureItem art, bool flip)
        {
            double a = FigureItem.Radians(_pose.Get("wang")), g = _back ? -Tilt : Tilt;
            int m = _back ? -1 : 1;
            HeldShape s = _pose.Has("wang") && art.Kind != MotionSlots.Hand ? art.Blade(new[] { 0, Math.Sin(a) + g * Math.Cos(a), m * Math.Cos(a) }, new[] { 0, Math.Cos(a) - g * Math.Sin(a), -m * Math.Sin(a) }) : art.Turn(78, 0.9);
            return flip ? s.Flip() : s;
        }


        private double[] HighElbow(string limb, double x, double y, int out_)
        {
            LimbDef l = _frame.Limbs[limb];
            double sx = l.From[0] + (l.From[0] < 0 ? -1 : 1) + _lean, sy = l.From[1] + _bob;
            return new[] { (sx + x) / 2 + 1.5 * out_, y < sy + 4 ? Math.Max(sy, y) + 3 : (sy + y) / 2 + 2 };
        }

        private void Arm3(string limb, double[] elbow, double[] hand)
        {
            double[][] j = Joints(limb, elbow, hand);
            Jointed(limb, _frame.Limbs[limb], j[0], j[1], j[2], null);
            Seal(1);
        }

        private bool Over { get { return _back && !Long && _pose.On("carry"); } }


        private void HandsBehind()
        {
            HoldDef hold = _frame.Hold;
            if (_arms != null)
            {
                if (_back ? _arms.MainAhead : !_arms.WeaponAhead) Stick(_gun, _gx, _gy);
                if (_back && _arms.OffAhead) { if (_gun2 != null) Stick(_gun2, _gx2, _gy2); Arm3(hold.Off, _arms.OffElbow, _arms.Off); }
                if (_back && _arms.MainAhead) Arm3(hold.Main, _arms.MainElbow, _arms.Main);
            }
            else if (_back && !Over)
            {
                StickBoth();
                Reach(hold.Off, _fore); Seal(1);
                Reach(hold.Main, At(_gun.Grip)); Seal(1);
            }
        }

        private void HandsFront()
        {
            HoldDef hold = _frame.Hold;
            if (_arms != null)
            {
                if (_back && !_arms.MainAhead) Stick(_gun, _gx, _gy);
                if (!(_back && _arms.OffAhead))
                {
                    if (_back && _gun2 != null) Stick(_gun2, _gx2, _gy2);
                    Arm3(hold.Off, _arms.OffElbow, _arms.Off);
                    if (!_back && _gun2 != null) Stick(_gun2, _gx2, _gy2);
                }
                if (!(_back && _arms.MainAhead)) Arm3(hold.Main, _arms.MainElbow, _arms.Main);
                if (_back || !_arms.WeaponAhead) return;
                Stick(_gun, _gx, _gy);
                Disc(_hand2[0], _hand2[1] + 0.3, 2.2, Fist(hold.Main));
                Seal(1);
                return;
            }
            if (_back)
            {
                if (!Over) return;
                StickBoth();
                Reach(hold.Off, _fore); Seal(1);
                Reach(hold.Main, At(_gun.Grip)); Seal(1);
                return;
            }
            bool top = _pistol && !_pose.On("carry");
            if (!top) StickBoth();
            Reach(hold.Off, new[] { _fore[0] + (!Long ? 0 : _pose.On("carry") ? 1 : 3.5), _fore[1] }); Seal(1);
            Reach(hold.Main, At(_gun.Grip)); Seal(1);
            if (_pose.On("mag") && _foreMag != null) Magazine(_foreMag, Fist(hold.Off), _gun);
            if (!top) return;
            Stick(_gun, _gx, _gy);
            double[] g = At(_gun.Grip);
            Fingers(g[0], g[1], Fist(hold.Main));
            if (_gun2 == null) return;
            Stick(_gun2, _gx2, _gy2);
            Fingers(_hand2[0], _hand2[1], Fist(hold.Main));
        }

        private void StickBoth()
        {
            Stick(_gun, _gx, _gy);
            if (_gun2 != null) Stick(_gun2, _gx2, _gy2);
        }

        private uint Fist(string limb) { return Piece(_frame.Limbs[limb].Parts[1]).Fist(); }
    }
}
