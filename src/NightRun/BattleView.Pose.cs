using System;
using System.Collections.Generic;
using NightRun.Rules;
using UnityEngine;
using UnityEngine.UI;

namespace NightRun
{







    internal static partial class BattleView
    {


        private struct Grip
        {
            public readonly int X, Y, Angle;
            public readonly bool Left;
            public readonly float Hand;
            public Grip(int x, int y, bool left, int angle, float hand) { X = x; Y = y; Left = left; Angle = angle; Hand = hand; }
        }


        private static readonly Dictionary<string, Grip> PoseGrips = new Dictionary<string, Grip>
        {
            { "thief_rifle_side", new Grip(20, 23, false, 0, -1.0f) },
            { "thief_rifle_down", new Grip(18, 26, false, 0, -1.0f) },
            { "thief_rifle_up", new Grip(13, 18, true, -28, 0.62f) },
            { "thief_pistol_side", new Grip(34, 22, false, 0, -1.0f) },
            { "thief_pistol_down", new Grip(13, 26, true, 0, -1.0f) },
            { "thief_pistol_up", new Grip(9, 18, true, -20, -1.0f) },
            { "thief_melee_side", new Grip(14, 35, false, 30, -1.0f) },
            { "thief_melee_down", new Grip(13, 31, false, 35, -1.0f) },
            { "thief_melee_up", new Grip(34, 21, false, 35, -1.0f) },
            { "scav_rifle_side", new Grip(25, 30, false, -12, -1.0f) },
            { "scav_rifle_down", new Grip(22, 30, false, -15, -1.0f) },
            { "scav_rifle_up", new Grip(10, 21, true, -28, 0.62f) },
            { "scav_pistol_side", new Grip(35, 29, false, 0, -1.0f) },
            { "scav_pistol_down", new Grip(34, 30, false, 0, -1.0f) },
            { "scav_pistol_up", new Grip(8, 18, true, -20, -1.0f) },
            { "scav_melee_side", new Grip(22, 35, false, 40, -1.0f) },
            { "scav_melee_down", new Grip(19, 35, true, -30, -1.0f) },
            { "scav_melee_up", new Grip(10, 20, true, 30, -1.0f) },
            { "cartel_rifle_side", new Grip(17, 25, false, -5, -1.0f) },
            { "cartel_rifle_down", new Grip(16, 25, false, -12, -1.0f) },
            { "cartel_rifle_up", new Grip(11, 20, true, -28, 0.62f) },
            { "cartel_pistol_side", new Grip(37, 18, false, 0, -1.0f) },
            { "cartel_pistol_down", new Grip(25, 21, false, 0, -1.0f) },
            { "cartel_pistol_up", new Grip(11, 11, true, -20, -1.0f) },
            { "cartel_melee_side", new Grip(38, 26, false, 40, -1.0f) },
            { "cartel_melee_down", new Grip(34, 23, false, -30, -1.0f) },
            { "cartel_melee_up", new Grip(8, 26, true, 30, -1.0f) },
            { "merc_rifle_side", new Grip(20, 23, false, 0, -1.0f) },
            { "merc_rifle_down", new Grip(18, 26, false, 0, -1.0f) },
            { "merc_rifle_up", new Grip(13, 18, true, -28, 0.62f) },
            { "merc_pistol_side", new Grip(34, 22, false, 0, -1.0f) },
            { "merc_pistol_down", new Grip(13, 26, true, 0, -1.0f) },
            { "merc_pistol_up", new Grip(9, 18, true, -20, -1.0f) },
            { "merc_melee_side", new Grip(33, 31, false, 40, -1.0f) },
            { "merc_melee_down", new Grip(31, 34, false, -30, -1.0f) },
            { "merc_melee_up", new Grip(9, 33, true, 30, -1.0f) },
            { "mercplate_rifle_side", new Grip(20, 23, false, 0, -1.0f) },
            { "mercplate_rifle_down", new Grip(18, 26, false, 0, -1.0f) },
            { "mercplate_rifle_up", new Grip(13, 18, true, -28, 0.62f) },
            { "mercplate_pistol_side", new Grip(34, 22, false, 0, -1.0f) },
            { "mercplate_pistol_down", new Grip(13, 26, true, 0, -1.0f) },
            { "mercplate_pistol_up", new Grip(9, 18, true, -20, -1.0f) },
            { "mercplate_melee_side", new Grip(33, 31, false, 40, -1.0f) },
            { "mercplate_melee_down", new Grip(31, 34, false, -30, -1.0f) },
            { "mercplate_melee_up", new Grip(9, 33, true, 30, -1.0f) },
        };


        private const int PoseW = 48, PoseH = 59, PosePadX = 30, PosePadTop = 16, PosePadBottom = 6;


        private static int PoseTarget(string cls)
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


