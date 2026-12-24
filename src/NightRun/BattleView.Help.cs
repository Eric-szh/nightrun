using System;
using System.Collections.Generic;
using NightRun.Rules;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

using EventType = NightRun.Rules.EventType;

namespace NightRun
{
    internal static partial class BattleView
    {




        private static int _helpTab;
        internal const int NotesTab = 3;
        internal const int GunsTab = 4;
        private static string _noteOpen;
        private static float _chipsBottom;
        private static RectTransform _cardRoot;
        private static float _cardH;
        private static bool _helpFits = true;
        private static float _helpContentBottom;
        private const float HelpTabH = 28f, HelpPad = 8f, HelpSize = 15f, HelpMinSize = 12f, HelpPara = 10f, HelpTightLine = -8f, CardHeadH = 32f;





        private static string HelpRows(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return "";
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


        private static TextMeshProUGUI HelpText(RectTransform parent, float x, float y, float w, string s, float size, out float h, float line = 0f)
        {
            TextMeshProUGUI t = Ui.Text(parent, x, y, w, 600f, size, TextAlignmentOptions.TopLeft, Ui.Ink, s);
            t.paragraphSpacing = HelpPara;
            t.lineSpacing = line;
            h = Mathf.Ceil(t.GetPreferredValues(s, w, 0f).y);
            t.rectTransform.sizeDelta = new Vector2(w, h + 4f);
            return t;
        }


        private static string VisionHelp()
        {
            string s = Loc.T("nightrun.battle.help_vision", KeyBinds.Name(KeyBinds.Intents));
            RulesConfig c = _b != null ? _b.Cfg : null;
            if (c != null && c.Stealth)
                s += "\n" + Loc.T("nightrun.battle.help_vision_alert", c.AlertSuspectAt, c.AlertBarMax, c.AlertCalmRadius, c.AlertSoftDecay, Battle.SneakMul(c));
            return s;
        }





        private static void BuildHelp() { BuildHelp(_chipsBottom); }






        private static void BuildHelp(float top, float size = HelpSize, float line = 0f)
        {
            if (_helpBox == null) return;
            Clear(_helpBox);
            _helpBox.gameObject.SetActive(_showHelp);
            _info = null;
            if (!_showHelp) return;
            float h = InfoH - top;
            Ui.Box(_helpBox, 0f, top, InfoW, h, Ui.PanelLight);
            Ui.Frame(_helpBox, 0f, top, InfoW, h, 2f, Ui.Cyan);

            string[] names = { Loc.T("nightrun.battle.help_ops_title"), Loc.T("nightrun.battle.help_vision_title"), Loc.T("nightrun.battle.help_intents_title"), Loc.T("nightrun.learn.tab_notes"), Loc.T("nightrun.battle.help_guns_title") };
            const float gap = 6f;
            float tw = (InfoW - 2f * HelpPad - (names.Length - 1) * gap) / names.Length;
            for (int i = 0; i < names.Length; i++)
            {
                int k = i;
                UiButton b = Ui.Button(_helpBox, HelpPad + i * (tw + gap), top + HelpPad, tw, HelpTabH, names[i], HelpSize, () => { _helpTab = k; BuildHelp(); });

                b.Label.enableWordWrapping = false;
                b.Label.enableAutoSizing = true;
                b.Label.fontSizeMin = 10f;
                b.Label.fontSizeMax = HelpSize;
                b.Set(null, true, i == _helpTab);
            }
            float y = top + HelpPad + HelpTabH + 12f;
            float w = InfoW - 20f;
            float closeY = InfoH - 30f;
            float textH;
            if (_helpTab != NotesTab)
            {
                string body = _helpTab == 0 ? BasicsHelp() : _helpTab == 1 ? VisionHelp() : _helpTab == GunsTab ? GunsHelp() : IntentHelp();
                _info = HelpText(_helpBox, 10f, y, w, HelpRows(body), size, out textH, line);
                _helpContentBottom = y + textH;
            }
            else _helpContentBottom = BuildNotes(y, w, closeY - 40f, size - 1f);

            float limit = _helpTab == NotesTab ? closeY - 44f : closeY - 2f;
            _helpFits = _helpContentBottom <= limit;
            if (!_helpFits && top > SideCol.RowsTop + 0.5f)
            {

                float want = top - (_helpContentBottom - limit) - 4f;
                float snap = want >= ChipsTopB ? want : want >= HandsTop - 4f ? HandsTop - 4f : SideCol.RowsTop;
                BuildHelp(Mathf.Max(SideCol.RowsTop, Mathf.Min(snap, top - 1f)), size, line);
                return;
            }
            if (!_helpFits && size > HelpMinSize + 0.5f)
            {
                BuildHelp(top, size - 1f, line);
                return;
            }
            if (!_helpFits && line > HelpTightLine)
            {
                BuildHelp(top, size, HelpTightLine);
                return;
            }
            Ui.Text(_helpBox, 10f, closeY, w, 26f, 13f, TextAlignmentOptions.Left, Ui.Dim, Loc.T("nightrun.battle.help_close"));
        }





        private static float BuildNotes(float y, float w, float toggleY, float textSize)
        {
            List<string> seen = Learn.SeenList;
            seen.Remove("ops");
            float bottom = y;
            if (seen.Count == 0)
            {
                float eh;
                TextMeshProUGUI e = HelpText(_helpBox, 10f, y, w, Loc.T("nightrun.learn.notes_empty"), 14f, out eh);
                e.color = Ui.Dim;
                bottom = y + eh;
            }
            else
            {
                if (_noteOpen == null || !seen.Contains(_noteOpen)) _noteOpen = seen[seen.Count - 1];
                foreach (string id in seen)
                {
                    string nid = id;
                    bool open = id == _noteOpen;
                    UiButton b = Ui.Button(_helpBox, HelpPad, bottom, InfoW - 2f * HelpPad, HelpTabH, Learn.Title(id), HelpSize, () => { _noteOpen = nid; BuildHelp(); });
                    b.Label.alignment = TextAlignmentOptions.Left;
                    b.Label.rectTransform.anchoredPosition = new Vector2(10f, 0f);
                    b.Set(null, true, open);
                    bottom += HelpTabH + 6f;
                    if (!open) continue;
                    float bh;
                    HelpText(_helpBox, 10f, bottom + 2f, w, CardBody(id), textSize, out bh);
                    bottom += bh + 12f;
                }
            }
            UiButton t = Ui.Button(_helpBox, HelpPad, toggleY, InfoW - 2f * HelpPad, HelpTabH,
                Learn.On ? Loc.T("nightrun.learn.toggle_on") : Loc.T("nightrun.learn.toggle_off"), 14f, ToggleLearn);
            t.Set(null, true, false);
            return bottom;
        }


        private static string CardBody(string id)
        {
            string s = Learn.Body(id, _b.Cfg);
            return id == "ops" ? HelpRows(s) : TipBox.NoBreak(s);
        }

        private static void ToggleLearn()
        {
            Learn.SetOn(!Learn.On);
            DrawCard();
            BuildHelp();
        }





        private static void DrawCard()
        {
            if (_cardRoot == null) return;
            Clear(_cardRoot);
            _cardH = 0f;
            string id = Learn.Showing;
            if (id != null && _b != null)
            {
                float top = _chipsBottom, w = InfoW - 20f;
                float th;
                TextMeshProUGUI body = HelpText(_cardRoot, 10f, top + CardHeadH + 8f, w, CardBody(id), 14f, out th);
                float h = CardHeadH + 8f + th + 10f;
                Ui.Box(_cardRoot, 0f, top, InfoW, h, Ui.Panel);
                Ui.Box(_cardRoot, 0f, top, InfoW, CardHeadH, Ui.PanelLight);
                Ui.Text(_cardRoot, 10f, top + 2f, InfoW - 54f, CardHeadH - 4f, 15f, TextAlignmentOptions.Left, Ui.Cyan, Learn.Title(id));
                Ui.Frame(_cardRoot, 0f, top, InfoW, h, 2f, Ui.Cyan);
                Ui.Button(_cardRoot, InfoW - 32f, top + 4f, 24f, 24f, "×", 15f, CloseCard);
                body.rectTransform.SetAsLastSibling();
                _cardH = h;
            }
            float logTop = _chipsBottom + (_cardH > 0f ? _cardH + 8f : 0f);
            SideCol.MoveLog(_logBox, _logHead, _logText, logTop, InfoW, InfoH);
            UpdateLogText();
        }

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
            if (_showHelp && _helpTab == NotesTab) BuildHelp();
        }





