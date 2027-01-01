using System;
using System.Collections.Generic;

namespace NightRun.Rules
{




    public struct AimRing
    {

        public int TargetId;

        public int Chance, CoverCut;

        public double Radius;

        public double Side, Up;

        public double OpenLo, OpenHi;

        public double X, Y;

        public bool Crouch;

        public double FromX, FromY;

        internal List<CoverGeometry.Solid> Occ;


        public Func<double, Func<double, bool>> Fronts() { return Of == null ? null : Of.FrontStops(Line); }
        internal Battle Of;
        internal ShotLine Line;


        public bool Stops(double side, double up)
        {
            double top = Occ == null ? 0 : CoverGeometry.TopAt(Occ, side, 0);
            return top > 0 && up < top;
        }
    }
}
