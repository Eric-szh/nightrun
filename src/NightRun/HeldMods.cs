using System;
using System.Collections.Generic;
using System.Text;
using NightRun.Rules;
using UnityEngine;

namespace NightRun
{





    internal static class HeldMods
    {
        private struct Layer
        {
            public ItemSpriteModifier Mod;
            public bool Behind;
        }

        internal sealed class Set
        {
            private readonly List<Layer> _layers = new List<Layer>();

            public string Key = "";
            public int Count { get { return _layers.Count; } }

            internal void Add(ItemSpriteModifier m, bool behind) { _layers.Add(new Layer { Mod = m, Behind = behind }); }

            internal void Sign()
            {
                var sb = new StringBuilder();
                foreach (Layer l in _layers)
                    sb.Append('+').Append(l.Mod.sprite.name).Append('@').Append(Mathf.RoundToInt(l.Mod.position.x)).Append(',').Append(Mathf.RoundToInt(l.Mod.position.y))
                      .Append(',').Append(l.Mod.orientation).Append(l.Mod.isFlipped ? "f" : "").Append(l.Behind ? "b" : "");
                Key = sb.ToString();
            }





            public Pix Compose(Pix gun, out int gunX, out int gunY)
            {
                var parts = new List<KeyValuePair<Pix, Vector2Int>>();
                int under = 0;
                foreach (Layer l in _layers)
                {
                    Pix p = HeldDownscale.SpritePixels(l.Mod.sprite);
                    if (p == null) continue;
                    if (l.Mod.isFlipped) p = Mirror(p);
                    for (int i = 0; i < ((l.Mod.orientation % 4) + 4) % 4; i++) p = p.RotateDown();
                    var part = new KeyValuePair<Pix, Vector2Int>(p, new Vector2Int(Mathf.RoundToInt(l.Mod.position.x), Mathf.RoundToInt(-l.Mod.position.y)));
                    if (l.Behind) parts.Insert(under++, part);
                    else parts.Add(part);
                }
                int x0 = 0, y0 = 0, x1 = gun.W, y1 = gun.H;
                foreach (var part in parts)
                {
                    x0 = Math.Min(x0, part.Value.x); y0 = Math.Min(y0, part.Value.y);
                    x1 = Math.Max(x1, part.Value.x + part.Key.W); y1 = Math.Max(y1, part.Value.y + part.Key.H);
                }
                var o = new Pix(x1 - x0, y1 - y0);
                gunX = -x0; gunY = -y0;
                for (int i = 0; i < under; i++) Blit(o, parts[i].Key, parts[i].Value.x - x0, parts[i].Value.y - y0);
                Blit(o, gun, gunX, gunY);
                for (int i = under; i < parts.Count; i++) Blit(o, parts[i].Key, parts[i].Value.x - x0, parts[i].Value.y - y0);
                return o;
            }
        }


        public static Set Of(GameItem gun)
        {
            var set = new Set();
            try
            {
                foreach (GameItem c in gun.FindAllChildItems())
                {
                    if (c == null || c == gun) continue;
                    GameInventory inv = c.parentInventory;
                    if (inv == null || inv.GetParentItem() != gun) continue;
                    var own = c.parentItemSpriteModifierForItemFunc;
                    var slot = inv.parentItemSpriteModifierForItemFunc;
                    if (own != null) Take(set, own(c, inv, inv.GetIncompleteItemInventorySlot(c), c.modifiedShape, c.modifiedState, gun), Behind(gun, c));
                    if (slot != null) Take(set, slot(c, inv, inv.GetIncompleteItemInventorySlot(c), c.modifiedShape, c.modifiedState, gun), false);
                }
                set.Sign();
            }
            catch (Exception e)
            {
                ProbeLog.Line("[外观] " + gun.identifier + " 的配件图问不出：" + e.GetType().Name + ": " + e.Message + "，手里画裸枪");
                return new Set();
            }
            return set;
        }

        private static void Take(Set set, List<ItemSpriteModifier> mods, bool behind)
        {
            if (mods == null) return;
            var sorted = new List<ItemSpriteModifier>(mods);
            sorted.Sort((a, b) => a.priority.CompareTo(b.priority));
            foreach (ItemSpriteModifier m in sorted)
                if (m.sprite != null) set.Add(m, behind);
        }




        private static bool Behind(GameItem gun, GameItem mod)
        {

            OwnMagDef own = OwnMags.Find(mod.identifier);
            if (own != null) return own.Id != OwnMags.Belt && OwnGuns.Find(gun.identifier) != null;
            return gun.identifier == "stinger_smg" && mod.identifier.StartsWith("mag_22", StringComparison.Ordinal);
        }

        private static Pix Mirror(Pix p)
        {
            var r = new Pix(p.W, p.H);
            for (int y = 0; y < p.H; y++)
                for (int x = 0; x < p.W; x++)
                    r.P[y * p.W + (p.W - 1 - x)] = p.P[y * p.W + x];
            return r;
        }

        private static void Blit(Pix dst, Pix src, int ox, int oy)
        {
            for (int y = 0; y < src.H; y++)
                for (int x = 0; x < src.W; x++)
                    if (dst.In(ox + x, oy + y)) dst.Set(ox + x, oy + y, Pix.Over(dst.Get(ox + x, oy + y), src.Get(x, y)));
        }
    }
}