        private const string BareItem = "nightrun.bare";

        private sealed class PoseWeapon { public Pix Pix; public int GripX, GripY; }

        private static readonly Dictionary<string, PoseWeapon> _poseWeapons = new Dictionary<string, PoseWeapon>();
        private static readonly Dictionary<string, Pix> _poseBodies = new Dictionary<string, Pix>();
        private static readonly Dictionary<string, Sprite> _poseSprites = new Dictionary<string, Sprite>();


        private static readonly Dictionary<int, string> _drawnPose = new Dictionary<int, string>();
        internal static string DrawnPose(int id) { string k; return _drawnPose.TryGetValue(id, out k) ? k : null; }

#if !NR_RELEASE

        internal static readonly Dictionary<int, string> DevDownDrawn = new Dictionary<int, string>();
#endif


        internal static bool MercPlated(Unit u) { return u.Kit != null && u.Kit.Pieces.Length > 0; }


        private static bool PoseOf(Unit u, out string fam, out string pose, out string itemId, out string cls)
        {
            fam = pose = itemId = cls = null;
            if (u.IsAlly || u.Pest || u.Def.Carrier) return false;
            if (u.Def.IsThief) fam = "thief";
            else if (IsScav(u)) fam = "scav";
            else if (u.Def.IsCartel) fam = "cartel";
            else if (u.Def.Family == EnemyFamily.Merc) fam = MercPlated(u) ? "mercplate" : "merc";
            else return false;
            if (u.Gun2 != null && u.Gun2.Weapon != null) return false;
            if (u.Panicked)
            {

                pose = "melee"; cls = "blunt"; itemId = BareItem;
            }
            else if (Armed(u))
            {
                cls = Looks.ClassOf(u.Gun);

                if (cls == null || cls == Looks.LightClass) cls = Looks.IconClass;
                if (cls == Looks.IconClass) cls = u.Gun.Weapon != null && u.Gun.Weapon.TwoHanded ? "rifle" : "pistol";
                pose = Looks.TwoHandedClass(cls) ? "rifle" : "pistol";
                itemId = u.Gun.Weapon != null ? u.Gun.Weapon.Id : BareItem;
            }
            else
            {

                pose = "melee";
                switch (u.AttackClass)
                {
                    case WeaponClass.Blade: cls = "knife"; break;
                    case WeaponClass.HeavyBlade: cls = "cleaver"; break;
                    default: cls = "blunt"; break;
                }
                itemId = u.MeleeId ?? u.Def.MeleeWeapon;
                if (string.IsNullOrEmpty(itemId)) itemId = cls == "knife" ? "kitchen_knife" : cls == "cleaver" ? "kitchen_cleaver" : "pipe_weapon";
            }
            return !string.IsNullOrEmpty(itemId) && Art.Get("nr_pose_" + fam + "_" + pose + "_side") != null;
        }





        private struct PoseMemo { public string Fam, Pose, Item, Cls; }

        private static readonly Dictionary<Unit, PoseMemo> _poseMemo = new Dictionary<Unit, PoseMemo>();

        private static bool PoseLook(RectTransform layer,Unit u, float px, float py, float scale, string balanceKey)
        {
            if (NRD.DirectorHost.Native)
            {
                bool outcome = default;
                if (!NRD.MachinePose.Allow(balanceKey, ref outcome)) return outcome;
            }
            string fam, pose, itemId, cls;


            PoseMemo memo;
            if (u.Down)
            {
                if (!_poseMemo.TryGetValue(u, out memo)) { _drawnPose.Remove(u.Id); return false; }
                fam = memo.Fam; pose = memo.Pose; itemId = memo.Item; cls = memo.Cls;
            }
            else if (PoseOf(u, out fam, out pose, out itemId, out cls)) _poseMemo[u] = new PoseMemo { Fam = fam, Pose = pose, Item = itemId, Cls = cls };
            else { _poseMemo.Remove(u); _drawnPose.Remove(u.Id); return false; }
            Dir d = ShownFacing(u);
            string face = d == Dir.Up ? "up" : d == Dir.Down ? "down" : "side";
            bool flip = face == "side" && d == Dir.Left;
            string key = fam + "_" + pose + "_" + face;
            Sprite s = PoseSprite(key, itemId, cls);
            if (s == null) { _drawnPose.Remove(u.Id); return false; }
            _drawnPose[u.Id] = key + "|" + itemId;

            float ps = _cell * scale / PoseW;
            float w = s.rect.width * ps, h = s.rect.height * ps;
            float bodyLeft = px + (_cell - PoseW * ps) / 2f, bodyTop = py + _cell - PoseH * ps;
            float x = bodyLeft - PosePadX * ps, y = bodyTop - PosePadTop * ps;
            bool captain = _b != null && _b.IsCaptain(u) && !u.Down;
            if (!u.IsAlly && (u.Identity == Identity.Faction || captain))
            {
                Sprite o = OutlineOf("pose:" + key + "|" + itemId + "|" + cls, s, 1);
                if (o != null)
                {
                    float pad = ps * (o.rect.width - s.rect.width) / 2f;
                    PoseImage(layer, o, x - pad, y - pad, w + 2f * pad, h + 2f * pad, captain ? ColCaptain : ColFaction, flip);
                    if (captain) DevCaptainOutlined++;
                    else DevOutlined = balanceKey;
                }
            }
            Color col = BalancedSprite(balanceKey) ? SpriteBalance * Ambient : Ambient;
            PoseImage(layer, s, x, y, w, h, col, flip);
            return true;
        }

