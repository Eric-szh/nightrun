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

            _panFree.SetAsLastSibling();
            _fixedLayer = Ui.Rect(root, "fixed", 0f, 0f, CanvasW, CanvasH);
            _btnTipRoot.SetAsLastSibling();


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
            Ui.Cover(bg);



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


            _cell = FitCell(g);
            Layout(g, _cell, out _ox, out _oy);
            if (_panReset)
            {
                _panReset = false;
                _scale = 1f;
                _px = _py = 0f;
                _edgeWho.Clear();
            }
            Vector2 cam = ClampCam(new Vector2(_px, _py), _scale = Mathf.Clamp(_scale, MinScale, MaxScale));
            _px = _tpx = cam.x;
            _py = _tpy = cam.y;
            _zoomAnim = _homing = false;



            _window = Ui.Rect(root, "window", -Win, -Win, CanvasW + 2f * Win, CanvasH + 2f * Win);
            _window.gameObject.AddComponent<RectMask2D>();

            Ui.Box(_window, 0f, 0f, CanvasW + 2f * Win, CanvasH + 2f * Win, OutBg);
            _view = Ui.Rect(_window, "view", Win, Win + BoardY, AreaW, AreaH);
            _pan = Ui.Rect(_view, "pan", 0f, -BoardY, CanvasW, CanvasH);
            _appliedPx = _appliedPy = float.NaN;



            float ex = Mathf.Round(AreaW * 0.9f), ey = Mathf.Round(AreaH * 0.9f) + 120f;
            float outW = AreaW + 2f * ex, outH = AreaH + 2f * ey;
            RectTransform outside = Ui.Rect(_pan, "outside", -ex, BoardY - ey, outW, outH);
            outside.gameObject.AddComponent<RectMask2D>();
            int gx0 = -Mathf.CeilToInt((_ox + ex) / _cell) - 1, gx1 = g.W + Mathf.CeilToInt((outW - ex - _ox - g.W * _cell) / _cell) + 1;
            int gy0 = -Mathf.CeilToInt((_oy - BoardY + ey) / _cell) - 1, gy1 = g.H + Mathf.CeilToInt((BoardY - ey + outH - _oy - g.H * _cell) / _cell) + 1;
            if (InUpper) _upSalt = MapSalt();
            bool upFloor = InUpper && UpperFloorData();
            BuildOutside(outside, ex + _ox, ey + _oy - BoardY, gx0, gy0, gx1, gy1);

            _floorLayer = Ui.Rect(_pan, "floor", 0f, 0f, CanvasW, CanvasH);
            if (upFloor) UpperFloor();

            _lamps = InUpper ? new List<Lamp>() : SceneLamps();
            bool lights = !InUpper && (_lamps.Count > 0 || SceneAmbient() != Color.white);
            RectTransform tiles = lights ? Ui.Rect(_floorLayer, "tiles", 0f, 0f, CanvasW, CanvasH) : _floorLayer;
            RectTransform lit = lights ? Ui.Rect(_floorLayer, "lights", 0f, 0f, CanvasW, CanvasH) : null;
            _markLayer = Ui.Rect(_pan, "marks", 0f, 0f, CanvasW, CanvasH);
            _markSig = 17;
            BuildShade(Ui.Rect(_pan, "shade", 0f, 0f, CanvasW, CanvasH), g);
            _standLayer = Ui.Rect(_pan, "standing", 0f, 0f, CanvasW, CanvasH);
            _hoodLayer = Ui.Rect(_pan, "hood", 0f, 0f, CanvasW, CanvasH);
            _tintLayer = Ui.Rect(_pan, "tint", 0f, 0f, CanvasW, CanvasH);
            _rangeLayer = Ui.Rect(_pan, "range", 0f, 0f, CanvasW, CanvasH);
            _rangeSig = null;
            _squadMarks = Ui.Rect(_pan, "squad_marks", 0f, 0f, CanvasW, CanvasH);
            BuildLinks(Ui.Rect(_pan, "links", _ox, _oy, CanvasW, CanvasH));
            _objectLayer = Ui.Rect(_pan, "objects", 0f, 0f, CanvasW, CanvasH);
            _topLayer = Ui.Rect(_pan, "top", 0f, 0f, CanvasW, CanvasH);



            _aimLayer = Ui.Rect(_pan, "aim", 0f, 0f, CanvasW, CanvasH);

            _tagLayer = Ui.Rect(_pan, "tags", 0f, 0f, CanvasW, CanvasH);
            _clickLayer = Ui.Rect(_pan, "click", 0f, 0f, CanvasW, CanvasH);
            _statusLayer = Ui.Rect(_pan, "status", 0f, 0f, CanvasW, CanvasH);
            _fxLayer = Ui.Rect(_pan, "fx", 0f, 0f, CanvasW, CanvasH);
            _boxLayer = Ui.Rect(_view, "boxes", 0f, -BoardY, CanvasW, CanvasH);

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

                    Image tile = upFloor ? null : Ui.Box(tiles, px, py, _cell, _cell, Ambient);
                    if (upFloor) { }
                    else if (floorSprite != null)
                    {
                        LayTile(tile, floorSprite, px, py, _cell, flipX, flipY);
                    }
                    else
                    {
                        float v = ((x * 7 + y * 13) % 5 - 2) * 0.006f;
                        tile.color = new Color(ColFloor.r + v, ColFloor.g + v, ColFloor.b + v);
                    }

                    Ui.Box(_floorLayer, px + _cell - 1f, py, 1f, _cell, ColLine);
                    Ui.Box(_floorLayer, px, py + _cell - 1f, _cell, 1f, ColLine);

                    _tints[x, y] = Ui.Box(_tintLayer, px, py, _cell, _cell, TintNone);


                    Image click = Ui.Box(_clickLayer, px, py, _cell, _cell, TintNone, true);
                    BattleCell cell = click.gameObject.AddComponent<BattleCell>();
                    cell.X = x;
                    cell.Y = y;
                }
            }
            if (lit != null)
            {
                BuildSceneLights(lit);
                RectTransform steam = Ui.Rect(_pan, "steam", 0f, 0f, CanvasW, CanvasH);
                steam.SetSiblingIndex(_aimLayer.GetSiblingIndex());
                BuildSteam(steam);
            }
        }


        private static void LayTile(Image tile, Sprite s, float px, float py, float cell, bool fx, bool fy)
        {
            tile.sprite = s;
            RectTransform t = tile.rectTransform;
            t.pivot = new Vector2(0.5f, 0.5f);
            t.anchoredPosition = new Vector2(px + cell / 2f, -(py + cell / 2f));
            t.localScale = new Vector3(fx ? -1f : 1f, fy ? -1f : 1f, 1f);
        }





        private static Sprite FloorSprite(int x, int y, out bool flipX, out bool flipY)
        {
            return Tile("floor", FloorPiece(x, y, out flipX, out flipY));
        }

        private static string FloorPiece(int x, int y, out bool flipX, out bool flipY)
        {
            int bx = x >> 1, by = y >> 1;
            uint k = (uint)(bx * 73856093 ^ by * 19349663 ^ 0x5bd1e995);
            k = (k * 2654435761u) >> 8;
            flipX = ((k >> 2) & 1) != 0;
            flipY = ((k >> 3) & 1) != 0;
            int qx = flipX ? 1 - (x & 1) : x & 1, qy = flipY ? 1 - (y & 1) : y & 1;
            return "" + (k % 4) + qx + qy;
        }

        private static bool HasFloor(int x, int y)
        {
            Pos p = new Pos(x, y);
            return _b.Grid.InBounds(p) && _b.Grid.Get(p) != Terrain.Void;
        }





        private static void BuildHud(RectTransform root)
        {
            _barDrawn = false;
            _hudRoot = root;
            const float iconW = BarIconW, rowH = HandRowH;
            _barRowY = CanvasH - Edge - rowH;


            RectTransform task;
            _hudTask = NewBlock(root, "top_task", false, out task);
            _taskBack = Ui.Rect(task, "back", 0f, 0f, CanvasW, CanvasH);
            _objective = Ui.Text(task, 0f, TopY, TaskMinW, TopH, 19f, TextAlignmentOptions.Center, Ui.Ink);
            _objective.enableWordWrapping = true;
            _objective.enableAutoSizing = true;
            _objective.fontSizeMin = 13f;
            _objective.fontSizeMax = 19f;
            BuildAlertBar(task);
            DrawTaskBox(false, TaskMinW);


            RectTransform life;
            _hudLife = NewBlock(root, "top_life", false, out life);
            _lifeBack = Ui.Rect(life, "back", 0f, 0f, CanvasW, CanvasH);
            _lifeSig = null;
            const float pipW = 13f, pipGap = 2f, labelW = 42f, numW = 68f;
            const float bar10 = 10 * (pipW + pipGap), group = labelW + bar10 + 2f + numW, arLabelW = 56f, arBarW = 96f, arW = arLabelW + arBarW + 2f + numW;
            bool armor = _b.HeroArmorMax > 0;
            _lifeRight = CanvasW - Edge;
            _lifeBarsX = _lifeRight - 10f - group - (armor ? 16f + arW : 0f);
            float x = _lifeBarsX, hpY = TopY + 5f, apY = TopY + 36f;
            Ui.Text(life, x, hpY, labelW, 28f, 17f, TextAlignmentOptions.Left, Ui.Ink, Loc.T("nightrun.battle.hud_hp"));
            _hpBar = StatBar(life, x + labelW, bar10 - pipGap, _b.HeroMaxHp, false, hpY + 2f);
            _hpBar.Extra = Ui.Box(life, x + labelW + 4f, hpY + 6f, 0f, 16f, Color.white);
            _hpBar.Extra.enabled = false;
            _hpText = Ui.Text(life, x + labelW + bar10 + 2f, hpY, numW, 28f, 15f, TextAlignmentOptions.Left, Ui.Dim);
            _hpText.enableWordWrapping = false;
            _apLabel = Ui.Text(life, x, apY, labelW, 28f, 17f, TextAlignmentOptions.Left, Ui.Ink, Loc.T("nightrun.battle.hud_ap"));
            _apBar = StatBar(life, x + labelW, 3 * 34f - 6f, _b.Cfg.ActionPoints, true, apY + 2f);
            Ui.PonderArea(life, x, apY, labelW + 3 * 34f - 6f, 28f, "bar:ap");

            _apExtra = Ui.Text(life, x + labelW, apY, 3 * 34f - 12f, 28f, 16f, TextAlignmentOptions.Right, Ui.Ink);
            BuildApFlash(life, x + labelW, apY + 2f, 3 * 34f - 6f);
            _arBar = null; _arText = null;
            if (armor)
            {
                float ax = x + group + 16f;
                Ui.Text(life, ax, hpY, arLabelW, 28f, 17f, TextAlignmentOptions.Left, Ui.Ink, Loc.T("nightrun.battle.hud_armor"));
                _arBar = StatBar(life, ax + arLabelW, arBarW, _b.HeroArmorMax, false, hpY + 2f);
                _arText = Ui.Text(life, ax + arLabelW + arBarW + 2f, hpY, numW, 28f, 15f, TextAlignmentOptions.Left, Ui.Dim);
                _arText.enableWordWrapping = false;
            }


            RectTransform bar = BuildBarRoot(root);
            RectTransform left, mid, rightRoot;
            _hudLeft = NewBlock(bar, "left_bar", true, out left);
            _gearShift = 0f;
            _leftBack = Ui.Rect(left, "back", 0f, 0f, CanvasW, CanvasH);


            _btnBag = BagDock.ButtonShown ? BagButton(left, Edge, RowY(1), iconW, rowH) : null;


            _btnLeave = IconButton(left, Edge, RowY(0), iconW, rowH, "nr_icon_leave", Loc.T("nightrun.battle.btn_leave"), Leave,
                () => _leaveArmed && !string.IsNullOrEmpty(_hint) ? _hint
                    : Loc.T(_b != null && _b.Corridor ? "nightrun.battle.leave_tip_corridor" : "nightrun.battle.leave_tip", KeyBinds.Name(KeyBinds.Leave)));
            _btnLeave.Ponder = () => new[] { "button:leave" };
            _btnLeave.EdgeOn = Ui.Bad;
            _btnLeave.EdgeOff = Ui.Rust;

            _btnShed = null;
            _leftRows = 2;
            if (_b.PerkShed)
            {
                Vector2 at = LeftExtraSlot(0);
                _btnShed = IconButton(left, at.x, at.y, iconW, rowH, "nr_icon_shed", Loc.T("nightrun.battle.btn_shed"), Shed,
                    () => Loc.T("nightrun.battle.shed_tip"));
                _btnShed.EdgeOn = Ui.Bad;
                _btnShed.EdgeOff = Ui.Rust;
            }
            _leftSkillRoot = Ui.Rect(left, "left_skill", 0f, 0f, CanvasW, CanvasH);


            _hudSquad = NewBlock(bar, "squad", true, out _squadRoot);
            _squadSig = null;

            _hudMid = NewBlock(bar, "mid_bar", true, out mid);

            _skillRoot = Ui.Rect(mid, "skill_bar", 0f, 0f, CanvasW, CanvasH);
            _skillSig = null;
            _allyRoot = Ui.Rect(mid, "ally_bar", 0f, 0f, CanvasW, CanvasH);
            _allySig = null;
            _actBtns.Clear();
            _groupBtns.Clear();
            _skillBtns.Clear();
            _skillTips.Clear();
            _permRoot = Ui.Rect(mid, "perm_bar", 0f, 0f, CanvasW, CanvasH);

            _hudRight = NewBlock(bar, "right_bar", true, out rightRoot);
            _rightBack = Ui.Rect(rightRoot, "back", 0f, 0f, CanvasW, CanvasH);
            _rightSkillRoot = Ui.Rect(rightRoot, "right_skill", 0f, 0f, CanvasW, CanvasH);






            _btnMove = IconButton(_permRoot, 0f, RowY(0), iconW, rowH, IconOf("button:move"), WordOf("button:move"), OnMoveButton,
                () => _pendMove ? Loc.T("nightrun.battle.move_confirm_tip", PlayScreen.Asked.Quote(MoveTo(_pendMovePos)).Ap)
                    : _moveMode ? Loc.T("nightrun.battle.move_mode_tip")
                    : _b.MoveButtonAp > 0 ? Loc.T("nightrun.battle.move_tip", _b.MoveButtonAp, KeyBinds.Name(KeyBinds.Move))
                    : Loc.T("nightrun.battle.move_tip_free", KeyBinds.Name(KeyBinds.Move)));
            _btnFire = IconButton(_permRoot, BarStep, RowY(0), iconW, rowH, IconOf("button:fire"), WordOf("button:fire"), OnFireButton, FireTip);
            _btnFire.Ponder = () => new[] { "button:fire" };

            _btnCharge = IconButton(_permRoot, 2 * BarStep, RowY(0), iconW, rowH, IconOf("button:charge"), WordOf("button:charge"), OnChargeButton, ChargeBtnTip);
            _btnCharge.Ponder = () => new[] { "button:charge" };
            _btnAim = IconButton(_permRoot, 3 * BarStep, RowY(0), iconW, rowH, IconOf("button:aim"), WordOf("button:aim"),
                () => Do(BattleAction.Aim(_hand), AimFailText()),
                () => AimTip());
            _btnAim.Ponder = () => new[] { "button:aim" };

            _btnBreathe = IconButton(_permRoot, 4 * BarStep, RowY(0), iconW, rowH, "nr_icon_breathe", Loc.T("nightrun.skill.breathe"),
                () => PickSkill(SkillRow.Breathe), () => SkillTip(SkillRow.Breathe));
            _btnBreathe.Ponder = () => SkillTags(SkillRow.Breathe);
            _btnUndo = IconButton(rightRoot, UndoX, RowY(1), iconW, rowH, IconOf("button:undo"), WordOf("button:undo"), Undo,
                () => Loc.T("nightrun.battle.undo_tip", KeyBinds.Name(KeyBinds.Undo)));
            _btnMove.Ponder = () => new[] { "button:move" };
            _btnUndo.Ponder = () => new[] { "button:undo" };
            _btnIntent = IconButton(rightRoot, UndoX, RowY(0), iconW, rowH, IconOf("button:intents"), WordOf("button:intents"), ToggleIntents,
                () => _showAllIntents ? Loc.T("nightrun.battle.intents_hide_tip", KeyBinds.Name(KeyBinds.Intents)) : Loc.T("nightrun.battle.intents_show_tip", KeyBinds.Name(KeyBinds.Intents)));
            _btnIntent.Ponder = () => new[] { "button:intents" };
            _btnEnd = IconButton(rightRoot, EndX, RowY(1), EndW, BarRowStep + rowH, IconOf("button:end"), WordOf("button:end"), OnEndButton,
                () => _thinking ? Loc.T(_thinkFriends ? "nightrun.battle.no_wait_friends_tip" : "nightrun.battle.no_wait_tip") : _playing ? (_fast ? Loc.T("nightrun.battle.end_fast_on_tip") : Loc.T("nightrun.battle.end_fast_tip", KeyBinds.Name(KeyBinds.FastForward)))
                    : _endArmed ? Loc.T("nightrun.battle.end_armed_tip")
                    : Loc.T("nightrun.battle.end_tip", KeyBinds.Name(KeyBinds.EndTurn)));
            _hudFoes = NewBlock(bar, "foes", true, out _foeRoot);
            _foeSig = null;
            _sayTop = 0f;
            _sayRoot = Ui.Rect(bar, "say", 0f, 0f, CanvasW, CanvasH);
            _sayShown = "";
            _btnTipRoot = Ui.Rect(root, "btn_tip", 0f, 0f, CanvasW, CanvasH);
        }
    }
}
