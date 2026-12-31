using System;
using System.Collections.Generic;
using NightRun.Rules;
using UnityEngine;

namespace NightRun
{




    internal static class NearFigure
    {
        internal const int Size = 128;
        internal const float BarrelUp = 36f;


        internal sealed class Shot
        {

            internal Texture Tex, Under, Over; internal Rect Uv = new Rect(0f, 0f, 1f, 1f);

            internal Vector2 Size = new Vector2(NearFigure.Size, NearFigure.Size), Pivot = new Vector2(52f, 74f);
            internal float Big = 2f;
            internal Vector2 Muzzle;
        }

        private sealed class Gun
        {
            internal readonly string Item, Pic; internal readonly int Arms; internal readonly Vector2Int? Front; internal readonly Vector2Int Hand; internal readonly Pix Paper;
            internal Gun(string item, string pic, int arms, int x = 0, int y = 0, int handX = 0, int handY = 0) { Item = item; Pic = pic; Arms = arms; if (x > 0) Front = new Vector2Int(x, y); Hand = new Vector2Int(handX, handY); }
            internal Gun(string item, int arms, PaperGun paper) { Item = item; Pic = "item:" + item; Arms = arms; Front = paper.Front; Paper = paper.Picture; }
        }

        private const int Long = 0, Pistol = 1, Both = 2;


        private static readonly Gun[] Guns =
        {
            new Gun("shotgun", "shotgun", Long, 96, 48), new Gun("double_barrel_shotgun", "double_barrel", Long, 97, 52, -3, 2), new Gun("smg", "heavy_smg", Long, 98, 46),
            new Gun("decker_smg", "hm_heavy_smg", Long, 96, 48), new Gun("stinger_smg", "hm_light_smg", Long, 93, 51, -5, 3),
            new Gun("handmade_pistol", "pistol", Pistol), new Gun("heavy_handmade_pistol", "heavy_pistol", Pistol), new Gun("printed_gun", "printed", Pistol),
            new Gun("glock_receiver", "glock", Pistol), new Gun("revolver", "revolver", Pistol), new Gun("stun_gun", "stun", Pistol),
            new Gun(OwnGuns.Mg, "mg", Long, 98, 44), new Gun(OwnGuns.Rifle, "rifle", Long, 100, 42), new Gun(OwnGuns.Sniper, "sniper", Long, 94, 48, -4, 2),
        };

        private static readonly Dictionary<GunKind, string> StandIn = new Dictionary<GunKind, string>
        {
            { GunKind.Pistol, "pistol" }, { GunKind.Smg, "heavy_smg" }, { GunKind.Shotgun, "shotgun" }, { GunKind.Rifle, "rifle" }, { GunKind.Sniper, "sniper" }, { GunKind.Mg, "mg" },
        };

        private static readonly Dictionary<string, string> Mods = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            { "rds", "sight_small" }, { "rds_makeshift", "sight_small" }, { "sight_ar_reflex", "sight_small" }, { "scope_variable", "sight_long" }, { "scope_compact", "sight_long" },
            { "silencer", "muzzle_long" }, { "silencer2", "muzzle_long" }, { "silencer_makeshift", "muzzle_long" }, { "barrel", "muzzle_long" }, { "compensator", "muzzle_short" },
        };

        private static readonly Vector2Int FarBy = new Vector2Int(2, -22);
        internal static readonly Color32 Rim = new Color32(41, 34, 52, 255);
        private static readonly Dictionary<string, Shot> _made = new Dictionary<string, Shot>(StringComparer.Ordinal);

        private static readonly Dictionary<string, PaperGun> _cutting = new Dictionary<string, PaperGun>(StringComparer.Ordinal);
        private static readonly Dictionary<string, Gun> _known = new Dictionary<string, Gun>(StringComparer.Ordinal);

        private static Gun Of(WeaponSpec w)
        {
            while (!Ready(w)) { }
            return _known[w.Id];
        }


        internal static bool Ready(WeaponSpec w)
        {
            if (_known.ContainsKey(w.Id)) return true;
            Gun g = Array.Find(Guns, x => x.Item == w.Id), like = SameKind(w);
            PaperGun paper;
            _cutting.TryGetValue(w.Id, out paper);
            if (g == null)
            {
                g = like;
                ProbeLog.Try("拿物品图做近景 " + w.Id, () =>
                {
                    if (paper != null) paper.Step();
                    else
                    {
                        Pix item = BattleView.ItemPix(w.Id);
                        if (item == null) return;
                        _cutting[w.Id] = paper = new PaperGun(item, like.Arms == Pistol);
                    }
                    g = paper.Done ? new Gun(w.Id, like.Arms, paper) : null;
                });
            }
            if (g == null) return false;
            _cutting.Remove(w.Id);
            _known[w.Id] = g;
            return true;
        }

        private static Gun SameKind(WeaponSpec w)
        {
            string pic = w.TwoHanded || w.Kind != GunKind.Smg ? StandIn[w.Kind] : "pistol";
            return Array.Find(Guns, x => x.Pic == pic);
        }





