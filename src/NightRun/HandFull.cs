using UnityEngine;

namespace NightRun
{






    internal static class HandFull
    {
        private static GameItem _item, _there;
        private static GameInventory _parent;
        private static int _units, _hand, _frame;


        internal static bool Busy { get { return _item != null; } }

        internal static void Reset() { _item = null; _there = null; _parent = null; }


        internal static int HandUnderCursor(GameItem dragged) { return HandAt((Vector2)Input.mousePosition, dragged); }





        internal static int HandAt(Vector2 screen, GameItem dragged)
        {
            GameItemElement element = dragged as GameItemElement;
            PixelWindow top = RenderHandler.RaycastFindParentElement<PixelWindow>(screen, element != null ? element.fakeBackground : null);
            if (top != null && !GearWindow.IsGearWindow(top)) return -1;
            return GearWindow.HandPanelAt(screen);
        }


        internal static void Release(int frame, GameItem dragged, int hand)
        {
            Reset();
            if (hand < 0 || dragged == null) return;
            GameItem there = GearWindow.ItemIn(hand);
            if (there == null || there == dragged || !GameBridge.CanBeHeld(dragged) || !GeneralHelper.IsItemOwned(dragged)) return;
            _item = dragged; _there = there; _parent = dragged.parentInventory;
            _units = dragged.unitCount; _hand = hand; _frame = frame;
        }


        internal static bool Judge(int frame, bool dragging, GameItem current)
        {
            if (_item == null || frame <= _frame) return false;
            GameItem item = _item, there = _there;
            GameInventory parent = _parent;
            int units = _units, hand = _hand;
            Reset();
            if (dragging && current == item) return false;
            if (item.parentInventory != parent || item.unitCount < units || GearWindow.ItemIn(hand) != there) return false;
            GearWindow.HandFullHint(hand, item, there);
            return true;
        }
    }
}
