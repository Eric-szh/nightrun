using System;
using System.Collections.Generic;
using NightRun.Rules;
using TMPro;
using UnityEngine;

namespace NightRun
{

    internal struct ShotDot { internal Vector2 At; internal float Cell, Unit; }


    internal interface IShotPen
    {
        ShotDot At(ShotSpot s);

        ShotSpot Stop(ShotSpot from, ShotSpot end);
        void Line(Vector2 a, Vector2 b, float thick, Color c);

        void Box(Vector2 corner, float size, Color c);
    }





    internal static class ShotArt
    {
        private static readonly Color Hot = new Color(1f, 0.98f, 0.86f, 1f), Yellow = new Color(1f, 0.84f, 0.28f, 1f), Flame = new Color(1f, 0.56f, 0.14f, 1f);




        internal const float TrailFade = 0.14f;


        internal static ShotDot Tip(IShotPen pen, ShotPath p, float t) { return pen.At(ShotSpot.Lerp(p.From, pen.Stop(p.From, p.To), Mathf.Min(1f, t / p.Fly))); }





        internal static bool Bullet(IShotPen pen, ShotPath p, float t, bool heavy = false)
        {
            float fly = p.Fly, k = Mathf.Min(1f, t / fly), fade = Mathf.Clamp01((t - fly) / TrailFade);
            if (p.Nothing || fade >= 1f) return false;
            var trail = new Color(1f, 0.80f, 0.35f, (p.Pellet ? 0.6f : 0.75f) * (1f - fade));
            ShotSpot end = pen.Stop(p.From, p.To);
            ShotDot from = pen.At(p.From), tip = Tip(pen, p, t);
            if (heavy) { Slug(pen, p, t, end, from, tip, 1f - fade); return true; }
            pen.Line(from.At, tip.At, (p.Pellet ? 2f : 3f) * tip.Unit, trail);
            if (t >= fly) return true;

            float len = Mathf.Min(1f, (p.Pellet ? 0.16f : 0.38f) / p.Cells), back = k * (1f - len);
            ShotDot tail = pen.At(ShotSpot.Lerp(p.From, end, back)), head = pen.At(ShotSpot.Lerp(p.From, end, back + len));
            pen.Line(tail.At, head.At, (p.Pellet ? 4f : 6f) * head.Unit, new Color(1f, 0.98f, 0.85f, 1f));
            return true;
        }


        private static void Slug(IShotPen pen, ShotPath p, float t, ShotSpot end, ShotDot from, ShotDot tip, float shown)
        {
            float k = Mathf.Min(1f, t / p.Fly);
            ShotDot back = pen.At(ShotSpot.Lerp(p.From, end, Mathf.Max(0f, k - 0.45f))), mid = pen.At(ShotSpot.Lerp(p.From, end, Mathf.Max(0f, k - 0.18f)));
            pen.Line(back.At, tip.At, 5f * from.Unit, new Color(1f, 0.59f, 0.16f, 0.8f * shown));
            if (t >= p.Fly) return;
            pen.Line(mid.At, tip.At, 7f * from.Unit, Hot);
        }




        private const float FlashFull = 0.10f, FlashCore = 0.04f;
        internal const float FlashTime = FlashFull + FlashCore;

        private static readonly int[,] HotCells = { { 0, 0 }, { 1, 0 }, { 0, 1 }, { 0, -1 }, { 1, 1 }, { 1, -1 } };
        private static readonly int[,] YellowCells = { { -1, 0 }, { 2, 0 }, { 2, 1 }, { 2, -1 }, { 0, 2 }, { 0, -2 }, { 1, 2 }, { 1, -2 }, { 3, 0 } };
        private static readonly int[,] FlameCells = { { 4, 0 }, { 3, 1 }, { 3, -1 } };


        internal const float BigFlash = 1.5f;





