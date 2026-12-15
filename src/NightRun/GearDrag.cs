using System;
using System.Globalization;
using UnityEngine;

namespace NightRun
{






    internal static class GearDrag
    {
        private const string File = "gear_window_pos.txt";

        private static Vector2? _pos;
        private static bool _loaded;
        private static PixelWindow _hooked;
        private static TreeNodeRender _back;


        internal static bool Moved { get { Load(); return _pos.HasValue; } }


        internal static TreeNodeRender Back { get { return _back; } }


        internal static void DevPlace(Vector2? p) { Load(); _pos = p; GearWindow.AfterReset(); }


        internal static Vector2? DevPos { get { Load(); return _pos; } }

        private static void Load()
        {
            if (_loaded) return;
            _loaded = true;
            try
            {
                if (!ModHelper.ModDataFileExists(NightRunMod.Id, File)) return;
                string[] p = (ModHelper.ReadModDataFileText(NightRunMod.Id, File) ?? "").Trim().Split(',');
                float x, y;
                if (p.Length == 2 && float.TryParse(p[0], NumberStyles.Float, CultureInfo.InvariantCulture, out x)
                    && float.TryParse(p[1], NumberStyles.Float, CultureInfo.InvariantCulture, out y))
                {
                    _pos = new Vector2(x, y);
                    ProbeLog.Line("[装备] 读到拖过的装备窗口位置 " + _pos.Value);
                }
            }
            catch (Exception e) { ProbeLog.Line("[装备] 读 " + File + " 失败，装备窗口用默认位置: " + e.GetType().Name + ": " + e.Message); }
        }

        private static void Save()
        {
            string text = _pos.HasValue ? _pos.Value.x.ToString("0.##", CultureInfo.InvariantCulture) + "," + _pos.Value.y.ToString("0.##", CultureInfo.InvariantCulture) : "";
            ProbeLog.Try("存装备窗口位置", () => ModHelper.WriteModDataFileText(NightRunMod.Id, File, text));
        }


        internal static void Reset()
        {
            Load();
            if (!_pos.HasValue) return;
            _pos = null;
            _dirty = false;
            Save();
            ProbeLog.Line("[装备] 装备窗口位置已重置，回到贴背包窗口的摆法");
            GearWindow.AfterReset();
        }


        internal static Vector2 Clamp(Vector2 p, float w, float h)
        {
            RectTransform host = Ui.Host();
            var canvas = host != null ? host.parent as RectTransform : null;
            float cw = canvas != null && canvas.rect.width > 1f ? canvas.rect.width : 959f;
            float ch = BagDock.CanvasH();
            float x = Mathf.Clamp(p.x, 0f, Mathf.Max(0f, cw - w));
            float y = Mathf.Clamp(p.y, -ch + h, 0f);
            if (h > ch) y = 0f;
            return new Vector2(x, y);
        }


        internal static Vector2 Where(float w, float h) { return Clamp(_pos.Value, w, h); }


        internal static void Tick(PixelWindow win)
        {
            if (win == null || win.rectTransform == null) return;
            if (!ReferenceEquals(win, _hooked)) Hook(win);
            if (_back != null && _back.image != null && !_back.image.raycastTarget) _back.image.raycastTarget = true;
        }

        private static void Hook(PixelWindow win)
        {
            _hooked = win;
            _back = null;
            foreach (Transform child in win.rectTransform)
            {
                TreeNodeRender node = child.GetComponent<TreeNodeRender>();
                if (node == null || node.eventHandler == null || node.image == null || node.eventHandler.mouseDragFunc.Count == 0) continue;
                _back = node;
                break;
            }
            if (_back == null) { ProbeLog.Line("!! [装备] 找不到装备窗口的底板，拖不动"); return; }
            var drags = _back.eventHandler.mouseDragFunc;
            var vanilla = drags[0];
            drags[0] = data => { bool used = vanilla(data); ProbeLog.Try("记下装备窗口拖到的位置", () => Dragged(win)); return used; };
            ProbeLog.Line("[装备] 装备窗口放开拖动");
        }

        private static void Dragged(PixelWindow win)
        {
            RectTransform rt = win.rectTransform;
            if (rt == null) return;
            float s = rt.localScale.x;
            Vector2 p = Clamp(rt.anchoredPosition, win.widthPixels * s, win.heightPixels * s);
            if ((rt.anchoredPosition - p).sqrMagnitude > 0.01f) rt.anchoredPosition = p;
            bool first = !_pos.HasValue;
            _pos = p;
            _dirty = true;
            if (first) ProbeLog.Line("[装备] 装备窗口拖过，位置归玩家 " + p);
            GearWindow.Replace();
        }

        private static bool _dirty;


        internal static void SaveIfDirty() { if (!_dirty) return; _dirty = false; Save(); }
    }
}
