using System;
using UnityEngine;

namespace NightRun
{




    internal sealed class DropWatch : MonoBehaviour
    {
        private const float Moved = 12f, Settle = 0.25f, ShakeTime = 0.3f;

        private Func<GameGridInventory> _grid;
        private RectTransform _window;
        private GameItem _held, _check;
        private Vector2 _downAt;
        private float _checkAt;
        private Transform _shaking;
        private Vector3 _home;
        private float _shakeStart;

        public static void Attach(RectTransform window, Func<GameGridInventory> grid)
        {
            if (window == null) return;
            DropWatch w = window.gameObject.AddComponent<DropWatch>();
            w._window = window;
            w._grid = grid;
        }

        private Camera Cam()
        {
            Canvas c = _window.GetComponentInParent<Canvas>();
            return c == null || c.renderMode == RenderMode.ScreenSpaceOverlay ? null : c.worldCamera;
        }

        private static Transform Root(GameItem item)
        {
            GameItemElement el = item as GameItemElement;
            if (el == null || el.rectTransform == null) return null;
            Transform h = el.handler != null ? el.handler.transform : null;
            return h != null && el.rectTransform.IsChildOf(h) ? h : el.rectTransform;
        }

        private GameItem ItemAt(Vector2 screen)
        {
            GameGridInventory grid = _grid();
            if (grid == null || grid.childItems == null) return null;
            int g = UISettings.current != null && UISettings.current.gridSize > 0 ? UISettings.current.gridSize : 16;
            foreach (GameItem it in grid.childItems)
            {
                GameItemElement el = it as GameItemElement;
                GridShape s = it != null ? it.modifiedShape : null;
                Vector2 local;
                if (el == null || el.rectTransform == null || s == null
                    || !RectTransformUtility.ScreenPointToLocalPointInRectangle(el.rectTransform, screen, Cam(), out local)) continue;

                if (local.x >= 0f && local.x < s.globalWidth * g && local.y <= 0f && local.y > -s.globalHeight * g) return it;
            }
            return null;
        }

        private void Update()
        {
            ProbeLog.Try("放不下的检查", Tick);
        }

        private void Tick()
        {
            Vector2 mouse = Input.mousePosition;
            if (Input.GetMouseButtonDown(0)) { _held = ItemAt(mouse); _downAt = mouse; }
            if (Input.GetMouseButtonUp(0) && _held != null)
            {
                if ((mouse - _downAt).magnitude > Moved && !RectTransformUtility.RectangleContainsScreenPoint(_window, mouse, Cam()))
                {
                    _check = _held;
                    _checkAt = Time.unscaledTime + Settle;
                }
                _held = null;
            }
            if (_check != null && Time.unscaledTime >= _checkAt)
            {
                GameItem it = _check;
                _check = null;
                if (it.parentInventory == (GameInventory)_grid()) Failed(it);
            }
            if (_shaking != null)
            {
                float t = (Time.unscaledTime - _shakeStart) / ShakeTime;
                if (t >= 1f) { _shaking.localPosition = _home; _shaking = null; }
                else _shaking.localPosition = _home + new Vector3(Mathf.Round(Mathf.Sin(t * Mathf.PI * 6f) * 3f * (1f - t)), 0f, 0f);
            }
        }

        private void Failed(GameItem item)
        {
            ProbeLog.Line("[箱子] " + item.identifier + " 拖出去没放成");
            NightSfx.Deny();
            if (_shaking != null) _shaking.localPosition = _home;
            _shaking = Root(item);
            if (_shaking == null) return;
            _home = _shaking.localPosition;
            _shakeStart = Time.unscaledTime;
        }

        private void OnDestroy()
        {
            if (_shaking != null) _shaking.localPosition = _home;
        }
    }
}
