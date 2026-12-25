using System;
using System.Collections.Generic;
using NightRun.Rules;

namespace NightRun
{






    internal static class RatPackItem
    {
        public const string Id = RatPackLink.Item;
        public const string Sprite = "nightrun_ratpack";
        public const int InnerW = 9, InnerH = 4;
        private const float EmptyCheckDelay = 0.2f;

        private static readonly HashSet<GameItem> _checking = new HashSet<GameItem>();
        private static bool _hooked;


        public static GameItem Make()
        {
            GameItem item = ItemDirectory.CreateEmptyItem(Id);
            item.SetSpriteAndShapeFromMod(NightRunMod.Id, Sprite);
            item.name = Loc.T("nightrun.ratpack.name");
            item.shortDescription = Loc.T("nightrun.ratpack_item.desc");
            item.unitValue = 0;
            var built = DirectoryUtils.CreateGridWindow(InnerW, InnerH);
            built.Item1.SetTitle(item.name);
            item.SetContentWindow(built.Item1);
            built.Item2.mayInventoryAddItemFunc = (it, inv) => Accepts(it) && (!RunSession.Active || !IsRat(it) || MayReturn(it, item));
            built.Item2.onSlotRemoveItemEndFunc = (it, inv, marker) =>
            {
                if (RunSession.Active) Belongs(it, item);
                ProbeLog.Try("鼠群：拿走一件", () => CheckEmptyLater(item));
            };
            AudioHelper.InitRat(item);
            DragRules.Attach(item);
            return item;
        }





        internal static void Hook()
        {
            if (_hooked) return;
            _hooked = true;
            RatPackLink.FromItem = x =>
            {
                int[] hp, max, weight, slot;
                RatPackRats.Read((GameItem)x, out hp, out max, out weight, out slot);
                return new Dictionary<string, object> { { "hp", hp }, { "max", max }, { "weight", weight }, { "slot", slot } };
            };
            RatPackLink.ToItem = (x, rats) => RatPackRats.WriteBack((GameItem)x, (int[])rats["hp"], (int[])rats["max"], (int[])rats["slot"]);
            ModHook.OnGameLoadedLate += StartDragHooks;
            ModHook.OnNewGameStarted += scenario => StartDragHooks();
        }

        private static void StartDragHooks() { Forget(); ProbeLog.Try("鼠群：起拖放回调", () => DragRules.Attach(ItemDirectory.CreateEmptyItem(Id))); }

        public static bool Is(GameItem item) { return item != null && item.identifier == Id; }


        public static bool IsRat(GameItem item)
        {
            return item != null && item.IsTag(HusbandryHelper.ANIMAL_ITEM_TAG) && HusbandryHelper.GetSpecies(item) == AnimalSpecies.Rat;
        }

        public static bool IsLiveRat(GameItem item) { return IsRat(item) && !HusbandryHelper.IsAnimalDead(item); }


        internal static void Tip(TipSink b, GameItem item)
        {
            bool shop = !RunSession.Active && !RunSession.Fighting;
            if (Is(item))
            {
                int[] hp, max, weight, slot;
                RatPackRats.Read(item, out hp, out max, out weight, out slot);
                b.AddLine(Loc.T("nightrun.ratpack_item.fit", Array.FindAll(hp, h => h > 0).Length));
                Hint(b, "nightrun.ratpack_item.open_hint");
                if (shop) Hint(b, "nightrun.ratpack_item.add_hint");
            }
            else if (shop && IsLiveRat(item) && GeneralHelper.IsItemOwned(item) && PackOf(item) == null) Hint(b, "nightrun.ratpack_item.rat_hint");
        }

        private static void Hint(TipSink b, string key) { b.AddLine(Loc.T(key), color: RenderHandler.ColorPalette.LightBlue, keep: true, home: true); }


        public static GameItem PackOf(GameItem item)
        {
            GameItem owner = ItemPlaces.Holder(item);
            return Is(owner) ? owner : null;
        }





        public static bool Accepts(GameItem it)
        {
            if (it == null) return false;
            if (it.IsTag(HusbandryHelper.ANIMAL_FECES_TAG)) return true;
            if (!GeneralHelper.IsItemOwned(it)) return false;
            if (it.IsTag(HusbandryHelper.ANIMAL_ITEM_TAG)) return IsRat(it);
            return it.IsTag("CALORIE_VALUE_TAG") && !it.IsTag("CANNED_FOOD_TAG");
        }


        private static readonly Dictionary<GameItem, GameItem> _from = new Dictionary<GameItem, GameItem>();

        private static bool MayReturn(GameItem rat, GameItem pack)
        {
            GameItem was;
            return PackOf(rat) == pack || (_from.TryGetValue(rat, out was) && was == pack);
        }


        internal static void Belongs(GameItem rat, GameItem pack) { if (IsRat(rat)) _from[rat] = pack; }


        private static void Forget() { _from.Clear(); }



        private static void CheckEmptyLater(GameItem pack)
        {
            if (!_checking.Add(pack)) return;
            ModHelper.Delay(NightRunMod.Id, EmptyCheckDelay, () => ProbeLog.Try("鼠群：看是不是拿空了", () => CheckEmpty(pack)));
        }

        private static void CheckEmpty(GameItem pack)
        {
            _checking.Remove(pack);
            if (DeadItems.IsDead(pack)) return;
            if (Dragging()) { CheckEmptyLater(pack); return; }

            List<GameItem> inside = pack.FindAllChildItems();
            if (inside == null || inside.Count > 0) return;
            if (pack.contentWindow != null && pack.contentWindow.IsVisible()) pack.contentWindow.Hide();
            pack.Destroy();
            ProbeLog.Line("[鼠群] 里面一样不剩，销毁");
        }

        private static bool Dragging()
        {
            ItemMouseDragHandler h = ItemMouseDragHandler.current;
            ItemMultiSelectHandler m = ItemMultiSelectHandler.current;
            return (h != null && h.IsDraggingItem) || (m != null && m.IsGroupDragging);
        }
    }
}
