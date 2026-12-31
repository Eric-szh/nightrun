using System;
using System.Collections.Generic;
using NightRun.Rules;
using UnityEngine;

namespace NightRun
{

    internal sealed class HeldShape
    {
        internal Pix Pix;
        internal double[] Grip = { 0, 0 }, Fore = { 0, 0 }, Butt = { 0, 0 }, Muzzle = { 0, 0 };
        internal static readonly HeldShape None = new HeldShape { Pix = new Pix(1, 1) };

        internal HeldShape Flip()
        {
            return new HeldShape { Pix = Pix.Flipped(), Grip = Over(Grip), Fore = Over(Fore), Butt = Over(Butt), Muzzle = Over(Muzzle) };
        }
        private double[] Over(double[] p) { return new[] { Pix.W - p[0], p[1] }; }
    }





    internal sealed class FigureItem
    {
        private const int Big = 4;


        internal readonly string Kind;

        internal readonly string Style;

        internal string Key;
        private readonly Pix _src;
        private readonly double _length;
        private readonly double[] _grip, _fore, _butt, _muzzle;

        private readonly HeldShape _round;
        private readonly Dictionary<KeyValuePair<double, double>, HeldShape> _turned = new Dictionary<KeyValuePair<double, double>, HeldShape>();


        internal FigureItem(Pix src, string kind, string style, double length, double[] grip, double[] fore, double[] butt, double[] muzzle)
        {
            _src = src; Kind = kind; Style = style; _length = length;
            _grip = grip; _fore = fore; _butt = butt; _muzzle = muzzle;
        }


        private readonly HeldShape[] _box;

        internal FigureItem(HeldShape side, HeldShape front, HeldShape back, string key)
        {
            _box = new[] { side, front, back }; Kind = MotionSlots.Long; Key = key;
        }


        internal FigureItem(Pix still, double[] grip, string key)
        {
            Kind = MotionSlots.Melee; Key = key;
            _round = new HeldShape { Pix = still, Grip = grip, Fore = grip, Butt = grip, Muzzle = grip };
        }


        internal readonly string Thrown;

        internal FigureItem(Pix round, string thrown)
        {
            Thrown = thrown; Kind = MotionSlots.Melee;
            var c = new double[] { round.W / 2, round.H / 2 };
            _round = new HeldShape { Pix = round, Grip = c, Fore = c, Butt = c, Muzzle = c };
        }


        internal HeldShape Turn(double ang, double squash = 1)
        {
            if (_round != null) return _round;
            if (_box != null) return _box[Math.Abs(ang) <= 60 ? 0 : ang > 0 ? 1 : 2];
            ang = Math.Round(ang * 2) / 2.0;
            var key = new KeyValuePair<double, double>(ang, squash);
            HeldShape s;
            if (!_turned.TryGetValue(key, out s)) _turned[key] = s = Make(ang, squash);
            return s;
        }


        internal HeldShape Toward(double ang)
        {
            if (_box != null) return Turn(ang);
            const double squash = 0.72;
            int at = ang > 0 ? 90 : -90;
            return (ang - at) * at > 0 ? Turn(2 * at - ang, squash).Flip() : Turn(ang, squash);
        }

        private HeldShape Make(double ang, double squash)
        {
            int left, top, w = (int)(_src.W * Big * squash), h = _src.H * Big, r = 2 * Math.Max(w, h), ox = (r - w) / 2, oy = (r - h) / 2;
            Pix turned = HeldDownscale.Turned(_src, w, h, r, ox, oy, ang, out left, out top);
            double s = (_length - 2) / _src.W / Big;
            int tw = Math.Max(1, (int)Math.Round(turned.W * s)), th = Math.Max(1, (int)Math.Round(turned.H * s));
            double a = Radians(ang), ca = Math.Cos(a), sa = Math.Sin(a);
            Func<double[], double[]> at = p =>
            {
                double x = p[0] * Big * squash - w / 2.0, y = p[1] * Big - h / 2.0;
                double bx = x * ca - y * sa + r / 2.0 - left, by = x * sa + y * ca + r / 2.0 - top;
                return new[] { bx * tw / turned.W + 1, by * th / turned.H + 1 };
            };
            return new HeldShape { Pix = HeldDownscale.Outlined(HeldDownscale.Snapped(turned, tw, th)), Grip = at(_grip), Fore = at(_fore), Butt = at(_butt), Muzzle = at(_muzzle) };
        }




        internal HeldShape Blade(double[] k, double[] w)
        {
            if (_round != null) return _round;
            if (Math.Abs(k[2]) + Math.Abs(w[2]) < 0.05 && k[0] * w[1] - k[1] * w[0] > 0) return Turn(Math.Atan2(k[1], k[0]) / Radians(1));
            double s = (_length - 2) / _src.W;
            Func<double, double, int, double> at = (x, y, i) => (k[i] * (x - _grip[0]) + w[i] * (y - _grip[1])) * s;

            double[] thick = Kind == MotionSlots.Hand && Math.Abs(k[0]) < 0.1 ? new double[] { -1, 0, 1 } : Style == HeldPicture.Blunt ? new[] { -0.5, 0.5 } : new double[] { 0 };
            var seen = new Dictionary<Vector2Int, KeyValuePair<double, Color32>>();
            for (int y = 0; y < _src.H; y++)
                for (int x = 0; x < _src.W; x++)
                {
                    if (!Solid(x, y) || !Solid(x + 3, y) || !Solid(x - 3, y) || !Solid(x, y + 3) || !Solid(x, y - 3)) continue;
                    double px = at(x, y, 0), py = at(x, y, 1), pz = at(x, y, 2);
                    foreach (double t in thick)
                    {
                        var q = new Vector2Int((int)Math.Floor(px + t + 0.5), (int)Math.Floor(py + 0.5));
                        KeyValuePair<double, Color32> was;
                        if (!seen.TryGetValue(q, out was) || pz > was.Key) seen[q] = new KeyValuePair<double, Color32>(pz, _src.Get(x, y));
                    }
                }
            if (seen.Count == 0) return Turn(0);
            int x0 = int.MaxValue, y0 = int.MaxValue, x1 = int.MinValue, y1 = int.MinValue;
            foreach (Vector2Int q in seen.Keys) { x0 = Math.Min(x0, q.x); y0 = Math.Min(y0, q.y); x1 = Math.Max(x1, q.x); y1 = Math.Max(y1, q.y); }
            var im = new Pix(x1 - x0 + 1, y1 - y0 + 1);
            foreach (KeyValuePair<Vector2Int, KeyValuePair<double, Color32>> kv in seen) { Color32 c = kv.Value.Value; c.a = 255; im.Set(kv.Key.x - x0, kv.Key.y - y0, c); }
            Func<double[], double[]> on = p => new[] { at(p[0], p[1], 0) - x0 + 1, at(p[0], p[1], 1) - y0 + 1 };
            return new HeldShape { Pix = HeldDownscale.Outlined(im), Grip = on(_grip), Fore = on(_fore), Butt = on(_butt), Muzzle = on(_muzzle) };
        }

        private bool Solid(int x, int y) { return _src.In(x, y) && _src.Get(x, y).a > 40; }
        internal static double Radians(double deg) { return deg * (Math.PI / 180.0); }
    }
}
