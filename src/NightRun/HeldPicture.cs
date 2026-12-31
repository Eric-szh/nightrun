using System;
using System.Collections.Generic;
using NightRun.Rules;
using UnityEngine;

namespace NightRun
{




    internal static class HeldPicture
    {





        public static Pix ForHero(Pix src, string cls, bool two, HeldMods.Set mods,
            out HeldDownscale.Style style, out int target, out bool fitted, out int gx, out int gy)
        {
            style = HeroStyle(cls, src, two, out target);
            int bx = 0, by = 0;
            fitted = mods.Count > 0 && style == HeldDownscale.Style.Gun;
            Pix full = fitted ? mods.Compose(src, out bx, out by) : src;
            return HeldDownscale.Make(full, style, target, out gx, out gy, fitted ? src : null, bx, by);
        }

        private static HeldDownscale.Style HeroStyle(string cls, Pix src, bool two, out int target)
        {
            switch (cls)
            {
                case "pistol": target = 18; return HeldDownscale.Style.Gun;
                case "smg": target = 20; return HeldDownscale.Style.Gun;
                case "shotgun": target = 26; return HeldDownscale.Style.Gun;
                case "rifle": target = 27; return HeldDownscale.Style.Gun;
                case "knife": target = 17; return HeldDownscale.Style.Blade;
                case "cleaver": target = 18; return HeldDownscale.Style.Blade;
                case "blunt": target = 17; return HeldDownscale.Style.Diag;
            }
            if (two) { target = 27; return HeldDownscale.Style.Gun; }
            int lo = Mathf.Max(1, Mathf.Min(src.W, src.H)), hi = Mathf.Max(src.W, src.H);
            if (hi >= 2.5f * lo) { target = 17; return HeldDownscale.Style.Diag; }
            target = 18; return HeldDownscale.Style.Gun;
        }



        internal const string Knife = "knife", Cleaver = "cleaver", Blunt = "blunt";


        internal sealed class Chest
        {
            internal readonly double[] MainElbow, Main, OffElbow, Off, BladeK, BladeW;

            internal readonly bool Loose;


            internal Chest(double[] mainElbow, double[] main, double deg, int up, double[] offElbow = null, double[] off = null)
            {
                double c = Math.Cos(FigureItem.Radians(deg)), s = Math.Sin(FigureItem.Radians(deg));
                MainElbow = mainElbow; Main = main; Loose = off == null;
                OffElbow = offElbow ?? new[] { 2, 6.8 }; Off = off ?? new[] { 1.8, 13.8 };
                BladeK = new[] { c, s, 0 }; BladeW = new[] { up * s, -up * c, 0 };
            }
        }

        private static readonly Dictionary<string, Chest> Chests = new Dictionary<string, Chest>
        {
            { Knife, new Chest(new[] { -2.8, 6 }, new double[] { 3, 9 }, -8, -1) },
            { Cleaver, new Chest(new[] { -2.8, 6 }, new[] { 2.6, 7.6 }, -14, 1, new[] { 3, 6.4 }, new[] { -3.2, 11.2 }) },
            { Blunt, new Chest(new[] { -2.8, 6.2 }, new[] { 1.6, 10.6 }, -38, -1) },
        };


        internal static Chest ChestOf(string style) { Chest c; return style != null && Chests.TryGetValue(style, out c) ? c : null; }





        public static FigureItem ForFigure(Pix src, string cls, HoldPoints hold, HeldMods.Set mods)
        {
            if (mods != null && mods.Count > 0 && (cls == "pistol" || Looks.TwoHandedClass(cls)))
            {
                int bx, by;
                src = mods.Compose(src, out bx, out by);
                hold = null;
            }
            int cx, cy, x1, y1;
            if (!HeldDownscale.Bounds(src, 40, out cx, out cy, out x1, out y1)) return null;
            Pix p = HeldDownscale.CropAlpha(src, 40);
            int w = p.W, h = p.H;
            bool pistol = cls == "pistol", gun = pistol || Looks.TwoHandedClass(cls);
            int muzzle = Column(p, w - 1, true);
            Func<double[], double, double, double[]> at = (written, x, y) => written != null ? new[] { written[0] - cx, written[1] - cy } : new[] { x, y };
            double[] grip = at(hold?.Grip, (int)(w * (gun ? HeldDownscale.GunGripX : 0.17)), gun ? (int)(h * HeldDownscale.GunGripY) : Column(p, (int)(w * 0.17), true));
            double[] fore = gun ? at(hold?.Fore, (int)(w * 0.6), Column(p, (int)(w * 0.6), false)) : grip;
            double[] butt = at(hold?.Butt, 0, Math.Min(Column(p, 0, true), muzzle + (int)Math.Round(h * 0.1)));
            double length = hold?.Length ?? FigureLength(cls);
            return new FigureItem(p, !gun ? MotionSlots.Melee : pistol ? MotionSlots.Hand : MotionSlots.Long, gun ? null : cls,
                (length - 2) * w / Math.Max(w, h) + 2, grip, fore, butt, at(hold?.Muzzle, w - 1, muzzle));
        }


        public static FigureItem ForBox(Pix src, string key)
        {
            Pix p = HeldDownscale.CropAlpha(src, 40), side = Resized(p, 20), wide = Resized(p, 28);
            int w = side.W, h = side.H, W = wide.W, H = wide.H;
            Func<Pix, int, int, int, int, int, HeldShape> at = (pix, gx, gy, fx, fy, bx) => new HeldShape
            {
                Pix = pix, Grip = new double[] { gx, gy }, Fore = new double[] { fx, fy }, Butt = new double[] { bx, pix.H / 2 }, Muzzle = new double[] { pix.W, pix.H / 2 },
            };
            return new FigureItem(at(side, 3, h - 3, w - 5, h - 3, 0), at(side, 5, h - 2, w - 7, h - 2, w / 2), at(wide, W - 3, H - 2, 3, H - 2, W / 2 + 12), key);
        }

        private static Pix Resized(Pix p, int w) { return Resized(p, w, Math.Max(1, (int)Math.Round(w * (double)p.H / p.W))); }


        internal static Pix Resized(Pix p, int w, int h)
        {
            var o = new Pix(w, h);
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) o.P[y * w + x] = p.P[(2 * y + 1) * p.H / (2 * h) * p.W + (2 * x + 1) * p.W / (2 * w)];
            return o;
        }


        private static int Column(Pix p, int x, bool mid)
        {
            int a = -1, b = -1;
            for (int y = 0; y < p.H; y++) if (p.Get(x, y).a > 40) { if (a < 0) a = y; b = y; }
            return a < 0 ? p.H / 2 : mid ? (a + b) / 2 : b;
        }

        private static int FigureLength(string cls)
        {
            switch (cls)
            {
                case "pistol": return 18;
                case "smg": return 29;
                case Knife: return 17;
                case Cleaver: return 20;
                case Blunt: return 24;
                case Looks.LightClass: return 11;
                case Looks.IconClass: return 17;
                default: return 30;
            }
        }
    }
}
