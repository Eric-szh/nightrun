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
        private static bool PlayerLook(RectTransform layer, Unit u, float px, float py, bool flip, bool down)
        {
            LookToken t = null;
            ProbeLog.Try("拼主角棋子", () => t = Looks.TokenFor(u.Hands, RunSession.HandItem, down));
            if (t == null || t.Sprite == null) { DevPlayerLook = "nr_player"; return false; }
            LookWindow.DrawToken(layer, t, px, py, _cell, flip, t.Made ? SpriteBalance * Ambient : Ambient);
            if (down) DrawDropped(layer, t, u.Pos);
            DevPlayerLook = (t.Made ? "拼的" : "上传的") + (down ? "（倒地）" : "") + " " + t.Sprite.rect.width + "×" + t.Sprite.rect.height + "，叠层 " + t.Overlays.Count + "，" + t.HeldDesc;
            return true;
        }





        private static string FaceIcon(Dir d)
        {
            return d == Dir.Left ? "nr_icon_face_l" : d == Dir.Right ? "nr_icon_face_r" : d == Dir.Up ? "nr_icon_face_u" : "nr_icon_face_d";
        }





        private static Dir ShownFacing(Unit u)
        {
            Dir held;
            if (_playing && _visFacing.TryGetValue(u.Id, out held)) return held;
            if (_b == null || _playing || u.IsAlly || u.Down || u.Intent.Kind != IntentKind.Sweep) return u.Facing;
            return _b.SweepDir(u);
        }





        private static readonly System.Collections.Generic.Dictionary<int, string> _drawnKey = new System.Collections.Generic.Dictionary<int, string>();


        internal static string DrawnKey(int id) { string k; return _drawnKey.TryGetValue(id, out k) ? k : null; }

        private static string FacingKey(Unit u, string key, ref bool flip)
        {
            if (u.IsAlly || u.Down || IsRat(u)) return key;
            Dir d = ShownFacing(u);
            if (d != Dir.Up && d != Dir.Down) return key;
            string k = key + (d == Dir.Up ? "_up" : "_down");
            if (Art.Get(k) == null) return key;
            flip = false;
            return k;
        }


        private static void FacingMark(RectTransform layer, float px, float py, Dir facing)
        {
            Pos v = DirUtil.ToVec(facing);
            var d = new Vector2(v.X, v.Y);
            var side = new Vector2(-d.y, d.x);
            var c = new Vector2(px + _cell * 0.5f, py + _cell * 0.86f);
            Vector2 tip = c + d * (_cell * 0.44f);
            Vector2 back = c + d * (_cell * 0.30f);
            Color col = new Color(0.95f, 0.85f, 0.30f, 0.95f);
            float t = Mathf.Max(2f, _cell * 0.04f);
            Ui.Line(layer, back.x + side.x * _cell * 0.10f, back.y + side.y * _cell * 0.10f, tip.x, tip.y, t, col);
            Ui.Line(layer, back.x - side.x * _cell * 0.10f, back.y - side.y * _cell * 0.10f, tip.x, tip.y, t, col);
        }

        private static void DrawUnit(Unit u, float px, float py)
        {
            long t0 = Hitch.Now();
            try { DrawUnitNow(u, px, py); }
            finally { Hitch.Add(Hitch.Units, t0); }
        }

        private static void DrawUnitNow(Unit u, float px, float py)
        {



            RectTransform obj = UnitBox(_uObj, u.Id, _objectLayer);
            RectTransform over = UnitBox(_uOver, u.Id, _topLayer);
            if (u.IsAlly) { _meObj = obj; _meOver = over; }

            bool rat = IsRat(u);

            string key = u.IsAlly ? "nr_player" : rat ? (u.Def == EnemyDefs.MeatRat && Art.Get(MeatRatKey) != null ? MeatRatKey : "nr_rat") : IsScav(u) ? "nr_scav" : "nr_thief";



            if (!u.IsAlly && u.Def.IsThief && Armed(u) && Art.Get("nr_thief_gun") != null) key = "nr_thief_gun";
            else if (!u.IsAlly && u.Def == EnemyDefs.KnifeThief && Art.Get("nr_thief_blade") != null) key = "nr_thief_blade";

            else if (!u.IsAlly && IsScav(u) && u.Gun2 != null && u.Gun2.Weapon != null && Art.Get(ScavDualKey) != null) key = ScavDualKey;
            if (!u.IsAlly && u.Def.IsCartel) key = CartelLook(u);
            if (_lookBattle != _b) { _lookKey.Clear(); _headBefore.Clear(); _lookBattle = _b; }
            _lookKey[u] = key;
            Color? tint = null;
            if (!u.IsAlly && u.Def.IsThief && Art.Get(key) == null && Art.Get("nr_scav") != null)
            {
                key = "nr_scav";
                tint = Armed(u) ? ThiefGunTint : ThiefTint;
            }

            bool flip = ShownFacing(u) == Dir.Left;
            if (tint == null) key = FacingKey(u, key, ref flip);
            _drawnKey[u.Id] = key;

            Color idColor = u.IsAlly ? ColPlayer : u.Identity == Identity.Bystander ? ColBystander
                          : u.Identity == Identity.Faction ? ColFaction : ColEnemy;

            Ui.Box(obj, px + _cell * 0.16f, py + _cell * 0.80f, _cell * 0.68f, _cell * 0.13f, ColShadow);
            float bodyH = _cell * BodyFrac(u), bodyW = _cell * (rat ? 0.62f : 0.44f);
            float bx = px + (_cell - bodyW) / 2f, by = py + _cell * 0.88f - bodyH;
            _headBody[u.Id] = new HeadRow.Box(0f, by - py, _cell, py + _cell - by);

            if (!u.IsAlly && u.Identity == Identity.Faction && tint == null) FactionOutline(obj, key, px, py, flip, GrowScale(u));

            if (!(u.IsAlly && PlayerLook(obj, u, px, py, ShownFacing(u) == Dir.Left, false))
                && !Sprite(obj, key, px, py, flip,(key.StartsWith("nr_rat_meat") ? NativeScale(key) : 1f) * GrowScale(u), tint))
            {
                Ui.Box(obj, bx, by, bodyW, bodyH, idColor);
                Ui.Text(obj, px, by + (bodyH - _cell * 0.42f) / 2f, _cell, _cell * 0.42f, _cell * 0.30f,
                    TextAlignmentOptions.Center, u.Identity == Identity.Bystander && !u.IsAlly ? new Color(0.15f, 0.13f, 0.13f) : Color.white,
                    u.IsAlly ? Loc.T("nightrun.battle.letter_you") : rat ? Loc.T("nightrun.battle.letter_rat") : IsScav(u) ? Loc.T("nightrun.battle.letter_scav") : Loc.T("nightrun.battle.letter_thief"));
            }
            if (u.IsAlly)
            {

                float ap0 = HeadBar.Ap(_cell);
                float mw = MeBlockW(u, ap0), mh = MeBlockH(u, ap0);
                float mx = px + Mathf.Round((_cell - mw) / 2f), mtop = Mathf.Round(by - mh - 5f);
                HeadRow.Shift ms;
                if (_barShift.TryGetValue(u.Id, out ms)) { mx += ms.Dx; mtop -= ms.Lift; }
                _headPips[u.Id] = new HeadRow.Box(mx - px, mtop - py, mw, mh);
                DrawMeBar(over, u, mx, mtop);
                return;
            }






            float ap = HeadBar.Ap(_cell);
            int hpNow = Mathf.Max(0, ShownHp(u)), inLen = HeadBar.InnerLen(u.MaxHp);
            float total = HeadBar.Width(u.MaxHp, ap), barH = HeadBar.Height(ap);
            float top = Mathf.Round(by - barH - 5f), bx0 = px + Mathf.Round((_cell - total) / 2f);


            HeadRow.Shift shift;
            if (_barShift.TryGetValue(u.Id, out shift)) { bx0 += shift.Dx; top -= shift.Lift; }
            _headPips[u.Id] = new HeadRow.Box(bx0 - px, top - py, total, barH);
            Color barFill = MachineryStyle.PROGRESS_FILL_DANGER, barEmpty = new Color(0.106f, 0.086f, 0.133f);
            Ui.Box(over, bx0, top, total, barH, new Color(0.161f, 0.133f, 0.204f));
            float inH = HeadBar.InnerRows * ap;
            Ui.Box(over, bx0 + ap, top + ap, inLen * ap, inH, barEmpty);


            float fillPx = Mathf.Min(inLen * ap, Mathf.Max(0f, hpNow) * HeadBar.SegAp / HpPerPip * ap);
            if (fillPx > 0f) Ui.Box(over, bx0 + ap, top + ap, fillPx, inH, barFill);
            for (int k = 1; k * HeadBar.SegAp < inLen; k++)
            {
                int dx = k * HeadBar.SegAp - 1;
                Color baseC = (dx + 0.5f) * ap < fillPx ? barFill : barEmpty;
                Ui.Box(over, bx0 + ap + dx * ap, top + ap, ap, inH, new Color(baseC.r * 0.45f, baseC.g * 0.45f, baseC.b * 0.45f, 1f));
            }

            if (u.Intent.Kind == IntentKind.Stunned && !u.Down) StunStars(over, px + _cell / 2f, by + _cell * 0.08f);
            string tag = u.Intent.Kind == IntentKind.Pursue ? Loc.T("nightrun.battle.head_pursue") : u.Intent.Kind == IntentKind.Charge ? Loc.T("nightrun.battle.head_charge")
                       : u.Intent.Kind == IntentKind.Sweep ? Loc.T("nightrun.battle.head_sweep") : u.Intent.Kind == IntentKind.Stunned ? Loc.T("nightrun.battle.head_stunned")
                       : u.Intent.Kind == IntentKind.Dash ? Loc.T("nightrun.battle.head_dash") : u.Intent.Kind == IntentKind.Devour ? Loc.T("nightrun.battle.head_devour") : "";



            string intentIcon = u.Intent.Kind == IntentKind.Pursue ? "nr_icon_pursue" : u.Intent.Kind == IntentKind.Charge ? "nr_icon_charge"
                              : u.Intent.Kind == IntentKind.Sweep ? "nr_icon_sweep" : u.Intent.Kind == IntentKind.Stunned ? "nr_icon_stun"
                              : u.Intent.Kind == IntentKind.Dash ? "nr_icon_dash" : u.Intent.Kind == IntentKind.Devour ? "nr_icon_devour" : null;

            string headIcon = intentIcon, headNum = "", headIcon2 = null;
            Color tagColor = Ui.Warn;


            switch (u.Intent.Kind)
            {
                case IntentKind.Fire: headIcon = "nr_icon_fire"; tag = Loc.T("nightrun.battle.head_fire"); break;
                case IntentKind.Reposition: headIcon = "nr_icon_move"; headIcon2 = "nr_icon_fire"; tag = Loc.T("nightrun.battle.head_reposition"); break;
                case IntentKind.Reload: headIcon = "nr_icon_reload"; tag = Loc.T("nightrun.battle.head_reload"); break;
                case IntentKind.ClearJam: headIcon = "nr_icon_reload"; headNum = "!"; tag = Loc.T("nightrun.battle.head_clearjam"); break;

                case IntentKind.AlarmRun: headIcon = "nr_icon_move"; headIcon2 = "nr_icon_alarm"; tag = Loc.T("nightrun.battle.head_alarm_run"); tagColor = Ui.Bad; break;
                case IntentKind.AlarmPull: headIcon = "nr_icon_alarm"; headNum = "!"; tag = Loc.T("nightrun.battle.head_alarm_pull"); tagColor = Ui.Bad; break;

                case IntentKind.Throw: headIcon = "nr_icon_throw"; tag = Loc.T("nightrun.skill.head_throw"); break;

                case IntentKind.Haul: headIcon = HaulIcon; tag = Loc.T("nightrun.battle.head_haul"); break;
            }

            CardHead(u, ref headIcon, ref headIcon2, ref headNum, ref tagColor, ref tag);
            if (!u.Pest)
            {


                if (u.Mood == Mood.Challenging) { tag = Loc.T("nightrun.battle.head_challenge", u.ChallengeLeft); tagColor = Ui.Bad; headIcon = "nr_icon_alert"; headNum = u.ChallengeLeft.ToString(); }
                else if (u.Mood == Mood.Waiting) { tag = Loc.T("nightrun.battle.head_waiting"); tagColor = Ui.Ink; headIcon = "nr_icon_trade"; }

                else if (u.Mood == Mood.Unaware && u.Barters && _b != null && _b.Barter) { tag = Loc.T("nightrun.battle.head_waiting"); tagColor = Ui.Ink; headIcon = "nr_icon_trade"; }
                else if (u.Mood == Mood.Pacified) { tag = Loc.T("nightrun.battle.head_pacified"); tagColor = Ui.Good; headIcon = "nr_icon_ok"; }
                else if (u.Mood == Mood.Unaware)
                {
                    tagColor = new Color(0.95f, 0.85f, 0.30f);

                    Pos np; Dir nf;
                    bool changes = NextVisionOf(u, out np, out nf) != null;

                    if (_b != null && _b.Examining(u.Id)) { tag = Loc.T("nightrun.battle.head_investigate"); headIcon = "nr_icon_question"; }

                    else if (_b != null && _b.TraitOf(u) == Trait.Erratic) { tag = ""; headIcon = null; }
                    else if (changes && np != u.Pos) { tag = Loc.T("nightrun.battle.head_patrol"); headIcon = "nr_icon_move"; }
                    else if (changes && nf != u.Facing) { tag = Loc.T("nightrun.battle.head_turn"); headIcon = FaceIcon(nf); }
                    else { tag = Loc.T("nightrun.battle.head_look"); headIcon = "nr_icon_intent"; }
                }

                if (u.Mood != Mood.Hostile)
                {
                    headIcon2 = null;
                    if (u.Mood != Mood.Challenging) headNum = "";
                }
            }




            string traitIcon = !u.Pest && u.Mood == Mood.Unaware && _b != null ? TraitIconName(_b.TraitOf(u)) : null;
            if (!_playing) _headBefore[u.Id] = new HeadLook { Icon = headIcon, Icon2 = headIcon2, Num = headNum, Tag = tag, Color = tagColor, Trait = traitIcon };
            else
            {
                HeadLook was;
                if (_headBefore.TryGetValue(u.Id, out was)) { headIcon = was.Icon; headIcon2 = was.Icon2; headNum = was.Num; tag = was.Tag; tagColor = was.Color; traitIcon = was.Trait; }
            }
            if (IntroHeadHidden(u)) { headIcon = null; headIcon2 = null; headNum = ""; tag = ""; traitIcon = null; }

            if (!u.Pest && !u.Down) FacingMark(obj, px, py, ShownFacing(u));
            Sprite headSprite = headIcon != null ? Art.Get(headIcon) : null;
            if (headSprite != null)
            {
                float size = Mathf.Round(_cell * 0.30f);
                Sprite second = headIcon2 != null ? Art.Get(headIcon2) : null;

                bool wideNum = headNum.Length > 2 || headNum.IndexOf(' ') >= 0 || (headNum.Length > 0 && headNum[0] > 255);
                float numFont = wideNum ? Mathf.Round(_cell * 0.20f) : _cell * 0.24f;
                float numW = headNum == "" ? 0f : wideNum ? NumWidth(headNum, numFont) : size * 0.7f;
                float ix = Mathf.Round(px + (_cell - size) / 2f - numW / 2f - (second != null ? size * 0.5f + 1f : 0f)), iy = Mathf.Round(top - size - 3f);
                Ui.Box(over, ix, iy, size, size, tagColor).sprite = headSprite;
                _headIcons.Add(new HeadIcon { X = ix, Y = iy, Size = size, Cell = u.Pos, Tip = HeadTip(u) });
                if (second != null)
                {

                    Ui.Box(over, ix + size + 2f, iy, size, size, tagColor).sprite = second;
                    _headIcons.Add(new HeadIcon { X = ix + size + 2f, Y = iy, Size = size, Cell = u.Pos, Tip = HeadTip(u) });
                }

                if (headNum != "" && !wideNum)
                    Ui.Text(over, ix + size + 1f, iy - 2f, size * 1.2f, size + 4f, _cell * 0.24f, TextAlignmentOptions.Left, tagColor, headNum);
                else if (headNum != "")
                {
                    float nx = ix + size + 2f + (second != null ? size + 2f : 0f);


                    Ui.Box(over, nx - 2f, iy, numW + 6f, size, new Color(0.106f, 0.086f, 0.133f, 0.82f));
                    Color numCol = tagColor == Ui.Bad ? new Color(1f, 0.50f, 0.46f) : tagColor;
                    Ui.Text(over, nx, iy - 1f, numW + 6f, size + 2f, numFont, TextAlignmentOptions.Left, numCol, headNum);

                    for (float x = nx; x < nx + numW; x += size) _headIcons.Add(new HeadIcon { X = x, Y = iy, Size = size, Cell = u.Pos, Tip = HeadTip(u) });
                }
            }
            else if (tag != "")
                Ui.Text(over, px - _cell * 0.3f, top - _cell * 0.30f, _cell * 1.6f, _cell * 0.30f, _cell * 0.21f,
                    TextAlignmentOptions.Center, tagColor, tag);
            if (traitIcon != null) DrawTraitIcon(over, u, px, top, traitIcon);
        }
    }
}