        internal static Shot Make(string key, BodyDef body, Func<string, Pix> layer, WeaponSpec gun, GameItem item, WeaponSpec other, GameItem otherItem)
        {
            string near;
            if (!body.Pictures.TryGetValue(BodyDef.Near, out near)) return null;
            Gun g = Of(gun), far = other != null && Of(other).Arms == Pistol && Of(gun).Arms == Pistol ? Of(other) : null;
            List<string> worn = Worn(g, item);
            key += "|" + g.Pic + string.Join("", worn) + "|" + far?.Pic + (far != null ? string.Join("", Worn(far, otherItem)) : "");
            Shot s;
            if (_made.TryGetValue(key, out s) && s.Tex != null) return s;

            Pix under = new Pix(Size, Size), mid = new Pix(Size, Size), over = new Pix(Size, Size);
            string arms = body.Pictures[BodyDef.NearArms[far != null ? Both : g.Arms]];
            if (far != null)
            {
                Lay(under, Held(far), FarBy.x, FarBy.y);
                foreach (string m in Worn(far, otherItem)) Lay(under, Picture(m), FarBy.x, FarBy.y);
                Lay(under, layer(arms + "_far"), 0, 0);
            }
            var guns = new Pix(Size, Size);
            Lay(guns, Held(g), 0, 0);
            foreach (string m in worn) Lay(guns, Picture(m), 0, 0);
            Lay(under, guns, 0, 0);
            Lay(mid, layer(near), 0, 0);
            string hair;
            if (body.Pictures.TryGetValue(FigureBook.HairPicture + BodyDef.Near, out hair)) Lay(mid, layer(hair), 0, 0);
            Lay(over, layer(arms), g.Hand.x, g.Hand.y);
            if (far == null && g.Front != null) Lay(over, layer(arms + "_front"), g.Front.Value.x, g.Front.Value.y);

            var all = new Pix(Size, Size);
            foreach (Pix p in new[] { under, mid, over }) Lay(all, p, 0, 0);
            if (far == null && g.Front != null) Edge(over, all, new RectInt(g.Front.Value.x, g.Front.Value.y, 16, 16));
            var whole = new Pix(Size, Size);
            Lay(whole, all, 0, 0);
            Mend(whole);
            for (int y = 0; y < Size; y++) for (int x = 0; x < Size; x++) if (all.Get(x, y).a == 0 && whole.Get(x, y).a > 0) mid.Set(x, y, whole.Get(x, y));
            return _made[key] = new Shot { Under = Sharp(under), Tex = Sharp(mid), Over = Sharp(over), Muzzle = Tip(guns) };
        }


        private static void Edge(Pix hand, Pix all, RectInt at)
        {
            for (int y = at.yMin; y < at.yMax; y++) for (int x = at.xMin; x < at.xMax; x++)
            {
                if (!hand.In(x, y) || hand.Get(x, y).a == 0 || hand.Get(x, y).Equals(Rim)) continue;
                foreach (Vector2Int d in new[] { Vector2Int.left, Vector2Int.right, Vector2Int.up, Vector2Int.down })
                    if (all.In(x + d.x, y + d.y) && all.Get(x + d.x, y + d.y).a == 0) { hand.Set(x + d.x, y + d.y, Rim); all.Set(x + d.x, y + d.y, Rim); }
            }
        }

        private static Texture2D Sharp(Pix p) { Texture2D t = p.ToTexture(false); t.filterMode = FilterMode.Point; return t; }


        internal static Shot Armed(LookToken t, int hand, float big)
        {
            string key = t.Sprite.GetInstanceID() + "|" + hand;
            foreach (LookOverlay o in t.Overlays) key += "|" + o.Sprite.GetInstanceID() + "," + o.U + "," + o.V;
            Shot s;
            if (_made.TryGetValue(key, out s) && s.Tex != null) return s;

            Pix body = HeldDownscale.SpritePixels(t.Sprite);
            float fine = body.W / (t.WidthCells * Looks.W), reach = 0f;
            foreach (LookOverlay o in t.Overlays) reach = Mathf.Max(reach, (o.Sprite.rect.width + o.Sprite.rect.height) * o.WidthArt / o.Sprite.rect.width * fine);
            int edge = Mathf.CeilToInt(reach);
            var all = new Pix(body.W + edge * 2, body.H + edge * 2);
            Lay(all, body, edge, edge);
            int firing = t.Overlays.Count > 1 && hand == 0 ? 1 : 0;
            Vector2 muzzle = Vector2.zero;
            for (int i = 0; i < t.Overlays.Count; i++)
            {
                LookOverlay o = t.Overlays[i];
                Vector2 tip = Stamp(all, HeldDownscale.SpritePixels(o.Sprite), new Vector2(edge + o.U * body.W, edge + o.V * body.H), o.Pivot, o.WidthArt * fine / o.Sprite.rect.width, o.Angle + (o.Gun ? BarrelUp : 0f));
                if (i == firing) muzzle = tip;
            }
            var size = new Vector2(all.W, all.H);
            return _made[key] = new Shot { Tex = all.ToTexture(true), Size = size, Pivot = size / 2f, Big = big / fine, Muzzle = muzzle };
        }


