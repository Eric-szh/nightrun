using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;

namespace NightRunRatDirector
{
    // These three game loops read raw Input independently of the Unity UI raycast.
    // Keep EventSystem and BattleView live, including when the log is collapsed.
    [HarmonyPatch(typeof(InputActionManager), "Update")]
    internal static class StoreItemInput
    {
        static bool Prepare() => !DirectorHost.UseLegacy;

        internal static bool Blocked() => ChallengeBridge.Active?.BlockStoreInput() == true;
        static bool Prefix(InputActionManager __instance,out List<InputActionHandler> __state){
            __state=null;
            var p=Practice.Current;
            if(p?.StorageOpen!=true)return !Blocked();
            var handlers=p.Bag.Inputs;
            handlers.Clear();
            foreach(var h in __instance.actionHandlers)
                if(h is ItemMultiSelectHandler || h is ItemMouseDragHandler || h is ItemMouseDoubleClickHandler ||
                   h is ItemMouseHandler || h is ItemTooltipHandler || h is ItemDefaultActivateHandler ||
                   h is ItemContextHandler || h is ItemSelectHandler ||
                   h is SelectableElementHandler) // native MachineryButton hover, press and release
                    handlers.Add(h);
            __state=__instance.actionHandlers;
            __instance.actionHandlers=handlers;
            return true;
        }
        static void Finalizer(InputActionManager __instance,List<InputActionHandler> __state){
            if(__state!=null)__instance.actionHandlers=__state;
        }
    }

    [HarmonyPatch(typeof(StoreUIManager), "Update")]
    internal static class StoreShortcutInput
    {
        static bool Prepare() => !DirectorHost.UseLegacy;

        internal static bool Prefix() => !StoreItemInput.Blocked();
    }

    [HarmonyPatch(typeof(CustomEventHandler), "Update")]
    internal static class StoreDoubleClickInput
    {
        static bool Prepare() => !DirectorHost.UseLegacy;

        internal static bool Prefix(ref bool ___hasRayCast)
        {
            if (Practice.Current?.StorageOpen==true || !StoreItemInput.Blocked()) return true;
            // Preserve Update's end-of-frame invalidation of the cached UI hit.
            ___hasRayCast = false;
            return false;
        }
    }

    // Keep the press, drag and release with whichever surface received the press.
    // Multiple game dispatchers can ask in the same frame.
    internal sealed class FixturePointer
    {
        internal bool Captured;

        internal bool Blocks(bool board, bool overPanel, bool down, bool held, bool up)
        {
            if (board) Captured = true;
            else if (down) Captured = overPanel;
            else if (!held && !up) Captured = false;
            return Captured || (overPanel && !held && !up);
        }
    }

    public sealed partial class Director
    {
        private readonly FixturePointer pointer = new FixturePointer();
        private GameObject panelCanvas;
        private RectTransform panelShield;

        private static bool StoreDragging() =>
            (ItemMouseDragHandler.current != null && ItemMouseDragHandler.current.IsDraggingItem) ||
            (ItemMultiSelectHandler.current != null && ItemMultiSelectHandler.current.IsGroupDragging);

        private static bool ButtonHeld() =>
            Input.GetMouseButton(0) || Input.GetMouseButton(1) || Input.GetMouseButton(2);

        internal bool BlockStoreInput()
        {
            if (!initialized) return false;
            if (Practice.Current != null)
                return pointer.Blocks(true,true,false,false,false);
            if (!show && !pointer.Captured) return false;
            return BlockPanelInput();
        }

        private bool BlockPanelInput()
        {
            if (!pointer.Captured && StoreDragging()) return false;
            var pos = Input.mousePosition;
            bool inside = show && PanelRect().Contains(new Vector2(pos.x, Screen.height - pos.y));
            return pointer.Blocks(false, inside,
                Input.GetMouseButtonDown(0) || Input.GetMouseButtonDown(1) || Input.GetMouseButtonDown(2),
                ButtonHeld(), Input.GetMouseButtonUp(0) || Input.GetMouseButtonUp(1) || Input.GetMouseButtonUp(2));
        }

        // OnGUI buttons don't participate in Unity's normal pointer hit testing.
        private void SyncPanelShield()
        {
            if (!show)
            {
                if (!ReferenceEquals(panelCanvas, null)) ReleasePanelShield();
                return;
            }
            if (panelCanvas == null)
            {
                panelCanvas = new GameObject("NightRunRatDirector.PanelInput",
                    typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster));
                var canvas = panelCanvas.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = 32001;
                var hit = new GameObject("Panel", typeof(RectTransform), typeof(Image));
                panelShield = (RectTransform)hit.transform;
                panelShield.SetParent(panelCanvas.transform, false);
                panelShield.anchorMin = panelShield.anchorMax = panelShield.pivot = Vector2.up;
                var image = hit.GetComponent<Image>();
                image.color = Color.clear;
                image.raycastTarget = true;
            }
            Rect rect = PanelRect();
            panelShield.anchoredPosition = new Vector2(rect.x, -rect.y);
            panelShield.sizeDelta = rect.size;
        }

        private void ReleasePanelShield()
        {
            if (panelCanvas != null)
            {
                panelCanvas.SetActive(false);
                Destroy(panelCanvas);
            }
            panelCanvas = null;
            panelShield = null;
        }
    }
}
