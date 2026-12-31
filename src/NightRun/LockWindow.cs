using System;
using System.Collections.Generic;
using NightRun.Rules;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace NightRun
{




    internal static class LockWindow
    {
        private const string Atlas = "Items/items_broken_machine", Tools = "Items/items_tool", Materials = "Items/items_material", Modules = "Items/items_module";

        private static readonly Color Edge = new Color(0.62f, 0.29f, 0.24f);
        private const int TextSize = 9;

        private static PixelWindow _window;
        private static readonly List<GameGridInventory> _grids = new List<GameGridInventory>();
        private static readonly List<RectTransform> _boards = new List<RectTransform>();
        private static MachineryText _points;
        private static RectTransform _tip;
        private static int _box = -1;

        internal static bool IsOpen { get { return _window != null; } }
        internal static int Box { get { return _box; } }

        internal static string DevPoints { get { return _points != null ? _points.GetText() : ""; } }

        internal static void Open(Battle b, int container)
        {
            Close();
            LockedBox x = b.LockedBoxOf(container);
            LockedBoxKind k = b.KindOf(x);
            _box = container;
            var panels = new MachineryPanel[k.Layers.Length];
            for (int i = 0; i < panels.Length; i++)
            {
                LockBoard d = x.Board(k, i);
                var grid = new GameGridInventory(d.W, d.H);
                grid.mayInventoryAddItemFunc = (item, inv) => false;
                _grids.Add(grid);
                panels[i] = MachineHelper.Panel(GameText.UI(i < panels.Length - 1 ? "ui_rm_section_external" : "ui_rm_section_internal"), grid, "nightrun_lock_" + i, true);
            }
            _points = new MachineryText("", TextSize, HorizontalAlignmentOptions.Left, false).SetColor(Ui.Cyan).SetFillWidth(true);
            var column = new GridPixelElement(1, 2);
            column.Attach(new MachineryPanelRow(panels), 0, 0);
            column.Attach(_points, 0, 1);
            _window = new PixelWindow(true, Loc.T(k.Name), WindowStyle.Machinery);
            _window.Attach(column);
            _window.closeCallback = () => ProbeLog.Try("关拆解盘", Close);
            Draw(b);
            _window.Validate();
            _window.Show();
            Place();
            Draw(b);
            ProbeLog.Line("[上锁箱子] 打开拆解盘：箱子 " + container + "（" + k.Id + "），开了 " + x.Layer + " 层");
        }


        internal static void Forget()
        {
            _window = null; _points = null; _tip = null; _box = -1;
            _grids.Clear(); _boards.Clear();
        }

        internal static void Close()
        {
            if (_window == null) return;
            PixelWindow w = _window;
            Forget();

            w.closeCallback = null;
            w.Hide();
            ModHelper.Delay(NightRunMod.Id, 0.5f, () => ProbeLog.Try("销毁拆解盘", w.Destroy));
        }


        internal static void Sync(Battle b)
        {
            if (_window == null) return;
            LockedBox x = b.LockedBoxOf(_box);
            if (b.IsOver || b.WhyNotOpen(_box) != null) Close();
            else Draw(b);
        }


        private static void Place()
        {
            float ax, ay, aw, ah;
            RectTransform w = _window.rectTransform, parent = (RectTransform)w.parent;
            if (!WindowArea.Of(w, out ax, out ay, out aw, out ah)) { ax = ay = 0f; aw = parent.rect.width; ah = parent.rect.height; }
            w.anchoredPosition = new Vector2(Mathf.Round(ax + (aw - _window.widthPixels) / 2f), Mathf.Round(ay - Mathf.Max(0f, (ah - _window.heightPixels) * 0.8f)));
        }

        private static void Draw(Battle b)
        {
            LockedBox x = b.LockedBoxOf(_box);
            LockedBoxKind k = b.KindOf(x);
            int left = x.StepsLeft(b.Round);
            _points.SetText(left > 0 ? Loc.T("nightrun.lockbox.points_left", b.Hero.AP, k.PerAp, left) : Loc.T("nightrun.lockbox.points", b.Hero.AP, k.PerAp));
            foreach (RectTransform r in _boards) if (r != null) UnityEngine.Object.Destroy(r.gameObject);
            _boards.Clear();
            Hover(null, null, 0);
            for (int i = 0; i < _grids.Count; i++)
            {
                RectTransform on = _grids[i].rectTransform;
                LockBoard d = x.Board(k, i);
                float cell = (float)_grids[i].widthPixels / d.W;
                RectTransform r = Ui.Rect(on, "nightrun_lock_board", 0f, 0f, cell * d.W, cell * d.H);
                _boards.Add(r);
                DrawBoard(b, r, x, d, i, cell);
            }
        }

        private static void DrawBoard(Battle b, RectTransform r, LockedBox x, LockBoard d, int layer, float cell)
        {
            bool shown = layer <= x.Layer;
            ulong off = x.Off(layer);
            for (int cy = 0; cy < d.H; cy++)
                for (int cx = 0; cx < d.W; cx++)
                {
                    LockPart p = shown ? d.At(cx, cy) : null;
                    string back = p == null ? "rm_reinforced_panel" : OnBoard(p.Kind) ? "rm_component_background" : "rm_background";
                    Picture(r, Atlas, back, cx * cell, cy * cell, cell, cell, false).raycastTarget = true;
                }
            if (!shown) { Ui.Frame(r, 0f, 0f, d.W * cell, d.H * cell, 1f, Edge); return; }
            for (int cy = 0; cy < d.H; cy++)
                for (int cx = 0; cx < d.W; cx++)
                {
                    if (d.At(cx, cy) == null) continue;
                    float px = cx * cell, py = cy * cell;
                    if (d.At(cx - 1, cy) == null) Ui.Box(r, px - 1f, py - 1f, 1f, cell + 2f, Edge);
                    if (d.At(cx + 1, cy) == null) Ui.Box(r, px + cell, py - 1f, 1f, cell + 2f, Edge);
                    if (d.At(cx, cy - 1) == null) Ui.Box(r, px, py - 1f, cell, 1f, Edge);
                    if (d.At(cx, cy + 1) == null) Ui.Box(r, px, py + cell, cell, 1f, Edge);
                }
            foreach (LockPart p in d.Parts)
            {
                bool gone = LockBoard.IsOff(off, p.No);
                foreach (KeyValuePair<string, string> s in Sprites(d, off, p, gone)) Picture(r, s.Key, s.Value, p.X * cell, p.Y * cell, p.W * cell, p.H * cell, true);
                if (gone || layer < x.Layer) continue;
                LockPart part = p;
                float left = p.X * cell, top = p.Y * cell;
                var hit = Ui.Box(r, left, top, p.W * cell, p.H * cell, Color.clear, true).gameObject.AddComponent<LockPartClick>();
                hit.name = "nightrun_lock_part_" + part.No;
                hit.OnClick = () => BattleView.TakeApart(_box, part.No);
                hit.OnHover = on => Hover(on ? Tip(b, x, part) : null, r, 0, left, top, part.W * cell, part.H * cell);
            }
        }


        private static bool OnBoard(LockPartKind k) { return k == LockPartKind.Lock || k == LockPartKind.Battery || k == LockPartKind.Circuit; }


        private static IEnumerable<KeyValuePair<string, string>> Sprites(LockBoard d, ulong off, LockPart p, bool gone)
        {
            switch (p.Kind)
            {
                case LockPartKind.Screw: yield return Of(Atlas, gone ? "rm_screw_base" : "rm_screw_set"); break;
                case LockPartKind.Cover: yield return Of(Atlas, gone ? "rm_access_panel_base" : "rm_access_panel"); break;
                case LockPartKind.Lock: if (!gone) yield return Of(Atlas, d.Powered(off, p.No) ? "rm_anti_tamper_armed" : "rm_anti_tamper_disarmed"); break;
                case LockPartKind.Plate: yield return Of(Atlas, "rm_structural_panel"); break;
                case LockPartKind.Circuit: yield return p.W * p.H == 6 ? Of(Materials, "electronic1") : p.W * p.H == 4 ? Of(Modules, "module_red_3") : Of(Modules, "farm_module5"); break;
                case LockPartKind.Battery: if (!gone) yield return Of(Tools, p.Look == 0 ? "battery100" : "battery_ext100"); break;
                case LockPartKind.Wire: if (!gone) foreach (string s in Wire(d.Links(off, p.No))) yield return Of(Atlas, "rm_wire_" + s); break;
            }
        }

        private static KeyValuePair<string, string> Of(string atlas, string name) { return new KeyValuePair<string, string>(atlas, name); }


        private static string[] Wire(int links)
        {
            switch (links)
            {
                case 1: return new[] { "vertical_upper" };
                case 2: return new[] { "vertical_lower" };
                case 3: return new[] { "vertical" };
                case 4: return new[] { "horizontal_left" };
                case 5: return new[] { "left_upper" };
                case 6: return new[] { "left_lower" };
                case 7: return new[] { "vertical", "horizontal_left" };
                case 8: return new[] { "horizontal_right" };
                case 9: return new[] { "right_upper" };
                case 10: return new[] { "right_lower" };
                case 11: return new[] { "vertical", "horizontal_right" };
                case 13: return new[] { "horizontal", "vertical_upper" };
                case 14: return new[] { "horizontal", "vertical_lower" };
                case 15: return new[] { "vertical", "horizontal_left", "horizontal_right" };
                default: return new[] { "horizontal" };
            }
        }


        private static Image Picture(RectTransform r, string atlas, string name, float x, float y, float w, float h, bool turn)
        {
            Image img = Ui.Box(r, x, y, w, h, Color.white);
            Sprite s = RenderHandler.TryLoadFromAtlas(atlas, name);
            img.sprite = s;
            if (s == null) { img.color = Color.clear; return img; }
            if (!turn || (s.rect.width > s.rect.height) == (w > h) || w == h) return img;
            RectTransform t = img.rectTransform;
            t.pivot = new Vector2(0.5f, 0.5f);
            t.sizeDelta = new Vector2(h, w);
            t.anchoredPosition = new Vector2(x + w / 2f, -(y + h / 2f));
            t.localRotation = Quaternion.Euler(0f, 0f, 90f);
            return img;
        }

        private static string Tip(Battle b, LockedBox x, LockPart p)
        {
            string tool = LockedBoxes.ToolFor(b.KindOf(x), p);
            switch (p.Kind)
            {
                case LockPartKind.Plate: return GameText.Item("item_rm_structural_panel_name");
                case LockPartKind.Circuit: return Loc.T("nightrun.lockbox.circuit");
            }
            string name = GameText.Item(p.Kind == LockPartKind.Screw ? "item_rm_screw_set_name" : p.Kind == LockPartKind.Wire ? "item_rm_wire_set_name"
                : p.Kind == LockPartKind.Battery ? "item_energy_credit_name" : p.Kind == LockPartKind.Lock ? "item_rm_anti_tamper_name" : "item_rm_access_panel_name");
            if (tool.Length == 0) return name;
            string need = Loc.T("nightrun.lockbox.need_tool", RunSession.ItemNameById(tool));
            return name + "\n" + (b.HasToolFor(x, p) ? need : "<color=#D14742>" + need + "</color>");
        }


        private static void Hover(string tip, RectTransform board, int pad, float x = 0f, float y = 0f, float w = 0f, float h = 0f)
        {
            if (_tip != null) UnityEngine.Object.Destroy(_tip.gameObject);
            _tip = null;
            if (tip == null) return;
            Canvas canvas = board.GetComponentInParent<Canvas>().rootCanvas;
            float scale = ((RectTransform)canvas.transform).rect.height / 1080f;
            _tip = Ui.Rect(board, "nightrun_lock_tip", 0f, 0f, 0f, 0f);
            _tip.localScale = new Vector3(scale, scale, 1f);
            const float width = 170f;
            TipBox.Show(_tip, tip, x / scale, y / scale, w / scale, h / scale, board.sizeDelta.x / scale, 9999f, null, false, width);
        }
    }


    internal sealed class LockPartClick : MonoBehaviour, IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler
    {
        public Action OnClick;
        public Action<bool> OnHover;

        public void OnPointerClick(PointerEventData e) { if (!BattleView.BlockClick("拆解盘") && e.button == PointerEventData.InputButton.Left) ProbeLog.Try("拆解盘上点一块", OnClick); }
        public void OnPointerEnter(PointerEventData e) { ProbeLog.Try("拆解盘上指着", () => OnHover(true)); }
        public void OnPointerExit(PointerEventData e) { ProbeLog.Try("拆解盘上移开", () => OnHover(false)); }
    }
}
