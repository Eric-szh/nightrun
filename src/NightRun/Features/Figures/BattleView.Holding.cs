using System;
using System.Collections.Generic;
using NightRun.Rules;
using UnityEngine;

namespace NightRun
{

    internal static partial class BattleView
    {

        private const string BareItem = "nightrun.bare";

        private const string CarryItem = "carry:";


        private static FigureItem Carried(BodyDef body, string key)
        {
            Pix p = SheetOf(body.Carry);
            if (p == null) return null;
            if (body.CarryGrip == null) return HeldPicture.ForBox(p, key);
            return new FigureItem(p, body.CarryGrip, key);
        }

        private const string CrateItem = "nightrun.crate", CrateClass = "crate", CratePicture = "nr_crate_den_target";


        internal static bool MercPlated(Unit u) { return u.Kit != null && u.Kit.Pieces.Length > 0; }


        private static void InHand(Unit u, out string itemId, out string cls)
        {
            cls = "blunt"; itemId = BareItem;
            if (u.Def.Carrier)
            {
                if (!u.Down && !u.ThrewDown) { cls = CrateClass; itemId = CrateItem; }
                return;
            }
            if (Packs.Neutral(u)) return;
            if (Battle.HoldsGun(u))
            {
                cls = GunClass(u.Gun);
                itemId = u.ThrewDown ? BareItem : u.Gun.Weapon.Id;
                return;
            }
            cls = MeleeClass(u.AttackClass);
            itemId = u.MeleeId ?? u.Def.MeleeWeapon;
            if (string.IsNullOrEmpty(itemId)) itemId = cls == "knife" ? "kitchen_knife" : cls == "cleaver" ? "kitchen_cleaver" : "pipe_weapon";
            if (u.ThrewDown || u.Def.Theirs != null && u.Def.Theirs.BareHands) itemId = BareItem;
        }


        private static string GunClass(HeldItem gun)
        {
            string cls = Looks.ClassOf(gun);
            if (cls != null && cls != Looks.LightClass && cls != Looks.IconClass) return cls;
            return gun.Weapon != null && gun.Weapon.TwoHanded ? "rifle" : "pistol";
        }

        private static string MeleeClass(WeaponClass c) { return c == WeaponClass.Blade ? "knife" : c == WeaponClass.HeavyBlade ? "cleaver" : "blunt"; }


        private static string StandInItem(string cls)
        {
            switch (cls)
            {
                case "pistol": return "glock_receiver";
                case "shotgun": return "shotgun";
                case "knife": return "kitchen_knife";
                case "cleaver": return "kitchen_cleaver";
                case "blunt": return "pipe_weapon";
                default: return "smg";
            }
        }


        internal static Pix Framed(Sprite s)
        {
            Pix p = HeldDownscale.SpritePixels(s);
            if (p == null) return null;
            int fw = Mathf.RoundToInt(s.rect.width), fh = Mathf.RoundToInt(s.rect.height);
            Vector2 off = Vector2.zero;
            try { off = s.textureRectOffset; } catch (Exception e) { ProbeLog.Line("!! 取 " + s.name + " 的图集偏移出错：" + e.Message); }
            int ox = Mathf.RoundToInt(off.x), oy = fh - Mathf.RoundToInt(off.y) - p.H;
            var o = new Pix(fw, fh);
            for (int y = 0; y < p.H; y++) for (int x = 0; x < p.W; x++) if (o.In(x + ox, y + oy)) o.Set(x + ox, y + oy, p.Get(x, y));
            return o;
        }


        internal static Pix ItemPix(string itemId)
        {
#if !NR_RELEASE
            if (DevNoIcon.Contains(itemId)) { ProbeLog.Line("[手里的] " + itemId + " 开发开关：当作拿不到物品图"); return null; }
#endif
            Sprite icon = null;
            GameItem item = DirectoryMaster.Item(itemId, false);
            if (item != null)
            {
                try { icon = Looks.ItemIcon(item); }
                finally { try { item.Destroy(); } catch (Exception e) { ProbeLog.Line("!! 销毁临时 " + itemId + " 出错：" + e.Message); } }
            }
            Pix src = icon != null && icon.name != "unknownSprite" ? HeldDownscale.SpritePixels(icon) : null;
            if (src == null) ProbeLog.Line("[手里的] " + itemId + " 拿不到物品图（图集 " + (item == null ? "没有这件东西" : "「" + item.spriteAtlasPath + "」图名「" + item.spritePath + "」mod 图 " + item.useSpriteFromMod + "，取到精灵 " + (icon != null)) + "）");
            return src;
        }


        internal static string DrawnPose(int id)
        {
            FigureMemo m;
            return _figureMemo.TryGetValue(id, out m) && m.Look != null ? m.Id + "|" + m.Look.Held : null;
        }

#if !NR_RELEASE

        internal static readonly Dictionary<int, string> DevDownDrawn = new Dictionary<int, string>();

        internal static readonly HashSet<string> DevNoIcon = new HashSet<string>();
        internal static void DevForgetFigures() { ForgetFigures(); }
        internal static bool DevItemIcon(string itemId) { return ItemPix(itemId) != null; }
#endif
    }
}