        private static void PoseImage(RectTransform layer, Sprite s, float x, float y, float w, float h, Color col, bool flip)
        {
            Image img = Ui.Box(layer, x, y, w, h, col);
            img.sprite = s;
            if (!flip) return;
            RectTransform rt = img.rectTransform;
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(x + w / 2f, -y);
            rt.localScale = new Vector3(-1f, 1f, 1f);
        }


        private static Sprite PoseSprite(string key, string itemId, string cls)
        {
            string ck = key + "|" + itemId + "|" + cls;
            Sprite s;
            if (_poseSprites.TryGetValue(ck, out s)) return s;
            _poseSprites[ck] = null;
            ProbeLog.Try("姿势拼图 " + ck, () =>
            {
                Pix body = PoseBody(key);
                Grip g;
                if (body == null || !PoseGrips.TryGetValue(key, out g)) return;
                Pix p;
                PoseWeapon wpn = null;
                if (itemId != BareItem)
                {


                    ProbeLog.Try("姿势武器 " + itemId, () => wpn = PoseWeaponOf(itemId, cls));
                    if (wpn == null) ProbeLog.Try("姿势替身 " + cls, () => wpn = PoseWeaponOf(StandInItem(cls), cls));
                }
                if (wpn == null)
                {
                    p = new Pix(PoseW + 2 * PosePadX, PoseH + PosePadTop + PosePadBottom);
                    Over(p, body, PosePadX, PosePadTop);
                    _poseSprites[ck] = p.ToSprite(false);
                    return;
                }
                p = ComposePose(body, g, wpn, key.EndsWith("_up"), key.Contains("_rifle_"));
                _poseSprites[ck] = p.ToSprite(false);
                ProbeLog.Line("[姿势] " + ck + "：武器 " + wpn.Pix.W + "×" + wpn.Pix.H + "，拼成 " + p.W + "×" + p.H);
            });
            return _poseSprites[ck];
        }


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

#if !NR_RELEASE

        internal static readonly HashSet<string> DevNoIcon = new HashSet<string>();
        internal static void DevForgetPoses() { _poseSprites.Clear(); _poseWeapons.Clear(); }
        internal static bool DevPoseIcon(string itemId, string cls) { return PoseWeaponOf(itemId, cls) != null; }
#endif


        private static Pix PoseBody(string key)
        {
            Pix b;
            if (_poseBodies.TryGetValue(key, out b)) return b;
            _poseBodies[key] = null;
            Sprite s = Art.Get("nr_pose_" + key);
            Pix p = s != null ? HeldDownscale.SpritePixels(s) : null;
            if (p == null) return null;
            int fw = Mathf.RoundToInt(s.rect.width), fh = Mathf.RoundToInt(s.rect.height);
            Vector2 off = Vector2.zero;
            try { off = s.textureRectOffset; } catch (Exception) { }
            int ox = Mathf.RoundToInt(off.x), oy = fh - Mathf.RoundToInt(off.y) - p.H;
            int k = Mathf.Max(1, Mathf.RoundToInt(fw / (float)PoseW));
            b = new Pix(PoseW, PoseH);
            for (int y = 0; y < PoseH; y++)
                for (int x = 0; x < PoseW; x++)
                {
                    int sx = x * k + k / 2 - ox, sy = y * k + k / 2 - oy;
                    if (p.In(sx, sy)) b.Set(x, y, p.Get(sx, sy));
                }
            _poseBodies[key] = b;
            return b;
        }


