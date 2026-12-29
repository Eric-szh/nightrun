using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using NightRun.Rules;

namespace NightRun
{





    internal static class RatFeeding
    {

        private const string FoodTag = "nightrun.rat_food";
        private const int Calls = 2;
        private const float CallGap = 0.35f;


        internal static string Grown(GameItem rat) { return State(rat)[1]; }


        internal static void SetGrown(GameItem rat, string food)
        {
            if (food == "" && !rat.IsTag(FoodTag)) return;
            string s = food + "," + food;
            rat.ModifyTag(FoodTag, t => t.Enable().SetString(s));
        }

        private static string[] State(GameItem rat)
        {
            string[] s = rat != null && rat.IsTag(FoodTag) ? (rat.GetTagReadonly(FoodTag).GetString() ?? "").Split(',') : null;
            return s != null && s.Length == 2 ? s : new[] { "", "" };
        }


        private static string FoodOf(GameItem food)
        {
            string[] kinds = Kinds(food);
            TraitDef best = null;
            foreach (TraitDef t in ModRegistry.Now.Traits)
                if (t.Fed && (best == null || t.FoodOrder < best.FoodOrder) && t.IsFood(kinds, food)) best = t;
            return best != null ? best.Id : "";
        }


        private static string[] Kinds(GameItem food)
        {
            FoodFx fx = FoodTraits.Of(Provisions.Info(food), RunSession.Config);
            var l = new List<string>();
            if (fx.Greasy) l.Add("greasy");
            if (fx.Sweet) l.Add("sweet");
            if (fx.Heal > 0) l.Add("protein");
            return l.ToArray();
        }


        internal static void Ate(GameItem rat, string food)
        {
            if (food == "") return;
            string[] now = State(rat);
            string grown = now[0] == food ? food : now[1];
            string s = food + "," + grown;
            rat.ModifyTag(FoodTag, t => t.Enable().SetString(s));
            if (grown == now[1]) return;
            RatTraits.Refresh(rat);
            ProbeLog.Line("[老鼠] 长成 " + grown);
        }


        private static bool Edible(GameItem it)
        {
            return it.IsTag("CALORIE_VALUE_TAG") && !it.IsTag("CANNED_FOOD_TAG") && !GutterflowPelletHelper.IsPellet(it) && !IndustrialFishFeedHelper.IsFeed(it);
        }

        private sealed class Meal
        {
            internal List<GameItem> Food = new List<GameItem>();
            internal List<string> Kind = new List<string>();
            internal List<GameItem> Hidden = new List<GameItem>();
        }

        [HarmonyPatch(typeof(HusbandryHelper), "TryFeed")]
        private static class Feed
        {

            private static void Prefix(GameItem item, GameInventory inventory, out Meal __state)
            {
                __state = null;
                if (inventory == null || !RatPackItem.IsRat(item)) return;
                var meal = new Meal();
                ProbeLog.Try("老鼠喂养：看格子里有什么", () =>
                {
                    foreach (GameItem it in inventory.childItems)
                        if (Edible(it)) { meal.Food.Add(it); meal.Kind.Add(FoodOf(it)); }
                    List<TraitDef> picky = RatTraits.Of(item).Where(t => t.HasLikes).ToList();
                    if (picky.Count == 0) return;
                    bool[] liked = meal.Food.Select(f => picky.Exists(t => t.IsLiked(Kinds(f), f))).ToArray();
                    if (!liked.Contains(true)) return;

                    for (int i = 0; i < meal.Food.Count; i++)
                        if (!liked[i] && meal.Food[i].DisableTag("CALORIE_VALUE_TAG", true)) meal.Hidden.Add(meal.Food[i]);
                });
                __state = meal;
            }

            private static void Postfix(GameItem item, GameInventory inventory, Meal __state)
            {
                if (__state == null) return;
                ProbeLog.Try("老鼠喂养：记这一顿", () =>
                {
                    var left = inventory.childItems;
                    for (int i = 0; i < __state.Food.Count; i++)
                        if (!left.Contains(__state.Food[i])) { Ate(item, __state.Kind[i]); return; }
                });
            }

            private static void Finalizer(Meal __state)
            {
                if (__state == null) return;
                foreach (GameItem it in __state.Hidden) it.EnableTag("CALORIE_VALUE_TAG", true);
            }

            private static Exception Cleanup(Exception ex) { return RatTraits.Patched("HusbandryHelper.TryFeed", ex); }
        }


        [HarmonyPatch(typeof(HusbandryHelper), "Poop")]
        private static class Poop
        {
            private static bool Prefix(GameItem gameItem) { return !RatPackItem.IsRat(gameItem) || !RatTraits.Of(gameItem).Exists(t => t.Clean); }

            private static Exception Cleanup(Exception ex) { return RatTraits.Patched("HusbandryHelper.Poop", ex); }
        }


        [HarmonyPatch(typeof(HusbandryHelper), "MoveAround")]
        private static class Restless
        {
            private static void Prefix(GameItem gameItem, GameInventory gameInventory, out string __state)
            {
                EmporiumEntry store = EmporiumEntry.Instance;
                bool loose = store != null && (gameInventory == store.invElement || gameInventory == store.backInvinvElement || gameInventory == store.showcaseElement);
                __state = loose && RatPackItem.IsRat(gameItem) && RatTraits.Of(gameItem).Exists(t => t.Restless) ? Spot(gameItem) : null;
            }

            private static void Postfix(GameItem gameItem, string __state)
            {
                if (__state == null) return;
                ProbeLog.Try("老鼠：挪窝", () =>
                {
                    for (int i = 0; i < 5 && Spot(gameItem) == __state; i++)
                        if (!HusbandryHelper.TryMoveToRandomSpotInGrid(gameItem)) return;
                });
            }

            private static string Spot(GameItem it)
            {
                return it.parentInventory == null ? "" : it.parentInventory.GetHashCode() + ":" + it.modifiedShape.minX + "," + it.modifiedShape.minY;
            }

            private static Exception Cleanup(Exception ex) { return RatTraits.Patched("HusbandryHelper.MoveAround", ex); }
        }


        internal static void Squeak()
        {
            for (int i = 1; i <= Calls; i++)
                ModHelper.Delay(NightRunMod.Id, CallGap * i, () => AudioManager.Instance.Play("rat_pickup"));
        }


        [HarmonyPatch(typeof(ItemMouseDragHandler), "StartDrag")]
        private static class Loud
        {
            private static void Postfix(ItemMouseDragHandler __instance)
            {
                ProbeLog.Try("老鼠：多叫几声", () =>
                {
                    GameItem held = __instance.GetCurrentItem();
                    if (held == null) return;
                    IEnumerable<GameItem> rats = RatPackItem.Is(held) ? RatPackRats.Rats(held) : RatPackItem.IsRat(held) ? new List<GameItem> { held } : new List<GameItem>();
                    if (!rats.Any(r => !HusbandryHelper.IsAnimalDead(r) && RatTraits.Of(r).Exists(t => t.Calls))) return;
                    Squeak();
                });
            }

            private static Exception Cleanup(Exception ex) { return RatTraits.Patched("ItemMouseDragHandler.StartDrag", ex); }
        }
    }
}
