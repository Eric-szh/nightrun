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

        private static LookToken HeroToken(RectTransform layer, Battle b, Unit u, Func<int, GameItem> item, float px, float py, float cell, bool flip, bool down, Color light)
        {
            LookToken t = null;
            ProbeLog.Try("拼主角棋子", () => t = TokenOf(b, u, item, down));
            if (t == null || t.Sprite == null) return null;
            LookWindow.DrawToken(layer, t, px, py, cell, flip, BodyTint(t.Made, light));
            return t;
        }


        private static Color BodyTint(bool made, Color light) { return made ? SpriteBalance * light : light; }


        private static Color BodyTint(int id) { return BodyTint(id != Battle.HeroId || Looks.Current.Mode != Looks.ModeUpload, Ambient); }

        private static LookToken TokenOf(Battle b, Unit u, Func<int, GameItem> item, bool down)
        {
            return Looks.TokenFor(u.Hands, item, h => GunLooks.Ask(b.Guns, u.States, h, h.Weapon != null ? b.ModeOf(h.Weapon) : null), down);
        }

        private static bool PlayerLook(RectTransform layer, Unit u, float px, float py, bool flip, bool down)
        {
            LookToken t = HeroToken(layer, _b, u, RunSession.HandItem, px, py, _cell, flip, down, Ambient);
            if (t == null) { DevPlayerLook = "nr_player"; return false; }
            if (down) DrawDropped(layer, t, u.Pos);
            else GunKick.Watch(layer);
            DevPlayerLook = (t.Made ? "拼的" : "上传的") + (down ? "（倒地）" : "") + " " + t.Sprite.rect.width + "×" + t.Sprite.rect.height + "，叠层 " + t.Overlays.Count + "，" + t.HeldDesc;
            return true;
        }





        private static string FaceIcon(Dir d)
        {
            return d == Dir.Left ? "nr_icon_face_l" : d == Dir.Right ? "nr_icon_face_r" : d == Dir.Up ? "nr_icon_face_u" : "nr_icon_face_d";
        }





        private static Dir ShownFacing(Unit u)
        {

            if (_b == null || u.IsAlly || u.Down || u.Intent.Kind != IntentKind.Sweep || (_playing && !PlayScreen.SameRound)) return u.Facing;
            return _b.SweepDir(u);
        }


        private static bool ShowsFacing(Unit u) { return !u.Pest && !u.Down; }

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





        private static HeadLook HeadLookNow(int id)
        {
            Unit told = ActTold(id);
            if (told != null) return HeadLookOf(told);
            if (FoesDeciding) return ThinkingHead(id);
            using (PlayScreen.Before())
            {
                Unit u = _playing && !_thinking && !PlayScreen.Taped ? null : _b.Find(id);
                return u != null ? HeadLookOf(u) : new HeadLook { Tag = "", Acts = new List<HeadAct>() };
            }
        }

        private static HeadLook HeadLookOf(Unit u)
        {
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

                case IntentKind.Struggle: headIcon = "nr_icon_shake"; tag = Loc.T("nightrun.battle.head_struggle"); break;
                case IntentKind.Haul: headIcon = HaulIcon; tag = Loc.T("nightrun.battle.head_haul"); break;
            }

            CardHead(u, ref headIcon, ref headIcon2, ref headNum, ref tagColor, ref tag);
            if (!u.Pest)
            {


                if (u.Mood == Mood.Challenging) { tag = Loc.T("nightrun.battle.head_challenge", u.ChallengeLeft); tagColor = Ui.Bad; headIcon = "nr_icon_alert"; headNum = u.ChallengeLeft.ToString(); }
                else if (u.Mood == Mood.Waiting) { tag = Loc.T("nightrun.battle.head_waiting"); tagColor = Ui.Ink; headIcon = "nr_icon_trade"; }

                else if (u.Mood == Mood.Unaware && u.Barters && _b != null && _b.Barter) { tag = Loc.T("nightrun.battle.head_waiting"); tagColor = Ui.Ink; headIcon = "nr_icon_trade"; }
                else if (u.Captive) { tag = Loc.T("nightrun.battle.float_surrendered"); tagColor = Ui.Warn; headIcon = "nr_icon_handsup"; }
                else if (u.Mood == Mood.Pacified) { tag = Loc.T("nightrun.battle.head_pacified"); tagColor = Ui.Good; headIcon = "nr_icon_ok"; }
                else if (u.Mood == Mood.Unaware)
                {
                    tagColor = new Color(0.95f, 0.85f, 0.30f);

                    Pos np; Dir nf;
                    bool changes = NextVisionOf(u, out np, out nf) != null;

                    if (_b != null && _b.Dazed(u)) { tag = Loc.T("nightrun.battle.head_stunned"); headIcon = "nr_icon_stun"; }
                    else if (_b != null && _b.Examining(u.Id)) { tag = Loc.T("nightrun.battle.head_investigate"); headIcon = "nr_icon_question"; }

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
            if (CalmText(u) != null)
            {
                bool guards = Packs.Guarding(u);
                string mark = u.Def.Theirs != null ? u.Def.Theirs.Head : null;
                tag = Loc.T(guards ? "nightrun.battle.head_guarding" : "nightrun.battle.head_neutral");
                tagColor = guards ? Ui.Warn : Ui.Good;
                headIcon = mark != null && Art.Get(mark) != null ? mark : guards ? "nr_icon_intent" : "nr_icon_ok";
            }

            string traitIcon = !u.Pest && u.Mood == Mood.Unaware && _b != null ? TraitIconName(_b.TraitOf(u)) : null;
            return new HeadLook { Icon = headIcon, Icon2 = headIcon2, Tag = tag, Color = tagColor, Acts = HeadActs(u, headIcon, headIcon2, headNum, tagColor, traitIcon),
                Grab = _b.TakesYourThings(u), Tip = HeadTip(u), TraitTip = traitIcon != null ? TraitLine(u) : null };
        }


        private static void DrawJobBubble(RectTransform over, Unit u, float px, float py, HeadRow.Stack st)
        {
            JobBubble kind = JobBubbles.Over(_b, u);
            if (kind == JobBubble.None) return;
            float top = py + _cell * 0.88f - _cell * BodyFrac(u);
            foreach (HeadRow.Box box in new[] { st.Armor, st.Bar, st.Acts, st.Status }) if (box.H > 0f) top = Mathf.Min(top, box.Y);
            float unit = Mathf.Round(_cell * 0.30f) / 11f;
            float w = Mathf.Round(unit * 11f), h = Mathf.Round(unit * 14f);
            float x = Mathf.Round(px + _cell * 0.50f), y = Mathf.Round(top - h - 1f);
            Pos behind = new Pos(u.Pos.X, u.Pos.Y - 1);
            if (y < MapShown().yMin + 2f || (_b.Grid.InBounds(behind) && !_b.Grid.Walkable(behind))) { x = Mathf.Round(px + _cell * 0.76f); y = Mathf.Round(py + _cell * 0.88f - _cell * BodyFrac(u)); }
            Sprite art = Art.Get("nr_bubble_" + kind.ToString().ToLowerInvariant());
            if (art == null) return;
            Image img = Ui.Box(over, x, y, w, h, Color.white);
            img.sprite = art;
            img.raycastTarget = false;
        }

        private static void DrawUnitNow(Unit u, float px, float py)
        {
            u = _b.Find(u.Id) ?? u;



            RectTransform obj = UnitBox(_uObj, u.Id, _objectLayer);
            RectTransform over = UnitBox(_uOver, u.Id, _topLayer);
            bool hero = u.Id == Battle.HeroId, mate = IsMate(u);

            bool rat = IsRat(u);
            Picture picture = PictureOf(u, false);
            string key = picture.Key, own = picture.Own;
            Color? tint = picture.Tint;
            bool flip = picture.Flip;

            Color idColor = u.IsAlly ? ColPlayer : u.Identity == Identity.Bystander ? ColBystander
                          : u.Identity == Identity.Faction ? ColFaction : ColEnemy;
            float bodyH = _cell * BodyFrac(u), bodyW = _cell * (rat ? 0.62f : 0.44f);
            float bx = px + (_cell - bodyW) / 2f, by = py + _cell * 0.88f - bodyH;
            _headBody[u.Id] = new HeadRow.Box(0f, by - py, _cell, py + _cell - by);


            bool posed = FigureDraw(obj, u, px, py);
#if !NR_RELEASE

            Unit fell = PlayScreen.Truth.Find(u.Id);
            if (fell != null && fell.Down && !u.IsAlly && !DevDownDrawn.ContainsKey(u.Id)) DevDownDrawn[u.Id] = posed ? DrawnPose(u.Id) : "整张:" + key;
#endif
            if (!posed && !u.IsAlly && u.Identity == Identity.Faction && tint == null) FactionOutline(obj, key, px, py, flip, (own != null ? NativeScale(key) : 1f) * GrowScale(u));

            int before = obj.childCount;
            if (!posed && !(hero && PlayerLook(obj, u, px, py, ShownFacing(u) == Dir.Left, false))
                && !Sprite(obj, key, px, py, flip,(own != null || key.StartsWith("nr_rat_meat") ? NativeScale(key) : 1f) * GrowScale(u), tint))
            {
                Ui.Box(obj, bx, by, bodyW, bodyH, idColor);
                Ui.Text(obj, px, by + (bodyH - _cell * 0.42f) / 2f, _cell, _cell * 0.42f, _cell * 0.30f,
                    TextAlignmentOptions.Center, u.Identity == Identity.Bystander && !u.IsAlly ? new Color(0.15f, 0.13f, 0.13f) : Color.white,
                    hero ? Loc.T("nightrun.battle.letter_you") : mate ? Loc.T("nightrun.battle.letter_ally") : rat ? Loc.T("nightrun.battle.letter_rat") : IsScav(u) ? Loc.T("nightrun.battle.letter_scav") : Loc.T("nightrun.battle.letter_thief"));
            }
            if (!posed) ShadeAt(obj, ShadeKind.Body, before);
            if (mate)
            {
                HeadRow.Stack ally = StackOf(u, px, py, true, !string.IsNullOrEmpty(AllyTag(u)), HeadMarks(u).Count > 0);
                _headStack[u.Id] = ally;
                DrawMateBars(HeadNode(over, FrameOf(u, px, py, ally)), u, ally);
                return;
            }
            if (hero)
            {

                HeadRow.Stack ms = StackOf(u, px, py, true, false, HeadMarks(u).Count > 0);
                _headStack[u.Id] = ms;
                DrawMeBar(HeadNode(over, FrameOf(u, px, py, ms)), u, ms);
                return;
            }

            PinnedFeet(obj, u, px, py);

            if (_b != null && _b.StunReplacesIntent(u)) StunStars(over, px + _cell / 2f, by + _cell * 0.08f);
            HeadLook look = HeadLookNow(u.Id);
#if !NR_RELEASE
            _devHeadDrawn[u.Id] = look;
#endif
            if (IntroHeadHidden(u)) { look.Acts = new List<HeadAct>(); look.Tag = ""; }

            if (ShowsFacing(u)) FacingMark(obj, px, py, ShownFacing(u));

            bool word = look.Acts.Count == 0 && look.Tag != "";
            HeadRow.Stack st = StackOf(u, px, py, true, look.Acts.Count > 0 || word, HeadMarks(u).Count > 0, look.Acts.Exists(a => a.NewRow));
            _headStack[u.Id] = st;
            RectTransform head = HeadNode(over, FrameOf(u, px, py, st));
            DrawArmorBar(head, u, st.Armor);
            DrawHpBar(head, u, st.Bar);
            DrawActs(head, u, st.Acts, look);
            if (word) HdText(head, st.Acts.X, st.Acts.Y, st.Acts.W, st.Acts.H, ActFont * HdK, TextAlignmentOptions.Center, look.Color, look.Tag);
            DrawJobBubble(head, u, px, py, st);
        }
    }
}
