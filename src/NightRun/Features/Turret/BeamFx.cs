using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace NightRun
{





    internal class BeamFx : MonoBehaviour
    {

        internal const float Charge = 0.35f, Hold = 0.95f, Off = 1.10f, End = 1.70f;

        private const float Wide = 0.27f, Narrow = 0.23f;

        private static readonly Color Hot = Rgb(255, 238, 218, 255), Red = Rgb(255, 74, 60, 235), Dark = Rgb(168, 26, 44, 150), Streak = Rgb(255, 150, 120, 255), Mote = Rgb(255, 160, 130, 255);
        private static readonly Color[] Fire = { Hot, Rgb(255, 214, 72, 255), Rgb(255, 143, 36, 255), Red };
        private static readonly Color[] Ember = { Rgb(255, 170, 90, 255), Rgb(232, 70, 48, 255), Rgb(140, 32, 44, 220) };


        private readonly List<Image> _bars = new List<Image>(), _blocks = new List<Image>();
        private int _bar, _block;
        private Vector2 _from, _dir, _side;
        private Vector2[] _hits;
        private float _len, _cell, _px, _turn, _t, _rate = 1f;

#if !NR_RELEASE

        internal static int DevLive, DevShown, DevPieces, DevCut;
        internal static double DevMs;
#endif


        internal static float Spawn(RectTransform layer, Vector2 from, Vector2 to, List<Vector2> hits, float cell)
        {
            float far = Vector2.Distance(from, to);
            if (layer == null || far < 1f) return 0f;
            BeamFx f = Ui.Rect(layer, "nightrun_beam", 0f, 0f, 1f, 1f).gameObject.AddComponent<BeamFx>();
            f._dir = (to - from) / far;
            f._side = new Vector2(-f._dir.y, f._dir.x);
            f._turn = -Mathf.Atan2(f._dir.y, f._dir.x) * Mathf.Rad2Deg;
            f._from = from + f._dir * (cell * 0.30f);
            f._len = far + cell * 0.05f;
            f._cell = cell;
            f._px = Mathf.Max(2f, Mathf.Round(cell / 48f * 3f));
            f._hits = hits.ToArray();
            for (int i = 0; i < 9; i++) f._bars.Add(f.New(new Vector2(0f, 0.5f)));
            f.Draw();
            return Charge;
        }

        private Image New(Vector2 pivot)
        {
            Image img = Ui.Box(transform, 0f, 0f, 1f, 1f, Color.clear);
            img.rectTransform.pivot = pivot;
            img.enabled = false;
            return img;
        }

        private void Update()
        {

            _rate = Mathf.Max(_rate, BattleView.Speed);
            _t += Time.unscaledDeltaTime * (BattleView.Speed > 0f ? _rate : 0f);
            if (_t >= End) { Destroy(gameObject); return; }
            Draw();
        }

        private void Draw()
        {
#if !NR_RELEASE
            long t0 = System.Diagnostics.Stopwatch.GetTimestamp();
#endif
            _bar = _block = 0;
            if (_t < Charge) Load(_t / Charge);
            else if (_t < Off) Fired();
            if (_t >= Hold) Embers();
            for (int i = _bar; i < _bars.Count; i++) if (_bars[i].enabled) _bars[i].enabled = false;
            for (int i = _block; i < _blocks.Count; i++) if (_blocks[i].enabled) _blocks[i].enabled = false;
#if !NR_RELEASE
            DevPieces = Mathf.Max(DevPieces, _bar + _block);
            DevMs = System.Math.Max(DevMs, (System.Diagnostics.Stopwatch.GetTimestamp() - t0) * 1000.0 / System.Diagnostics.Stopwatch.Frequency);
#endif
        }


        private void Load(float k)
        {
            if ((int)(_t * 24f) % 2 == 0) Bar(0f, _len, _px * 0.5f, new Color(Red.r, Red.g, Red.b, 0.35f + 0.43f * k));
            for (int i = 0; i < 10; i++)
            {
                float ph = Mathf.Repeat(k * 1.7f + Dice(i, 1), 1f), a = Dice(i, 2) * Mathf.PI * 2f;
                Block(_from + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (_cell * 0.62f * (1f - ph)), ph < 0.5f ? 1f : 1.7f, ph > 0.5f ? Mote : Red);
            }
            int n = 1 + (int)(k * 2.99f);
            Block(_from, n + 2, Red);
            Block(_from, n, Hot);
        }


        private void Fired()
        {
            int f = (int)(_t * 24f);
            bool full = _t < Hold;
            float k = full ? 1f : _t < Hold + 0.05f ? 0.55f : _t < Hold + 0.10f ? 0.28f : 0.12f, w = _cell * (f % 2 == 1 ? Wide : Narrow) * k;
            Bar(0f, _len, w, Dark);
            Bar(0f, _len, w * 0.62f, Red);
            Bar(0f, _len, w * 0.26f, Hot);
            if (!full) return;
            for (int i = 0; i < 9; i++)
            {
                float a = Mathf.Repeat(_t * _cell * 26f + i * _len / 9f, _len);
                if (i % 3 != 0) Bar(a, Mathf.Min(_len, a + _cell * 0.28f), w * 0.12f, Streak);
                Block(On(Dice(f, i) * _len, (Dice(f, i + 20) < 0.5f ? -0.62f : 0.62f) * w), 1f, Red);
            }
            Block(_from, f % 2 == 1 ? 5f : 4f, Red);
            Block(_from, 3f, Hot);
            for (int i = 0; i < _hits.Length; i++) Burst(_hits[i], i + 1, 14, 1.25f);
            Burst(On(_len, 0f), 0, 10, 1.1f);
        }

        private void Burst(Vector2 at, int seed, int n, float spread)
        {
            float back = Mathf.Atan2(-_dir.y, -_dir.x);
            for (int i = 0; i < n; i++)
            {
                int s = 100 * (seed + 1) + i;
                float ph = Mathf.Repeat(_t * 3.2f + Dice(s, 3), 1f), a = back + Mathf.Lerp(-1.25f, 1.25f, Dice(s, 4));
                float far = _cell * (0.12f + 0.42f * spread * Mathf.Lerp(0.6f, 1.1f, Dice(s, 5)) * ph);
                Block(at + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * far, ph < 0.35f ? 2f : 1.3f, Fire[(int)(ph * Fire.Length)]);
            }
        }


        private void Embers()
        {
            for (int i = 0; i < 34; i++)
            {
                float q = (_t - Hold) / Mathf.Lerp(0.25f, End - Hold, Dice(i, 6));
                if (q >= 1f) continue;
                Vector2 p = On(Dice(i, 7) * _len, Mathf.Lerp(-0.13f, 0.13f, Dice(i, 8)) * _cell);
                Block(p - new Vector2(0f, q * _cell * 0.10f), q < 0.5f ? 1.4f : 1f, Ember[(int)(q * 3f)]);
            }
        }



        private Vector2 On(float along, float aside) { return _from + _dir * along + _side * aside; }


        private void Bar(float a, float b, float w, Color c)
        {
            Image img = _bars[_bar++];
            RectTransform rt = img.rectTransform;
            Vector2 p = On(a, 0f);
            rt.anchoredPosition = new Vector2(p.x, -p.y);
            rt.sizeDelta = new Vector2(b - a, Mathf.Max(1f, w));
            rt.localRotation = Quaternion.Euler(0f, 0f, _turn);
            Show(img, c);
        }


        private void Block(Vector2 at, float n, Color c)
        {
            if (_block == _blocks.Count) _blocks.Add(New(new Vector2(0f, 1f)));
            Image img = _blocks[_block++];
            float s = Mathf.Round(_px * n);
            img.rectTransform.anchoredPosition = new Vector2(Mathf.Round(at.x - s / 2f), -Mathf.Round(at.y - s / 2f));
            img.rectTransform.sizeDelta = new Vector2(s, s);
            Show(img, c);
        }

        private static void Show(Image img, Color c)
        {
            img.color = c;
            if (!img.enabled) img.enabled = true;
        }


        private static float Dice(int a, int b) { return Mathf.Min(0.9999f, Mathf.Repeat(Mathf.Sin(a * 12.9898f + b * 78.233f) * 43758.55f, 1f)); }

        private static Color Rgb(int r, int g, int b, int a) { return new Color(r / 255f, g / 255f, b / 255f, a / 255f); }

#if !NR_RELEASE
        private void Awake() { DevLive++; DevShown++; DevPieces = 0; DevMs = 0; }
        private void OnDestroy() { DevLive--; if (_t < End) DevCut++; }
#endif
    }
}