        private static string IntentHelp()
        {
            RulesConfig c = HelpCfg();
            string s = Loc.T("nightrun.battle.help_intents", c.CardConeMelee, c.CardConeGun, c.ChargeHitBonus, c.ChargeDamageBonus);

            if (c.RatDashAfterBite) s += "\n" + Loc.T("nightrun.battle.help_intents_dash");

            if (c.RatDashAfterBite && c.MeatRatGrowMax > 0 && _b != null && _b.Units.Exists(u => u.Def.Basis == EnemyDefs.MeatRat))
                s += "\n" + Loc.T("nightrun.battle.help_intents_devour");

            if (c.Stealth) s += "\n" + Loc.T("nightrun.battle.help_intents_traits", c.WanderCells);
            return s;
        }





        private static string GunsHelp()
        {
            RulesConfig c = HelpCfg();
            return Loc.T("nightrun.battle.help_guns", c.SweepMaxTargets, c.SweepSwitchPenalty, c.SuppressCellsPerLayer, c.SuppressMinCells,
                Battle.CritMulText(c), ArmorDefs.PierceOfAmmo(10, c), c.NonLethalDamagePct,
                Battle.PistolShotAp(c), Battle.RifleSingleAp(c), new GunClassDef().ShotCost,
                BoltAction.ClassCost(c, GunKind.Sniper), c.Class(GunKind.Mg).BandMinCells, c.Class(GunKind.Mg).BandShotsMult, c.Class(GunKind.Mg).ReloadFixed * c.CostOther, c.Class(GunKind.Mg).BandCellsPerLayer,
                c.KickControlPerCell, c.BarrelStamina, Battle.BarrelFollowAp(c), c.KickClearFired, c.ActionPoints, Battle.CareTierPct(c.CareCleanFrom), Battle.CareTierPct(c.CareHeavyBelow));
        }


