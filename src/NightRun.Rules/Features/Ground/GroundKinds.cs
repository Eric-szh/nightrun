using System;
using System.Collections.Generic;

namespace NightRun.Rules
{
    using Row = Dictionary<string, object>;


    internal enum GroundForm { Patch, Item, Cover }


    internal enum GroundSide { Any, Foe, Ours, None }


    internal enum GroundLeave { Gone, Stay }




    internal sealed class GroundKind
    {
        public string Id;
        public string Source = GunRegistry.BuiltInSource, Label;
        public string Name = null;
        public GroundForm Form = GroundForm.Patch;
        public string Picture = null;
        public int Color = -1;
        public GroundSide Side = GroundSide.Any;
        public bool Once = false;
        public int Damage = 0, Ache = 0;
        public int Radius = -1;
        public int Durability = 0;
        public string Spare = null;
        public GroundLeave Leave = GroundLeave.Gone;
        public Action<Row> Enter = null, Gone = null;

        public string What { get { return Source + " 的 " + Label; } }


        public bool Sides(Unit u) { return Side == GroundSide.Any || Side == (u.IsAlly ? GroundSide.Ours : GroundSide.Foe); }

        private static readonly string[] Spares = { null, "hero", "ours" };

        public static int SpareNo(string s) { int i = Array.IndexOf(Spares, s); return i < 0 ? 0 : i; }
        public static string SpareOf(int n) { return n > 0 && n < Spares.Length ? Spares[n] : null; }


        private static int Rgb(string s)
        {
            int rgb;
            return s != null && s.Length == 7 && s[0] == '#' && int.TryParse(s.Substring(1), System.Globalization.NumberStyles.AllowHexSpecifier, System.Globalization.CultureInfo.InvariantCulture, out rgb) ? rgb : -1;
        }

        private static readonly string[] Forms = { "patch", "item", "cover" }, SideNames = { "any", "foe", "ours", "none" }, Leaves = { "gone", "stay" };


        internal static GroundKind Read(string source, string label, Row options)
        {
            var k = new GroundKind { Id = source + ":" + label, Source = source, Label = label };
            string what = k.What;
            Action<string> say = why => ModRegistry.Say(what, why);
            foreach (KeyValuePair<string, object> kv in options ?? new Row())
            {
                string s = kv.Value as string;
                int? n = ModRegistry.Whole(kv.Value);
                bool ok = true;
                switch (kv.Key)
                {
                    case "name": k.Name = s; ok = s != null; break;
                    case "form":
                        if (Array.IndexOf(Forms, s) < 0) { say("form 只收 patch、item、cover，不收这一条"); return null; }
                        k.Form = (GroundForm)Array.IndexOf(Forms, s);
                        break;
                    case "picture": k.Picture = s; ok = s != null; break;
                    case "color": k.Color = Rgb(s); ok = k.Color >= 0; break;
                    case "side": ok = Array.IndexOf(SideNames, s) >= 0; if (ok) k.Side = (GroundSide)Array.IndexOf(SideNames, s); break;
                    case "once": ok = kv.Value is bool; if (ok) k.Once = (bool)kv.Value; break;
                    case "damage": ok = n != null; if (ok) k.Damage = ModRegistry.Keep(n.Value, 0, 9999, "damage", say); break;
                    case "pain": ok = n != null; if (ok) k.Ache = ModRegistry.Keep(n.Value, 0, 9999, "pain", say); break;
                    case "radius": ok = n != null; if (ok) k.Radius = ModRegistry.Keep(n.Value, 0, 2, "radius", say); break;
                    case "hp": ok = n != null; if (ok) k.Durability = ModRegistry.Keep(n.Value, 0, 9999, "hp", say); break;
                    case "spare": ok = SpareNo(s) > 0; if (ok) k.Spare = s; break;
                    case "leave": ok = Array.IndexOf(Leaves, s) >= 0; if (ok) k.Leave = (GroundLeave)Array.IndexOf(Leaves, s); break;
                    case "enter": k.Enter = kv.Value as Action<Row>; ok = k.Enter != null; break;
                    case "gone": k.Gone = kv.Value as Action<Row>; ok = k.Gone != null; break;
                    default: say("没有 " + kv.Key + " 这一栏，不看它"); break;
                }
                if (!ok) say(kv.Key + " 写错了，当没写");
            }
            if (k.Name == null) { say("缺 name，不收"); return null; }
            if (GroundKinds.HpRefused(k.Form, k.Durability > 0, say)) k.Durability = 0;
            return k;
        }
    }


    internal static class GroundKinds
    {

        internal static readonly GroundKind CardPatch = new GroundKind { Id = "patch", Label = "patch", Side = GroundSide.Ours };


        private static readonly GroundKind Mine = new GroundKind { Id = "mine", Label = "mine", Name = "nightrun.ground.mine", Form = GroundForm.Item, Picture = "nr_icon_grenade", Side = GroundSide.Foe, Once = true, Damage = 60, Radius = 1 };

        private static readonly GroundKind Cover = new GroundKind { Id = "cover", Label = "cover", Name = "nightrun.ground.cover", Form = GroundForm.Cover, Picture = "nr_cover", Side = GroundSide.None };

        private static readonly GroundKind Unknown = new GroundKind { Id = "?", Label = "?", Form = GroundForm.Item, Side = GroundSide.None };


        internal static readonly string[] Reserved = { "patch", "mine", "cover", "crate", "rubble" };


        internal static string FullId(string source, string id) { return Array.IndexOf(Reserved, id) >= 0 ? id : AllyDef.Full(source, id); }


        internal static bool HpRefused(GroundForm form, bool wrote, Action<string> say)
        {
            if (!wrote || form == GroundForm.Cover) return false;
            say("hp 只有 cover 能写，当没写");
            return true;
        }


        internal static GroundKind Find(Battle b, string id)
        {
            if (id == null || id == CardPatch.Id) return CardPatch;
            if (id == Mine.Id) return Mine;
            if (id == Cover.Id) return Cover;
            return b.Guns.Mods.GroundOf(id);
        }

        internal static GroundKind Of(Battle b, string id) { return Find(b, id) ?? Unknown; }
    }
}
