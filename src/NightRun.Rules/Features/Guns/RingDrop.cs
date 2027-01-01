using System;
using System.Collections.Generic;

namespace NightRun.Rules
{

    internal struct Heading
    {

        public double Phi;

        public double At, High;

        public double Part;

        public BodyPart On;
    }







    internal sealed class RingDrop
    {

        private const double Grow = 1.05;

        private readonly double _ring, _cx, _cy, _far, _turn, _half, _tall;

        private readonly List<Limb> _man;
        private readonly List<CoverGeometry.Solid> _occ;
        private readonly Dictionary<ShotOutcome, Patch> _patches = new Dictionary<ShotOutcome, Patch>();

        internal readonly double Span;


        private sealed class Patch
        {
            internal readonly List<CoverGeometry.Slice> Slices = new List<CoverGeometry.Slice>();
            internal double Area;
        }


        internal RingDrop(Battle b, ShotLine L, bool gone)
        {
            b.RingAt(L, out _ring, out _cx, out _cy);
            CoverShot g = L.Geo;
            _far = g.Solved ? g.Dist : Math.Sqrt((L.At.X - L.OX) * (L.At.X - L.OX) + (L.At.Y - L.OY) * (L.At.Y - L.OY));
            _turn = g.Solved ? Battle.Wrap(g.CAng - L.Aim) : 0;
            _occ = g.Solved ? g.Occ : new List<CoverGeometry.Solid>();
            BodySize size = b.SizeOf(L.Target);
            _half = size.Half;
            _tall = size.Tall(g.Crouch);
            _man = BodyParts.Split(b.Cfg, size, _tall, g.Aimed != BodyPart.None);
            double most = _ring;
            if (gone) Cut(ShotOutcome.None, ref most);
            else
                for (int r = 0; r < 100; r++)
                    if (!_patches.ContainsKey(Battle.FateOf(L, r))) Cut(Battle.FateOf(L, r), ref most);
            Span = Math.Abs(_turn) + Math.Atan2(Math.Abs(_cx) + most, _far);
        }


        internal Heading Of(ShotOutcome fate, double q, double part)
        {
            Patch p = _patches[fate];
            double left = q * p.Area;
            int i = 0;
            while (i < p.Slices.Count - 1 && left > p.Slices[i].Area) left -= p.Slices[i++].Area;
            double u, high;
            p.Slices[i].Pick(left, part, out u, out high);
            u += _cx; high += _cy;
            Heading h = Toward(u, high);
            h.Part = part; h.On = p.Slices[i].On;
            return h;
        }


        internal Heading Toward(double u, double high) { return new Heading { Phi = _turn + Math.Atan2(u, _far), At = Math.Sqrt(_far * _far + u * u), High = high }; }


        internal void Split(double hit, double[] parts)
        {
            Patch p = _patches[ShotOutcome.Hit];
            foreach (CoverGeometry.Slice s in p.Slices) parts[(int)s.On] += hit * s.Area / p.Area;
        }


        internal Heading Across(double a, double part)
        {
            double u = _cx + _ring * Math.Sin(a);
            Heading h = Toward(u, _cy + (2 * part - 1) * _ring * Math.Cos(a));
            h.Part = part;
            return h;
        }


        internal double Column(double phi)
        {
            double off = Battle.Wrap(phi - _turn);
            if (Math.Abs(off) >= Math.PI / 2) return off < 0 ? -Math.PI / 2 : Math.PI / 2;
            return Math.Asin(Math.Max(-1.0, Math.Min(1.0, (_far * Math.Tan(off) - _cx) / _ring)));
        }

        private void Cut(ShotOutcome fate, ref double most)
        {
            var p = new Patch();
            for (double r = _ring; p.Area <= 0; r *= Grow)
            {
                p.Slices.Clear();
                foreach (Limb l in Block(fate, _cx - r, _cx + r))
                {
                    int from = p.Slices.Count;
                    CoverGeometry.Rect q = l.Area;
                    CoverGeometry.CutDisc(q.X0 - _cx, q.X1 - _cx, q.Y0 - _cy, q.Y1 - _cy, r, p.Slices);
                    for (int i = from; i < p.Slices.Count; i++) { CoverGeometry.Slice s = p.Slices[i]; s.On = l.Part; p.Slices[i] = s; }
                }
                foreach (CoverGeometry.Slice s in p.Slices) p.Area += s.Area;
                most = Math.Max(most, r);
            }
            _patches[fate] = p;
        }


        private List<Limb> Block(ShotOutcome fate, double x0, double x1)
        {
            const double Sky = double.PositiveInfinity;
            if (fate == ShotOutcome.Hit)
            {
                List<Limb> open = CoverGeometry.Open(_occ, _man);
                return open.Count > 0 ? open : _man;
            }
            List<CoverGeometry.Rect> l;
            if (fate == ShotOutcome.None) l = new List<CoverGeometry.Rect> { new CoverGeometry.Rect { X0 = x0, X1 = x1, Y0 = -Sky, Y1 = Sky } };
            else if (fate == ShotOutcome.Cover) l = CoverGeometry.Columns(_occ, x0, x1, Sky, 0, true);
            else
            {
                l = CoverGeometry.Columns(new List<CoverGeometry.Solid>(_occ) { new CoverGeometry.Solid { X0 = -_half, X1 = _half, Top = _tall } }, x0, x1, Sky, 0, false);
                foreach (Limb a in _man) l = Without(l, a.Area);
                l.Add(new CoverGeometry.Rect { X0 = x0, X1 = x1, Y0 = -Sky, Y1 = 0 });
            }
            return l.ConvertAll(q => new Limb { Area = q });
        }


        private static List<CoverGeometry.Rect> Without(List<CoverGeometry.Rect> from, CoverGeometry.Rect hole)
        {
            var o = new List<CoverGeometry.Rect>();
            foreach (CoverGeometry.Rect q in from)
            {
                double x0 = Math.Max(q.X0, hole.X0), x1 = Math.Min(q.X1, hole.X1), y0 = Math.Max(q.Y0, hole.Y0), y1 = Math.Min(q.Y1, hole.Y1);
                if (x0 >= x1 || y0 >= y1) { o.Add(q); continue; }
                if (q.X0 < x0) o.Add(new CoverGeometry.Rect { X0 = q.X0, X1 = x0, Y0 = q.Y0, Y1 = q.Y1 });
                if (q.Y0 < y0) o.Add(new CoverGeometry.Rect { X0 = x0, X1 = x1, Y0 = q.Y0, Y1 = y0 });
                if (y1 < q.Y1) o.Add(new CoverGeometry.Rect { X0 = x0, X1 = x1, Y0 = y1, Y1 = q.Y1 });
                if (x1 < q.X1) o.Add(new CoverGeometry.Rect { X0 = x1, X1 = q.X1, Y0 = q.Y0, Y1 = q.Y1 });
            }
            return o;
        }
    }
}
