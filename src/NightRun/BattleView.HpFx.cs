using System;
using System.Collections.Generic;
using NightRun.Rules;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NightRun
{






    internal static partial class BattleView
    {
        private const float HpHold = 0.4f, HpShrink = 0.2f;


        private static readonly Dictionary<int, KeyValuePair<int, int>> _hpAim = new Dictionary<int, KeyValuePair<int, int>>();


        private sealed class HpWas { public int Hp, From; public float Since; }
        private static readonly Dictionary<int, HpWas> _hpWas = new Dictionary<int, HpWas>();
        private static Battle _hpWasIn;

        private static float GhostOf(HpWas w)
        {
            float k = ((Time.unscaledTime - w.Since) * Speed - HpHold) / HpShrink;
            return Mathf.Lerp(w.From, w.Hp, Mathf.Clamp01(k));
        }

        private static void HpNote(int id, int hp)
        {
            if (!ReferenceEquals(_hpWasIn, PlayScreen.Truth)) { _hpWasIn = PlayScreen.Truth; _hpWas.Clear(); }
            HpWas w;
            if (!_hpWas.TryGetValue(id, out w)) { _hpWas[id] = new HpWas { Hp = hp, From = hp }; return; }
            if (hp < w.Hp) { w.From = Mathf.CeilToInt(Mathf.Max(GhostOf(w), w.Hp)); w.Since = Time.unscaledTime; }
            else if (hp > w.Hp) w.From = hp;
            w.Hp = hp;
        }


        private static void DrawFallingBar(RectTransform layer, Unit u, float px, float py)
        {
            HpWas w;
            if (!_hpWas.TryGetValue(u.Id, out w) || w.Hp <= Mathf.Max(0, ShownHp(u)) && GhostOf(w) <= w.Hp) return;
            RectTransform own = Ui.Rect(layer, "falling_bar", 0f, 0f, CanvasW, CanvasH);
            HeadRow.Box b = StackOf(u, px, py, true, false, false).Bar;
            HpUi a = DrawHpBar(own, u, new HeadRow.Box(b.X, b.Y - b.H, b.W, b.H));
            a.Fx.Gone = own.gameObject;
        }




        private static void HpAim(BattleAction a, params int[] aimed)
        {
            _hpAsk += () => HpAimTell(a, aimed);
            NextFrame(HpAimAsked);
        }

        private static Action _hpAsk;
        private static readonly Action HpAimAsked = HpAimDue;

        private static void HpAimDue()
        {
            Action ask = _hpAsk;
            _hpAsk = null;
            if (ask != null && _b != null) ask();
        }

        private static void HpAimClear() { _hpAim.Clear(); _hpAsk = null; }

        private static void HpAimTell(BattleAction a, int[] aimed)
        {
            ActionForecast f = PlayScreen.Asked.Forecast(Mine(a));
            foreach (HitForecast h in f.Hits)
            {
                if (h.SameBullet || Array.IndexOf(aimed, h.OnId) < 0 && (Array.IndexOf(aimed, h.ForId) < 0 || h.First < 0)) continue;
                int lost = h.InRow;
                if (h.ByPellets != null)
                {
                    double avg = 0;
                    for (int k = 1; k < h.ByPellets.Length; k++) avg += h.PelletOdds[k] * h.ByPellets[k].ToHp;
                    lost = (int)Math.Round(avg, MidpointRounding.AwayFromZero);
                }
                HpAimAdd(h.OnId, lost);
            }
        }




        private static void HpAimFan(ShotPreview v, Pos aim)
        {
            foreach (FanHit f in v.Fan) HpAimAdd(f.ShieldId > 0 ? f.ShieldId : f.UnitId, f.Pos == aim && v.Sneak ? v.SneakDamage : f.AvgDamage);
        }

        private static void HpAimAdd(int id, int lost)
        {
            if (lost <= 0) return;
            KeyValuePair<int, int> had;
            _hpAim[id] = _hpAim.TryGetValue(id, out had) ? new KeyValuePair<int, int>(had.Key, had.Value + lost) : new KeyValuePair<int, int>(lost, lost);
        }

        private static readonly Color HdLit = new Color(0.91f, 0.59f, 0.54f);
        private static readonly Color HdMostA = new Color(0.59f, 0.22f, 0.23f), HdMostB = new Color(0.69f, 0.24f, 0.235f);


        private sealed class HpFx : MonoBehaviour
        {
            public int Id, Hp;
            public float X, Full, One;
            public Image Ghost, Most, Lost;
            public TextMeshProUGUI Num;
            public RectTransform Over;
            public HeadRow.Box Box;

            public GameObject Gone;
            private RectTransform _down;
            private int _wrote = -1;

            private float At(float hp) { return Mathf.Min(Full, Mathf.Max(0f, hp) * One); }

            private void Span(Image img, float from, float to, Color color)
            {
                RectTransform rt = img.rectTransform;
                rt.anchoredPosition = new Vector2(X + At(from), rt.anchoredPosition.y);
                SetW(img, At(to) - At(from));
                img.color = color;
            }

            public void Tick()
            {
                HpWas w;
                float ghost = _hpWas.TryGetValue(Id, out w) ? GhostOf(w) : Hp;
                if (Gone != null && ghost <= Hp) { Destroy(Gone); return; }
                Span(Ghost, Hp, ghost, HdWhite);
                KeyValuePair<int, int> aim;
                bool aimed = _hpAim.TryGetValue(Id, out aim) && Hp > 0;
                bool on = Time.unscaledTime % 0.74f < 0.42f;
                int first = aimed ? aim.Key : 0, all = aimed ? aim.Value : 0;
                Span(Most, Hp - all, Hp - first, on ? HdMostA : HdMostB);
                Span(Lost, Hp - first, Hp, on ? HdWhite : HdLit);
                int num = aimed && on ? Mathf.Max(0, Hp - first) : Hp;
                if (num != _wrote) Num.text = (_wrote = num).ToString();
                bool down = aimed && first >= Hp;
                if (down && _down == null) _down = DownMark();
                if (_down != null) _down.gameObject.SetActive(down && on);
            }


            private RectTransform DownMark()
            {
                RectTransform r = Ui.Rect(Over, "down", 0f, 0f, CanvasW, CanvasH);
                float k = HdK, e = Mathf.Max(1.5f * k, 1.02f / HdPx(Over));
                Ui.Frame(r, X - e, Box.Y + 4f * k - e, Full + 2f * e, 10f * k + 2f * e, e, HdWhite);
                string word = Loc.T("nightrun.battle.hp_down");
                float tw = Ui.TextW(word, 14f * k) + 8f * k, tx = Box.X + Box.W + 2f * k;
                Ui.Box(r, tx, Box.Y, tw, Box.H, HdPlate);
                Ui.Frame(r, tx, Box.Y, tw, Box.H, e * 0.7f, HdWhite);
                HdText(r, tx, Box.Y, tw, Box.H, 14f * k, TextAlignmentOptions.Center, HdWhite, word);
                return r;
            }


            public void Set(int hp, float one)
            {
                Hp = hp;
                One = one;
                _wrote = -1;
                Tick();
            }

            private void Update() { Tick(); }
        }
    }
}
