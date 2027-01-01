using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using NightRun.Rules;

namespace NightRun
{




    internal sealed class Pix
    {
        public readonly int W, H;
        public readonly Color32[] P;

        public Pix(int w, int h) { W = w; H = h; P = new Color32[w * h]; }

        public Color32 Get(int x, int y) { return P[y * W + x]; }
        public void Set(int x, int y, Color32 c) { P[y * W + x] = c; }
        public bool In(int x, int y) { return x >= 0 && y >= 0 && x < W && y < H; }


        public void Lay(Pix src, int ox, int oy)
        {
            if (src == null) return;
            for (int y = 0; y < src.H; y++)
                for (int x = 0; x < src.W; x++)
                    if (In(ox + x, oy + y)) Set(ox + x, oy + y, Over(Get(ox + x, oy + y), src.Get(x, y)));
        }


        public Pix Flipped()
        {
            var o = new Pix(W, H);
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) o.Set(W - 1 - x, y, Get(x, y));
            return o;
        }


        public static Pix Decode(byte[] bytes)
        {
            if (bytes == null || bytes.Length == 0) return null;
            var t = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                if (!ImageConversion.LoadImage(t, bytes, false)) return null;
                Color32[] raw = t.GetPixels32();
                var p = new Pix(t.width, t.height);
                for (int y = 0; y < p.H; y++)
                    Array.Copy(raw, (p.H - 1 - y) * p.W, p.P, y * p.W, p.W);
                return p;
            }
            finally { UnityEngine.Object.Destroy(t); }
        }

        public Texture2D ToTexture(bool smooth)
        {
            var t = new Texture2D(W, H, TextureFormat.RGBA32, false);
            var raw = new Color32[W * H];
            for (int y = 0; y < H; y++) Array.Copy(P, y * W, raw, (H - 1 - y) * W, W);
            t.SetPixels32(raw);
            t.filterMode = smooth ? FilterMode.Bilinear : FilterMode.Point;
            t.wrapMode = TextureWrapMode.Clamp;
            t.Apply(false, false);
            return t;
        }

        public Sprite ToSprite(bool smooth)
        {
            Texture2D t = ToTexture(smooth);
            return Sprite.Create(t, new Rect(0f, 0f, W, H), new Vector2(0.5f, 0.5f), 100f);
        }


        public Pix RotateDown()
        {
            var r = new Pix(H, W);
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                    r.P[(W - 1 - x) * r.W + y] = P[y * W + x];
            return r;
        }


        public Pix CropOpaque()
        {
            int x0 = W, y0 = H, x1 = -1, y1 = -1;
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                    if (P[y * W + x].a > 0) { if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y; }
            if (x1 < 0) return this;
            var r = new Pix(x1 - x0 + 1, y1 - y0 + 1);
            for (int y = 0; y < r.H; y++) Array.Copy(P, (y + y0) * W + x0, r.P, y * r.W, r.W);
            return r;
        }


        public static Color32 Over(Color32 dst, Color32 src)
        {
            if (src.a == 0) return dst;
            if (src.a == 255 || dst.a == 0) return src;
            float sa = src.a / 255f, da = dst.a / 255f, oa = sa + da * (1f - sa);
            return new Color32(
                (byte)Mathf.RoundToInt((src.r * sa + dst.r * da * (1f - sa)) / oa),
                (byte)Mathf.RoundToInt((src.g * sa + dst.g * da * (1f - sa)) / oa),
                (byte)Mathf.RoundToInt((src.b * sa + dst.b * da * (1f - sa)) / oa),
                (byte)Mathf.RoundToInt(oa * 255f));
        }





        public Pix Resample(float sx, float sy, float sw, float sh, int dw, int dh)
        {
            var r = new Pix(dw, dh);
            float kx = sw / dw, ky = sh / dh;
            for (int y = 0; y < dh; y++)
            {
                float fy0 = sy + y * ky, fy1 = fy0 + ky;
                int iy0 = Mathf.Clamp(Mathf.FloorToInt(fy0), 0, H - 1);
                int iy1 = Mathf.Clamp(Mathf.Max(iy0 + 1, Mathf.CeilToInt(fy1)), iy0 + 1, H);
                for (int x = 0; x < dw; x++)
                {
                    float fx0 = sx + x * kx, fx1 = fx0 + kx;
                    int ix0 = Mathf.Clamp(Mathf.FloorToInt(fx0), 0, W - 1);
                    int ix1 = Mathf.Clamp(Mathf.Max(ix0 + 1, Mathf.CeilToInt(fx1)), ix0 + 1, W);
                    long sr = 0, sg = 0, sb = 0, sa = 0;
                    int n = 0;
                    for (int yy = iy0; yy < iy1; yy++)
                        for (int xx = ix0; xx < ix1; xx++)
                        {
                            Color32 c = P[yy * W + xx];
                            sr += c.r * c.a; sg += c.g * c.a; sb += c.b * c.a; sa += c.a;
                            n++;
                        }
                    if (n == 0 || sa == 0) { r.P[y * dw + x] = new Color32(0, 0, 0, 0); continue; }
                    r.P[y * dw + x] = new Color32((byte)(sr / sa), (byte)(sg / sa), (byte)(sb / sa), (byte)(sa / n));
                }
            }
            return r;
        }





        public void ClearBackground(int tol)
        {
            int tol2 = tol * tol;
            var seen = new bool[W * H];
            var queue = new int[W * H];
            int[] corners = { 0, W - 1, (H - 1) * W, H * W - 1 };
            foreach (int start in corners)
            {
                if (seen[start]) continue;
                Color32 refc = P[start];
                bool refClear = refc.a == 0;
                int head = 0, tail = 0;
                queue[tail++] = start;
                seen[start] = true;
                while (head < tail)
                {
                    int i = queue[head++];
                    P[i] = new Color32(0, 0, 0, 0);
                    int x = i % W, y = i / W;
                    for (int d = 0; d < 4; d++)
                    {
                        int nx = d == 0 ? x - 1 : d == 1 ? x + 1 : x, ny = d == 2 ? y - 1 : d == 3 ? y + 1 : y;
                        if (nx < 0 || ny < 0 || nx >= W || ny >= H) continue;
                        int j = ny * W + nx;
                        if (seen[j]) continue;
                        Color32 c = P[j];
                        bool bg;
                        if (c.a == 0) bg = true;
                        else if (refClear) bg = false;
                        else
                        {
                            int dr = c.r - refc.r, dg = c.g - refc.g, db = c.b - refc.b;
                            bg = dr * dr + dg * dg + db * db <= tol2;
                        }
                        if (!bg) continue;
                        seen[j] = true;
                        queue[tail++] = j;
                    }
                }
            }
        }
    }



    internal struct InHand
    {
        public GameItem Item;
        public string Look;
    }

    internal sealed class HeldArt
    {
        public Pix Pix;
        public int GripX, GripY;
        public float Angle;

        public string Key;
        private Sprite _sprite;
        public Sprite Sprite { get { if (_sprite == null && Pix != null) _sprite = Pix.ToSprite(false); return _sprite; } }
    }


    internal sealed class LookRamps
    {
        public readonly List<Color32[]> Skin = new List<Color32[]>(), Hair = new List<Color32[]>(), Cloth = new List<Color32[]>();
    }


    internal sealed class LookKit
    {
        public readonly Dictionary<string, HeldArt> Held = new Dictionary<string, HeldArt>();

        public readonly LookRamps Board = new LookRamps(), Near = new LookRamps();
        public string Missing;
        public void Miss(string what) { if (Missing == null) Missing = what; ProbeLog.Line("[外观] 部件缺了或读坏了：" + what); }
    }


    internal sealed class LookChoice
    {
        public string Mode = Looks.ModeMade, Body = "m", Hair = "0", Outfit = "", Upload = "";
        public int Skin, HairColor, Shirt;

        public int Pants = DefaultPants;
        public const int DefaultPants = 1;

        public LookChoice Clone() { return (LookChoice)MemberwiseClone(); }

        public string ToJson()
        {
            return "{\"mode\":" + RecJson.Quote(Mode) + ",\"body\":" + RecJson.Quote(Body) + ",\"skin\":" + Skin + ",\"hair\":" + RecJson.Quote(Hair)
                + ",\"hairColor\":" + HairColor + ",\"shirt\":" + Shirt + ",\"pants\":" + Pants + ",\"outfit\":" + RecJson.Quote(Outfit) + ",\"upload\":" + RecJson.Quote(Upload) + "}";
        }


        public static LookChoice Parse(string json)
        {
            var c = new LookChoice();
            if (string.IsNullOrEmpty(json)) return c;
            try
            {
                object o = RecJson.Parse(json);
                c.Mode = RecJson.GetStr(o, "mode", c.Mode) == Looks.ModeUpload ? Looks.ModeUpload : Looks.ModeMade;
                c.Body = RecJson.GetStr(o, "body", c.Body);
                c.Skin = RecJson.GetInt(o, "skin", 0);
                c.Hair = RecJson.GetStr(o, "hair", c.Hair);
                c.HairColor = RecJson.GetInt(o, "hairColor", 0);
                c.Shirt = RecJson.GetInt(o, "shirt", 0);
                c.Pants = RecJson.GetInt(o, "pants", DefaultPants);
                c.Outfit = RecJson.GetStr(o, "outfit", "");
                c.Upload = RecJson.GetStr(o, "upload", "");
            }
            catch (Exception e) { ProbeLog.Line("[外观] look.json 读不懂，用默认：" + e.Message); return new LookChoice(); }
            return c;
        }
    }


    internal sealed class UploadSet
    {

        public float X, Y, W;

        public readonly List<Vector2> Hands = new List<Vector2>();
        public bool RemoveBg;
        public int Tol = Looks.TolDefault;

        public UploadSet Clone()
        {
            var s = new UploadSet { X = X, Y = Y, W = W, RemoveBg = RemoveBg, Tol = Tol };
            s.Hands.AddRange(Hands);
            return s;
        }


        public static UploadSet Default(int sw, int sh)
        {
            var s = new UploadSet();
            float cw = Mathf.Min(sw, sh * Looks.Aspect);
            float ch = cw / Looks.Aspect;
            s.W = cw / sw;
            s.X = (sw - cw) / 2f / sw;
            s.Y = (sh - ch) / 2f / sh;
            return s;
        }


        public void PixelRect(int sw, int sh, out float x, out float y, out float w, out float h)
        {
            w = Mathf.Clamp(W * sw, 8f, Mathf.Min(sw, sh * Looks.Aspect));
            h = w / Looks.Aspect;
            x = Mathf.Clamp(X * sw, 0f, sw - w);
            y = Mathf.Clamp(Y * sh, 0f, sh - h);
        }

        public void SetPixelRect(int sw, int sh, float x, float y, float w)
        {
            W = w / sw; X = x / sw; Y = y / sh;
            float px, py, pw, ph;
            PixelRect(sw, sh, out px, out py, out pw, out ph);
            W = pw / sw; X = px / sw; Y = py / sh;
        }

        public string ToJson()
        {
            var sb = new StringBuilder("{\"crop\":[");
            sb.Append(RecJson.Num(X)).Append(',').Append(RecJson.Num(Y)).Append(',').Append(RecJson.Num(W)).Append("],\"hands\":[");
            for (int i = 0; i < Hands.Count; i++)
            {
                if (i > 0) sb.Append(',');
                sb.Append('[').Append(RecJson.Num(Hands[i].x)).Append(',').Append(RecJson.Num(Hands[i].y)).Append(']');
            }
            sb.Append("],\"removeBg\":").Append(RemoveBg ? "true" : "false").Append(",\"tol\":").Append(Tol).Append('}');
            return sb.ToString();
        }

        public static UploadSet Parse(string json, int sw, int sh)
        {
            UploadSet s = Default(sw, sh);
            if (string.IsNullOrEmpty(json)) return s;
            try
            {
                object o = RecJson.Parse(json);
                List<object> crop = RecJson.Arr(o, "crop");
                double cx, cy, cw;
                if (crop != null && crop.Count >= 3 && RecJson.Real(crop[0], out cx) && RecJson.Real(crop[1], out cy) && RecJson.Real(crop[2], out cw) && cw > 0)
                {
                    s.X = (float)cx; s.Y = (float)cy; s.W = (float)cw;
                }
                List<object> hands = RecJson.Arr(o, "hands");
                if (hands != null)
                    foreach (object h in hands)
                    {
                        float x, y;
                        if (s.Hands.Count < 2 && RecJson.Pair(h, out x, out y)) s.Hands.Add(new Vector2(Mathf.Clamp01(x), Mathf.Clamp01(y)));
                    }
                s.RemoveBg = RecJson.GetBool(o, "removeBg", false);
                s.Tol = Mathf.Clamp(RecJson.GetInt(o, "tol", Looks.TolDefault), Looks.TolMin, Looks.TolMax);
            }
            catch (Exception e) { ProbeLog.Line("[外观] 上传图的设置读不懂，用默认：" + e.Message); }
            return s;
        }
    }


    internal sealed class LookOverlay
    {
        public Sprite Sprite;
        public float U, V;
        public Vector2 Pivot;
        public float WidthArt;
        public float Angle;
        public bool Gun;
    }


    internal sealed class LookToken
    {
        public Sprite Sprite;
        public float WidthCells = 1f;

        public string HeldDesc = "手里 0 件";

        public readonly List<HeldArt> Dropped = new List<HeldArt>();
        public readonly List<LookOverlay> Overlays = new List<LookOverlay>();
    }















    internal static class Looks
    {
        public const string ModeMade = "made", ModeUpload = "upload";
        public const string DataKey = "look";
        public const string Folder = "Looks/";
        public const string TokenFolder = "tokens/";

        public const int W = 48;

        public const int UpW = 144, UpH = 165;
        public const float Aspect = 144f / 165f;

        public const int WorkW = 576;
        public const int TolDefault = 40, TolMin = 0, TolMax = 150, TolStep = 10;

        public static readonly string[] HeldClasses = { "blunt", "knife", "cleaver", "pistol", "smg", "shotgun", "rifle", "light" };
        public const string LightClass = "light";

        public const string IconClass = "?";



        private static string _raw;
        private static LookChoice _cur;





        private static string FileName { get { return DataKey + ".json"; } }

        public static LookChoice Current
        {
            get
            {
                if (_cur != null) return _cur;
                string raw = "";
                try
                {
                    if (ModHelper.ModDataFileExists(NightRunMod.Id, FileName))
                        raw = ModHelper.ReadModDataFileText(NightRunMod.Id, FileName) ?? "";
                }
                catch (Exception) { raw = ""; }
                _raw = raw;
                _cur = LookChoice.Parse(raw);
                return _cur;
            }
        }

        public static void Save(LookChoice c)
        {
            string j = c.ToJson();
            try { ModHelper.WriteModDataFileText(NightRunMod.Id, FileName, j); }
            catch (Exception e) { ProbeLog.Line("[外观] 写 " + FileName + " 失败：" + e.Message); }
            _raw = j;
            _cur = c.Clone();
            ProbeLog.Line("[外观] 存进 " + FileName + "：" + j);
        }


        public static void Reset()
        {
            try { ModHelper.DeleteModDataFile(NightRunMod.Id, FileName); } catch (Exception) { }
            _raw = null; _cur = null;
            ProbeLog.Line("[外观] 删掉了 " + FileName + "，回到默认");
        }



        private static LookKit _kit;
        private static bool _kitTried;


        public static LookKit Kit
        {
            get
            {
                if (!_kitTried)
                {
                    _kitTried = true;
                    LookKit k = null;
                    ProbeLog.Try("读主角部件", () => k = LoadKit());
                    _kit = k ?? new LookKit { Missing = "look.json" };
                }
                return _kit;
            }
        }


        public static bool KitReady { get { return Kit.Missing == null; } }

        public static void ReloadKit() { _kitTried = false; _kit = null; _itemArt.Clear(); ClearUploadCache(); ClearCache(); }





        public static void ClearUploadCache() { _sets.Clear(); _srcName = null; _src = null; }

        public static string HeldFile(string cls) { return "held_" + cls + ".png"; }

        private static object ReadJson(LookKit k, string name)
        {
            string path = Folder + name;
            if (!ModHelper.ModFileExists(NightRunMod.Id, path)) { k.Miss(name); return null; }
            try { return RecJson.Parse(ModHelper.ReadModFileText(NightRunMod.Id, path)); }
            catch (Exception e) { k.Miss(name + "（" + e.Message + "）"); return null; }
        }

        private static Pix ReadPng(LookKit k, string name, bool required = true)
        {
            string path = Folder + name;
            if (!ModHelper.ModFileExists(NightRunMod.Id, path)) { if (required) k.Miss(name); return null; }
            Pix p = null;
            try { p = Pix.Decode(ModHelper.ReadModFileBytes(NightRunMod.Id, path)); }
            catch (Exception e) { ProbeLog.Line("[外观] 解 " + name + " 出错：" + e.GetType().Name + ": " + e.Message); }
            if (p == null && required) k.Miss(name + "（解不出图）");
            return p;
        }

        private static Vector2Int V(object pair, LookKit k, string what)
        {
            float x, y;
            if (!RecJson.Pair(pair, out x, out y)) { k.Miss("look.json 的 " + what); return Vector2Int.zero; }
            return new Vector2Int(Mathf.RoundToInt(x), Mathf.RoundToInt(y));
        }

        private static void ReadRamps(LookKit k, string file, LookRamps into)
        {
            object ramps = ReadJson(k, file);
            if (ramps == null) return;
            Ramp(ramps, file, "skin", k, into.Skin);
            Ramp(ramps, file, "hair", k, into.Hair);
            Ramp(ramps, file, "cloth", k, into.Cloth);
        }

        private static void Ramp(object ramps, string file, string key, LookKit k, List<Color32[]> list)
        {
            List<object> groups = RecJson.Arr(ramps, key);
            if (groups == null || groups.Count == 0) { k.Miss(file + " 的 " + key); return; }
            foreach (object g in groups)
            {
                var l = g as List<object>;
                if (l == null || l.Count < 4) { k.Miss(file + " 的 " + key + "（每组要 4 个颜色）"); return; }
                var c = new Color32[4];
                for (int i = 0; i < 4; i++)
                {
                    Color col;
                    if (!(l[i] is string) || !ColorUtility.TryParseHtmlString((string)l[i], out col)) { k.Miss(file + " 的 " + key + " 颜色 " + l[i]); return; }
                    c[i] = col;
                }
                list.Add(c);
            }
        }

        private static LookKit LoadKit()
        {
            var k = new LookKit();
            object look = ReadJson(k, "look.json");
            if (look != null)
            {
                Dictionary<string, object> held = RecJson.Obj(look, "held");
                foreach (string cls in HeldClasses)
                {
                    Dictionary<string, object> h = held != null && held.ContainsKey(cls) ? held[cls] as Dictionary<string, object> : null;
                    if (h == null) { k.Miss("look.json 的 held." + cls); continue; }
                    Vector2Int g = V(h.ContainsKey("grip") ? h["grip"] : null, k, "held." + cls + ".grip");
                    Pix p = ReadPng(k, HeldFile(cls));
                    if (p != null) k.Held[cls] = new HeldArt { Pix = p, GripX = g.x, GripY = g.y, Angle = RecJson.GetFloat(h, "angle", 0f), Key = "cls:" + cls };
                }
            }
            ReadRamps(k, "ramps.json", k.Board);
            ReadRamps(k, "ramps_near.json", k.Near);
            ProbeLog.Line(k.Missing == null
                ? "[外观] 色表和手持图齐了：肤色 " + k.Board.Skin.Count + "，发色 " + k.Board.Hair.Count + "，衣服颜色 " + k.Board.Cloth.Count
                : "[外观] 部件不齐（" + k.Missing + "），捏人不能用，棋子用 nr_player");
            return k;
        }



        private static readonly uint[] SkinKeys = { 0xFF0000, 0xCC0000, 0x990000, 0x660000 };
        private static readonly uint[] HairKeys = { 0x00FF00, 0x00CC00, 0x009900, 0x006600 };
        private static readonly uint[] ShirtKeys = { 0x0000FF, 0x0000CC, 0x000099, 0x000066 };
        private static readonly uint[] PantsKeys = { 0xFF00FF, 0xCC00CC, 0x990099, 0x660066 };

        internal static uint Rgb(Color32 c) { return ((uint)c.r << 16) | ((uint)c.g << 8) | c.b; }

        private static int Pick(int i, int n) { return n <= 0 ? 0 : Mathf.Clamp(i, 0, n - 1); }


        internal static Dictionary<uint, Color32> Colors(LookChoice c) { return Recolor(Kit.Board, c); }


        internal static Dictionary<uint, Color32> NearColors(LookChoice c) { return Recolor(Kit.Near, c); }




        internal static LookDef PickDef(List<LookDef> all, bool hair, bool woman, string chosen)
        {
            List<LookDef> fit = Defs(all, hair, woman);
            int n;
            if (hair && int.TryParse(chosen, out n) && n >= 0 && n < fit.Count) return fit[n];
            return fit.Find(l => l.Id == chosen) ?? (fit.Count > 0 ? fit[0] : null);
        }

        internal static List<LookDef> Defs(List<LookDef> all, bool hair, bool woman) { return all.FindAll(l => l.Hair == hair && l.Pictures[woman ? 1 : 0] != null); }


        private static Dictionary<uint, Color32> Recolor(LookRamps k, LookChoice c)
        {
            var m = new Dictionary<uint, Color32>();
            Add(m, SkinKeys, k.Skin, c.Skin);
            Add(m, HairKeys, k.Hair, c.HairColor);
            Add(m, ShirtKeys, k.Cloth, c.Shirt);
            Add(m, PantsKeys, k.Cloth, c.Pants);
            return m;
        }

        private static void Add(Dictionary<uint, Color32> m, uint[] keys, List<Color32[]> ramp, int pick)
        {
            if (ramp.Count == 0) return;
            Color32[] g = ramp[Pick(pick, ramp.Count)];
            for (int i = 0; i < keys.Length; i++) m[keys[i]] = g[i];
        }









        public static string ClassOf(HeldItem h)
        {
            if (h == null) return null;
            if (h.IsLight) return LightClass;
            if (h.Weapon == null) return IconClass;
            WeaponSpec w = h.Weapon;
            switch (w.Class)
            {
                case WeaponClass.Unarmed: return null;
                case WeaponClass.Blunt:
                case WeaponClass.Blade:
                case WeaponClass.HeavyBlade: return MeleeClassName(w.Class);
                case WeaponClass.Gun:
                    if (w.Shotgun) return "shotgun";
                    if (w.Smg && w.TwoHanded) return "smg";
                    return w.TwoHanded ? "rifle" : "pistol";
                default: return IconClass;
            }
        }


        public static string MeleeClassName(WeaponClass c) { return c == WeaponClass.Blade ? "knife" : c == WeaponClass.HeavyBlade ? "cleaver" : "blunt"; }

        public static bool TwoHandedClass(string cls) { return cls == "smg" || cls == "shotgun" || cls == "rifle"; }

        public static bool GunClassName(string cls) { return cls == "pistol" || TwoHandedClass(cls); }


        public static void Grips(HeldItem[] hands, out string back, out string front, out int backHand, out int frontHand, out bool two)
        {
            back = front = null;
            backHand = 0; frontHand = 1;
            two = false;
            if (hands == null) return;
            int holder = TwoHands.Holder(hands);
            if (holder >= 0)
            {
                two = true;
                frontHand = holder; backHand = -1;
                front = ClassOf(hands[holder]);
                if (front != null && front != IconClass && !TwoHandedClass(front)) two = false;
                return;
            }
            front = hands.Length > 1 ? ClassOf(hands[1]) : null;
            back = hands.Length > 0 ? ClassOf(hands[0]) : null;
        }




        public static Sprite ItemIcon(GameItem g)
        {

            if (g == null || string.IsNullOrEmpty(g.spritePath) || g.useSpriteFromMod && string.IsNullOrEmpty(g.spriteAtlasPath)) return null;
            try
            {
                return g.useSpriteFromMod
                    ? (CustomUIManager.Instance != null ? CustomUIManager.Instance.GetSprite(g.spriteAtlasPath + ":" + g.spritePath, true) : null)
                    : RenderHandler.TryLoadFromAtlas(g.spriteAtlasPath ?? "", g.spritePath);
            }
            catch (Exception) { return null; }
        }


        private static readonly Dictionary<string, HeldArt> _itemArt = new Dictionary<string, HeldArt>();






        public static HeldArt ArtFor(LookKit k, string cls, InHand hand, bool two)
        {
            if (cls == null) return null;
            HeldArt kitArt = null;
            if (cls != IconClass) k.Held.TryGetValue(cls, out kitArt);
            GameItem item = hand.Item;
            if (cls == LightClass || item == null) return kitArt;
            HeldMods.Set mods = HeldMods.Of(item);
            if (hand.Look != null)
            {
                HeldArt changed = Shrunk(cls, item, two, mods, "look:" + hand.Look, () => Art.Get(hand.Look), hand.Look, "画原来的图");
                if (changed != null) return changed;
            }
            return Shrunk(cls, item, two, mods, item.spriteAtlasPath + "|" + item.spritePath, () => ItemIcon(item), item.spriteAtlasPath + " / " + item.spritePath,
                kitArt != null ? "用手画的 " + HeldFile(cls) : "手上不画") ?? kitArt;
        }


        private static HeldArt Shrunk(string cls, GameItem item, bool two, HeldMods.Set mods, string picture, Func<Sprite> sprite, string from, string instead)
        {
            string key = item.identifier + "|" + picture + mods.Key;
            HeldArt art;
            if (!_itemArt.TryGetValue(key, out art))
            {
                art = null;
                string why = null;
                try
                {
                    Sprite s = sprite();
                    Pix src = s != null ? HeldDownscale.SpritePixels(s) : null;
                    if (s == null) why = "拿不到图（" + from + "）";
                    else if (src == null) why = "取不到像素";
                    else
                    {
                        int target, gx, gy;
                        HeldDownscale.Style st;
                        bool fitted;
                        Pix p = HeldPicture.ForHero(src, cls, two, mods, out st, out target, out fitted, out gx, out gy);
                        if (p == null) why = "缩出来不透明的太少（" + src.W + "×" + src.H + "）";
                        else
                        {
                            art = new HeldArt { Pix = p, GripX = gx, GripY = gy, Angle = 0f, Key = "item:" + key };
                            ProbeLog.Line("[外观] " + item.identifier + " 的图缩成 " + p.W + "×" + p.H + "（" + st + "，长边 " + target + "，原图 " + src.W + "×" + src.H
                                + (s.texture != null && s.texture.isReadable ? "，可读" : "，拷贴图") + "），握点 " + gx + "," + gy
                                + (fitted ? "，叠了配件 " + mods.Key : ""));
                        }
                    }
                }
                catch (Exception e) { why = "出错：" + e.GetType().Name + ": " + e.Message; art = null; }
                if (art == null) ProbeLog.Line("[外观] " + item.identifier + " 的图没缩成：" + why + "，" + instead);
                _itemArt[key] = art;
            }
            return art;
        }

        private static LookOverlay HeldOverlay(HeldArt art, float u, float v)
        {
            if (art == null || art.Pix == null || art.Sprite == null) return null;
            return new LookOverlay
            {
                Sprite = art.Sprite, U = u, V = v,
                Pivot = new Vector2((art.GripX + 0.5f) / art.Pix.W, 1f - (art.GripY + 0.5f) / art.Pix.H),
                WidthArt = art.Pix.W, Angle = art.Angle,
            };
        }



        private static readonly Dictionary<string, Sprite> _bases = new Dictionary<string, Sprite>();
        private static readonly Dictionary<string, int> _baseW = new Dictionary<string, int>();

        public static void ClearCache()
        {
            foreach (Sprite s in _bases.Values)
                if (s != null) { Texture2D t = s.texture; UnityEngine.Object.Destroy(s); if (t != null) UnityEngine.Object.Destroy(t); }
            _bases.Clear();
            _baseW.Clear();
        }

        private static Sprite CachedBase(string key, bool smooth, Func<Pix> make)
        {
            Sprite s;
            if (_bases.TryGetValue(key, out s)) return s;
            if (_bases.Count > 40) ClearCache();
            Pix p = make();
            s = p != null ? p.ToSprite(smooth) : null;
            _bases[key] = s;
            _baseW[key] = p != null ? p.W : 0;
            return s;
        }



        private static string _srcName;
        private static Pix _src;
        private static readonly Dictionary<string, UploadSet> _sets = new Dictionary<string, UploadSet>();

        public const int SourceMax = 1536;


        public static List<string> UploadFiles()
        {
            var list = new List<string>();
            List<string> all = null;
            try { all = ModHelper.ListModDataFiles(NightRunMod.Id); } catch (Exception e) { ProbeLog.Line("[外观] 列 ModData 出错：" + e.Message); }
            if (all == null) return list;
            foreach (string f in all)
            {
                string p = (f ?? "").Replace('\\', '/');
                if (!p.StartsWith(TokenFolder, StringComparison.OrdinalIgnoreCase)) continue;
                string name = p.Substring(TokenFolder.Length);
                if (name.IndexOf('/') >= 0) continue;
                string low = name.ToLowerInvariant();
                if (low.EndsWith(".png") || low.EndsWith(".jpg") || low.EndsWith(".jpeg")) list.Add(name);
            }
            list.Sort(StringComparer.OrdinalIgnoreCase);
            return list;
        }


        public static string TokenFolderPath()
        {
            string root = "";
            try
            {
                root = ModHelper.GetModDataFolder(NightRunMod.Id) ?? "";
                if (!ModHelper.ModDataFileExists(NightRunMod.Id, TokenFolder + "readme.txt"))
                    ModHelper.WriteModDataFileText(NightRunMod.Id, TokenFolder + "readme.txt", Loc.T("nightrun.look.readme"));
            }
            catch (Exception e) { ProbeLog.Line("[外观] 建 tokens 文件夹出错：" + e.Message); }

            return root.Replace('/', '\\').TrimEnd('\\') + "\\tokens";
        }

        public static string SetFileOf(string image)
        {
            int dot = image.LastIndexOf('.');
            return TokenFolder + (dot > 0 ? image.Substring(0, dot) : image) + ".json";
        }


        public static Pix Source(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            if (name == _srcName) return _src;
            _srcName = name;
            _src = null;
            try
            {
                if (!ModHelper.ModDataFileExists(NightRunMod.Id, TokenFolder + name)) { ProbeLog.Line("[外观] 上传的图不见了：" + name); return null; }
                Pix p = Pix.Decode(ModHelper.ReadModDataFileBytes(NightRunMod.Id, TokenFolder + name));
                if (p == null) { ProbeLog.Line("[外观] 上传的图解不出：" + name); return null; }
                int big = Mathf.Max(p.W, p.H);
                if (big > SourceMax)
                {
                    float k = (float)SourceMax / big;
                    p = p.Resample(0f, 0f, p.W, p.H, Mathf.Max(1, Mathf.RoundToInt(p.W * k)), Mathf.Max(1, Mathf.RoundToInt(p.H * k)));
                }
                _src = p;
                ProbeLog.Line("[外观] 读上传的图 " + name + "（" + p.W + "×" + p.H + "）");
            }
            catch (Exception e) { ProbeLog.Line("[外观] 读上传的图出错：" + name + "：" + e.GetType().Name + ": " + e.Message); }
            return _src;
        }


        public static UploadSet SetOf(string name)
        {
            UploadSet s;
            if (_sets.TryGetValue(name, out s)) return s;
            Pix src = Source(name);
            if (src == null) return null;
            string json = null;
            try { if (ModHelper.ModDataFileExists(NightRunMod.Id, SetFileOf(name))) json = ModHelper.ReadModDataFileText(NightRunMod.Id, SetFileOf(name)); }
            catch (Exception e) { ProbeLog.Line("[外观] 读 " + SetFileOf(name) + " 出错：" + e.Message); }
            s = UploadSet.Parse(json, src.W, src.H);
            _sets[name] = s;
            return s;
        }

        public static void SaveSet(string name, UploadSet s)
        {
            _sets[name] = s.Clone();
            try { ModHelper.WriteModDataFileText(NightRunMod.Id, SetFileOf(name), s.ToJson()); }
            catch (Exception e) { ProbeLog.Line("[外观] 写 " + SetFileOf(name) + " 出错：" + e.Message); }
        }


        public static Pix BuildUpload(Pix src, UploadSet s)
        {
            float x, y, w, h;
            s.PixelRect(src.W, src.H, out x, out y, out w, out h);
            Pix work;
            if (s.RemoveBg)
            {
                int ww = Mathf.Clamp(Mathf.RoundToInt(w), UpW, WorkW), wh = Mathf.RoundToInt(ww / Aspect);
                work = src.Resample(x, y, w, h, ww, wh);
                work.ClearBackground(s.Tol);
                return work.Resample(0f, 0f, work.W, work.H, UpW, UpH);
            }
            return src.Resample(x, y, w, h, UpW, UpH);
        }







        public static LookToken TokenFor(HeldItem[] hands, Func<int, GameItem> itemOf, Func<HeldItem, string> lookOf, bool down)
        {
            string back, front;
            int bh, fh;
            bool two;
            Grips(hands, out back, out front, out bh, out fh, out two);
            Func<string, int, InHand> at = (cls, h) => cls != null && h >= 0 ? new InHand { Item = itemOf(h), Look = lookOf(hands[h]) } : default(InHand);
            return Build(Current, back, front, two, at(back, bh), at(front, fh), down);
        }


        public static LookToken Build(LookChoice c, string back, string front, bool two, InHand backItem, InHand frontItem, bool down)
        {
            return c != null && c.Mode == ModeUpload ? BuildUploadToken(c, back, front, two, backItem, frontItem, down) : null;
        }


        private static void DropArts(LookToken t, LookKit k, string back, string front, bool two, InHand backItem, InHand frontItem)
        {
            t.Dropped.Clear();
            HeldArt f = front != null ? ArtFor(k, front, frontItem, two) : null;
            HeldArt b = back != null && !two ? ArtFor(k, back, backItem, false) : null;
            if (f != null) t.Dropped.Add(f);
            if (b != null) t.Dropped.Add(b);
            t.HeldDesc = "手里 0 件，掉在地上 " + t.Dropped.Count + " 件" + (t.Dropped.Count > 0 ? "：" + string.Join("，", t.Dropped.ConvertAll(a => a.Key).ToArray()) : "");
        }


        private static string HeldText(HeldArt back, HeldArt front, bool two)
        {
            var parts = new List<string>();
            if (back != null) parts.Add("后手 " + back.Key);
            if (front != null) parts.Add((two ? "双手 " : "前手 ") + front.Key);
            return "手里 " + parts.Count + " 件" + (parts.Count > 0 ? "：" + string.Join("，", parts.ToArray()) : "");
        }

        private static LookToken BuildUploadToken(LookChoice c, string back, string front, bool two, InHand backItem, InHand frontItem, bool down)
        {
            Pix src = Source(c.Upload);
            UploadSet s = src != null ? SetOf(c.Upload) : null;
            if (src == null || s == null) return null;
            string key = "up|" + c.Upload + "|" + s.ToJson() + "|" + down;
            Sprite sp = CachedBase(key, true, () =>
            {
                Pix p = BuildUpload(src, s);
                return down ? p.RotateDown().CropOpaque() : p;
            });
            if (sp == null) return null;
            var t = new LookToken { Sprite = sp, WidthCells = _baseW[key] / (float)UpW };
            LookKit k = Kit;
            if (down) { DropArts(t, k, back, front, two, backItem, frontItem); return t; }
            if (s.Hands.Count == 0) return t;

            var things = new List<HeldArt>();
            var drawn = new List<HeldArt>();
            var guns = new List<bool>();
            if (front != null) { things.Add(ArtFor(k, front, frontItem, two)); guns.Add(GunClassName(front)); }
            if (back != null && !two) { things.Add(ArtFor(k, back, backItem, false)); guns.Add(GunClassName(back)); }
            for (int i = 0; i < things.Count && i < s.Hands.Count; i++)
            {
                Vector2 at = s.Hands[i];
                LookOverlay o = HeldOverlay(things[i], at.x, at.y);
                if (o != null) { o.Gun = guns[i]; t.Overlays.Add(o); drawn.Add(things[i]); }
            }
            t.HeldDesc = HeldText(null, null, false);
            if (drawn.Count > 0) t.HeldDesc = "手里 " + drawn.Count + " 件（叠层）：" + string.Join("，", drawn.ConvertAll(a => a.Key).ToArray());
            return t;
        }







        public static string DevDump(string file)
        {
            LookChoice cur = Current;
            var rows = new List<List<Pix>>();
            var names = new List<string>();
            if (cur.Mode == ModeUpload)
            {
                Pix src = Source(cur.Upload);
                UploadSet s = src != null ? SetOf(cur.Upload) : null;
                if (s == null) return "上传的图读不出：" + cur.Upload;
                Pix p = BuildUpload(src, s);
                foreach (Vector2 h in s.Hands)
                {
                    int hx = Mathf.Clamp(Mathf.RoundToInt(h.x * p.W), 0, p.W - 1), hy = Mathf.Clamp(Mathf.RoundToInt(h.y * p.H), 0, p.H - 1);
                    for (int d = -3; d <= 3; d++) { if (p.In(hx + d, hy)) p.Set(hx + d, hy, new Color32(255, 220, 60, 255)); if (p.In(hx, hy + d)) p.Set(hx, hy + d, new Color32(255, 220, 60, 255)); }
                }
                rows.Add(new List<Pix> { p, p.RotateDown().CropOpaque() });
                names.Add("上传 " + cur.Upload + "（黄十字是点的手）");
            }
            else return "look dump 只拼上传的图；捏的人是会动的，进战斗看";
            const int scale = 3, cell = 72 * scale + 8;
            int cols = 0;
            foreach (List<Pix> r in rows) cols = Mathf.Max(cols, r.Count);
            var sheet = new Pix(cols * cell, rows.Count * cell);
            var bg = new Color32(58, 51, 70, 255);
            for (int i = 0; i < sheet.P.Length; i++) sheet.P[i] = bg;
            for (int ry = 0; ry < rows.Count; ry++)
                for (int cx = 0; cx < rows[ry].Count; cx++)
                {
                    Pix p = rows[ry][cx];
                    bool smooth = cur.Mode == ModeUpload;
                    int sc = smooth ? 1 : scale;
                    int ox = cx * cell + (cell - p.W * sc) / 2, oy = ry * cell + cell - 4 - p.H * sc;
                    for (int y = 0; y < p.H * sc; y++)
                        for (int x = 0; x < p.W * sc; x++)
                        {
                            if (!sheet.In(ox + x, oy + y)) continue;
                            Color32 c = p.P[(y / sc) * p.W + x / sc];
                            int i = (oy + y) * sheet.W + ox + x;
                            sheet.P[i] = Pix.Over(sheet.P[i], c);
                        }
                }
            Texture2D t = sheet.ToTexture(false);
            try { ModHelper.WriteModDataFileBytes(NightRunMod.Id, file, ImageConversion.EncodeToPNG(t)); }
            finally { UnityEngine.Object.Destroy(t); }
            return "写了 " + file + "（" + sheet.W + "×" + sheet.H + "）：" + string.Join("、", names.ToArray()) + "；列 = 站着、倒地";
        }
    }
}
