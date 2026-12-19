using System;
using UnityEngine;

namespace NightRun
{




    internal static class GearFold
    {
        private const string File = "gear_window_fold.txt";
        private const int HeaderButton = 14, TabW = HeaderButton, TabH = 76;

        private static bool _folded;
        private static bool _loaded;
        private static PixelWindow _tab;
        private static MachineryButton _tabButton, _tabArrow, _foldButton;

        private static bool? _hold;

        internal static bool Folded { get { Load(); return _hold ?? _folded; } }


        internal static void Hold()
        {
            if (_hold != null || GearDrag.Moved) return;
            _hold = true;
            GearWindow.FoldChanged();
        }


        internal static void Release()
        {
            if (_hold == null) return;
            _hold = null;
            GearWindow.FoldChanged();
        }


        internal static PixelWindow Tab { get { return _tab; } }
        internal static MachineryButton TabButton { get { return _tabButton; } }
        internal static MachineryButton TabArrow { get { return _tabArrow; } }
        internal static MachineryButton FoldButton { get { return _foldButton; } }


        internal static void DevReload() { _loaded = false; _folded = false; }

        private static void Load()
        {
            if (_loaded) return;
            _loaded = true;
            try
            {
                if (ModHelper.ModDataFileExists(NightRunMod.Id, File)) _folded = (ModHelper.ReadModDataFileText(NightRunMod.Id, File) ?? "").Trim() == "1";
            }
            catch (Exception e) { ProbeLog.Line("[装备] 读 " + File + " 失败，装备窗口照展开的算: " + e.GetType().Name + ": " + e.Message); }
        }


        internal static void Set(bool folded, string how)
        {
            Load();
            if (_hold != null)
            {
                if (_hold == folded) return;
                _hold = folded;
                ProbeLog.Line("[装备] 装备窗口" + (folded ? "收起" : "展开") + "（" + how + "，结算中，不记）");
                GearWindow.FoldChanged();
                return;
            }
            if (_folded == folded) return;
            _folded = folded;
            ProbeLog.Try("存装备窗口收起", () => ModHelper.WriteModDataFileText(NightRunMod.Id, File, folded ? "1" : "0"));
            ProbeLog.Line("[装备] 装备窗口" + (folded ? "收起" : "展开") + "（" + how + "）");
            GearWindow.FoldChanged();
        }


        private static void Later(bool folded, string how)
        {
            ModHelper.Delay(NightRunMod.Id, 0.02f, () => ProbeLog.Try("装备窗口收起展开", () => Set(folded, how)));
        }


        internal static void AddButton(PixelWindow window)
        {
            _foldButton = new MachineryButton("<", () => Later(true, "收起按钮"), HeaderButton, HeaderButton);
            window.AddHeaderButton(_foldButton);
        }

        internal static void ShowTab(bool show)
        {
            if (!show)
            {
                if (_tab != null && _tab.IsVisible()) _tab.Hide();
                return;
            }
            if (_tab == null) Build();
            if (_tab != null && !_tab.IsVisible()) _tab.Show();
        }

        private static void Build()
        {

            string title = NightRun.Rules.Loc.T("nightrun.gear.title").ToUpperInvariant();
            string name = "";
            foreach (char c in title) name += (name.Length > 0 ? "\n" : "") + c;
            _tabButton = new MachineryButton(name, () => Later(false, "竖条"), TabW, Mathf.Max(TabH, 16 * (title.Length + 1)));
            var panel = new MachineryPanel((string)null, _tabButton, "nightrun_gear_tab");
            _tab = new PixelWindow(false, "", WindowStyle.Machinery);
            _tab.Attach(new MachineryPanelRow(new[] { panel }));


            _tabArrow = new MachineryButton(">", () => Later(false, "竖条"), HeaderButton + 5, HeaderButton);
            _tab.AddHeaderButton(_tabArrow);
            _tab.Validate();
        }





        internal static void PlaceTab(Vector2 window, bool edge)
        {
            if (_tab == null || _tab.rectTransform == null || !_tab.IsVisible()) return;
            Vector2 pos = GearDrag.Clamp(new Vector2(edge && !BagDock.Split ? 0f : window.x, window.y), _tab.widthPixels, _tab.heightPixels);
            if (_tab.rectTransform.anchoredPosition != pos) _tab.rectTransform.anchoredPosition = pos;
        }


        internal static void Tick()
        {
            if (_tab == null || !Folded || !_tab.IsVisible()) return;
            ItemMouseDragHandler h = ItemMouseDragHandler.current;
            if (h == null || !h.IsDraggingItem) return;
            if (Over((Vector2)Input.mousePosition)) Set(false, "拖着东西到竖条上");
        }


        internal static bool Over(Vector2 screen)
        {
            RectTransform rt = _tab != null ? _tab.rectTransform : null;
            if (rt == null) return false;
            Canvas c = rt.GetComponentInParent<Canvas>();
            Camera cam = c != null && c.rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay ? c.rootCanvas.worldCamera : null;
            Vector2 at;
            return RectTransformUtility.ScreenPointToLocalPointInRectangle(rt, screen, cam, out at)
                   && at.x >= 0f && at.x <= _tab.widthPixels && at.y <= 0f && at.y >= -_tab.heightPixels;
        }


        internal static void CloseTab()
        {
            PixelWindow old = _tab;
            _tab = null;
            _tabButton = null;
            _tabArrow = null;
            _foldButton = null;
            if (old == null || old.rectTransform == null) return;
            old.Hide();
            ModHelper.Delay(NightRunMod.Id, 0.5f, () => ProbeLog.Try("销毁装备竖条", () => { if (old.rectTransform != null) old.Destroy(); }));
        }


        internal static void Forget() { _tab = null; _tabButton = null; _tabArrow = null; _foldButton = null; _hold = null; }
    }
}
