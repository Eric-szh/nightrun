using System;
using System.Collections.Generic;
using NightRun.Rules;
using UnityEngine;

namespace NightRun
{













    internal static class OverflowCrate
    {

        public const int BaseW = 12, BaseH = 8;

        public const int MaxW = 24;

        private static PixelWindow _window;
        private static GameGridInventory _grid;
        private static bool _filling, _hooked, _rebuilding;


        internal static string DevGridSize { get { return _grid == null ? "没有" : _grid.inventoryShape.width + "×" + _grid.inventoryShape.height; } }


        internal static PixelWindow DevWindow { get { return _window; } }


        public static void Hook()
        {
            if (_hooked) return;
            _hooked = true;
            ModHook.OnGoingSleepEarly += () => ProbeLog.Try("临时储藏区：睡觉时清掉", () => ClearAll("睡觉"));
            OverflowSave.Hook();
        }


        public static bool IsOpen { get { ForgetGone(); return _window != null && _grid != null; } }





        private static void ForgetGone()
        {
            if (_window == null) return;
            bool here;
            try { here = _window.rectTransform != null; }
            catch (Exception) { here = false; }
            if (here) return;
            ProbeLog.Line("[临时储藏区] 窗口的画面已经跟着上一个场景没了，忘掉旧的");
            _window = null;
            _grid = null;
        }





        internal static void ApplyShown()
        {
            if (!IsOpen) return;
            bool shown = !RunSession.StillOut;

            _window.Show();
            if (shown) ProbeLog.Try("摆临时储藏区", Place);
            else _window.Hide();
            ProbeLog.Line("[回店] 临时储藏区" + (shown ? "露面" : "藏起来") + "，里面 " + Items().Count + " 件");
        }


        public static GameInventory Inner() { ForgetGone(); return _grid; }


        public static List<GameItem> Items()
        {
            ForgetGone();
            var l = new List<GameItem>();
            if (_grid != null && _grid.childItems != null) foreach (GameItem c in _grid.childItems) if (c != null) l.Add(c);
            return l;
        }




        public static string TryPut(GameItem it, Func<GameItem, bool> stillOut)
        {
            if (it == null) return null;
            try
            {
                if (!IsOpen) Open(BaseW, BaseH);
                Fill(it);
                int w = _grid.inventoryShape.width, h = _grid.inventoryShape.height;
                for (int i = 0; i < 40 && stillOut(it); i++)
                {
                    if (w < MaxW) w = Math.Min(MaxW, w + 6); else h += 4;
                    Rebuild(w, h);
                    Fill(it);
                }
            }
            catch (Exception ex) { ProbeLog.Line("!! [回店] 临时储藏区装 " + it.identifier + " 出错：" + ex.GetType().Name + ": " + ex.Message); }
            if (stillOut(it)) { ProbeLog.Line("!! [回店] " + it.identifier + " 临时储藏区装不进"); return null; }
            ProbeLog.Line("[回店] " + it.identifier + " 放进临时储藏区（格子 " + DevGridSize + "，里面 " + Items().Count + " 件）");
            return Loc.T("nightrun.item.overflow_name");
        }




        internal static int Restore(List<GameItem> items, GameInventory from, int w, int h)
        {
            if (items.Count == 0) return 0;
            if (!IsOpen) Open(Math.Max(BaseW, w), Math.Max(BaseH, h));
            int put = 0;
            foreach (GameItem it in items)
            {
                from.Expel(it);
                if (HomeReturn.InBounds(_grid, it.modifiedShape) && HomeReturn.CellsFree(it, _grid, it.modifiedShape))
                {
                    _filling = true;
                    try { _grid.UncheckedAccept(it); }
                    finally { _filling = false; }
                }
                if (it.parentInventory != (GameInventory)_grid) TryPut(it, x => x.parentInventory != (GameInventory)_grid);
                if (it.parentInventory == (GameInventory)_grid) put++;
                else from.UncheckedAccept(it);
            }
            return put;
        }

        private static void Open(int w, int h)
        {
            _grid = new GameGridInventory(w, h);
            _grid.mayInventoryAddItemFunc = (item, inv) => _filling;
            _grid.onSlotRemoveItemEndFunc = (item, inv, marker) => ProbeLog.Try("临时储藏区拿走一件", Removed);
            string title = Loc.T("nightrun.item.overflow_name");
            _window = new PixelWindow(false, title, WindowStyle.Machinery);
            MachineryPanel panel = MachineHelper.Panel(title, _grid, "nightrun_overflow", true);
            _window.Attach(new MachineryPanelRow(new[] { panel }));
            _window.Validate();
            ApplyShown();
            DropWatch.Attach(_window.rectTransform, () => _grid);

            PixelWindow mine = _window;
            ModHelper.Delay(NightRunMod.Id, 0.1f, () => { if (_window == mine) ProbeLog.Try("再摆临时储藏区", Place); });
            ProbeLog.Line("[回店] 打开临时储藏区，格子 " + w + "×" + h);
        }