        internal static bool Flash(IShotPen pen, ShotSpot from, ShotSpot to, float big, bool atMuzzle, float t)
        {
            if (t >= FlashTime) return false;
            ShotDot a = pen.At(from);
            Vector2 d = pen.At(pen.Stop(from, to)).At - a.At;
            if (d.sqrMagnitude < 1f) return false;
            d.Normalize();
            float px = Block(a.Cell, big);
            Vector2 c = a.At + d * (atMuzzle ? px * 1.5f : a.Cell * 0.55f - px * 4.5f);

            float cx = Mathf.Round(c.x) - Mathf.Floor(px / 2f), cy = Mathf.Round(c.y) - Mathf.Floor(px / 2f);

            int fx = Mathf.Abs(d.x) >= Mathf.Abs(d.y) ? (d.x > 0 ? 1 : -1) : 0, fy = fx == 0 ? (d.y > 0 ? 1 : -1) : 0;
            foreach (KeyValuePair<int[,], Color> part in t < FlashFull ? Whole : Middle)
                for (int k = 0; k < part.Key.GetLength(0); k++)
                {
                    int i = part.Key[k, 0], j = part.Key[k, 1];
                    pen.Box(new Vector2(cx + (i * fx - j * fy) * px, cy + (i * fy + j * fx) * px), px, part.Value);
                }
            return true;
        }

        private static readonly KeyValuePair<int[,], Color>[] Middle = { Part(HotCells, Hot) }, Whole = { Part(FlameCells, Flame), Part(YellowCells, Yellow), Part(HotCells, Hot) };
        private static KeyValuePair<int[,], Color> Part(int[,] cells, Color c) { return new KeyValuePair<int[,], Color>(cells, c); }


        internal static float Block(float cell, float big) { return Mathf.Max(3f, Mathf.Round(cell * 5f / 48f * big)); }


        internal static void Discharge(WeaponSpec gun, Action casing, Action flash)
        {
            casing();
            if (!Quiet(gun)) flash();
        }

        internal static bool Quiet(WeaponSpec gun) { return gun != null && gun.Suppressed > 0; }




        internal static readonly Color[] Fire = { Hot, Yellow, Flame },
            Blood = { new Color32(236, 84, 76, 255), new Color32(196, 40, 48, 255), new Color32(150, 26, 40, 255) },
            Dust = { new Color32(206, 202, 210, 255), new Color32(150, 146, 160, 255), new Color32(112, 108, 124, 255) };

        private const float SplashFly = 0.16f, SplashTail = 0.05f;
        internal const float SplashTime = SplashFly + SplashTail;

        private static readonly float[] Ang = { -70f, -35f, -10f, 15f, 40f, 75f };
        private static readonly float[] Dist = { 0.22f, 0.32f, 0.26f, 0.34f, 0.28f, 0.20f };





        internal static bool Splash(IShotPen pen, Color[] tints, ShotSpot at, ShotSpot from, float t)
        {
            if (t >= SplashTime) return false;
            ShotDot a = pen.At(at);
            Vector2 back = pen.At(from).At - a.At;
            if (back.sqrMagnitude < 1f) back = new Vector2(0f, -1f);
            back.Normalize();
            float px = Block(a.Cell, 1f);
            Vector2 c = new Vector2(Mathf.Round(a.At.x) - px / 2f, Mathf.Round(a.At.y) - px / 2f);
            pen.Box(c, px, tints[0]);
            for (int i = 0; t < SplashFly && i < Ang.Length; i++)
            {
                float r = Ang[i] * Mathf.Deg2Rad;
                Vector2 d = new Vector2(back.x * Mathf.Cos(r) - back.y * Mathf.Sin(r), back.x * Mathf.Sin(r) + back.y * Mathf.Cos(r)), p = c + d * (Dist[i] * a.Cell * t / SplashFly);
                pen.Box(new Vector2(Mathf.Round(p.x), Mathf.Round(p.y)), px, tints[1 + (i & 1)]);
            }
            return true;
        }




