using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace NightRunRatDirector {
    // Keep the native module shape and saved sprite paths. Only the rendered sprite
    // depends on this particular item's tags (including tags restored from old saves).
    [HarmonyPatch(typeof(GameItemElement), "ResolveItemSprite")]
    internal static class HiveChipArt {
        static bool Prepare() => !DirectorHost.UseLegacy;

        const string Prefix = HiveSite.Id + ".chip.";
        static readonly Dictionary<string, Sprite> Sprites = new Dictionary<string, Sprite>();
        static readonly HashSet<string> Warned = new HashSet<string>();

        internal static string Key(GameItem item) {
            string stem;
            switch (item?.identifier) {
                case Prefix + "doubao": stem = "nrd_chip_doubao_"; break;
                case Prefix + "gemini": stem = "nrd_chip_gemini_"; break;
                case Prefix + "deepseek": stem = "nrd_chip_deepseek_"; break;
                case Prefix + "gpt": stem = "nrd_chip_gpt_"; break;
                default: return null;
            }
            if (!HiveLearningChips.All.TryGetValue(item.identifier, out var model)) return null;
            return stem + "abc"[HiveLearningChips.StageIndex(HiveLearningChips.Progress(item), model.Max)];
        }

        // Square source windows on the untouched 627 px sheets, in Unity coordinates.
        // B and C have asymmetric gutters. Allow space for horns, ears and hair.
        const int SourceSize = 627;
        static Rect Window(string key) {
            switch (key) {
                case "nrd_chip_doubao_a": return new Rect(61, 47, 504, 504);
                case "nrd_chip_gemini_a": return new Rect(61, 47, 504, 504);
                case "nrd_chip_deepseek_a": return new Rect(61, 47, 504, 504);
                case "nrd_chip_gpt_a": return new Rect(61, 47, 504, 504);
                case "nrd_chip_doubao_b": return new Rect(79, 29, 512, 512);
                case "nrd_chip_gemini_b": return new Rect(36, 29, 512, 512);
                case "nrd_chip_deepseek_b": return new Rect(75, 74, 520, 520);
                case "nrd_chip_gpt_b": return new Rect(32, 74, 520, 520);
                case "nrd_chip_doubao_c": return new Rect(59, 48, 512, 512);
                case "nrd_chip_gemini_c": return new Rect(28, 50, 552, 552);
                case "nrd_chip_deepseek_c": return new Rect(22, 47, 576, 576);
                case "nrd_chip_gpt_c": return new Rect(18, 51, 576, 576);
                default: throw new ArgumentException("Unknown chip art key", nameof(key));
            }
        }

        // Root Textures PNGs are loaded with mipmaps. Only touch our dedicated HD
        // textures. The native module shape still controls inventory placement.
        static Sprite CreateDisplay(Texture2D texture, Rect window, float ppu) {
            if (texture == null || texture.width != SourceSize || texture.height != SourceSize)
                throw new InvalidOperationException("芯片高清稿尺寸错误");
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Bilinear;
            texture.mipMapBias = -0.5f;
            var sprite = Sprite.Create(texture, window, new Vector2(.5f, .5f), ppu, 0, SpriteMeshType.FullRect);
            if (sprite == null) throw new InvalidOperationException("芯片高清图创建失败");
            return sprite;
        }

        static Sprite Display(string key) {
            if (Sprites.TryGetValue(key, out var cached) && cached != null) return cached;
            try {
                var mod = ModLoader.Mods.Find(m => m.Manifest?.ID == AiParticipation.ModId);
                if (mod?.Textures != null && mod.Textures.TryGetValue(key + "_hd", out var texture)) {
                    var window = Window(key);
                    // Image.SetNativeSize uses rect.width / (spritePPU / canvasPPU).
                    var sprite = CreateDisplay(texture, window, window.width * 100f / 32f);
                    Sprites[key] = sprite;
                    return sprite;
                }
                if (Warned.Add(key + "_hd")) Director.Warn("芯片高清稿未加载，暂用同阶段像素图 " + key);
            } catch (Exception e) {
                if (Warned.Add(key + "_hd")) Director.Warn("芯片高清稿暂不可用 " + key + " " + e.GetType().Name);
            }
            return DistrictArt.Load(key, 32, 32);
        }

        static void Postfix(GameItemElement __instance, ref Sprite __result) {
            string key = null;
            try {
                key = Key(__instance);
                if (key == null) return;
                // The game's Tiled image samples only a 32 px corner of an HD
                // sprite for alpha hits. All four chips occupy a solid 2x2 box.
                // Use that rectangle even on fallback. Leave the drag ghost alone.
                var node = __instance.background;
                if (node != null && node.image != null)
                    node.image.alphaHitTestMinimumThreshold = 0f;
                __result = Display(key);
            } catch (Exception e) {
                string id = key ?? __instance.identifier;
                if (Warned.Add(id)) Director.Warn("芯片外观暂用原图 " + id + " " + e.GetType().Name);
            }
        }

        internal static void AfterLearn(GameItem item, int uses, int max) {
            if (HiveLearningChips.StageIndex(uses - 1, max) == HiveLearningChips.StageIndex(uses, max)
                || !(item is GameItemElement element)) return;
            try {
                // A detached item will resolve its new stage when its view is created.
                if (element.background != null && element.fakeBackground != null)
                    element.ValidatePartialSprite();
            } catch (Exception e) {
                if (Warned.Add("refresh")) Director.Warn("芯片图标刷新延迟 " + e.GetType().Name);
            }
        }
    }
}