        private static PoseWeapon PoseWeaponOf(string itemId, string cls)
        {
            string ck = itemId + "|" + cls;
            PoseWeapon w;
            if (_poseWeapons.TryGetValue(ck, out w)) return w;
            _poseWeapons[ck] = null;
#if !NR_RELEASE
            if (DevNoIcon.Contains(itemId)) { ProbeLog.Line("[姿势] " + itemId + " 开发开关：当作拿不到物品图"); return null; }
#endif
            Sprite icon = null;
            GameItem item = DirectoryMaster.Item(itemId, false);
            if (item != null)
            {
                try { icon = Looks.ItemIcon(item); }
                finally { try { item.Destroy(); } catch (Exception e) { ProbeLog.Line("!! 销毁临时 " + itemId + " 出错：" + e.Message); } }
            }
            Pix src = icon != null ? HeldDownscale.SpritePixels(icon) : null;
            if (src == null) { ProbeLog.Line("[姿势] " + itemId + " 拿不到物品图（图集 " + (item == null ? "没有这件东西" : "「" + item.spriteAtlasPath + "」图名「" + item.spritePath + "」mod 图 " + item.useSpriteFromMod + "，取到精灵 " + (icon != null)) + "）"); return null; }
            bool gun = cls == "pistol" || Looks.TwoHandedClass(cls);
            int gx, gy;
            Pix p = HeldDownscale.Make(src, gun ? HeldDownscale.Style.Gun : HeldDownscale.Style.Blade, PoseTarget(cls), out gx, out gy);
            if (p == null) { ProbeLog.Line("[姿势] " + itemId + " 缩坏了（原图 " + src.W + "×" + src.H + "）"); return null; }
            if (Looks.TwoHandedClass(cls)) gx = Mathf.RoundToInt(p.W * 0.15f);
            w = new PoseWeapon { Pix = p, GripX = gx, GripY = gy };
            _poseWeapons[ck] = w;
            return w;
        }





        private static Pix ComposePose(Pix body, Grip g, PoseWeapon wpn, bool back, bool rifle)
        {
            Pix wp = wpn.Pix;
            int gx = wpn.GripX, gy = wpn.GripY;
            if (back && g.Hand >= 0f) { gx = Mathf.RoundToInt(g.Hand * wp.W); gy = Mathf.RoundToInt(wp.H * 0.35f); }
            if (g.Left) { wp = Mirror(wp); gx = wp.W - 1 - gx; }
            if (g.Angle != 0) wp = RotateAbout(wp, gx, gy, g.Angle, out gx, out gy);

            var cv = new Pix(PoseW + 2 * PosePadX, PoseH + PosePadTop + PosePadBottom);
            int bx = PosePadX, by = PosePadTop;
            int wx = bx + g.X - gx, wy = by + g.Y - gy;
            if (back) { Over(cv, wp, wx, wy); Over(cv, body, bx, by); return cv; }
            Over(cv, body, bx, by);
            Over(cv, wp, wx, wy);
            for (int y = Math.Max(0, g.Y - 5); y <= Math.Min(PoseH - 1, g.Y + 5); y++)
                for (int x = Math.Max(0, g.X - 5); x <= Math.Min(PoseW - 1, g.X + 5); x++)
                {
                    Color32 c = body.Get(x, y);
                    if (c.a > 0 && c.r > 180 && c.r - c.b > 40) cv.Set(bx + x, by + y, c);
                }
            return cv;
        }

        private static void Over(Pix dst, Pix src, int ox, int oy)
        {
            for (int y = 0; y < src.H; y++)
                for (int x = 0; x < src.W; x++)
                {
                    Color32 c = src.Get(x, y);
                    if (c.a < 128 || !dst.In(ox + x, oy + y)) continue;
                    dst.Set(ox + x, oy + y, c);
                }
        }

        private static Pix Mirror(Pix p)
        {
            var o = new Pix(p.W, p.H);
            for (int y = 0; y < p.H; y++)
                for (int x = 0; x < p.W; x++) o.Set(p.W - 1 - x, y, p.Get(x, y));
            return o;
        }


        private static Pix RotateAbout(Pix p, int gx, int gy, int deg, out int ngx, out int ngy)
        {
            double a = deg * Math.PI / 180.0, ca = Math.Cos(a), sa = Math.Sin(a);
            int R = Math.Max(p.W, p.H) + 2;
            int size = 2 * R + 1;
            var big = new Pix(size, size);
            int minX = size, minY = size, maxX = -1, maxY = -1;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    double dx = x - R, dy = y - R;

                    int sx = (int)Math.Round(gx + dx * ca - dy * sa), sy = (int)Math.Round(gy + dx * sa + dy * ca);
                    if (!p.In(sx, sy)) continue;
                    Color32 c = p.Get(sx, sy);
                    if (c.a == 0) continue;
                    big.Set(x, y, c);
                    if (x < minX) minX = x; if (x > maxX) maxX = x; if (y < minY) minY = y; if (y > maxY) maxY = y;
                }
            if (maxX < 0) { ngx = gx; ngy = gy; return p; }
            var o = new Pix(maxX - minX + 1, maxY - minY + 1);
            for (int y = 0; y < o.H; y++)
                for (int x = 0; x < o.W; x++) o.Set(x, y, big.Get(minX + x, minY + y));
            ngx = R - minX; ngy = R - minY;
            return o;
        }
    }
}
