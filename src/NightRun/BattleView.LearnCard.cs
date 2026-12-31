using System.Collections.Generic;
using NightRun.Rules;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NightRun
{
    internal static partial class BattleView
    {




        private static float _chipsBottom;
        private static RectTransform _cardRoot;
        private static float _cardH;
        private static bool _cardHint;
        private static HoldBar _cardBar;
        private const float CardHeadH = 32f, CardPonderH = 26f;





        private static string CardRows(string raw)
        {
            string[] lines = raw.Split('\n');
            for (int i = 0; i < lines.Length; i++)
            {
                string l = lines[i];
                int at = l.IndexOf('：');
                if (at < 0) at = l.IndexOf(": ");
                if (at <= 0 || at > 64) continue;
                lines[i] = "<color=" + TipBlue + ">" + l.Substring(0, at) + "</color>" + l.Substring(at);
            }
            return TipBox.NoBreak(string.Join("\n", lines));
        }


        private static string CardBody(string id)
        {
            string s = Learn.Body(id, _b.Cfg);
            return id == "ops" ? CardRows(s) : TipBox.NoBreak(s);
        }


        internal static string BasicsText(RulesConfig c)
        {
            return Loc.T("nightrun.battle.help", KeyBinds.Name(KeyBinds.EndTurn), Battle.OtherAp(c), Battle.EngagedMoveAp(c), Battle.AttackAp(c),
                Battle.PistolShotAp(c), Battle.RifleSingleAp(c), Battle.OtherAp(c), Battle.OtherAp(c), Battle.EatCostWith(default(FoodFx), c));
        }





        private static void DrawCard()
        {
            if (_cardRoot == null) return;
            Clear(_cardRoot);
            _cardH = 0f;
            _cardBar = default(HoldBar);
            _cardHint = false;
            string id = Learn.Showing;
            if (id != null && _b != null)
            {
                float top = _chipsBottom, w = InfoW - 20f;
                string s = CardBody(id);
                TextMeshProUGUI body = Ui.Text(_cardRoot, 10f, top + CardHeadH + 8f, w, 600f, 14f, TextAlignmentOptions.TopLeft, Ui.Ink, s);
                body.paragraphSpacing = 10f;
                float th = Mathf.Ceil(body.GetPreferredValues(s, w, 0f).y);
                body.rectTransform.sizeDelta = new Vector2(w, th + 4f);
                bool ponder = PonderHold.Offers(Learn.PondersOf(id));
                float h = CardHeadH + 8f + th + 10f + (ponder ? CardPonderH : 0f);
                Ui.Box(_cardRoot, 0f, top, InfoW, h, Ui.Panel);
                Ui.Box(_cardRoot, 0f, top, InfoW, CardHeadH, Ui.PanelLight);
                Ui.Text(_cardRoot, 10f, top + 2f, InfoW - 54f, CardHeadH - 4f, 15f, TextAlignmentOptions.Left, Ui.Cyan, Learn.Title(id));
                if (ponder)
                {
                    Ui.Text(_cardRoot, 10f, top + h - CardPonderH - 4f, w, 22f, 14f, TextAlignmentOptions.Left, Ui.Dim, PonderHold.Hint);
                    _cardBar = new HoldBar(_cardRoot, 0f, top + h, InfoW);
                    _cardHint = true;
                }
                Ui.Frame(_cardRoot, 0f, top, InfoW, h, 2f, Ui.Cyan);
                Ui.Button(_cardRoot, InfoW - 32f, top + 4f, 24f, 24f, "×", 15f, CloseCard);
                body.rectTransform.SetAsLastSibling();
                _cardH = h;
            }
            float logTop = _chipsBottom + (_cardH > 0f ? _cardH + 8f : 0f);
            SideCol.MoveLog(_logBox, _logHead, _logText, logTop, InfoW, InfoH);
            UpdateLogText();
        }


        internal static string PonderCard { get { return IsOpen && !_b.IsOver && _cardRoot != null && Learn.Showing != null ? Learn.Showing : null; } }


        internal static void CardPonderBar(float fill) { _cardBar.Set(fill); }

        private static void CloseCard()
        {
            Learn.Close();
            DrawCard();
        }


        private static void LearnTick()
        {
            if (_b == null || _cardRoot == null || _playing || _b.IsOver) return;
            string id = Learn.Pick(_b);
            if (id == null) return;
            Learn.Show(id);
            DrawCard();
        }


        internal static string DevCardNote()
        {
            string head = _logHead != null ? Mathf.Round(-_logHead.rectTransform.anchoredPosition.y).ToString() : "?";
            return Learn.Showing == null ? "无卡片，记录标题 y " + head
                : "卡片 " + Learn.Showing + "，顶 y " + Mathf.Round(_chipsBottom) + " 高 " + Mathf.Round(_cardH) + "，思索行=" + _cardHint + "，记录标题 y " + head;
        }


        internal static bool DevLogSpills { get { return _logHead != null && _logHead.gameObject.activeSelf && -_logHead.rectTransform.anchoredPosition.y + 24f > InfoH; } }


        internal static void DevCloseCard() { CloseCard(); }
    }
}
