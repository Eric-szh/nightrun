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


        private static void Build()
        {
            DestroyHolder();
            Ui.EnsureFont();


            RectTransform layer = Ui.Host();
            bool hosted = layer != null;
            if (!hosted) layer = CustomUIManager.Instance.GetLayerRoot(CustomUIManager.LAYER_OVERLAY);
            if (layer == null)
            {
                ProbeLog.Line("!! 战斗画面没拿到任何可画的层");
                return;
            }

            _holder = new GameObject("nightrun_battle", typeof(RectTransform));
            var hrt = (RectTransform)_holder.transform;
            hrt.SetParent(layer, false);
            hrt.anchorMin = Vector2.zero;
            hrt.anchorMax = Vector2.one;
            hrt.offsetMin = hrt.offsetMax = Vector2.zero;
            hrt.SetAsFirstSibling();


            var design = new GameObject("design", typeof(RectTransform));
            var drt = (RectTransform)design.transform;
            drt.SetParent(hrt, false);
            drt.anchorMin = drt.anchorMax = drt.pivot = new Vector2(0.5f, 0.5f);
            drt.sizeDelta = new Vector2(1920f, 1080f);
            hrt = drt;


            BagDock.Sync("战斗画面");
            FitAreaH(hosted ? layer.localScale.y : 0f);
            RectTransform root = Slab(hrt, "map", CanvasW, CanvasH, new Vector2(MapLeft + (CanvasW + 16f) / 2f - 960f, 540f - SideCol.SlabTop - 8f - CanvasH / 2f));
            LogOnChange("frame", "[战斗] 地图窗口外框 x " + MapLeft + "–" + (MapLeft + CanvasW + 16f) + "（设计单位），地图区域 " + AreaW + "×" + AreaH + "；右栏外框从 x " + SideCol.SlabLeft + " 起");
            BuildMap(root);
            BuildHud(root);
            _panFreeAt = _panFree.GetSiblingIndex();


            RectTransform side = Slab(hrt, "info", InfoW, InfoH, SideCol.Center);
            _devMapSlab = (RectTransform)root.parent;
            _devSideSlab = (RectTransform)side.parent;
            BuildInfo(side);



            _holder.AddComponent<PlaybackTicker>();
            Hitch.NewRoom();
            ProbeLog.Try("记下画布", LogCanvases);
        }







        private static void FitAreaH(float scale)
        {
            float freeH;
            AreaH = ComputeAreaH(scale, out freeH);
            _builtScale = scale;
            _builtBagBtn = BagDock.ButtonShown;
            LogOnChange("freeh", "[战斗] " + (BagDock.Reserving ? "背包窗口顶边 " : "背包收着，用到画面底 ") + freeH + "（画布单位），地图区域高 " + AreaH + "，底板底边 " + (SideCol.SlabTop + CanvasH + 16f));
        }





        internal const float FillAreaH = SideCol.SlabBottom - SideCol.SlabTop - 16f - HudExtraH;





        private static float ComputeAreaH(float scale, out float freeH)
        {
            freeH = BagDock.FreeH(344f);
            if (!BagDock.Reserving) return FillAreaH;
            if (scale <= 0f) scale = 0.4994f;
            float free = freeH / scale;
            return Mathf.Floor(Mathf.Clamp(free - 6f - 16f - HudExtraH - SideCol.SlabTop, 400f, MaxAreaH));
        }

        private static float _builtScale;
        private static bool _builtBagBtn;





        internal static void RelayoutIfChanged()
        {
            if (_b == null || _holder == null) return;
            float freeH;
            float want = ComputeAreaH(_builtScale, out freeH);
            if (Mathf.Abs(want - AreaH) < 0.5f && _builtBagBtn == BagDock.ButtonShown) return;
            if (_playing) { ModHelper.Delay(NightRunMod.Id, 0.2f, () => ProbeLog.Try("战斗画面重排", RelayoutIfChanged)); return; }
            LogOnChange("relayout", "[战斗] 背包" + (BagDock.Reserving ? "常驻" : "收起") + "，地图区域高 " + AreaH + " → " + want + "，按钮" + (BagDock.ButtonShown ? "有" : "无") + "，重搭战斗画面");
            Reopen();
            if (LootWindow.IsOpen) LootWindow.Replace();
        }


        internal static float DevAreaH { get { return AreaH; } }
        internal static float DevAreaHWanted() { float f; return ComputeAreaH(_builtScale, out f); }
        internal static bool DevBagButton { get { return _btnBag != null; } }


        internal static bool DevCellCenter(Pos c, out Vector2 p)
        {
            p = default(Vector2);
            Rect r;
            if (!CellsScreenRect(c, 0, out r)) return false;
            p = r.center;
            return true;
        }


        internal static string DevAreaLine { get { return AreaW + "×" + AreaH; } }

        internal static RectTransform DevMapSlab { get { return _devMapSlab; } }

        internal static RectTransform DevSideSlab { get { return _devSideSlab; } }





        internal static RectTransform Slab(RectTransform parent, string name, float w, float h, Vector2 center)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(w + 16f, h + 16f);
            rt.anchoredPosition = center;
            Image bg = go.AddComponent<Image>();
            bg.color = new Color(Ui.PanelDark.r, Ui.PanelDark.g, Ui.PanelDark.b, 0.96f);
            bg.raycastTarget = true;



            Ui.Frame(rt, 0f, 0f, w + 16f, h + 16f, 2f, Ui.Cyan);

            return Ui.Rect(rt, "content", 8f, 8f, w, h);
        }






        private static void LogCanvases()
        {
            if (!NightRunMod.Dev) return;
            foreach (Canvas c in UnityEngine.Object.FindObjectsOfType<Canvas>())
            {
                if (c == null || !c.isRootCanvas) continue;
                ProbeLog.Line("[画布] " + c.name + "　画法 " + c.renderMode + "　排序 " + c.sortingOrder + "　层 " + c.sortingLayerName
                    + "　相机 " + (c.worldCamera != null ? c.worldCamera.name : "无"));
            }
        }





        private static void BuildMap(RectTransform root)
        {
            Grid g = _b.Grid;



            _cell = Mathf.Floor(Mathf.Min(MaxCell, Mathf.Min(AreaW / g.W, (AreaH - 2f) / (g.H + WallLift))));


            _bigRoom = _cell < MinCell;
            if (_bigRoom)
            {
                _cellFit = FitCell(g);
                _cellZoomMax = Mathf.Floor(MinCell * ZoomMaxFactor);
                _cell = _zoomCell > 0f ? Mathf.Clamp(Mathf.Round(_zoomCell), _cellFit, _cellZoomMax) : MinCell;
            }
            Layout(g, _cell, out _ox, out _oy, out _pxMax, out _pyMax);
            if (_panReset)
            {
                _panReset = false;
                Vector2 me = new Vector2(_ox + _b.Hero.Pos.X * _cell + _cell / 2f, _oy + _b.Hero.Pos.Y * _cell + _cell / 2f);
                _px = _tpx = Mathf.Round(Mathf.Clamp(me.x - AreaW / 2f, 0f, _pxMax));
                _py = _tpy = Mathf.Round(Mathf.Clamp(me.y - BoardY - AreaH / 2f, 0f, _pyMax));
            }
            else if (_zoomAnchor)
            {

                _zoomAnchor = false;
                _px = _tpx = Mathf.Round(Mathf.Clamp(_ox + _zoomGrid.x * _cell - _zoomView.x, -_padL, _pxMax));
                _py = _tpy = Mathf.Round(Mathf.Clamp(_oy + _zoomGrid.y * _cell - BoardY - _zoomView.y, 0f, _pyMax + _padB));
            }
            else
            {
                _px = _tpx = Mathf.Clamp(_px, -_padL, _pxMax);
                _py = _tpy = Mathf.Clamp(_py, 0f, _pyMax + _padB);
            }
            if (_bigRoom) ProbeLog.Line("[战斗] 房间 " + g.W + "×" + g.H + " 放不下，格子 " + _cell + "（缩放 " + _cellFit + " 到 " + _cellZoomMax + "），可平移 横 " + _pxMax + " 竖 " + _pyMax);


            _view = Ui.Rect(root, "view", 0f, BoardY, AreaW, AreaH);
            _view.gameObject.AddComponent<RectMask2D>();

            Ui.Box(_view, 0f, 0f, AreaW, AreaH, new Color(0.05f, 0.045f, 0.06f));
            _pan = Ui.Rect(_view, "pan", 0f, -BoardY, CanvasW, CanvasH);
            _appliedPx = _appliedPy = float.NaN;





            bool mates = _b.Guns.Mods.HasAllies;
            foreach (Unit u in _b.Units) if (IsMate(u)) { mates = true; break; }
            float ex = _bigRoom ? Mathf.Round(AreaW * 0.3f) : mates ? 500f : 0f, ey = _bigRoom ? Mathf.Round(AreaH * 0.3f) : mates ? 180f : 0f;
            float outW = AreaW + _pxMax + 2f * ex, outH = AreaH + _pyMax + 2f * ey;
            RectTransform outside = Ui.Rect(_pan, "outside", -ex, BoardY - ey, outW, outH);
            outside.gameObject.AddComponent<RectMask2D>();
            Ui.Box(outside, 0f, 0f, outW, outH, new Color(0.05f, 0.045f, 0.06f));
            var dark = new Color(0.30f, 0.29f, 0.34f);
            int gx0 = -Mathf.CeilToInt((_ox + ex) / _cell) - 1, gx1 = g.W + Mathf.CeilToInt((outW - ex - _ox - g.W * _cell) / _cell) + 1;
            int gy0 = -Mathf.CeilToInt((_oy - BoardY + ey) / _cell) - 1, gy1 = g.H + Mathf.CeilToInt((BoardY - ey + outH - _oy - g.H * _cell) / _cell) + 1;
            bool upFloor = InUpper && UpperFloorData();
            for (int y = upFloor ? gy1 : gy0; y < gy1; y++)
            {
                for (int x = gx0; x < gx1; x++)
                {
                    if (x >= 0 && y >= 0 && x < g.W && y < g.H && g.Get(new Pos(x, y)) != Terrain.Void) continue;
                    bool fx, fy;
                    Sprite s = FloorSprite(x, y, out fx, out fy);
                    if (s == null) continue;
                    Image tile = Ui.Box(outside, ex + _ox + x * _cell, ey + _oy - BoardY + y * _cell, _cell, _cell, dark);
                    tile.sprite = s;
                    RectTransform trt = tile.rectTransform;
                    trt.pivot = new Vector2(0.5f, 0.5f);
                    trt.anchoredPosition = new Vector2(ex + _ox + x * _cell + _cell / 2f, -(ey + _oy - BoardY + y * _cell + _cell / 2f));
                    trt.localScale = new Vector3(fx ? -1f : 1f, fy ? -1f : 1f, 1f);
                }
            }

            _floorLayer = Ui.Rect(_pan, "floor", 0f, 0f, CanvasW, CanvasH);
            if (upFloor) upFloor = UpperFloor(outside, ex, ey, gx0, gy0, gx1, gy1, dark);
            _hoodLayer = Ui.Rect(_pan, "hood", 0f, 0f, CanvasW, CanvasH);
            _tintLayer = Ui.Rect(_pan, "tint", 0f, 0f, CanvasW, CanvasH);
            _rangeLayer = Ui.Rect(_pan, "range", 0f, 0f, CanvasW, CanvasH);
            _rangeSig = null;
            _squadMarks = Ui.Rect(_pan, "squad_marks", 0f, 0f, CanvasW, CanvasH);
            _objectLayer = Ui.Rect(_pan, "objects", 0f, 0f, CanvasW, CanvasH);
            _topLayer = Ui.Rect(_pan, "top", 0f, 0f, CanvasW, CanvasH);



            _aimLayer = Ui.Rect(_pan, "aim", 0f, 0f, CanvasW, CanvasH);

            _tagLayer = Ui.Rect(_pan, "tags", 0f, 0f, CanvasW, CanvasH);
            _clickLayer = Ui.Rect(_pan, "click", 0f, 0f, CanvasW, CanvasH);
            _statusLayer = Ui.Rect(_pan, "status", 0f, 0f, CanvasW, CanvasH);
            _fxLayer = Ui.Rect(_pan, "fx", 0f, 0f, CanvasW, CanvasH);
            _boxLayer = Ui.Rect(_pan, "boxes", 0f, 0f, CanvasW, CanvasH);

            _squadRoot = Ui.Rect(root, "squad", 0f, 0f, CanvasW, CanvasH);
            _squadFade = _squadRoot.gameObject.AddComponent<CanvasGroup>();
            _squadSig = null;

            _panFree = Ui.Rect(root, "panfree", 0f, 0f, CanvasW, CanvasH);
            _tipLayer = Ui.Rect(_panFree, "tip", 0f, 0f, CanvasW, CanvasH);
            _menuLayer = Ui.Rect(_panFree, "menu", 0f, 0f, CanvasW, CanvasH);
            ApplyPan();
            _menu = null;

            _tints = new Image[g.W, g.H];
            for (int y = 0; y < g.H; y++)
            {
                for (int x = 0; x < g.W; x++)
                {
                    Pos p = new Pos(x, y);
                    if (g.Get(p) == Terrain.Void) continue;
                    float px = _ox + x * _cell, py = _oy + y * _cell;




                    bool flipX = false, flipY = false;
                    Sprite floorSprite = upFloor ? null : FloorSprite(x, y, out flipX, out flipY);

                    Image tile = upFloor ? null : Ui.Box(_floorLayer, px, py, _cell, _cell, Ambient);
                    if (upFloor) { }
                    else if (floorSprite != null)
                    {
                        tile.sprite = floorSprite;
                        RectTransform trt = tile.rectTransform;
                        trt.pivot = new Vector2(0.5f, 0.5f);
                        trt.anchoredPosition = new Vector2(px + _cell / 2f, -(py + _cell / 2f));
                        trt.localScale = new Vector3(flipX ? -1f : 1f, flipY ? -1f : 1f, 1f);
                    }
                    else
                    {
                        float v = ((x * 7 + y * 13) % 5 - 2) * 0.006f;
                        tile.color = new Color(ColFloor.r + v, ColFloor.g + v, ColFloor.b + v);
                    }

                    Ui.Box(_floorLayer, px + _cell - 1f, py, 1f, _cell, ColLine);
                    Ui.Box(_floorLayer, px, py + _cell - 1f, _cell, 1f, ColLine);

                    if (!HasFloor(x, y - 1)) Ui.Box(_floorLayer, px, py - _cell * 0.30f, _cell, _cell * 0.30f, ColWallFront);
                    if (!HasFloor(x - 1, y)) Ui.Box(_floorLayer, px - 3f, py, 3f, _cell, ColEdge);
                    if (!HasFloor(x + 1, y)) Ui.Box(_floorLayer, px + _cell, py, 3f, _cell, ColEdge);
                    if (!HasFloor(x, y + 1)) Ui.Box(_floorLayer, px, py + _cell, _cell, 3f, ColEdge);

                    _tints[x, y] = Ui.Box(_tintLayer, px, py, _cell, _cell, TintNone);


                    Image click = Ui.Box(_clickLayer, px, py, _cell, _cell, TintNone, true);
                    BattleCell cell = click.gameObject.AddComponent<BattleCell>();
                    cell.X = x;
                    cell.Y = y;
                }
            }
        }





        private static Sprite FloorSprite(int x, int y, out bool flipX, out bool flipY)
        {
            int bx = x >> 1, by = y >> 1;
            uint k = (uint)(bx * 73856093 ^ by * 19349663 ^ 0x5bd1e995);
            k = (k * 2654435761u) >> 8;
            flipX = ((k >> 2) & 1) != 0;
            flipY = ((k >> 3) & 1) != 0;
            int qx = flipX ? 1 - (x & 1) : x & 1, qy = flipY ? 1 - (y & 1) : y & 1;
            return Art.Get(FloorPrefix + (k % 4) + qx + qy);
        }

        private static bool HasFloor(int x, int y)
        {
            Pos p = new Pos(x, y);
            return _b.Grid.InBounds(p) && _b.Grid.Get(p) != Terrain.Void;
        }

        private static int _panFreeAt;


        private static void MenuOverBar(bool over)
        {
            if (_panFree == null) return;
            int at = over ? _panFree.parent.childCount - 1 : _panFreeAt;
            if (_panFree.GetSiblingIndex() != at) _panFree.SetSiblingIndex(at);
        }

        private static float _hintX;
        private static int _leaveSlots;


        private static void PlaceHint(int n)
        {
            if (_hintText == null) return;
            RectTransform r = _hintText.rectTransform;
            float x = LeaveSlotX(n);
            if (r.anchoredPosition.x == x) return;
            r.sizeDelta = new Vector2(r.sizeDelta.x - (x - r.anchoredPosition.x), r.sizeDelta.y);
            r.anchoredPosition = new Vector2(x, r.anchoredPosition.y);
        }





        private static void BuildHud(RectTransform root)
        {
            _barDrawn = false;

            const float pipW = 13f, pipGap = 2f, labelW = 42f, numW = 68f;
            float ten = 10 * (pipW + pipGap);

            float bar10 = ten, num = numW;


            float x = AreaW - (labelW + 3 * 34f);
            _apLabel = Ui.Text(root, x, 4f, labelW, 28f, 17f, TextAlignmentOptions.Left, Ui.Ink, Loc.T("nightrun.battle.hud_ap"));
            _apBar = StatBar(root, x + labelW, 3 * 34f - 6f, _b.Cfg.ActionPoints, true);

            _apExtra = Ui.Text(root, x + labelW, 4f, 3 * 34f - 12f, 28f, 16f, TextAlignmentOptions.Right, Ui.Ink);
            BuildApFlash(root, x + labelW, 3 * 34f - 6f);
            x -= 16f + labelW + bar10 + num;
            Ui.Text(root, x, 4f, labelW, 28f, 17f, TextAlignmentOptions.Left, Ui.Ink, Loc.T("nightrun.battle.hud_hp"));
            _hpBar = StatBar(root, x + labelW, bar10 - pipGap, _b.HeroMaxHp, false);
            _hpBar.Extra = Ui.Box(root, x + labelW + 4f, 10f, 0f, 16f, Color.white);
            _hpBar.Extra.enabled = false;
            _hpText = Ui.Text(root, x + labelW + bar10 + 2f, 4f, num, 28f, 15f, TextAlignmentOptions.Left, Ui.Dim);
            _hpText.enableWordWrapping = false;

            _arBar = null; _arText = null;
            if (_b.HeroArmorMax > 0)
            {
                const float arLabelW = 56f, arBarW = 96f;
                x -= 16f + arLabelW + arBarW + 2f + num;
                Ui.Text(root, x, 4f, arLabelW, 28f, 17f, TextAlignmentOptions.Left, Ui.Ink, Loc.T("nightrun.battle.hud_armor"));
                _arBar = StatBar(root, x + arLabelW, arBarW, _b.HeroArmorMax, false);
                _arText = Ui.Text(root, x + arLabelW + arBarW + 2f, 4f, num, 28f, 15f, TextAlignmentOptions.Left, Ui.Dim);
                _arText.enableWordWrapping = false;
            }


            _objective = Ui.Text(root, 0f, -1f, x - 18f, 40f, 19f, TextAlignmentOptions.Left, Ui.Ink);
            _objective.enableWordWrapping = true;
            _objective.enableAutoSizing = true;
            _objective.fontSizeMin = 13f;
            _objective.fontSizeMax = 19f;

            BuildAlertBar(root, x);



            float rowY = BarY + 6f;
            const float rowH = HandRowH, gap = 8f, iconW = BarIconW;
            _hudRoot = root;
            _barRowY = rowY;

            root = BuildBarRoot(root);
            float bx = AreaW - (8f * iconW + 7f * gap) - SkillGroupGap - SkillAreaW;
            _barPermX = bx;


            float hintX = 0f;
            _btnBag = null;
            if (BagDock.ButtonShown)
            {
                _btnBag = BagButton(root, 0f, rowY, iconW, rowH);
                hintX = iconW + gap;
            }



            _btnLeave = IconButton(root, hintX, rowY, iconW, rowH, "nr_icon_leave", Loc.T("nightrun.battle.btn_leave"), Leave,
                () => _leaveArmed && !string.IsNullOrEmpty(_hint) ? _hint
                    : Loc.T(_b != null && _b.Corridor ? "nightrun.battle.leave_tip_corridor" : "nightrun.battle.leave_tip", KeyBinds.Name(KeyBinds.Leave)));
            _btnLeave.EdgeOn = Ui.Bad;
            _btnLeave.EdgeOff = Ui.Rust;
            hintX += iconW + gap;

            _btnShed = null;
            if (_b != null && _b.PerkShed)
            {
                _btnShed = IconButton(root, hintX, rowY, iconW, rowH, "nr_icon_shed", Loc.T("nightrun.battle.btn_shed"), Shed,
                    () => Loc.T("nightrun.battle.shed_tip"));
                _btnShed.EdgeOn = Ui.Bad;
                _btnShed.EdgeOff = Ui.Rust;
                hintX += iconW + gap;
            }
            _hintX = hintX;
            _leaveSlots = 0;
            _hintText = Ui.Text(root, hintX, rowY, bx - 12f - hintX, rowH, 17f, TextAlignmentOptions.Left, Ui.Warn);
            _hintText.enableWordWrapping = true;
            _hintText.enableAutoSizing = true;
            _hintText.fontSizeMin = 11f;
            _hintText.fontSizeMax = 17f;

            _skillRoot = Ui.Rect(root, "skill_bar", 0f, 0f, CanvasW, CanvasH);
            _skillSig = null;
            _allyRoot = Ui.Rect(root, "ally_bar", 0f, 0f, CanvasW, CanvasH);
            _allySig = null;
            _actBtns.Clear();
            _groupBtns.Clear();
            _skillBtns.Clear();
            _skillTips.Clear();







            _btnMove = IconButton(root, bx + 0 * (iconW + gap), rowY, iconW, rowH, "nr_icon_move", Loc.T("nightrun.battle.btn_move"), OnMoveButton,
                () => _pendMove ? Loc.T("nightrun.battle.move_confirm_tip", PlayScreen.Asked.Quote(Mine(BattleAction.Move(_pendMovePos))).Ap)
                    : _moveMode ? Loc.T("nightrun.battle.move_mode_tip")
                    : _b.MoveButtonAp > 0 ? Loc.T("nightrun.battle.move_tip", _b.MoveButtonAp, KeyBinds.Name(KeyBinds.Move))
                    : Loc.T("nightrun.battle.move_tip_free", KeyBinds.Name(KeyBinds.Move)));
            _btnFire = IconButton(root, bx + 1 * (iconW + gap), rowY, iconW, rowH, "nr_icon_fire", Loc.T("nightrun.battle.btn_attack"), OnFireButton, FireTip);

            _btnCharge = IconButton(root, bx + 2 * (iconW + gap), rowY, iconW, rowH, "nr_icon_act_charge", Loc.T("nightrun.battle.btn_charge"), OnChargeButton, ChargeBtnTip);
            _btnAim = IconButton(root, bx + 3 * (iconW + gap), rowY, iconW, rowH, "nr_icon_aim", Loc.T("nightrun.battle.btn_aim"),
                () => Do(BattleAction.Aim(_hand), AimFailText()),
                () => AimTip());
            _btnReload = null;

            _btnBreathe = IconButton(root, bx + 4 * (iconW + gap), rowY, iconW, rowH, "nr_icon_breathe", Loc.T("nightrun.skill.breathe"),
                () => PickSkill(SkillRow.Breathe), () => SkillTip(SkillRow.Breathe));
            _btnUndo = IconButton(root, bx + 5 * (iconW + gap), rowY, iconW, rowH, "nr_icon_undo", Loc.T("nightrun.battle.btn_undo"), Undo,
                () => Loc.T("nightrun.battle.undo_tip", KeyBinds.Name(KeyBinds.Undo)));
            _btnIntent = IconButton(root, bx + 6 * (iconW + gap), rowY, iconW, rowH, "nr_icon_intent", Loc.T("nightrun.battle.btn_intent"), ToggleIntents,
                () => _showAllIntents ? Loc.T("nightrun.battle.intents_hide_tip", KeyBinds.Name(KeyBinds.Intents)) : Loc.T("nightrun.battle.intents_show_tip", KeyBinds.Name(KeyBinds.Intents)));
            _btnEnd = IconButton(root, bx + 7 * (iconW + gap), rowY, iconW, rowH, "nr_icon_end", Loc.T("nightrun.battle.btn_end"), OnEndButton,
                () => _thinking ? Loc.T(_thinkFriends ? "nightrun.battle.no_wait_friends_tip" : "nightrun.battle.no_wait_tip") : _playing ? (_fast ? Loc.T("nightrun.battle.end_fast_on_tip") : Loc.T("nightrun.battle.end_fast_tip", KeyBinds.Name(KeyBinds.FastForward)))
                    : _endArmed ? Loc.T("nightrun.battle.end_armed_tip")
                    : Loc.T("nightrun.battle.end_tip", KeyBinds.Name(KeyBinds.EndTurn)));
            _barPermRight = bx + 8f * iconW + 7f * gap;
        }
    }
}
