using System.Collections.Generic;
using NightRun.Rules;
using UnityEngine;

namespace NightRun
{
    internal static partial class BattleView
    {




        private static void BuildLinks(RectTransform layer)
        {
            layer.gameObject.AddComponent<LinkThreads>().Begin(layer, _cell / 48f);
        }


        internal static void LinkEnds(List<Vector2> ends)
        {
            ends.Clear();
            if (_b == null) return;
            foreach (KeyValuePair<Unit, Unit> p in LinkedState.Pairs(_b))
            {
                ends.Add(CaneBody(p.Key.Id));
                ends.Add(CaneBody(p.Value.Id));
            }
        }
    }





    internal class LinkThreads : MonoBehaviour
    {
        private const float Turn = 16f, Wide = 3f, Speed = 0.5f, Inset = 4f;
        private static readonly Color32 Rim = new Color32(0x29, 0x22, 0x34, 255), Red = new Color32(0xb0, 0x3a, 0x3c, 255), Gold = new Color32(0xe0, 0xb4, 0x4c, 255);
        private readonly List<Vector2> _ends = new List<Vector2>();
        private PixelQuads _px;
        private bool _drawn;

        internal static int DevLines;

        internal void Begin(RectTransform layer, float unit)
        {
            _px = layer.gameObject.AddComponent<PixelQuads>();
            _px.raycastTarget = false;
            _px.Unit = unit;
        }


        private void LateUpdate()
        {
            BattleView.LinkEnds(_ends);
            DevLines = _ends.Count / 2;
            if (_ends.Count == 0 && !_drawn) return;
            _px.Wipe();
            _drawn = _ends.Count > 0;
            for (int i = 0; i < _ends.Count; i += 2) Thread(_ends[i], _ends[i + 1]);
        }

        private void Thread(Vector2 a, Vector2 z)
        {
            float len = (z - a).magnitude - 2f * Inset;
            if (len < 2f) return;
            Vector2 on = (z - a).normalized, side = new Vector2(-on.y, on.x);
            a += on * Inset;
            float spin = Time.unscaledTime * Speed * 2f * Mathf.PI;
            for (float d = 0f; d <= len; d += 1f)
            {
                float k = d / Turn * 2f * Mathf.PI - spin;
                float off = Mathf.Sin(k) * Wide;
                bool redOver = Mathf.Cos(k) > 0f;
                Vector2 p = a + on * d;
                Dot(p + side * (redOver ? -off : off), redOver ? Gold : Red, false);
                Dot(p + side * (redOver ? off : -off), redOver ? Red : Gold, true);
            }
        }

        private void Dot(Vector2 p, Color32 c, bool over)
        {
            float x = Mathf.Round(p.x) - 1f, y = Mathf.Round(p.y) - 1f;
            if (over) _px.Put(x, y + 2f, 2f, 1f, Rim);
            _px.Put(x, y, 2f, 2f, c);
        }
    }
}
