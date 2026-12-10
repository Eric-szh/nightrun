using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace NightRun
{












    internal static class BagDrag
    {
        private static Vector2? _pos;
        private static PixelWindow _hooked;
        private static TreeNodeRender _back;


        public static bool Moved { get { return _pos.HasValue && Active; } }

        private static bool Active { get { return BagDock.Night && !BagDock.Split && !GearWindow.ForeignBag; } }


        internal static TreeNodeRender Back { get { return _back; } }


        internal static void Reset()
        {
            if (!_pos.HasValue) return;
            _pos = null;
            GearWindow.BagPlacedByPlayer();
            if (EmporiumEntry.Instance != null) EmporiumEntry.Instance.Validate(true);
        }


        public static float HomeX(PixelWindow bag)
        {
            RectTransform host = Ui.Host();
            var canvas = host != null ? host.parent as RectTransform : null;
            float w = canvas != null && canvas.rect.width > 1f ? canvas.rect.width : 959f;
            return (int)w / 2.1f - bag.widthPixels / 2;
        }


        public static float HomeY(PixelWindow bag, float scale)
        {
            return -((int)BagDock.CanvasH() - bag.heightPixels * scale);
        }


        public static void Tick()
        {
            if (!Active) return;
            PixelWindow bag = BagDock.Bag;
            if (bag == null || bag.rectTransform == null) return;
            if (!ReferenceEquals(bag, _hooked)) Hook(bag);
            if (_back != null && !_back.image.raycastTarget) _back.image.raycastTarget = true;
            Apply(bag);
        }


        public static void Apply(PixelWindow bag)
        {
            if (!Moved || bag == null || bag.rectTransform == null) return;
            RectTransform rt = bag.rectTransform;
            if ((rt.anchoredPosition - _pos.Value).sqrMagnitude < 0.01f) return;
            rt.anchoredPosition = _pos.Value;
            bag.FixBounds();
            _pos = rt.anchoredPosition;
            GearWindow.BagPlacedByPlayer();
        }


        public static void End()
        {
            if (_back == null || _back.image == null) return;
            _back.image.raycastTarget = false;
            if (_pos.HasValue && EmporiumEntry.Instance != null) EmporiumEntry.Instance.Validate(true);
        }

        private static void Hook(PixelWindow bag)
        {
            _hooked = bag;
            _back = null;


            foreach (Transform child in bag.rectTransform)
            {
                TreeNodeRender node = child.GetComponent<TreeNodeRender>();
                if (node == null || node.eventHandler == null || node.image == null || node.eventHandler.mouseDragFunc.Count == 0) continue;
                _back = node;
                break;
            }
            if (_back == null) { ProbeLog.Line("!! [背包] 找不到外出窗口的底板，夜行里拖不动"); return; }

            string freed = "[背包] 外出窗口放开拖动：底板图 " + (_back.image.sprite != null ? _back.image.sprite.name : "无") + "，Image " + (_back.image.enabled ? "开" : "关");
            if (LogDedupe.Changed("背包放开拖动", freed)) ProbeLog.Line(freed);

            var drags = _back.eventHandler.mouseDragFunc;
            var vanilla = drags[0];
            drags[0] = data => { bool used = vanilla(data); ProbeLog.Try("记下背包窗口拖到的位置", () => Dragged(bag)); return used; };
        }

        private static void Dragged(PixelWindow bag)
        {
            if (!Active || bag.rectTransform == null) return;
            _pos = bag.rectTransform.anchoredPosition;
            GearWindow.BagPlacedByPlayer();
            GearWindow.Replace();
            TrashWindow.Follow();
        }
    }
}
