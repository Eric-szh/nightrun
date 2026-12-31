using System;
using System.Collections.Generic;
using NightRun.Rules;
using UnityEngine;
using UnityEngine.UI;

namespace NightRun
{




    internal static partial class BattleView
    {
        private static ShadeBoard _shade;

        private static void BuildShade(RectTransform layer, Grid g)
        {
            _shade = layer.gameObject.AddComponent<ShadeBoard>();
            _shade.Begin(_ox, _oy, _cell, g.W, g.H, Framed, ShadeRays);
            _shade.Hidden = (x, y, kind) => _strike != null && _strike.Hides(FootCell(x, y), kind == ShadeKind.Thing);
            _shining = InUpper ? UpperGlows() : null;
        }

        private const float FootLow = 8f;

        private static Pos FootCell(float ax, float ay) { return new Pos(Mathf.FloorToInt(ax / UpT), Mathf.FloorToInt((ay - FootLow) / UpT)); }

        private static void ShadeUnder(Image image, ShadeKind kind) { _shade.Add(image, kind); }


        private static void ShadeAt(RectTransform layer, ShadeKind kind, int at = -1)
        {
            ShadeUnder(layer.GetChild(at < 0 ? layer.childCount - 1 : at).GetComponent<Image>(), kind);
        }


        internal static void ShadedStand(RectTransform layer, float px, float py, float cell, Action draw)
        {
            var board = Ui.Rect(layer, "shade", 0f, 0f, 1f, 1f).gameObject.AddComponent<ShadeBoard>();
            board.Begin(px, py, cell, 1, 1, Framed, (x, y, kind, into) => 0);
            int at = layer.childCount;
            draw();
            board.Add(layer.GetChild(at).GetComponent<Image>(), ShadeKind.Body);
        }


        private static bool Standing(string key, float px, float py, Color? tint = null)
        {
            if (!Sprite(_objectLayer, key, px, py, false, 1f, tint)) return false;
            ShadeAt(_objectLayer, ShadeKind.Thing);
            return true;
        }

        private static readonly List<Shining> _near = new List<Shining>();


        private static int ShadeRays(float ax, float ay, ShadeKind kind, ShadeRay[] into)
        {
            if (_b == null) return 0;
            Pos? own = null;
            if (kind == ShadeKind.Thing) { own = FootCell(ax, ay); ay -= FootLow; }
            LightsOn(ax, ay, own, _near);
            int count = 0;
            foreach (Shining s in _near)
            {
                var r = new ShadeRay
                {
                    Dir = s.Away.normalized, Long = 0.55f + 0.45f * Mathf.Min(1f, s.Far),
                    Dark = s.Far < 0.75f ? 0.62f : s.Far < 0.98f ? 0.50f : 0.34f,
                };
                int i = count < into.Length ? count++ : into[1].Dark < r.Dark ? 1 : -1;
                if (i < 0) continue;
                into[i] = r;
                if (i == 1 && into[1].Dark > into[0].Dark) { into[1] = into[0]; into[0] = r; }
            }
            return count;
        }
    }
}