        private static void Rebuild(int w, int h)
        {
            List<GameItem> keep = Items();
            _rebuilding = true;
            try
            {
                foreach (GameItem c in keep) _grid.Expel(c);
                Kill();
                Open(w, h);
                foreach (GameItem c in keep)
                {
                    Fill(c);
                    if (c.parentInventory != (GameInventory)_grid) ProbeLog.Line("!! [回店] 临时储藏区换大格子时 " + c.identifier + " 放不回去");
                }
            }
            finally { _rebuilding = false; }
            ProbeLog.Line("[回店] 临时储藏区格子换成 " + w + "×" + h);
        }


        private static void Removed()
        {
            if (_rebuilding || _filling || _grid == null) return;
            if (Items().Count > 0) return;

            PixelWindow w = _window;
            ModHelper.Delay(NightRunMod.Id, 0.1f, () => ProbeLog.Try("临时储藏区拿空关掉", () =>
            {
                if (_window != w || Items().Count > 0) return;
                ProbeLog.Line("[回店] 临时储藏区拿空了，关掉");
                Kill();
            }));
        }

        private static void Kill()
        {
            PixelWindow w = _window;
            _window = null;
            _grid = null;
            if (w == null) return;
            try { w.Hide(); } catch (Exception) { }
            try { w.Destroy(); } catch (Exception ex) { ProbeLog.Line("[回店] 关临时储藏区出错：" + ex.GetType().Name + ": " + ex.Message); }
        }


        private static void Place()
        {
            if (_window == null) return;
            RectTransform r = _window.rectTransform, parent = r != null ? r.parent as RectTransform : null;
            if (parent == null) return;
            float ax, ay, aw, ah;
            if (!WindowArea.Of(r, out ax, out ay, out aw, out ah)) { ax = 0f; ay = 0f; aw = parent.rect.width; ah = parent.rect.height; }

            if (aw <= 1f)
            {
                Canvas c = r.GetComponentInParent<Canvas>();
                RectTransform cr = c != null ? c.rootCanvas.transform as RectTransform : null;
                if (cr != null)
                {
                    float px = parent.lossyScale.x > 0f ? cr.lossyScale.x / parent.lossyScale.x : 1f;
                    float py = parent.lossyScale.y > 0f ? cr.lossyScale.y / parent.lossyScale.y : 1f;
                    ax = 0f; ay = 0f; aw = cr.rect.width * px; ah = cr.rect.height * py;
                }
            }
            float k = aw / 1920f, ww = _window.widthPixels;
            r.anchoredPosition = new Vector2(Mathf.Max(ax, ax + aw - ww - 24f * k), ay - 24f * k);

            r.SetAsLastSibling();
            ProbeLog.Line("[回店] 临时储藏区摆在 " + r.anchoredPosition + "，窗口 " + ww + "×" + _window.heightPixels
                + "；父节点 " + parent.name + " " + parent.rect.width + "×" + parent.rect.height + "，画面条 x " + ax + " y " + ay + " 宽 " + aw + " 高 " + ah
                + "，锚点 " + r.anchorMin + "-" + r.anchorMax + " 轴心 " + r.pivot + "，第 " + r.GetSiblingIndex() + " 个子节点");
        }


        private static void Fill(GameItem it)
        {
            _filling = true;
            try { PlaceOnGrid(it, _grid); }
            finally { _filling = false; }
        }




        public static int ClearAll(string why)
        {
            if (!IsOpen) return 0;
            var names = new List<string>();
            _rebuilding = true;
            try { foreach (GameItem c in Items()) { names.Add(c.identifier); c.Destroy(); } }
            finally { _rebuilding = false; }
            Kill();
            ProbeLog.Line("[回店] " + why + "：清掉临时储藏区，里面 " + names.Count + " 件" + (names.Count > 0 ? "（" + string.Join("、", names.ToArray()) + "）" : ""));
            return names.Count;
        }






        internal static bool PlaceOnGrid(GameItem it, GameInventory inv)
        {
            GameGridInventory grid = inv as GameGridInventory;
            if (it == null || grid == null || grid.inventoryShape == null || it.modifiedShape == null) return false;
            int w = grid.inventoryShape.width, h = grid.inventoryShape.height, n = Math.Max(1, it.unitCount);
            foreach (int rot in new[] { 0, 1 })
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                    {
                        GridShape at = new GridShapeBuilder(it.modifiedShape).SetTransform(x, y, false, rot);
                        if (HomeReturn.TryPlaceAt(it, inv, at, n, "[临时储藏区]")) return true;
                    }
            return false;
        }
    }
}
