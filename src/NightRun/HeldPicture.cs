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


        public static Pix ForFoe(Pix src, string cls, out int gx, out int gy)
        {
            bool gun = cls == "pistol" || Looks.TwoHandedClass(cls);
            Pix p = HeldDownscale.Make(src, gun ? HeldDownscale.Style.Gun : HeldDownscale.Style.Blade, FoeTarget(cls), out gx, out gy);
            if (p != null && Looks.TwoHandedClass(cls)) gx = Mathf.RoundToInt(p.W * 0.15f);
            return p;
        }

        private static int FoeTarget(string cls)
        {
            switch (cls)
            {
                case "pistol": return 20;
                case "smg": return 30;
                case "shotgun": case "rifle": return 32;
                case "knife": return 16;
                case "cleaver": return 22;
                case "blunt": return 22;
            }
            return 20;
        }
    }
}