        private static Vector2 Stamp(Pix all, Pix p, Vector2 at, Vector2 pivot, float k, float angle)
        {
            float cos = Mathf.Cos(angle * Mathf.Deg2Rad), sin = Mathf.Sin(angle * Mathf.Deg2Rad), r = (p.W + p.H) * k, farthest = float.MinValue;
            Vector2 way = new Vector2(Mathf.Cos(BarrelUp * Mathf.Deg2Rad), -Mathf.Sin(BarrelUp * Mathf.Deg2Rad)), grip = new Vector2(pivot.x * p.W, (1f - pivot.y) * p.H), tip = at;
            for (int y = Mathf.Max(0, (int)(at.y - r)); y < Mathf.Min(all.H, at.y + r); y++)
                for (int x = Mathf.Max(0, (int)(at.x - r)); x < Mathf.Min(all.W, at.x + r); x++)
                {
                    var here = new Vector2(x + 0.5f, y + 0.5f);
                    Vector2 d = (here - at) / k;
                    int px = Mathf.FloorToInt(grip.x + d.x * cos - d.y * sin), py = Mathf.FloorToInt(grip.y + d.x * sin + d.y * cos);
                    if (!p.In(px, py) || p.Get(px, py).a == 0) continue;
                    all.Set(x, y, Pix.Over(all.Get(x, y), p.Get(px, py)));
                    float along = Vector2.Dot(d, way);
                    if (along > farthest) { farthest = along; tip = here; }
                }
            return tip;
        }


        private static Pix Held(Gun g) { return g.Paper ?? Picture("gun_" + g.Pic); }

        private static Pix Picture(string name)
        {
            Sprite s = Art.Get("nr_near_" + name);
            return s != null ? BattleView.Framed(s) : null;
        }


        private static List<string> Worn(Gun g, GameItem item)
        {
            var on = new List<string>();
            if (item == null) return on;
            foreach (GameItem c in item.FindAllChildItems())
            {
                string kind;
                if (c == null || !Mods.TryGetValue(c.identifier, out kind)) continue;
                string pic = "mod_" + g.Pic + "_" + kind;
                if (!on.Contains(pic) && Art.Get("nr_near_" + pic) != null) on.Add(pic);
            }
            return on;
        }

        private static void Lay(Pix o, Pix p, int ox, int oy)
        {
            if (p == null) return;
            for (int y = 0; y < p.H; y++) for (int x = 0; x < p.W; x++)
                if (p.Get(x, y).a > 0 && o.In(x + ox, y + oy)) o.Set(x + ox, y + oy, Pix.Over(o.Get(x + ox, y + oy), p.Get(x, y)));
        }


        private static Vector2 Tip(Pix p)
        {
            int best = int.MinValue; var at = Vector2.zero;
            for (int y = 0; y < p.H; y++) for (int x = 0; x < p.W; x++)
                if (p.Get(x, y).a > 0 && x - y > best) { best = x - y; at = new Vector2(x + 0.5f, y + 1.5f); }
            return at;
        }


        private static void Mend(Pix p)
        {
            int n = Size;
            Func<int, int, Color32> at = (x, y) => x < 0 || y < 0 || x >= n || y >= n ? default(Color32) : p.Get(x, y);
            for (int pass = 0; pass < 2; pass++)
            {
                var fill = new List<Vector2Int>();
                for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
                    if (at(x, y).a == 0 && (at(x - 1, y).a > 0 ? 1 : 0) + (at(x + 1, y).a > 0 ? 1 : 0) + (at(x, y - 1).a > 0 ? 1 : 0) + (at(x, y + 1).a > 0 ? 1 : 0) >= 3) fill.Add(new Vector2Int(x, y));
                foreach (Vector2Int c in fill) p.Set(c.x, c.y, Rim);
            }
            var open = new bool[n * n];
            var todo = new Stack<Vector2Int>();
            Action<int, int> go = (x, y) => { if (x >= 0 && y >= 0 && x < n && y < n && !open[y * n + x] && at(x, y).a == 0) { open[y * n + x] = true; todo.Push(new Vector2Int(x, y)); } };
            for (int i = 0; i < n; i++) { go(i, 0); go(i, n - 1); go(0, i); go(n - 1, i); }
            while (todo.Count > 0) { Vector2Int c = todo.Pop(); go(c.x - 1, c.y); go(c.x + 1, c.y); go(c.x, c.y - 1); go(c.x, c.y + 1); }
            for (int y = n - 1; y >= 0; y--) for (int x = 0; x < n; x++)
            {
                if (open[y * n + x] || at(x, y).a > 0) continue;
                Color32 c = at(x, y + 1);
                p.Set(x, y, c.a > 0 && c.r + c.g + c.b > 150 && c.r < c.b + 30 ? c : Rim);
            }
        }
    }
}