        private static RulesConfig HelpCfg() { return _b != null ? _b.Cfg : RunSession.Config; }


        internal static string BasicsHelp()
        {
            RulesConfig c = HelpCfg();
            return Loc.T("nightrun.battle.help", KeyBinds.Name(KeyBinds.EndTurn), Battle.OtherAp(c), Battle.EngagedMoveAp(c), Battle.AttackAp(c),
                Battle.PistolShotAp(c), Battle.RifleSingleAp(c), Battle.OtherAp(c), Battle.OtherAp(c), Battle.EatCostWith(default(FoodFx), c));
        }


        internal static string DevHelpNote()
        {
            if (_helpBox == null) return "没有说明框";
            string tab = _helpTab == 0 ? "操作" : _helpTab == 1 ? "视野" : _helpTab == 2 ? "预告" : _helpTab == GunsTab ? "枪械" : "要点";
            return "页签 " + tab + "，框顶 y " + Mathf.Round(_chipsBottom) + "（状态小块底），内容底 " + Mathf.Round(_helpContentBottom) + "，关闭那行 y " + Mathf.Round(InfoH - 30f)
                + "，装得下=" + _helpFits + "，显示=" + _helpBox.gameObject.activeSelf;
        }


        internal static string DevHelpBody { get { return _showHelp && _info != null ? _info.text : ""; } }


        internal static void DevHelpTab(int i) { _helpTab = i; BuildHelp(); }


        internal static string DevCardNote()
        {
            string head = _logHead != null ? Mathf.Round(-_logHead.rectTransform.anchoredPosition.y).ToString() : "?";
            return Learn.Showing == null ? "无卡片，记录标题 y " + head
                : "卡片 " + Learn.Showing + "，顶 y " + Mathf.Round(_chipsBottom) + " 高 " + Mathf.Round(_cardH) + "，记录标题 y " + head;
        }


        internal static bool DevLogSpills { get { return _logHead != null && _logHead.gameObject.activeSelf && -_logHead.rectTransform.anchoredPosition.y + 24f > InfoH; } }


        internal static void DevCloseCard() { CloseCard(); }


        internal static void DevToggleLearn() { ToggleLearn(); }


        internal static float DevPulse { get { return HelpPulse.Live ? HelpPulse.Level : -1f; } }


        internal static void DevToggleHelp() { ToggleHelp(); }
    }
}
