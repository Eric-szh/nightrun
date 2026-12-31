using NightRun.Rules;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NightRun
{










    internal static partial class BattleView
    {
        private const float DeniedLife = 0.6f, DeniedShakeTime = 0.3f, DeniedBlink = 0.1f;

        private static string _hintValue = "";


        private static string _hint
        {
            get { return _hintValue; }
            set
            {
                _hintValue = value;
                if (SaysNoAp(value)) NoAp();
            }
        }


        private static bool SaysNoAp(string hint)
        {
            if (string.IsNullOrEmpty(hint)) return false;
            return HasHead(hint, Loc.T("nightrun.battle.ap_need", 0)) || HasHead(hint, Loc.T("nightrun.battle.ap_out_end", ""));
        }

        private static bool HasHead(string hint, string model)
        {
            int colon = model.IndexOfAny(new[] { '：', ':' });
            return colon > 0 && hint.IndexOf(model.Substring(0, colon + 1), System.StringComparison.Ordinal) >= 0;
        }

        private static float _deniedAt = -10f;
        private static bool _deniedLive;
        private static int _deniedCount;

        private static RectTransform ActorBox(System.Collections.Generic.Dictionary<int, RectTransform> boxes)
        {
            RectTransform r;
            return _b != null && _b.Player != null && boxes.TryGetValue(_b.Player.Id, out r) ? r : null;
        }
        private static GameObject _apFlash;
        private static Image _meApFlash;
        private static TextMeshProUGUI _apLabel;


        private static void BuildApFlash(RectTransform root, float x, float y, float w)
        {
            const float h = 24f, inset = 4f;
            RectTransform g = Ui.Rect(root, "apflash", x, y, w, h);
            Ui.Box(g, inset, inset, w - 2f * inset, h - 2f * inset, MachineryStyle.PROGRESS_FILL_DANGER);
            int n = _b.Cfg.ActionPoints;
            for (int i = 1; i < n; i++)
                Ui.Box(g, inset + (w - 2f * inset) * i / n - 1f, inset, 2f, h - 2f * inset, new Color(0f, 0f, 0f, 0.55f));
            Ui.Frame(g, -2f, -2f, w + 4f, h + 4f, 2f, MachineryStyle.PROGRESS_FILL_DANGER);
            _apFlash = g.gameObject;
            _apFlash.SetActive(false);
        }


        private static void NoAp()
        {
            NightSfx.Deny();
            if (_b == null || _b.IsOver || _playing || _hudRoot == null) return;
            if (!_deniedLive || Time.unscaledTime - _deniedAt > 0.05f) _deniedCount++;
            _deniedAt = Time.unscaledTime;
            _deniedLive = true;
            if (_hudRoot.GetComponent<ApDeniedFx>() == null) _hudRoot.gameObject.AddComponent<ApDeniedFx>();
        }


        private static void NoApIfRefused(BattleAction a)
        {
            if (RefusedForAp(a)) NoAp();
        }


        private static bool RefusedForAp(BattleAction a)
        {
            if (_b == null) return false;
            ActionQuote q = PlayScreen.Asked.Quote(Mine(a));
            return q.ShortOfAp;
        }


        private static string RefusedShort(BattleAction a)
        {
            if (_b == null) return null;
            a = Mine(a);
            ActionQuote q = PlayScreen.Asked.Quote(a);
            return q.Allowed ? null : WhyText.Short(q, a);
        }


        private static string RefusedText(BattleAction a, bool orEnd)
        {
            if (_b == null) return null;
            a = Mine(a);
            ActionQuote q = PlayScreen.Asked.Quote(a);
            if (q.Allowed) return null;
            string s = WhyText.Of(q, a);
            return orEnd && q.ShortOfAp ? OrEndTurn(s) : s;
        }


        internal static bool ApDeniedTick()
        {
            if (!_deniedLive) return false;
            float t = Time.unscaledTime - _deniedAt;
#if !NR_RELEASE
            if (_devDeniedHold) t = DeniedShakeTime / 12f;
#endif
            bool done = t >= DeniedLife || _b == null || _b.IsOver || _playing;
            bool on = !done && (int)(t / DeniedBlink) % 2 == 0;
            float x = 0f;
            if (!done && t < DeniedShakeTime)
            {
                float a = t / DeniedShakeTime;
                x = Mathf.Round(Mathf.Sin(a * Mathf.PI * 6f) * _cell * 0.09f * (1f - a));
            }

            if (!_playing)
            {
                RectTransform obj = ActorBox(_uObj), over = ActorBox(_uOver);
                if (obj != null) obj.anchoredPosition = new Vector2(x, 0f);
                if (over != null) over.anchoredPosition = new Vector2(x, 0f);
            }
            if (_apFlash != null) _apFlash.SetActive(on);
            if (_meApFlash != null) _meApFlash.enabled = on && _b.Player == _b.Hero;
            if (_apLabel != null) _apLabel.color = on ? MachineryStyle.PROGRESS_FILL_DANGER : Ui.Ink;
            if (done) _deniedLive = false;
            return !done;
        }


        private static void ResetApDenied()
        {
            _deniedLive = false;
            _deniedCount = 0;
        }

#if !NR_RELEASE
        private static bool _devDeniedHold;

        internal static int DevApDeniedCount { get { return _deniedCount; } }

        internal static bool DevApDeniedLive { get { return _deniedLive; } }

        internal static bool DevApDeniedHold { set { _devDeniedHold = value; if (value) NoAp(); } }

        internal static string DevApDeniedLook
        {
            get
            {
                return "顶栏" + (_apFlash != null && _apFlash.activeSelf ? "红" : "平") + " 头顶" + (_meApFlash != null && _meApFlash.enabled ? "红" : "平")
                    + " 偏" + (ActorBox(_uObj) != null ? ActorBox(_uObj).anchoredPosition.x : 0f).ToString("0");
            }
        }
#endif
    }


    internal class ApDeniedFx : MonoBehaviour
    {
        private void Update()
        {
            bool more = false;
            ProbeLog.Try("行动点不足的抖和闪", () => more = BattleView.ApDeniedTick());
            if (!more) Destroy(this);
        }
    }
}