        internal const float ShockTime = 0.72f;
        private const float ShockBlink = 0.05f;
        private const int Bolts = 6, Joints = 4;
        private static readonly Color ShockEdge = new Color32(92, 168, 255, 255), ShockCore = new Color32(232, 248, 255, 255);


        internal static bool Shock(IShotPen pen, ShotSpot at, float t)
        {
            if (t >= ShockTime) return false;
            ShotDot a = pen.At(at);
            float px = a.Cell / 48f;
            for (int pass = 0; pass < 2; pass++)
            {
                Color tint = pass == 0 ? ShockEdge : ShockCore;
                float w = pass == 0 ? 2f : 1f, mid = pass == 0 ? 7f : 4f;
                var rnd = new System.Random((int)(t / ShockBlink) * 31 + 7);
                for (int b = 0; b < Bolts; b++)
                {
                    float x = 0f, y = 0f, way = (b + (float)rnd.NextDouble()) * 6.283f / Bolts;
                    for (int j = 0; j < Joints; j++)
                    {
                        float turn = way + ((float)rnd.NextDouble() - 0.5f) * 2.2f;
                        for (int left = rnd.Next(2, 6); left > 0; left--)
                        {
                            x += Mathf.Cos(turn); y += Mathf.Sin(turn);
                            pen.Box(a.At + new Vector2(Mathf.Round(x) - w / 2f, Mathf.Round(y) - w / 2f) * px, w * px, tint);
                        }
                    }
                }
                pen.Box(a.At - new Vector2(mid, mid) * (px / 2f), mid * px, tint);
            }
            return true;
        }




        internal const float ArcRest = 0.35f;


        internal static Vector2 Arc(Vector2 a, Vector2 b, float high, float t, float fly, out float alpha)
        {
            bool air = t < fly;
            float past = t - fly, k = air ? t / fly : Mathf.Clamp01(past / 0.15f);
            alpha = Mathf.Clamp01(1f - (past - 0.15f) / 0.2f);
            return (air ? Vector2.Lerp(a, b, k) : b) - new Vector2(0f, Mathf.Sin(k * Mathf.PI) * high * (air ? 1f : 0.125f));
        }




        internal const float FloatLife = 0.75f;

        internal static float FloatUp(float t) { float k = 1f - Mathf.Clamp01(t / FloatLife); return 1f - k * k; }
        internal static float FloatAlpha(float t) { return Mathf.Clamp01((1f - t / FloatLife) / 0.4f); }

        internal static float FloatSize(float cell, float big) { return Mathf.Round(Mathf.Max(16f, cell * 0.30f) * big); }




        internal static void FloatEdge(TextMeshProUGUI t)
        {
            if (_floatFont == null) MakeFloatFont();
            t.font = _floatFont;
            t.fontSharedMaterial = _floatFont.material;
            t.fontSize *= 1.1f;
        }

        private static TMP_FontAsset _floatFont;


        private static void MakeFloatFont()
        {
            FontLoader fonts = FontLoader.Instance;
            _floatFont = UnityEngine.Object.Instantiate(fonts.tektur);
            _floatFont.fallbackFontAssetTable = new List<TMP_FontAsset> { fonts.lubrifont, Ui.Font };
            var edge = new Material(fonts.tektur.material);
            edge.EnableKeyword("OUTLINE_ON");

            edge.SetFloat(ShaderUtilities.ID_FaceDilate, 0.45f);
            edge.SetFloat(ShaderUtilities.ID_OutlineWidth, 0.3f);
            edge.SetColor(ShaderUtilities.ID_OutlineColor, new Color32(10, 8, 12, 255));
            ShaderUtilities.UpdateShaderRatios(edge);
            _floatFont.material = edge;
        }


        internal const float RedTime = 0.22f;

        internal const float CritWhite = 0.06f;

        internal static Color Red(Color was, float t, float white)
        {
            Color c = t < white ? Color.white : Color.Lerp(new Color(1f, 0.35f, 0.30f), was, (t - white) / RedTime);
            c.a = was.a;
            return c;
        }
    }
}
