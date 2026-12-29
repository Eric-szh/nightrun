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


        private static RectTransform _barRoot;
        private static GameObject _barBg;
        private static Image[] _barEdges;
        private static float _barBgH;
        private static float _barLift;
        private static string _barWhy = "";

        private const float BarGap = 6f, BarMinMap = 120f;





        private static RectTransform BuildBarRoot(RectTransform hud)
        {
            _barRoot = Ui.Rect(hud, "bar", 0f, 0f, CanvasW, CanvasH);
            float top = BarY - 6f, h = CanvasH + 8f - top;
            _barBgH = h;
            RectTransform bg = Ui.Rect(_barRoot, "bar_bg", -8f, top, CanvasW + 16f, h);
            Image img = bg.gameObject.AddComponent<Image>();
            img.color = Ui.PanelDark;
            img.raycastTarget = true;
            _barEdges = Ui.Frame(bg, 0f, 0f, CanvasW + 16f, h, 2f, Ui.Cyan);
            _barBg = bg.gameObject;
            _barBg.SetActive(false);
            _barLift = 0f;
            _barWhy = "";
            return _barRoot;
        }







        internal static void PlaceBar()
        {
            if (_barRoot == null || _b == null) return;
            float lift = 0f, winTop = float.MaxValue;
            string why = "";

            if (BagDock.Current == BagDock.Mode.Open && !BagDrag.Moved)
            {
                float top = BottomRowTop(out why, out winTop);
                if (top < float.MaxValue)
                    lift = Mathf.Round(Mathf.Clamp(CanvasH + 8f + BarGap - top, 0f, Mathf.Max(0f, BarY - 6f - BoardY - BarMinMap)));
            }


            float bgH = _barBgH + Mathf.Round(Mathf.Clamp(winTop < float.MaxValue ? winTop - (CanvasH + 8f - lift) : 0f, 0f, lift));
            if (Mathf.Abs(lift - _barLift) < 0.5f && Mathf.Abs(bgH - ((RectTransform)_barBg.transform).sizeDelta.y) < 0.5f) return;
            _barLift = lift;
            _barRoot.anchoredPosition = new Vector2(0f, lift);
            _barBg.SetActive(lift > 0f);
            SetBarBgHeight(bgH);
            _barWhy = why;
            ProbeLog.Line(lift > 0f
                ? "[战斗] 背包临时打开，底栏上移 " + lift + "（底边到 " + (CanvasH + 8f - lift) + "，" + why + "，左边那块内容区单位）"
                : "[战斗] 底栏回原位（背包 " + BagDock.Current + "）");
        }

        private static void SetBarBgHeight(float h)
        {
            RectTransform bg = (RectTransform)_barBg.transform;
            bg.sizeDelta = new Vector2(bg.sizeDelta.x, h);
            _barEdges[1].rectTransform.anchoredPosition = new Vector2(0f, -(h - 2f));
            for (int i = 2; i < 4; i++) _barEdges[i].rectTransform.sizeDelta = new Vector2(2f, h - 4f);
        }






        private static float BottomRowTop(out string who, out float winTop)
        {
            who = "";
            float best = float.MaxValue;
            PixelWindow[] wins = { BagDock.Split ? null : BagDock.Bag, BagDock.Split ? GearWindow.Window : null, TrashWindow.Shown ? TrashWindow.Window : null };
            string[] names = { "外出窗口", "装备窗口", "销毁窗口" };
            for (int i = 0; i < wins.Length; i++)
            {
                PixelWindow w = wins[i];
                RectTransform rt = w != null ? w.rectTransform : null;
                if (rt == null || !rt.gameObject.activeInHierarchy || !w.IsVisible()) continue;
                Vector2 a, c;
                if (!ToBar(rt, rt.TransformPoint(Vector3.zero), out a) || !ToBar(rt, rt.TransformPoint(new Vector3(w.widthPixels, -w.heightPixels, 0f)), out c)) continue;
                TakeTop(names[i], a, c, ref best, ref who);
            }
            winTop = best;
            RectTransform btn = BagCloseButton.ButtonRect;
            if (btn != null && btn.gameObject.activeInHierarchy)
            {
                var k = new Vector3[4];
                btn.GetWorldCorners(k);
                Vector2 a, c;
                if (ToBar(btn, k[1], out a) && ToBar(btn, k[3], out c)) TakeTop("关闭按钮", a, c, ref best, ref who);
            }
            return best;
        }





        internal static bool BarTopScreenY(out float screenY)
        {
            screenY = 0f;
            if (_hudRoot == null || _barRoot == null) return false;
            float top = BarY - 6f;
            if (BagDock.Current == BagDock.Mode.Open && !BagDrag.Moved)
            {
                string why;
                float rowTop = BottomRowTop(out why, out _);
                if (rowTop < float.MaxValue)
                    top -= Mathf.Clamp(CanvasH + 8f + BarGap - rowTop, 0f, Mathf.Max(0f, BarY - 6f - BoardY - BarMinMap));
            }
            Canvas dc = _hudRoot.GetComponentInParent<Canvas>();
            Camera dcam = dc != null && dc.rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay ? dc.rootCanvas.worldCamera : null;
            screenY = RectTransformUtility.WorldToScreenPoint(dcam, _hudRoot.TransformPoint(new Vector3(0f, -top, 0f))).y;
            return true;
        }

        private static void TakeTop(string name, Vector2 a, Vector2 c, ref float best, ref string who)
        {
            float left = Mathf.Min(a.x, c.x), right = Mathf.Max(a.x, c.x), top = Mathf.Min(a.y, c.y);
            if (right <= -8f || left >= CanvasW + 8f) return;
            if (top >= best) return;
            best = top;
            who = name + "顶边 " + Mathf.Round(top);
        }


        private static bool ToBar(RectTransform from, Vector3 world, out Vector2 p)
        {
            p = Vector2.zero;
            if (_hudRoot == null) return false;
            Canvas fc = from.GetComponentInParent<Canvas>();
            Camera fcam = fc != null && fc.rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay ? fc.rootCanvas.worldCamera : null;
            Vector2 sp = RectTransformUtility.WorldToScreenPoint(fcam, world);
            Canvas dc = _hudRoot.GetComponentInParent<Canvas>();
            Camera dcam = dc != null && dc.rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay ? dc.rootCanvas.worldCamera : null;
            Vector2 lp;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(_hudRoot, sp, dcam, out lp)) return false;
            p = new Vector2(lp.x, -lp.y);
            return true;
        }


        internal static float DevBarLift { get { return _barLift; } }
        internal static string DevBarLiftWhy { get { return _barWhy; } }

        internal static RectTransform DevHintRect { get { return _hintText != null ? _hintText.rectTransform : null; } }
        internal static GameObject DevEndButton { get { return _btnEnd != null ? _btnEnd.gameObject : null; } }

        internal static void DevHoverEnd() { _btnTip = null; if (_b != null) Refresh(false); }






        private static void BuildHands(RectTransform side)
        {
            _sideRoot = side;
            _handW = InfoW;
            _handExtra[0] = _handExtra[1] = 0f;
            for (int h = 0; h < 2; h++)
            {
                int hand = h;
                float y = HandsTop + h * (HandRowH + HandGap);
                _btnHand[h] = MakeHandBlock(side, y, h, () => SelectHand(hand), out _handWord[h]);
                _btnHand[h].OnRightClick = () => ServiceHand(hand);

                Func<string> tip = () => _b.MyHandBlocked(hand) ? TwoHandTip() : SmgHandTip(hand) ?? KickTip(hand) ?? RecoilTip(hand);
                _handTip[h] = tip;
                _btnHand[h].OnHover = on =>
                {
                    if (RealInputBlocked) return;
                    if (on && tip() != null) _btnTip = tip;
                    else if (_btnTip == tip) _btnTip = null;
                    Refresh(false);
                };
            }
            for (int h = 0; h < 2; h++)
            {
                int hand = h;
                float y = HandsTop + h * (HandRowH + HandGap), hx = InfoW - HandBtnW;
                _btnHandReload[h] = SmallIconButton(side, hx, y, "nr_icon_reload_s", 26f, Loc.T("nightrun.battle.btn_reload"), () => HandReload(hand), () => HandReloadTip(hand));
                _btnHandReload[h].OnRightClick = () => HandReload(hand);
                _btnHandAmmo[h] = SmallIconButton(side, hx, y + HandBtnStep, "nr_icon_ammo_s", 34f, Loc.T("nightrun.battle.ammo_type"), () => ToggleAmmoMenu(hand), () => HandAmmoTip(hand));
                UiButton mb = MakeModeButton(side, hx - HandModeW - 2f, y, () => SwitchModeClick(hand));
                Func<string> modeTip = () => ModeTip(GunOf(hand) != null ? GunOf(hand).Weapon : null, GunOf(hand)) + BarrelBlocked(hand);
                mb.OnHover = on =>
                {
                    if (RealInputBlocked) return;
                    if (on) _btnTip = modeTip;
                    else if (_btnTip == modeTip) _btnTip = null;
                    Refresh(false);
                };
                _btnHandMode[h] = mb;
                _btnHandBolt[h] = MakeBoltButton(side, hx - HandModeW - 2f, y, () => BoltClick(hand), () => BoltTip(hand));
                BuildUnderRow(side, hand, y + HandRowH);
                HoldWhilePlaying(mb, _btnHandBolt[h]);
            }
        }





        internal static UiButton MakeHandBlock(RectTransform side, float y, int h, Action onClick, out TextMeshProUGUI word)
        {
            UiButton block = Ui.Button(side, 0f, y, SideCol.W, HandRowH, "", 16f, onClick);
            TextMeshProUGUI lab = block.Label;
            lab.alignment = TextAlignmentOptions.Left;
            lab.enableWordWrapping = false;
            lab.enableAutoSizing = true;
            lab.fontSizeMin = 11f;
            lab.fontSizeMax = 16f;
            lab.rectTransform.anchoredPosition = new Vector2(HandWordW, 0f);
            word = Ui.Text(block.transform, 10f, 0f, HandWordW - 14f, HandRowH, 16f, TextAlignmentOptions.Left, Ui.Cyan,
                h == 0 ? Loc.T("nightrun.battle.hand_tag_left") : Loc.T("nightrun.battle.hand_tag_right"));
            word.enableAutoSizing = true;
            word.fontSizeMin = 11f;
            word.fontSizeMax = 16f;
            return block;
        }


        internal static void LayoutHandBlock(UiButton block, bool gun, float w, int slots = 0)
        {
            RectTransform lr = block.Label.rectTransform;
            lr.anchoredPosition = new Vector2(HandWordW, 0f);
            lr.sizeDelta = new Vector2(gun ? w - HandWordW - HandBtnW - 6f - slots * (HandModeW + 2f) : w - HandWordW - 8f, lr.sizeDelta.y);

            TextMeshProUGUI lab = block.Label;
            lab.enableWordWrapping = false;
            lab.ForceMeshUpdate();
            if (lab.textBounds.size.x > lr.sizeDelta.x + 0.5f) lab.enableWordWrapping = true;
        }


        private static UiButton MakeBoltButton(RectTransform root, float x, float y, Action onClick, Func<string> tip)
        {
            Sprite sprite = Art.Get("nr_icon_bolt_s");
            string name = Loc.T("nightrun.battle.btn_bolt");
            UiButton b = Ui.Button(root, x, y, HandModeW, HandRowH, sprite != null ? "" : name, 13f, onClick);
            b.DevName = name;
            if (sprite != null)
            {
                Image img = Ui.Box(b.transform, Mathf.Round((HandModeW - 30f) / 2f), Mathf.Round((HandRowH - 34f) / 2f), 30f, 34f, Color.white);
                img.sprite = sprite;
                b.Icon = img;
            }
            b.OnHover = on =>
            {
                if (RealInputBlocked) return;
                if (on) _btnTip = tip;
                else if (_btnTip == tip) _btnTip = null;
                Refresh(false);
            };
            b.Apply();
            return b;
        }


        internal static UiButton MakeModeButton(RectTransform root, float x, float y, Action onClick)
        {
            UiButton b = Ui.Button(root, x, y, HandModeW, HandRowH, "", 15f, onClick);
            b.DevName = Loc.T("nightrun.battle.mode_btn_name");
            TextMeshProUGUI lab = b.Label;
            lab.enableWordWrapping = false;
            lab.enableAutoSizing = true;
            lab.fontSizeMin = 8f;
            lab.fontSizeMax = 15f;
            lab.alignment = TextAlignmentOptions.Center;
            float side = HandModeW - 6f;
            Image icon = Ui.Box(b.transform, 3f, Mathf.Round((HandRowH - side) / 2f), side, side, Color.white);
            icon.name = "mode_icon";
            icon.preserveAspect = true;
            icon.gameObject.SetActive(false);
            return b;
        }


        internal static string ModeLabel(WeaponSpec w)
        {
            FireModeDef d = ModeOf(w);
            return ModeWord(d, d.LabelKey ?? d.NameKey);
        }


        private static FireModeDef ModeOf(WeaponSpec w) { return _b != null ? _b.ModeOf(w) : FireModeDef.Of(w.ModeNow); }

        internal static string ModeName(FireModeDef d) { return ModeWord(d, d.NameKey); }


        internal static string ModeWord(FireModeDef d, string key, params object[] args)
        {
            if (d == null || Loc.T(key) != key) return Loc.T(key, args);
            string s = GameText.OfMod(d.Source, key);
            if (s == key) return key;
            try { return args.Length > 0 ? string.Format(s, args) : s; }
            catch (FormatException) { return s; }
        }


        internal static void ShowMode(UiButton b, WeaponSpec w, bool usable)
        {
            FireModeDef d = ModeOf(w);
            Sprite icon = d.Icon != null ? ModIcon(d.Source, d.Icon) : null;
            Image img = b.transform.Find("mode_icon")?.GetComponent<Image>();
            if (img != null) { img.gameObject.SetActive(icon != null); if (icon != null) img.sprite = icon; }
            b.Icon = icon != null ? img : null;
            b.Set(icon != null ? "" : ModeLabel(w), usable, false);
        }


        private static Sprite ModPicture(string source, string name)
        {
            if (name.StartsWith("item:")) return FlyIcon(name.Substring("item:".Length));
            return (source != null && source != GunRegistry.BuiltInSource ? ModIcon(source, name) : null) ?? Art.Get(name);
        }

        private static readonly Dictionary<string, Sprite> _modIcons = new Dictionary<string, Sprite>();
        internal static Sprite ModIcon(string mod, string name)
        {
            Sprite s;
            string at = mod + ":" + name;
            if (_modIcons.TryGetValue(at, out s) && (s != null || ReferenceEquals(s, null))) return s;
            if (CustomUIManager.Instance == null) return null;
            try { s = CustomUIManager.Instance.GetModSprite(mod, name, true); }
            catch (Exception) { s = null; }
            return _modIcons[at] = s;
        }


        internal static string ModeTip(WeaponSpec w, HeldItem held = null)
        {
            if (w == null) return Loc.T("nightrun.battle.no_gun_in_hand");
            FireModeDef d = ModeOf(w);
            string next = ModeName(FireModeDef.Of(_b != null ? _b.NextModeOf(w) : Battle.NextMode(w)));
            RulesConfig c = _b != null ? _b.Cfg : RunSession.Config;
            var args = new object[d.TipArgs.Length];
            for (int i = 0; i < args.Length; i++)
                switch (d.TipArgs[i])
                {
                    case "next": args[i] = next; break;
                    case "ap": args[i] = AttackWays.ShotAp(c, w, d); break;
                    case "ap_now": args[i] = _b != null ? _b.ShotCost(w) : AttackWays.ShotAp(c, w, d); break;
                    case "barrel_follow_ap": args[i] = Battle.BarrelFollowAp(c); break;
                    case "min_spread": args[i] = d.MinSpreadOf(c); break;
                    case "burst_recoil_pct": args[i] = c.Class(w.Kind).BurstRecoilPct; break;
                    case "band_shots": args[i] = c.Class(w.Kind).BandShotsMult; break;
                    case "all_barrels_stamina": args[i] = held != null && held.Weapon == w ? Battle.AllBarrelsStaminaOf(c, held) : Battle.AllBarrelsStaminaOf(c, w); break;
                }
            return d.TipKey == null ? ModeName(d) : ModeWord(d, d.TipKey, args);
        }


        private static void SwitchModeClick(int hand)
        {
            if (_b == null || _b.IsOver || _playing) return;
            string why;
            if (!CanDo(BattleAction.SwitchMode(hand), out why)) return;
            if (_fanAim) { ClearPending(); _hint = ""; }
            RecApply(BattleAction.SwitchMode(hand));
            Refresh(true);
        }


        internal static UiButton MakeHandIconButton(RectTransform root, float x, float y, string icon, float iconW, string fallback, Action onClick)
        {
            Sprite sprite = Art.Get(icon);
            UiButton b = Ui.Button(root, x, y, HandBtnW, HandBtnH, sprite != null ? "" : fallback, 13f, onClick);
            b.DevName = fallback;
            if (sprite != null)
            {
                Image img = Ui.Box(b.transform, Mathf.Round((HandBtnW - iconW) / 2f), 2f, iconW, 22f, Color.white);
                img.sprite = sprite;
                b.Icon = img;
            }
            return b;
        }





        private static UiButton _btnBag;


        private static UiButton BagButton(RectTransform root, float x, float y, float w, float h)
        {
            Sprite sprite = null;
            ProbeLog.Try("背包按钮贴图", () => sprite = RenderHandler.TryLoadFromAtlas("Items/items_backpack2", "simple_backpack"));
            string label = Loc.T("nightrun.battle.btn_bag");
            Func<string> tip = () => Loc.T("nightrun.battle.bag_tip", KeyBinds.Name(KeyBinds.Bag));
            UiButton b = Ui.Button(root, x, y, w, h, sprite != null ? "" : label, 16f, () => KeyBinds.Dispatch(KeyBinds.Bag, "按钮"));
            b.DevName = label;
            if (sprite != null)
            {
                Image img = Ui.Box(b.transform, Mathf.Round((w - 44f) / 2f), Mathf.Round((h - 44f) / 2f), 44f, 44f, Color.white);
                img.sprite = sprite;
                img.preserveAspect = true;
                b.Icon = img;
            }
            _devBarTips["bag"] = tip;
            b.OnHover = on =>
            {
                if (RealInputBlocked) return;
                if (on) _btnTip = tip;
                else if (_btnTip == tip) _btnTip = null;
                Refresh(false);
            };
            b.Apply();
            return b;
        }

        private static UiButton IconButton(RectTransform root, float x, float y, float w, float h, string icon, string fallback,
            Action onClick, Func<string> tip)
        {
            Sprite sprite = Art.Get(icon);
            UiButton b = Ui.Button(root, x, y, w, h, "", 16f, onClick);
            b.DevName = fallback;
            if (sprite == null) FitName(b.Label, fallback);
            else
            {
                Image img = Ui.Box(b.transform, Mathf.Round((w - 50f) / 2f), Mathf.Round((h - 50f) / 2f), 50f, 50f, Color.white);
                img.sprite = sprite;
                b.Icon = img;
            }

            if (IsWhyIcon(icon))
            {
                Func<string> plain = tip;
                tip = () => BtnTip(plain(), BarWhy(icon));
            }
            _devBarTips[icon] = tip;
            TipOnHover(b, tip);
            if (icon != "nr_icon_end" && icon != "nr_icon_intent") HoldWhilePlaying(b);
            return b;
        }


        private static void HoldWhilePlaying(params UiButton[] buttons)
        {
            foreach (UiButton b in buttons) { UiButton at = b; at.Refuse = () => RefuseWhilePlaying(BusyActKey, "按钮 " + at.DevName); }
        }

        private const string BusyActKey = "nightrun.battle.busy_act";


        private static void TipOnHover(UiButton b, Func<string> tip)
        {
            b.OnHover = on =>
            {
                if (RealInputBlocked) return;
                if (on) _btnTip = tip;
                else if (_btnTip == tip) _btnTip = null;
                Refresh(false);
            };
            b.Apply();
        }





        private static UiButton SmallIconButton(RectTransform root, float x, float y, string icon, float iconW, string fallback,
            Action onClick, Func<string> tip)
        {
            UiButton b = MakeHandIconButton(root, x, y, icon, iconW, fallback, onClick);
            HoldWhilePlaying(b);
            b.OnHover = on =>
            {
                if (RealInputBlocked) return;
                if (on) _btnTip = tip;
                else if (_btnTip == tip) _btnTip = null;
                Refresh(false);
            };
            b.Apply();
            return b;
        }


        private static void SetBtn(UiButton b, string text, bool usable, bool primary)
        {
            if (b == null) return;
            if (b.Icon == null && text != null) FitName(b.Label, text);
            b.Set(null, usable, primary);
        }


        private static void FitName(TextMeshProUGUI lab, string name)
        {
            int cut = -1;
            for (int i = name.IndexOf(' '); i >= 0; i = name.IndexOf(' ', i + 1))
                if (cut < 0 || Math.Abs(2 * i - name.Length) < Math.Abs(2 * cut - name.Length)) cut = i;
            int half = (name.Length + 1) / 2;
            string two = cut >= 0 ? name.Substring(0, cut) + "\n" + name.Substring(cut + 1) : name.Substring(0, half) + "\n" + name.Substring(half);
            if (lab.text == name || lab.text == two) return;
            float size = lab.enableAutoSizing ? lab.fontSizeMax : lab.fontSize;
            lab.enableWordWrapping = false;
            lab.enableAutoSizing = false;
            lab.fontSize = size;
            bool one = lab.GetPreferredValues(name).x <= lab.rectTransform.rect.width;
            lab.fontSizeMin = 6f;
            lab.fontSizeMax = size;
            lab.margin = one ? Vector4.zero : new Vector4(0f, 0f, 6f, 0f);
            lab.enableAutoSizing = true;
            lab.text = one ? name : two;
        }


        private static void OnMoveButton()
        {
            if (_b == null || _b.IsOver || _playing) return;
            if (_pendMove)
            {
                Pos q = _pendMovePos;
                ClearPending();
                Do(BattleAction.Move(q), OrEndTurn(Loc.T("nightrun.battle.move_fail")));
                return;
            }
            bool on = !_moveMode;
            ClearPending();
            if (on && _b.MoveReachNow <= 0)
            {

                _hint = OrEndTurn(BarWhy("nr_icon_move"));
                NoAp();
                Refresh(false);
                return;
            }
            _moveMode = on;
            _hint = on ? Loc.T("nightrun.battle.move_mode_hint") : "";
            Refresh(false);
        }






        private static void OnEndButton()
        {
            if (!PlayScreen.Fighting) return;
            if (_thinking) { _thinkGiveUp = true; return; }
            if (_playing)
            {
                _fast = !_fast;
                ProbeLog.Line("[战斗] 快进" + (_fast ? "开" : "关"));
                SetBtn(_btnEnd, Loc.T("nightrun.battle.btn_end"), true, _fast);
                return;
            }
            int left = _b.ControlledAp;
            if (left > 0 && !_endArmed)
            {
                ClearPending();
                _endArmed = true;
                ProbeLog.Line("[战斗] 结束回合：还有 " + left + " 行动点，先提醒");
                _hint = Loc.T("nightrun.battle.end_armed_hint", left);
                Refresh(false);
                return;
            }
            Do(BattleAction.EndTurn(), "");
        }


        private static float _autoEndIdle;
        private const float AutoEndDelay = 0.3f;


        private static bool NobodyLeft()
        {
            if (_b.RatsInHoles > 0) return false;
            foreach (Unit u in _b.Units)
            {
                if (u.IsAlly || u.Down || u.Body != BodyState.Up) continue;
                if (u.Mood == Mood.Pacified || u.Mood == Mood.Waiting) continue;
                return false;
            }
            return true;
        }





        internal static void AutoEndTick(float dt)
        {
            bool ready = _b != null && _holder != null && !_b.IsOver && !_playing && !_introOn
                && _b.Player != null && _menu == null && !LootWindow.IsOpen && !AskQueue.IsOpen && NobodyLeft()
                && SquadSpent();
            if (!ready) { _autoEndIdle = 0f; return; }
            _autoEndIdle += dt;
            if (_autoEndIdle < AutoEndDelay) return;
            _autoEndIdle = 0f;
            ProbeLog.Line("[战斗] 人都打倒了、行动点用完：自动结束回合（看板 369）");
            Do(BattleAction.EndTurn(), "");
        }


        private static void Undo()
        {
            if (_b == null || _b.IsOver || _playing) return;
            CloseMenu();
            ClearPending();
            if (!_b.CanUndoMove)
            {
                _hint = Loc.T("nightrun.battle.undo_fail");
                Refresh(false);
                return;
            }
            RecUndoMove();
            ProbeLog.Line("[战斗] 撤销了上一次移动，行动点 " + _b.MyAp);
            _eventsShown = _b.Events.Count;
            if (_undoLog != null) { _log.Clear(); _log.AddRange(_undoLog); }
            _undoLog = null;
            _hint = Loc.T("nightrun.battle.undo_done");
            Refresh(true);
        }


        private static void CycleTarget()
        {
            if (_b == null || _b.IsOver || _playing) return;
            Unit p = _b.Player;
            var foes = new List<Unit>();
            foreach (Unit u in _b.Units) if (IsFoe(u) && InSights(p, u)) foes.Add(u);
            foes.Sort((a, b) =>
            {
                int da = Math.Abs(a.Pos.X - p.Pos.X) + Math.Abs(a.Pos.Y - p.Pos.Y), db = Math.Abs(b.Pos.X - p.Pos.X) + Math.Abs(b.Pos.Y - p.Pos.Y);
                return da != db ? da.CompareTo(db) : a.Id.CompareTo(b.Id);
            });
            int at = foes.FindIndex(u => u.Id == _pendTargetId);
            if (FanOn() && FanAimCell().HasValue) { Pos cur = FanAimCell().Value; at = foes.FindIndex(u => u.Pos == cur); }
            ClearPending();
            if (foes.Count == 0) _hint = Loc.T("nightrun.battle.no_foe_in_sight");
            else if (ShotgunHandNow())
            {

                EnterFan(foes[(at + 1) % foes.Count].Pos);
                return;
            }
            else
            {
                Unit next = foes[(at + 1) % foes.Count];
                _pendTargetId = next.Id;
                _hint = SelectHint(next, Loc.T("nightrun.battle.select_ready_enter", KeyBinds.Name(KeyBinds.Confirm)));
            }
            Refresh(false);
        }


        private static void Confirm()
        {
            if (_b == null || _b.IsOver || _playing) return;
            if (ActConfirm()) return;
            if (_trapMode != 0) { ConfirmTrap(); return; }
            if (FanOn()) { FanFire(FanAimCell()); return; }
            if (_pendMove) OnMoveButton();
            else if (PendingTarget() != null) OnFireButton();
            else if (_endArmed) OnEndButton();
            else if (_leaveArmed) Leave();
        }

        private static void Cancel()
        {
            if (_b == null || _b.IsOver || _playing) return;
            bool had = _pendMove || _pendTargetId >= 0 || _moveMode || _endArmed || _leaveArmed || _throwKind != null || _laserPick || _trapMode != 0 || _fanAim || _actPick != null;
            CloseMenu();
            ClearPending();
            if (had) _hint = Loc.T("nightrun.battle.cancelled");
            Refresh(false);
        }









        private static int _escAteFrame = -1;
        private static EscapeUIManager _escapeUi;


        internal static void UndoEscapeMenuIfAte()
        {
            if (_escAteFrame != Time.frameCount) return;
            _escAteFrame = -1;
            if (_escapeUi == null) _escapeUi = UnityEngine.Object.FindObjectOfType<EscapeUIManager>();
            if (_escapeUi == null || _escapeUi.menuPanel == null || !_escapeUi.menuPanel.activeSelf) return;
            _escapeUi.CloseEscapeMenu();
            ProbeLog.Line("[按键] Esc 被战斗界面用掉（收菜单或退出摆方向），原版同一帧打开的暂停菜单已关回");
        }








        private static bool EscTaken()
        {
            if (UseMenu.IsOpen) { _escAteFrame = Time.frameCount; UseMenu.Close(); return true; }
            if (_ammoMenuHand >= 0) { _escAteFrame = Time.frameCount; CloseMenu(); Refresh(false); return true; }
            if (_trapMode != 0 || _fanAim || _pendMove || _pendTargetId >= 0 || _moveMode || _endArmed || _leaveArmed || _throwKind != null || _laserPick || _actPick != null || _menu != null)
            {
                _escAteFrame = Time.frameCount;
                Cancel();
                return true;
            }

            if (BagDock.EscCollapse("Esc")) return true;
            return false;
        }


        internal static void MarkEscAte() { _escAteFrame = Time.frameCount; }


        internal static bool DevEsc()
        {
            if (_b == null || _holder == null || _b.IsOver || _playing) return false;
            return EscTaken();
        }


        internal static bool KeysLive { get { return PlayScreen.Fighting && _holder != null && !RealInputBlocked && !KeyBindHelper.SuppressHotkeys; } }

        internal static void Keys()
        {
            if (!KeysReady()) { if (_playing) RefuseKeyWhilePlaying(); return; }
            DetailTick();
            if (KeyBindHelper.SuppressHotkeys || RealInputBlocked) return;
            if (_introOn) { IntroKeys(); return; }
            if (Input.GetKeyDown(KeyCode.Escape) && EscTaken()) return;


            string pressed = PressedKey();
            if (pressed != null) KeyBinds.Dispatch(pressed, "按键");
        }


        private static string PressedKey()
        {
            foreach (string id in KeyOrder)
            {

                bool down = KeyBinds.Down(id) || (id == KeyBinds.Confirm && Input.GetKeyDown(KeyCode.KeypadEnter) && !KeyBinds.AnyBoundTo(KeyCode.KeypadEnter));
                if (down) return id;
            }
            return null;
        }


        private static void RefuseKeyWhilePlaying()
        {
            if (KeyBindHelper.SuppressHotkeys || RealInputBlocked) return;
            string id = PressedKey();
            if (id == KeyBinds.Intents) ToggleIntents();
            else if (id != null) RefuseWhilePlaying(BusyActKey, "快捷键 " + id);
        }


        private static readonly string[] KeyOrder =
        {
            KeyBinds.CycleTarget, KeyBinds.Confirm, KeyBinds.Cancel, KeyBinds.EndTurn, KeyBinds.Move, KeyBinds.Charge,
            KeyBinds.Aim, KeyBinds.Reload, KeyBinds.SwitchHand, KeyBinds.Undo, KeyBinds.Intents, KeyBinds.Leave, KeyBinds.Part,
        };


        internal static bool KeysReady() { return _b != null && _holder != null && !_b.IsOver && !_playing && !AskQueue.IsOpen; }




        internal static bool KeyAction(string id, out string what)
        {
            what = id;
            if (id == KeyBinds.EndTurn && _thinking) { OnEndButton(); return true; }
            if (!KeysReady()) { what = "战斗画面没开、已打完或正在播动作"; return false; }

            if (Directing && (id == KeyBinds.CycleTarget || id == KeyBinds.Charge || id == KeyBinds.Aim || id == KeyBinds.Reload || id == KeyBinds.SwitchHand || id == KeyBinds.Part))
            {
                what = "现在操控的是友方";
                return false;
            }
            switch (id)
            {
                case KeyBinds.CycleTarget: CycleTarget(); break;
                case KeyBinds.Confirm: Confirm(); break;
                case KeyBinds.Cancel: Cancel(); break;
                case KeyBinds.EndTurn: OnEndButton(); break;
                case KeyBinds.Move: OnMoveButton(); break;
                case KeyBinds.Charge: OnChargeButton(); break;
                case KeyBinds.Aim: Do(BattleAction.Aim(_hand), AimFailKeyText()); break;
                case KeyBinds.Reload: ServiceHand(-1); break;
                case KeyBinds.SwitchHand: SelectHand(1 - _hand); break;
                case KeyBinds.Undo: Undo(); break;
                case KeyBinds.Intents: ToggleIntents(); break;
                case KeyBinds.Part: CyclePart(); break;
                case KeyBinds.Leave: Leave(); break;
                default: what = "不是战斗里按一下的动作"; return false;
            }
            return true;
        }


        private static void OnFireButton()
        {
            if (_b == null || _b.IsOver || _playing) return;

            if (ShotgunHandNow())
            {
                if (FanOn()) { FanCancel(); return; }
                Unit pt = PendingTarget();
                EnterFan(pt != null ? pt.Pos : NearestFoeCell());
                return;
            }
            Unit t = PendingTarget();
            if (t != null)
            {
                ClearPending();
                Attack(t);
                return;
            }
            Unit p = _b.Player, best = null;
            int bestD = int.MaxValue;
            foreach (Unit u in _b.Units)
            {
                if (!IsButtonFoe(u) || !InSights(p, u)) continue;
                int d = Math.Abs(u.Pos.X - p.Pos.X) + Math.Abs(u.Pos.Y - p.Pos.Y);
                if (d < bestD) { bestD = d; best = u; }
            }
            ClearPending();
            if (best == null) _hint = Loc.T("nightrun.battle.no_foe_in_sight");
            else
            {
                _pendTargetId = best.Id;
                _hint = SelectHint(best, Loc.T("nightrun.battle.select_ready"));
            }
            Refresh(false);
        }


        private static bool IsFoe(Unit u)
        {
            return u != null && !u.IsAlly && !u.Down && (u.Mood == Mood.Hostile || u.Pest);
        }





        private static bool IsButtonFoe(Unit u)
        {
            return IsFoe(u) || (u != null && !u.IsAlly && !u.Down && u.Mood == Mood.Unaware && u.Attitude == Attitude.Hostile);
        }


        private static Unit PendingTarget()
        {
            if (_pendTargetId < 0 || _b == null) return null;

            foreach (Unit u in _b.Units) if (u.Id == _pendTargetId && (IsButtonFoe(u) || (u.Id == _pendMenuId && !u.IsAlly && (!u.Down || u.Captive)))) return u;
            _pendTargetId = -1;
            return null;
        }


        private static string MoveFail(Pos p)
        {
            BattleAction a = Mine(BattleAction.Move(p));
            ActionQuote q = PlayScreen.Asked.Quote(a);
            return q.Allowed || q.OutOfReach ? MoveRangeFail() : RefusedText(a, true);
        }


        private static string MoveRangeFail()
        {
            int cells = _b.MoveCellsOf(_b.Player);
            return OrEndTurn(_b.MoveCostExtra > 0 ? Loc.TN("nightrun.battle.move_fail_range_engaged", cells, cells, _b.MoveCost())
                : Loc.TN("nightrun.battle.move_fail_range", cells, cells, _b.MoveCost()));
        }


        private static void PickMove(Pos p)
        {
            string fail = MoveFail(p);
            if (_pendMove && _pendMovePos == p)
            {
                ClearPending();
                Do(BattleAction.Move(p), fail);
                return;
            }
            bool mode = _moveMode;
            ClearPending();
            _moveMode = mode;
            ActionQuote q = PlayScreen.Asked.Quote(Mine(BattleAction.Move(p)));
            if (!q.Allowed)
            {
                NoApIfRefused(BattleAction.Move(p));
                _hint = fail;
                Refresh(false);
                return;
            }
            _pendMove = true;
            _pendMovePos = p;
            _hint = Loc.T("nightrun.battle.move_picked", q.Ap);
            Refresh(false);
        }


        private static void BuildInfo(RectTransform side)
        {













            Ui.Box(side, 0f, 0f, InfoW, SideCol.HeadH, Ui.PanelLight);
            _round = Ui.Text(side, 10f, 4f, InfoW - 54f, 30f, 16f, TextAlignmentOptions.Left, Ui.Dim);
            UiButton helpBtn = Ui.Button(side, InfoW - 40f, 4f, 32f, 28f, "?", 17f, ToggleHelp);

            helpBtn.gameObject.AddComponent<HelpPulse>().Btn = helpBtn;



            Bar[] bars;
            TextMeshProUGUI[] nums;
            _sideNeeds = _b.HeroHasNeeds;
            SideCol.Rows(side, InfoW, _sideNeeds, _b.Cfg, out bars, out nums);
            _fedBar = bars[0]; _waterBar = bars[1]; _painBar = bars[2]; _stamBar = bars[3];
            _fedText = nums[0]; _waterText = nums[1]; _painText = nums[2]; _stamText = nums[3];
            BuildHands(side);
            _allySide = Ui.Rect(side, "ally_side", 0f, 0f, InfoW, InfoH);
            _allySideSig = null;

            _chipRoot = Ui.Rect(side, "chips", SideCol.Pad, ChipsTopB, InfoW - 2f * SideCol.Pad, 200f);
            _chipSig = null;
            _logBox = Ui.Box(side, 0f, ChipsTopB, InfoW, InfoH - ChipsTopB, Ui.Panel);
            _logHead = Ui.Text(side, 10f, ChipsTopB + 4f, InfoW - 20f, 24f, 15f, TextAlignmentOptions.Left, Ui.Cyan, Loc.T("nightrun.battle.log_title"));

            _logText = Ui.Text(side, 10f, ChipsTopB + 30f, InfoW - 20f, InfoH - ChipsTopB - 36f, 15f, TextAlignmentOptions.BottomLeft, Ui.Ink);
            ShotReports.Attach(side, _logText);
            _chipRoot.SetAsLastSibling();


            _chipsBottom = ChipsTopB;
            _cardH = 0f;
            _cardRoot = Ui.Rect(side, "learn_card", 0f, 0f, InfoW, InfoH);



            _helpBox = Ui.Rect(side, "help", 0f, 0f, InfoW, InfoH);
            _info = null;
            BuildHelp();

            _sideTip = Ui.Rect(side, "side_tip", 0f, 0f, InfoW, InfoH);
        }

        private static RectTransform _chipRoot, _sideTip;
        private static Image _logBox;
        private static TextMeshProUGUI _logHead;
        private static string _chipSig;
        private static readonly List<ChipHover> _chips = new List<ChipHover>();


        private static void DrawChips()
        {
            if (_chipRoot == null) return;
            List<StatusEntry> list = StatusList.Player(_b);
            RepTrip rep = null;
            ProbeLog.Try("本趟声望", () => rep = RunSession.RepNow(_b));
            string sig = StatusList.Sig(list) + "|" + RepBlock.Sig(rep);
            if (sig == _chipSig) return;
            _chipSig = sig;
            Clear(_chipRoot);
            TipBox.Clear(_sideTip);
            float h = StatusChips.Draw(_chipRoot, InfoW - 2f * SideCol.Pad, list, _sideTip, SideCol.Pad, ChipsTopB, InfoW, InfoH, _chips);
            _chipsBottom = ChipsTopB + (h > 0f ? h + 8f : 0f);

            float rh = RepBlock.Draw(_chipRoot, -SideCol.Pad, _chipsBottom - ChipsTopB, InfoW, rep);
            if (rh > 0f) _chipsBottom += rh + 8f;

            DrawCard();
            if (_showHelp) BuildHelp();
        }


        internal static string DevArmorText { get { return _arText != null ? _arText.text : ""; } }
        internal static string DevHpText { get { return _hpText != null ? _hpText.text : ""; } }


        internal static string DevChipNames
        {
            get
            {
                if (_chips.Count == 0) return "（无）";
                var parts = new List<string>();
                foreach (ChipHover c in _chips) if (c != null) parts.Add(c.Name);
                return string.Join("　", parts.ToArray());
            }
        }


        internal static string DevChipHover(int i)
        {
            if (i < 0 || i >= _chips.Count || _chips[i] == null) return null;
            _chips[i].Show();
            return _chips[i].Tip;
        }


        internal static void DevChipLeave() { TipBox.Clear(_sideTip); }

        private static RectTransform _helpBox;
        private static bool _showHelp;

        private static void ToggleHelp()
        {
            _showHelp = !_showHelp;
            if (_showHelp) Learn.MarkHelpSeen();
            BuildHelp();
        }
    }
}
