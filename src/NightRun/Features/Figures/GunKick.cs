using UnityEngine;

namespace NightRun
{




    internal sealed class GunKick : MonoBehaviour
    {
        private const float Seconds = 0.22f, Kick = 14f, Back = 0.1f;
        private static float _at = -10f, _up, _aim;
        private Quaternion _rest;
        private Vector2 _spot;


        internal static void On(Vector2 way)
        {
            _up = Lift(way);
            _at = Time.unscaledTime;
        }


        internal static void Aim(Vector2? way) { _aim = way != null ? Lift(way.Value) : 0f; }

        private static float Lift(Vector2 way) { return Mathf.Clamp(Mathf.Atan2(-way.y, Mathf.Abs(way.x)) * Mathf.Rad2Deg, -45f, 45f); }


        internal static void Watch(RectTransform layer)
        {
            foreach (RectTransform r in layer.GetComponentsInChildren<RectTransform>())
                if (r.name == "gun" && r.GetComponent<GunKick>() == null) r.gameObject.AddComponent<GunKick>();
        }

        private void Awake() { _rest = transform.localRotation; _spot = ((RectTransform)transform).anchoredPosition; Turn(); }

        private void Update() { Turn(); }

        private void Turn()
        {
            float left = Mathf.Clamp01(1f - (Time.unscaledTime - _at) * BattleView.Speed / Seconds);
            float way = transform.localScale.x < 0f ? -1f : 1f;
            transform.localRotation = _rest * Quaternion.Euler(0f, 0f, (left > 0f ? _up + Kick * left : _aim) * way);
            var rt = (RectTransform)transform;
            rt.anchoredPosition = _spot - new Vector2(rt.rect.width * Back * left * way, 0f);
        }
    }
}
