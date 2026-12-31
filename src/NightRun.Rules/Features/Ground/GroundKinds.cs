using System;
using System.Collections.Generic;

namespace NightRun.Rules
{
    using Row = Dictionary<string, object>;


    internal enum GroundForm { Patch, Item, Cover, Tall }


    internal enum GroundSide { Any, Foe, Ours, None }


    internal enum GroundLeave { Gone, Stay }


    public sealed class GroundSpot
    {
        public string Kind;
        public Pos Pos;
    }




    internal sealed class GroundKind
    {
        public string Id;
        public string Source = GunRegistry.BuiltInSource, Label;
        public string Name = null;

        public string Desc = null;
        public GroundForm Form = GroundForm.Patch;
        public string Picture = null;

        public string[] Pictures = null;
        public int Color = -1;
        public GroundSide Side = GroundSide.Any;
        public bool Once = false;
        public int Damage = 0, Ache = 0;

        public bool Bleed = false;
        public int Radius = -1;
        public int Durability = 0;
        public string Spare = null;
        public GroundLeave Leave = GroundLeave.Gone;

        public bool Avoid = false;

        public int Width = 1;

        public bool Sturdy = false;

        public Topple Topple = null;

        public bool Upright = false;
        public Action<Row> Enter = null, Gone = null;


        public bool Solid { get { return Form == GroundForm.Cover || Form == GroundForm.Tall; } }

        public Terrain Stands { get { return Form == GroundForm.Tall ? Terrain.FullCover : Terrain.HalfCover; } }


        public List<Pos> CellsAt(Pos at)
        {
            var l = new List<Pos>();
            for (int i = 0; i < Width; i++) l.Add(new Pos(at.X + i, at.Y));
            return l;
        }


        public string PictureAt(Pos at)
        {
            if (Pictures == null) return Picture;
            int n = Pictures.Length;
            return Pictures[(at.X + n / 2 * at.Y) % n];
        }

        public string What { get { return Source + " 的 " + Label; } }


        public bool Sides(Unit u) { return Side == GroundSide.Any || Side == (u.IsAlly ? GroundSide.Ours : GroundSide.Foe); }

        private static readonly string[] Spares = { null, "hero", "ours" };

        public static int SpareNo(string s) { int i = Array.IndexOf(Spares, s); return i < 0 ? 0 : i; }
        public static string SpareOf(int n) { return n > 0 && n < Spares.Length ? Spares[n] : null; }


        internal static int Rgb(string s)
        {
            int rgb;
            return s != null && s.Length == 7 && s[0] == '#' && int.TryParse(s.Substring(1), System.Globalization.NumberStyles.AllowHexSpecifier, System.Globalization.CultureInfo.InvariantCulture, out rgb) ? rgb : -1;
        }
    }


    internal static class GroundKinds
    {

        internal static readonly GroundKind CardPatch = new GroundKind { Id = "patch", Label = "patch", Side = GroundSide.Ours };


        private static readonly GroundKind Mine = new GroundKind { Id = "mine", Label = "mine", Name = "nightrun.ground.mine", Form = GroundForm.Item, Picture = "nr_icon_grenade", Side = GroundSide.Foe, Once = true, Damage = 60, Radius = 1 };

        internal const string CoverId = "cover";
        private static readonly GroundKind Cover = new GroundKind { Id = CoverId, Label = "cover", Name = "nightrun.ground.cover", Form = GroundForm.Cover, Picture = "nr_cover", Side = GroundSide.None };

        private static readonly GroundKind Unknown = new GroundKind { Id = "?", Label = "?", Form = GroundForm.Item, Side = GroundSide.None };


        internal static readonly string[] Reserved = { "patch", "mine", "cover", "crate", "rubble" };


        internal static string FullId(string source, string id) { return Array.IndexOf(Reserved, id) >= 0 ? id : AllyDef.Full(source, id); }


        internal static string Written(string s) { return s == Mine.Id || s == CoverId || s != null && s.IndexOf(':') > 0 ? s : null; }


        internal static bool HpRefused(GroundForm form, bool wrote, Action<string> say)
        {
            if (!wrote || form == GroundForm.Cover || form == GroundForm.Tall) return false;
            say("hp 只有 cover、tall 能写，当没写");
            return true;
        }


        internal static GroundKind Find(Battle b, string id) { return Find(b.Guns.Mods, id); }

        internal static GroundKind Find(ModBook mods, string id)
        {
            if (id == null || id == CardPatch.Id) return CardPatch;
            if (id == Mine.Id) return Mine;
            if (id == Cover.Id) return Cover;
            return mods.GroundOf(id);
        }

        internal static GroundKind Of(Battle b, string id) { return Find(b, id) ?? Unknown; }
    }
}
