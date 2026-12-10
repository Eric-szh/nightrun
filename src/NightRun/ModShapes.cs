using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace NightRun
{






    internal static class ModShapes
    {
        private sealed class Mask
        {
            public byte[] Data;
            public int Width, Count;
        }

        private static readonly Dictionary<string, Mask> Cache = new Dictionary<string, Mask>();


        private static Mask MaskFor(GameItem item)
        {
            if (item == null || !item.useSpriteFromMod || item.spriteAtlasPath != NightRunMod.Id) return null;
            string key = item.spritePath;
            Mask m;
            if (key == null) return null;
            if (Cache.TryGetValue(key, out m)) return m;
            LoadedMod me = ModLoader.Mods == null ? null : ModLoader.Mods.Find(x => x != null && x.Manifest != null && x.Manifest.ID == NightRunMod.Id);
            Sprite s;
            if (me == null || UISettings.current == null || !me.Sprites.TryGetValue(key, out s) || s == null) return null;
            int g = (int)UISettings.current.gridSize;
            Rect r = s.rect;
            int w = (int)r.width / g, h = (int)r.height / g;
            if (w < 1 || h < 1) return null;
            Color[] px = s.texture.GetPixels((int)r.xMin, (int)r.yMin, w * g, h * g);
            m = new Mask { Data = new byte[w * h], Width = w };
            for (int y = 0; y < h * g; y++)
                for (int x = 0; x < w * g; x++)
                {
                    if (px[y * w * g + x].a <= 0f) continue;
                    int i = (h - 1 - y / g) * w + x / g;
                    if (m.Data[i] != 0) continue;
                    m.Data[i] = 1;
                    m.Count++;
                }
            Cache[key] = m;
            return m;
        }

        public static int Cells(GridShape shape)
        {
            if (shape == null) return 0;
            var b = new GridShapeBuilder(shape);
            int n = 0;
            for (int y = 0; y < b.height; y++)
                for (int x = 0; x < b.width; x++)
                    if (b.GetLocal(x, y) != 0) n++;
            return n;
        }


        public static int Want(GameItem item)
        {
            Mask m = MaskFor(item);
            return m == null ? 0 : m.Count;
        }






        public static void WidenHit(GameItem item)
        {
            if (item == null || !item.useSpriteFromMod || item.spriteAtlasPath != NightRunMod.Id) return;
            var el = item as GameItemElement;
            if (el == null || el.background == null) return;
            Image img = el.background.image;
            if (img != null && img.alphaHitTestMinimumThreshold > 0f) img.alphaHitTestMinimumThreshold = 0f;
        }




        public static void Fix(GameItem item)
        {
            Mask m = MaskFor(item);
            if (m == null || m.Count == 0 || Cells(item.shape) >= m.Count) return;
            GridShape old = item.shape;
            int had = Cells(old);
            item.shape = new GridShapeBuilder(old).SetData((byte[])m.Data.Clone(), m.Width).Build();
            if (!item.CheckValidShapeState())
            {
                item.shape = old;
                return;
            }
            item.ValidateShapeState();
            ProbeLog.Line("[占格] " + item.identifier + "：" + had + " 格改成 " + Cells(item.shape) + " 格");
        }
    }
}
