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


    internal sealed class LookFrame
    {
        public Vector2Int Head, OneBack, OneFront, TwoBack, TwoFront;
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

        public bool Keyed;
        private Sprite _sprite;
        public Sprite Sprite { get { if (_sprite == null && Pix != null) _sprite = Pix.ToSprite(false); return _sprite; } }
    }


    internal sealed class LookKit
    {
        public readonly List<string> Bodies = new List<string>();
        public readonly Dictionary<string, LookFrame> Frames = new Dictionary<string, LookFrame>();
        public string HairRef = "m";
        public readonly List<string> Hairs = new List<string>();
        public readonly Dictionary<string, HeldArt> Held = new Dictionary<string, HeldArt>();
        public readonly Dictionary<string, Pix> Parts = new Dictionary<string, Pix>();
        public readonly List<Color32[]> Skin = new List<Color32[]>(), Hair = new List<Color32[]>(), Cloth = new List<Color32[]>();
        public string Missing;
        public void Miss(string what) { if (Missing == null) Missing = what; ProbeLog.Line("[外观] 部件缺了或读坏了：" + what); }
    }


    internal sealed class LookChoice
    {
        public string Mode = Looks.ModeMade, Body = "m", Hair = "0", Upload = "";
        public int Skin, HairColor, Shirt;

        public int Pants = DefaultPants;
        public const int DefaultPants = 1;

        public LookChoice Clone() { return (LookChoice)MemberwiseClone(); }

        public string ToJson()
        {
            return "{\"mode\":" + MiniJson.Quote(Mode) + ",\"body\":" + MiniJson.Quote(Body) + ",\"skin\":" + Skin + ",\"hair\":" + MiniJson.Quote(Hair)
                + ",\"hairColor\":" + HairColor + ",\"shirt\":" + Shirt + ",\"pants\":" + Pants + ",\"upload\":" + MiniJson.Quote(Upload) + "}";
        }


        public static LookChoice Parse(string json)
        {
            var c = new LookChoice();
            if (string.IsNullOrEmpty(json)) return c;
            try
            {
                object o = MiniJson.Parse(json);
                c.Mode = MiniJson.GetStr(o, "mode", c.Mode) == Looks.ModeUpload ? Looks.ModeUpload : Looks.ModeMade;
                c.Body = MiniJson.GetStr(o, "body", c.Body);
                c.Skin = MiniJson.GetInt(o, "skin", 0);
                c.Hair = MiniJson.GetStr(o, "hair", c.Hair);
                c.HairColor = MiniJson.GetInt(o, "hairColor", 0);
                c.Shirt = MiniJson.GetInt(o, "shirt", 0);
                c.Pants = MiniJson.GetInt(o, "pants", DefaultPants);
                c.Upload = MiniJson.GetStr(o, "upload", "");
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
            sb.Append(MiniJson.Num(X)).Append(',').Append(MiniJson.Num(Y)).Append(',').Append(MiniJson.Num(W)).Append("],\"hands\":[");
            for (int i = 0; i < Hands.Count; i++)
            {
                if (i > 0) sb.Append(',');
                sb.Append('[').Append(MiniJson.Num(Hands[i].x)).Append(',').Append(MiniJson.Num(Hands[i].y)).Append(']');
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
                object o = MiniJson.Parse(json);
                List<object> crop = MiniJson.Arr(o, "crop");
                if (crop != null && crop.Count >= 3 && crop[0] is double && crop[1] is double && crop[2] is double && (double)crop[2] > 0)
                {
                    s.X = (float)(double)crop[0]; s.Y = (float)(double)crop[1]; s.W = (float)(double)crop[2];
                }
                List<object> hands = MiniJson.Arr(o, "hands");
                if (hands != null)
                    foreach (object h in hands)
                    {
                        float x, y;
                        if (s.Hands.Count < 2 && MiniJson.Pair(h, out x, out y)) s.Hands.Add(new Vector2(Mathf.Clamp01(x), Mathf.Clamp01(y)));
                    }
                s.RemoveBg = MiniJson.GetBool(o, "removeBg", false);
                s.Tol = Mathf.Clamp(MiniJson.GetInt(o, "tol", Looks.TolDefault), Looks.TolMin, Looks.TolMax);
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
    }


    internal sealed class LookToken
    {
        public Sprite Sprite;
        public float WidthCells = 1f;
        public bool Made;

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

        public const int W = 48, H = 55;




        public const int Margin = 0;
        public const int CW = W + 2 * Margin;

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

        public static string BodyFile(string b) { return "body_" + b + "_side_0.png"; }
        public static string ArmsFile(string b, bool two, bool front) { return "arms_" + b + "_" + (two ? "two" : "one") + "_side_0_" + (front ? "front" : "back") + ".png"; }
        public static string HairFile(string h) { return "hair_" + h + "_side_0.png"; }
        public static string HeldFile(string cls) { return "held_" + cls + ".png"; }

        private static object ReadJson(LookKit k, string name)
        {
            string path = Folder + name;
            if (!ModHelper.ModFileExists(NightRunMod.Id, path)) { k.Miss(name); return null; }
            try { return MiniJson.Parse(ModHelper.ReadModFileText(NightRunMod.Id, path)); }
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
            if (!MiniJson.Pair(pair, out x, out y)) { k.Miss("look.json 的 " + what); return Vector2Int.zero; }
            return new Vector2Int(Mathf.RoundToInt(x), Mathf.RoundToInt(y));
        }

        private static List<Color32[]> Ramp(object ramps, string key, LookKit k)
        {
            var list = new List<Color32[]>();
            List<object> groups = MiniJson.Arr(ramps, key);
            if (groups == null || groups.Count == 0) { k.Miss("ramps.json 的 " + key); return list; }
            foreach (object g in groups)
            {
                var l = g as List<object>;
                if (l == null || l.Count < 4) { k.Miss("ramps.json 的 " + key + "（每组要 4 个颜色）"); return list; }
                var c = new Color32[4];
                for (int i = 0; i < 4; i++)
                {
                    Color col;
                    if (!(l[i] is string) || !ColorUtility.TryParseHtmlString((string)l[i], out col)) { k.Miss("ramps.json 的 " + key + " 颜色 " + l[i]); return list; }
                    c[i] = col;
                }
                list.Add(c);
            }
            return list;
        }

        private static LookKit LoadKit()
        {
            var k = new LookKit();
            object look = ReadJson(k, "look.json");
            object ramps = ReadJson(k, "ramps.json");
            if (look != null)
            {
                Dictionary<string, object> bodies = MiniJson.Obj(look, "bodies");
                if (bodies == null || bodies.Count == 0) k.Miss("look.json 的 bodies");
                else
                    foreach (KeyValuePair<string, object> kv in bodies)
                    {
                        List<object> side = MiniJson.Arr(kv.Value, "side");
                        if (side == null || side.Count == 0) { k.Miss("look.json 的 bodies." + kv.Key + ".side"); continue; }
                        object f0 = side[0];
                        Dictionary<string, object> one = MiniJson.Obj(f0, "one"), two = MiniJson.Obj(f0, "two");
                        if (one == null || two == null) { k.Miss("look.json 的 bodies." + kv.Key + " 的 one / two"); continue; }
                        var fr = new LookFrame
                        {
                            Head = V(((Dictionary<string, object>)f0).ContainsKey("head") ? ((Dictionary<string, object>)f0)["head"] : null, k, kv.Key + ".head"),
                            OneBack = V(one.ContainsKey("back") ? one["back"] : null, k, kv.Key + ".one.back"),
                            OneFront = V(one.ContainsKey("front") ? one["front"] : null, k, kv.Key + ".one.front"),
                            TwoBack = V(two.ContainsKey("back") ? two["back"] : null, k, kv.Key + ".two.back"),
                            TwoFront = V(two.ContainsKey("front") ? two["front"] : null, k, kv.Key + ".two.front"),
                        };
                        k.Bodies.Add(kv.Key);
                        k.Frames[kv.Key] = fr;
                    }
                k.HairRef = MiniJson.GetStr(look, "hairRef", "m");
                List<object> hairs = MiniJson.Arr(look, "hairs");
                if (hairs == null || hairs.Count == 0) k.Miss("look.json 的 hairs");
                else foreach (object h in hairs) if (h is string || h is double) k.Hairs.Add(h is string ? (string)h : ((double)h).ToString("0"));
                Dictionary<string, object> held = MiniJson.Obj(look, "held");
                foreach (string cls in HeldClasses)
                {
                    Dictionary<string, object> h = held != null && held.ContainsKey(cls) ? held[cls] as Dictionary<string, object> : null;
                    if (h == null) { k.Miss("look.json 的 held." + cls); continue; }
                    Vector2Int g = V(h.ContainsKey("grip") ? h["grip"] : null, k, "held." + cls + ".grip");
                    Pix p = ReadPng(k, HeldFile(cls));
                    if (p != null) k.Held[cls] = new HeldArt { Pix = p, GripX = g.x, GripY = g.y, Angle = MiniJson.GetFloat(h, "angle", 0f), Key = "cls:" + cls, Keyed = true };
                }
            }
            if (ramps != null)
            {
                k.Skin.AddRange(Ramp(ramps, "skin", k));
                k.Hair.AddRange(Ramp(ramps, "hair", k));
                k.Cloth.AddRange(Ramp(ramps, "cloth", k));
            }
            foreach (string b in k.Bodies)
            {
                foreach (string f in new[] { BodyFile(b), ArmsFile(b, false, false), ArmsFile(b, false, true), ArmsFile(b, true, false), ArmsFile(b, true, true) })
                {
                    Pix p = ReadPng(k, f);
                    if (p != null) k.Parts[f] = p;
                }
            }
            foreach (string h in k.Hairs)
            {
                Pix p = ReadPng(k, HairFile(h));
                if (p != null) k.Parts[HairFile(h)] = p;
            }
            if (k.Missing == null && !k.Frames.ContainsKey(k.HairRef)) k.Miss("look.json 的 hairRef " + k.HairRef + " 不是哪种身体");
            ProbeLog.Line(k.Missing == null
                ? "[外观] 部件齐了：身体 " + string.Join("/", k.Bodies.ToArray()) + "，发型 " + k.Hairs.Count + "，肤色 " + k.Skin.Count + "，发色 " + k.Hair.Count + "，衣服颜色 " + k.Cloth.Count
                : "[外观] 部件不齐（" + k.Missing + "），捏人不能用，棋子用 nr_player");
            return k;
        }



        private static readonly uint[] SkinKeys = { 0xFF0000, 0xCC0000, 0x990000, 0x660000 };
        private static readonly uint[] HairKeys = { 0x00FF00, 0x00CC00, 0x009900, 0x006600 };
        private static readonly uint[] ShirtKeys = { 0x0000FF, 0x0000CC, 0x000099, 0x000066 };
        private static readonly uint[] PantsKeys = { 0xFF00FF, 0xCC00CC, 0x990099, 0x660066 };

        private static uint Rgb(Color32 c) { return ((uint)c.r << 16) | ((uint)c.g << 8) | c.b; }

        private static int Pick(int i, int n) { return n <= 0 ? 0 : Mathf.Clamp(i, 0, n - 1); }


        private static Dictionary<uint, Color32> Recolor(LookKit k, LookChoice c)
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

        private static void Blit(Pix dst, Pix src, int ox, int oy, Dictionary<uint, Color32> map)
        {
            if (src == null) return;
            for (int y = 0; y < src.H; y++)
            {
                int dy = y + oy;
                if (dy < 0 || dy >= dst.H) continue;
                for (int x = 0; x < src.W; x++)
                {
                    int dx = x + ox;
                    if (dx < 0 || dx >= dst.W) continue;
                    Color32 c = src.P[y * src.W + x];
                    if (c.a == 0) continue;
                    Color32 to;
                    if (map != null && map.TryGetValue(Rgb(c), out to)) c = new Color32(to.r, to.g, to.b, c.a);
                    int i = dy * dst.W + dx;
                    dst.P[i] = Pix.Over(dst.P[i], c);
                }
            }
        }





        private static void BlitHeld(Pix dst, HeldArt art, int hx, int hy, Dictionary<uint, Color32> map, bool mirror = false)
        {
            if (art == null || art.Pix == null) return;
            if (!art.Keyed) map = null;
            Pix s = art.Pix;
            if (!mirror && Mathf.Abs(art.Angle) < 0.01f) { Blit(dst, s, hx - art.GripX, hy - art.GripY, map); return; }
            float rad = art.Angle * Mathf.Deg2Rad, cos = Mathf.Cos(rad), sin = Mathf.Sin(rad);
            int r = Mathf.CeilToInt(Mathf.Sqrt(s.W * s.W + s.H * s.H)) + 1;
            for (int dy = -r; dy <= r; dy++)
                for (int dx = -r; dx <= r; dx++)
                {
                    int tx = hx + dx, ty = hy + dy;
                    if (!dst.In(tx, ty)) continue;

                    float mx = mirror ? -dx : dx;
                    float sx = mx * cos - dy * sin + art.GripX, sy = mx * sin + dy * cos + art.GripY;
                    int ix = Mathf.FloorToInt(sx + 0.5f), iy = Mathf.FloorToInt(sy + 0.5f);
                    if (!s.In(ix, iy)) continue;
                    Color32 c = s.P[iy * s.W + ix];
                    if (c.a == 0) continue;
                    Color32 to;
                    if (map != null && map.TryGetValue(Rgb(c), out to)) c = new Color32(to.r, to.g, to.b, c.a);
                    int i = ty * dst.W + tx;
                    dst.P[i] = Pix.Over(dst.P[i], c);
                }
        }






        public static Pix ComposeMade(LookKit k, LookChoice c, HeldArt back, HeldArt front, bool two)
        {
            string b = k.Frames.ContainsKey(c.Body) ? c.Body : k.Bodies[0];
            LookFrame f = k.Frames[b];
            Dictionary<uint, Color32> map = Recolor(k, c);
            var cv = new Pix(CW, H);
            Pix part;
            if (k.Parts.TryGetValue(ArmsFile(b, two, false), out part)) Blit(cv, part, Margin, 0, map);
            if (k.Parts.TryGetValue(BodyFile(b), out part)) Blit(cv, part, Margin, 0, map);
            string hair = k.Hairs.Contains(c.Hair) ? c.Hair : k.Hairs[0];
            LookFrame hr;
            int hx = 0, hy = 0;
            if (k.Frames.TryGetValue(k.HairRef, out hr)) { hx = f.Head.x - hr.Head.x; hy = f.Head.y - hr.Head.y; }
            if (k.Parts.TryGetValue(HairFile(hair), out part)) Blit(cv, part, Margin + hx, hy, map);

            if (!two && back != null) BlitHeld(cv, back, Margin + f.OneBack.x, f.OneBack.y, map);
            if (k.Parts.TryGetValue(ArmsFile(b, two, true), out part)) Blit(cv, part, Margin, 0, map);
            Vector2Int fh = two ? f.TwoFront : f.OneFront;
            if (front != null) BlitHeld(cv, front, Margin + fh.x, fh.y, map);
            return cv;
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
                case WeaponClass.Blunt: return "blunt";
                case WeaponClass.Blade: return "knife";
                case WeaponClass.HeavyBlade: return "cleaver";
                case WeaponClass.Gun:
                    if (w.Shotgun) return "shotgun";
                    if (w.Smg && w.TwoHanded) return "smg";
                    return w.TwoHanded ? "rifle" : "pistol";
                default: return IconClass;
            }
        }

        public static bool TwoHandedClass(string cls) { return cls == "smg" || cls == "shotgun" || cls == "rifle"; }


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






        private static HeldDownscale.Style StyleOf(string cls, Pix src, bool two, out int target)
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
                        HeldDownscale.Style st = StyleOf(cls, src, two, out target);
                        int bx = 0, by = 0;
                        bool fitted = mods.Count > 0 && st == HeldDownscale.Style.Gun;
                        Pix full = fitted ? mods.Compose(src, out bx, out by) : src;
                        Pix p = HeldDownscale.Make(full, st, target, out gx, out gy, fitted ? src : null, bx, by);
                        if (p == null) why = "缩出来不透明的太少（" + src.W + "×" + src.H + "）";
                        else
                        {
                            art = new HeldArt { Pix = p, GripX = gx, GripY = gy, Angle = 0f, Key = "item:" + key, Keyed = false };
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
            if (c == null) return null;
            return c.Mode == ModeUpload ? BuildUploadToken(c, back, front, two, backItem, frontItem, down) : BuildMadeToken(c, back, front, two, backItem, frontItem, down);
        }

        private static LookToken BuildMadeToken(LookChoice c, string back, string front, bool two, InHand backItem, InHand frontItem, bool down)
        {
            LookKit k = Kit;
            if (k.Missing != null || k.Bodies.Count == 0) return null;
            HeldArt bArt = two ? null : ArtFor(k, back, backItem, false), fArt = ArtFor(k, front, frontItem, two);
            string key = "made|" + c.ToJson() + "|" + (bArt != null ? bArt.Key : "") + "|" + (fArt != null ? fArt.Key : "") + "|" + two + "|" + down;
            Sprite s = CachedBase(key, false, () =>
            {

                Pix p = down ? ComposeMade(k, c, null, null, two) : ComposeMade(k, c, bArt, fArt, two);
                return down ? p.RotateDown().CropOpaque() : p;
            });
            if (s == null) return null;
            var t = new LookToken { Sprite = s, WidthCells = _baseW[key] / (float)W, Made = true, HeldDesc = HeldText(bArt, fArt, two) };
            if (down) DropArts(t, k, back, front, two, backItem, frontItem);
            return t;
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
            var t = new LookToken { Sprite = sp, WidthCells = _baseW[key] / (float)UpW, Made = false };
            LookKit k = Kit;
            if (down) { DropArts(t, k, back, front, two, backItem, frontItem); return t; }
            if (s.Hands.Count == 0) return t;

            var things = new List<HeldArt>();
            var drawn = new List<HeldArt>();
            if (front != null) things.Add(ArtFor(k, front, frontItem, two));
            if (back != null && !two) things.Add(ArtFor(k, back, backItem, false));
            for (int i = 0; i < things.Count && i < s.Hands.Count; i++)
            {
                Vector2 at = s.Hands[i];
                LookOverlay o = HeldOverlay(things[i], at.x, at.y);
                if (o != null) { t.Overlays.Add(o); drawn.Add(things[i]); }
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
            var itemNames = new List<string>();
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
            else
            {
                LookKit k = Kit;
                if (k.Missing != null) return "部件不齐：" + k.Missing;
                Func<string, HeldArt> hand = cls => { HeldArt a; return k.Held.TryGetValue(cls, out a) ? a : null; };

                var items = new List<KeyValuePair<string, HeldArt>>();
                foreach (string[] e in DevItems)
                {
                    GameItem g = null;
                    try { g = DirectoryMaster.Item(e[0], true); } catch (Exception ex) { ProbeLog.Line("[外观] look dump 生成 " + e[0] + " 出错：" + ex.Message); }
                    bool two = TwoHandedClass(e[1]);
                    items.Add(new KeyValuePair<string, HeldArt>(e[1], g != null ? ArtFor(k, e[1], new InHand { Item = g }, two) : null));
                    itemNames.Add(e[0] + (g == null ? "（生成不出）" : ""));
                }
                foreach (string b in k.Bodies)
                {
                    LookChoice c = cur.Clone();
                    c.Body = b;
                    var row = new List<Pix> { ComposeMade(k, c, null, null, false) };
                    foreach (string cls in HeldClasses) row.Add(ComposeMade(k, c, null, hand(cls), TwoHandedClass(cls)));
                    row.Add(ComposeMade(k, c, hand("blunt"), hand("pistol"), false));
                    row.Add(ComposeMade(k, c, hand("knife"), hand("cleaver"), false));
                    row.Add(ComposeMade(k, c, null, null, false).RotateDown().CropOpaque());
                    foreach (KeyValuePair<string, HeldArt> it in items) row.Add(ComposeMade(k, c, null, it.Value, TwoHandedClass(it.Key)));
                    rows.Add(row);
                    names.Add(b);
                }
            }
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
            return "写了 " + file + "（" + sheet.W + "×" + sheet.H + "）：行 = " + string.Join("、", names.ToArray())
                + (cur.Mode == ModeUpload ? "；列 = 站着、倒地" : "；列 = 空手、" + string.Join("、", HeldClasses) + "（手画）、左钝器右手枪、左短刀右长刀、倒地空手、倒地拿长枪、"
                    + string.Join("、", itemNames.ToArray()) + "（原版物品图缩的）");
        }


        private static readonly string[][] DevItems =
        {
            new[] { "handmade_pistol", "pistol" }, new[] { "smg", "smg" }, new[] { "shotgun", "shotgun" }, new[] { "pipe_weapon", "blunt" },
            new[] { "kitchen_cleaver", "cleaver" }, new[] { "stun_baton", IconClass }, new[] { "flashlight", LightClass },
        };
    }
}
