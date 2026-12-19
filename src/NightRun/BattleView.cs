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
        public const string WindowId = "nightrun_battle";












        public const string InfoWindowId = "nightrun_battle_info";


        private const float MapLeft = RouteView.LeftX;


        private const float AreaW = SideCol.SlabLeft - SideCol.Gap - MapLeft - 16f, BoardY = 40f, MaxAreaH = 600f;


        private static float AreaH = MaxAreaH;


        private static float BarY { get { return BoardY + AreaH + 4f; } }
        private const float BarH = 64f;
        private const float CanvasW = AreaW;
        private static float CanvasH { get { return BarY + BarH; } }

        private const float HudExtraH = BoardY + 4f + BarH;
        private const float InfoW = SideCol.W, InfoH = SideCol.H, TipH = 300f;
        private const float WallLift = 0.45f;
        private const float MaxCell = 150f;


        private const float MinCell = 60f;

        private const int LogKeep = 300;

        private const int DevLogWindow = 16;

        private static readonly Color ColFloor = new Color(0.25f, 0.24f, 0.27f);
        private static readonly Color ColLine = new Color(0f, 0f, 0f, 0.16f);
        private static readonly Color ColEdge = new Color(0.06f, 0.05f, 0.06f);
        private static readonly Color ColWallTop = new Color(0.36f, 0.34f, 0.38f);
        private static readonly Color ColWallFront = new Color(0.18f, 0.17f, 0.20f);
        private static readonly Color ColCoverTop = new Color(0.46f, 0.38f, 0.27f);
        private static readonly Color ColCoverFront = new Color(0.30f, 0.24f, 0.17f);
        private static readonly Color ColCrateTop = new Color(0.66f, 0.50f, 0.20f);
        private static readonly Color ColCrateTarget = new Color(0.90f, 0.70f, 0.22f);
        private static readonly Color ColCrateDone = new Color(0.33f, 0.28f, 0.21f);

        private static readonly Color CrateEmptiedTint = new Color(0.55f, 0.55f, 0.58f, 1f);


        private static string XrayLine(int boxId)
        {
            List<string> list = null;
            ProbeLog.Try("X射线看箱子", () => list = RunSession.XrayList(boxId));
            if (list == null) return "";
            return "\n" + (list.Count == 0 ? Loc.T("nightrun.battle.tip_box_xray_none") : Loc.T("nightrun.battle.tip_box_xray", string.Join(Loc.T("nightrun.run.list_sep"), list.ToArray())));
        }
        private static readonly Color ColDoor = new Color(0.50f, 0.33f, 0.20f);
        private static readonly Color ColHole = new Color(0.05f, 0.04f, 0.05f);
        private static readonly Color ColPlayer = new Color(0.27f, 0.66f, 0.40f);
        private static readonly Color ColEnemy = new Color(0.76f, 0.28f, 0.25f);
        private static readonly Color ColShadow = new Color(0f, 0f, 0f, 0.35f);
        private static readonly Color TintReach = new Color(0.35f, 0.62f, 0.90f, 0.20f);
        private static readonly Color TintThreat = new Color(0.90f, 0.18f, 0.16f, 0.40f);
        private static readonly Color ColBystander = new Color(0.84f, 0.82f, 0.78f);
        private static readonly Color ColFaction = new Color(0.38f, 0.60f, 0.86f);
        private static readonly Color ColBody = new Color(0.36f, 0.33f, 0.33f);

        private static readonly Color ThiefTint = new Color(0.74f, 0.64f, 0.86f, 1f);
        private static readonly Color ThiefGunTint = new Color(1.00f, 0.58f, 0.52f, 1f);
        private static readonly Color TintVision = new Color(0.95f, 0.85f, 0.30f, 0.15f);
        private static readonly Color TintVisionHovered = new Color(0.95f, 0.85f, 0.30f, 0.34f);
        private static readonly Color TintDoorway = new Color(0.30f, 0.80f, 0.45f, 0.22f);
        private static readonly Color TintNone = new Color(0f, 0f, 0f, 0f);

        private static readonly Color TintSmoke = new Color(0.62f, 0.64f, 0.66f, 0.55f);
        private static readonly Color TintBlast = new Color(1.00f, 0.66f, 0.28f, 0.30f);

        private static Battle _b;
        private static Carried _carried;
        private static string _title;
        private static Action<int> _onSearched;
        private static Action _onEnded;
        private static GameObject _holder;
        private static readonly List<string> _log = new List<string>();
        private static int _eventsShown;

        internal static string PanHint { get { return Loc.T("nightrun.battle.pan_hint"); } }
        private const string PanHintKey = "nightrun.pan_hint";

        internal static string DevHint { get { return _hint ?? ""; } }

        internal static string DevNeedsBar { get { return _fedText == null || _waterText == null ? "（没有饱食、水分条）" : "饱食 " + _fedText.text + "　水分 " + _waterText.text; } }

        internal static string DevNeedsPanel
        {
            get
            {
                Func<string, TextMeshProUGUI, string> row = (name, num) => num == null ? name + "（无）" : name + " " + num.text;
                return row("饱食", _fedText) + "　" + row("水分", _waterText) + "　" + row("疼痛", _painText);
            }
        }

        internal static string DevTags { get { return _b == null ? "" : StatusList.Flat(StatusList.Player(_b)); } }


        internal static string DevRowsVsPanel(out bool rowsClear)
        {
            rowsClear = false;
            if (_fedBar == null && _painBar == null) return "没有三行";
            Image any = (_fedBar ?? _painBar).Fill;
            return DevSideVsPanel((RectTransform)any.transform.parent, out rowsClear);
        }

        internal static float DevLastSideTop = -1f;

        internal static string DevSideVsPanel(RectTransform side, out bool clear)
        {
            clear = false;
            if (side == null) return "没有右栏";
            float slabTop = ScreenY(side, -8f), headTop = ScreenY(side, 0f), rowsTop = ScreenY(side, SideCol.RowsTop - 6f);
            DevLastSideTop = slabTop;
            bool panel = NightRunMod.PanelShown;
            clear = !panel && slabTop >= 0f && slabTop <= Screen.height * 0.02f;
            return "右栏外框顶 " + slabTop.ToString("0") + "、回合格顶 " + headTop.ToString("0") + "、三行顶 " + rowsTop.ToString("0") + "（屏幕像素，屏幕高 " + Screen.height + "）；原版地点面板" + (panel ? "开着" : "没开");
        }

        private static RectTransform _devMapSlab, _devSideSlab;





        internal static bool CellsScreenRect(Pos c, int pad, out Rect r)
        {
            r = default(Rect);
            if (_b == null || _fxLayer == null) return false;
            Image probe = Ui.Box(_fxLayer, _ox + (c.X - pad) * _cell, _oy + (c.Y - pad) * _cell, (2 * pad + 1) * _cell, (2 * pad + 1) * _cell, new Color(0f, 0f, 0f, 0f));
            try
            {
                var corners = new Vector3[4];
                ((RectTransform)probe.transform).GetWorldCorners(corners);
                Canvas sc = probe.GetComponentInParent<Canvas>();
                Camera cam = sc != null && sc.rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay ? sc.rootCanvas.worldCamera : null;
                Vector2 a = RectTransformUtility.WorldToScreenPoint(cam, corners[0]), b = RectTransformUtility.WorldToScreenPoint(cam, corners[2]);
                r = Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y));
                return true;
            }
            finally { UnityEngine.Object.Destroy(probe.gameObject); }
        }


        internal static void DevSlabX(RectTransform slab, out float left, out float right)
        {
            left = right = -1f;
            if (slab == null) return;
            var c = new Vector3[4];
            slab.GetWorldCorners(c);
            Canvas sc = slab.GetComponentInParent<Canvas>();
            Camera cam = sc != null && sc.rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay ? sc.rootCanvas.worldCamera : null;
            left = RectTransformUtility.WorldToScreenPoint(cam, c[0]).x;
            right = RectTransformUtility.WorldToScreenPoint(cam, c[2]).x;
        }





        internal static string DevGapToSide(RectTransform left, RectTransform side, out bool ok)
        {
            ok = false;
            float l0, r0, l1, r1;
            DevSlabX(left, out l0, out r0);
            DevSlabX(side, out l1, out r1);
            if (l0 < 0f || l1 < 0f) return "量不到底板";
            float unit = Screen.width / 1920f;
            float gap = (l1 - r0) / unit;
            ok = Mathf.Abs(gap - SideCol.Gap) <= 2f;
            return "左边那块外框 x " + l0.ToString("0") + "–" + r0.ToString("0") + "、右栏外框 x " + l1.ToString("0") + "–" + r1.ToString("0") + "（屏幕像素，宽 " + Screen.width
                + "）；中间空 " + (l1 - r0).ToString("0") + " 像素 = " + gap.ToString("0.#") + " 设计单位（应为 " + SideCol.Gap + "）";
        }


        internal static string DevMapLayout(out bool ok)
        {
            string gap = DevGapToSide(_devMapSlab, _devSideSlab, out ok);
            return "地图区域 " + AreaW + "×" + AreaH + "（原来 1130 宽），格子 " + _cell + "；" + gap;
        }


        internal static float ScreenY(RectTransform side, float y)
        {
            Vector3 world = side.TransformPoint(new Vector3(0f, side.rect.yMax - y, 0f));
            Canvas sc = side.GetComponentInParent<Canvas>();
            Camera cam = sc != null && sc.rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay ? sc.rootCanvas.worldCamera : null;
            return Screen.height - RectTransformUtility.WorldToScreenPoint(cam, world).y;
        }

        internal static bool DevMenuOpen { get { return _menu != null; } }


        internal static bool DevMenuPick(string label)
        {
            if (_menu == null) return false;
            foreach (UiButton b in _menu.GetComponentsInChildren<UiButton>(true))
                if (b.Label != null && b.Label.text == label && b.OnClick != null) { b.OnClick(); return true; }
            return false;
        }


        internal static string DevMenuLabels()
        {
            if (_menu == null) return "";
            var list = new List<string>();
            foreach (UiButton b in _menu.GetComponentsInChildren<UiButton>(true))
                if (b.Label != null) list.Add(b.Label.text);
            return string.Join("、", list);
        }


        internal static int DevTargetId { get { return _targetId; } }


        internal static string DevStateLine
        {
            get
            {
                if (_b == null) return "";
                Pos? fan = DevFanCell;
                Unit p = _b.Player;
                return "fan=" + (FanOn() ? "1" : "0") + ",fancell=" + (fan.HasValue ? fan.Value.X + ":" + fan.Value.Y : "-")
                    + ",pendmove=" + (_pendMove ? _pendMovePos.X + ":" + _pendMovePos.Y : "-") + ",pendtarget=" + _pendTargetId
                    + ",movemode=" + (_moveMode ? "1" : "0") + ",endarmed=" + (_endArmed ? "1" : "0") + ",menu=" + (_menu != null ? "1" : "0")
                    + ",hand=" + _hand + ",ap=" + (p != null ? p.AP.ToString() : "-") + ",round=" + _b.Round + ",playing=" + (_playing ? "1" : "0") + ",intro=" + (_introOn ? "1" : "0") + ",over=" + (_b.IsOver ? "1" : "0")
                    + ",hint=" + (_hint ?? "").Replace("\n", " ").Replace("|", "/");
            }
        }
        private static bool _endedReported;
        private static int _hoverX = -1, _hoverY = -1;
        private static int _targetId = -1;
        private static readonly Color TintTarget = new Color(0.35f, 0.75f, 1.00f, 0.45f);



        private static bool _pendMove;
        private static Pos _pendMovePos;
        private static int _pendTargetId = -1;
        private static int _pendMenuId = -1;
        private static bool _moveMode;
        private static UiButton _btnMove, _btnFire;
        private static Func<string> _btnTip;


        private static bool _endArmed;
        private static bool _leaveArmed;
        private static string _leaveArmedSig;

        private static string LeaveSig(List<Unit> rep)
        {
            var ids = new List<string>();
            foreach (Unit u in rep) ids.Add(u.Id.ToString());
            return string.Join(",", ids.ToArray());
        }


        internal static bool DevLeaveArmed { get { return _leaveArmed; } }

        internal static bool DevLeaveRed { get { return _btnLeave != null && _btnLeave.IconOn.HasValue; } }
        private static bool _fast;
        private static List<string> _undoLog;
        private static UiButton _btnUndo, _btnIntent;



        private static bool _showAllIntents;


        internal const string IntentsFile = "intents.txt";


        internal static void LoadIntents()
        {
            _showAllIntents = false;
            try
            {
                if (!ModHelper.ModDataFileExists(NightRunMod.Id, IntentsFile)) return;
                _showAllIntents = (ModHelper.ReadModDataFileText(NightRunMod.Id, IntentsFile) ?? "").Trim() == "1";
                ProbeLog.Line("[战斗] 读了 " + IntentsFile + "：显示全部攻击预告 " + (_showAllIntents ? "开" : "关"));
            }
            catch (System.Exception e)
            {
                ProbeLog.Line("[战斗] 读 " + IntentsFile + " 失败，用默认（关）: " + e.GetType().Name + ": " + e.Message);
            }
        }


        private static bool IntentShown(Unit u)
        {
            if (_showAllIntents) return true;
            if (u.Id == _pendTargetId) return true;
            if (IntroLineOn(u)) return true;
            return _hoverX >= 0 && u.Pos.X == _hoverX && u.Pos.Y == _hoverY;
        }

        private static void ToggleIntents()
        {
            if (_b == null || _b.IsOver) return;
            _showAllIntents = !_showAllIntents;
            ProbeLog.Try("记下攻击预告开关", () => ModHelper.WriteModDataFileText(NightRunMod.Id, IntentsFile, _showAllIntents ? "1" : "0"));
            ProbeLog.Line("[战斗] 显示全部攻击预告：" + (_showAllIntents ? "开" : "关"));
            _hint = _showAllIntents ? Loc.T("nightrun.battle.intents_shown_hint") : Loc.T("nightrun.battle.intents_hidden_hint");
            Refresh(false);
        }
        private const float FastFactor = 4f;


#if NR_RELEASE
        internal static float Speed { get { return PlaySpeed; } }
#else

        internal static float DevSlow = 1f;
        internal static float Speed { get { return _playing ? PlaySpeed * DevSlow : PlaySpeed; } }
#endif
        private static float PlaySpeed { get { return _playing && _freezeLeft > 0f ? 0f : _playing && (_fast || (!RealInputBlocked && KeyBinds.Held(KeyBinds.FastForward))) ? FastFactor : _playing ? GruntRush : 1f; } }

        private static void ClearPending([System.Runtime.CompilerServices.CallerMemberName] string by = "")
        {
            if (_pendTargetId >= 0) LogPendingCleared(by);
            _pendMove = false;
            _pendTargetId = -1;
            _pendMenuId = -1;
            _moveMode = false;
            _endArmed = false;
            _leaveArmed = false;
            _throwKind = null;
            _throwDone = null;
            _laserPick = false;
            _trapMode = 0;
            _trapPick = null;
            _dualFirst = -1;
            _fanAim = false;
            _fanCell = null;
            _bandFrom = null;
            if (NRD.DirectorHost.Native) NRD.HiveFlashEnd.After();
        }


        private static float _cell, _ox, _oy;




        private static RectTransform _view, _pan, _panFree;
        private static float _px, _py, _tpx, _tpy, _pxMax, _pyMax;
        private static bool _panReset = true;
        private static bool _dragging;
        private static Vector2 _dragAt;
        private const float PanKeySpeed = 900f;
        private static float VLeft { get { return _px; } }
        private static float VTop { get { return BoardY + _py; } }
        private static float VBar { get { return BarY + _py; } }
        internal static bool Pannable
        {
            get
            {
                if (!NRD.DirectorHost.Native) return PannableBase();
                NRD.HiveRaisedBar.Before(
                    _b, _playing, _dragging, _zoomAnim, _cell,
                    _oy, AreaH, _barLift, ref _pyMax, ref _tpy);
                bool outcome = PannableBase();
                NRD.HiveRaisedBar.After(_b, _py, _pyMax, ref outcome);
                return outcome;
            }
        }

        private static bool PannableBase()
        { return _pxMax > 0f || _pyMax > 0f; }





        private static float _zoomCell;
        private static float _cellFit, _cellZoomMax;
        private static bool _bigRoom;
        private static bool _zoomAnchor;
        private static Vector2 _zoomGrid, _zoomView;
        private const float ZoomStep = 1.15f;
        private const float ZoomMaxFactor = 1.5f;



        private static bool _zoomAnim;
        private static float _zoomVis, _zoomTarget;
        private const float ZoomEase = 14f;
        private static float _appliedPx = float.NaN, _appliedPy = float.NaN;
        private static string _panLogHow;
        private static float _panLogAt = -10f;
        internal static bool Zoomable { get { return _bigRoom; } }
        private static RectTransform _floorLayer, _tintLayer, _rangeLayer, _objectLayer, _topLayer, _tagLayer, _aimLayer, _clickLayer, _statusLayer, _boxLayer, _tipLayer, _menuLayer;
        private static Image[,] _tints;


        private static TextMeshProUGUI _objective, _round, _hpText, _painText, _info, _hintText, _logText;
        private static Bar _hpBar, _apBar, _painBar, _arBar;
        private static TextMeshProUGUI _arText;

        private static Bar _fedBar, _waterBar;
        private static TextMeshProUGUI _fedText, _waterText;

        private static Bar _stamBar;
        private static TextMeshProUGUI _stamText;

        internal static string DevStaminaBar { get { return _stamText == null ? "（没有体力条）" : _stamText.text; } }
        private static TextMeshProUGUI _apExtra;


        internal sealed class Bar
        {
            public Image Fill;
            public float InnerW;
            public int Max;

            public Image Extra;
        }






        internal static Bar StatBar(RectTransform root, float x, float w, int max, bool segmented, float y = 6f)
        {
            const float h = 24f, inset = 4f;
            Image frame = Ui.Box(root, x, y, w, h, Color.white);
            Sprite fs = null;
            try { fs = MachineryStyle.ProgressFrame; } catch (Exception) { }
            if (fs != null)
            {
                frame.sprite = fs;
                frame.type = Image.Type.Sliced;
                frame.pixelsPerUnitMultiplier = 0.5f;
            }
            else
            {
                frame.color = Ui.Off;
                Ui.Frame(root, x, y, w, h, 2f, Ui.Dim);
            }
            var bar = new Bar { InnerW = w - 2f * inset, Max = Math.Max(1, max) };
            Ui.Box(root, x + inset, y + inset, bar.InnerW, h - 2f * inset, new Color(0f, 0f, 0f, 0.35f));
            bar.Fill = Ui.Box(root, x + inset, y + inset, bar.InnerW, h - 2f * inset, MachineryStyle.PROGRESS_FILL);
            if (segmented)
                for (int i = 1; i < max; i++)
                    Ui.Box(root, x + inset + bar.InnerW * i / max - 1f, y + inset, 2f, h - 2f * inset, new Color(0f, 0f, 0f, 0.55f));
            return bar;
        }




        private static void SetHpBar(Bar bar, int hp, int temp, Color color)
        {
            if (bar == null || bar.Fill == null) return;
            hp = Mathf.Max(0, hp); temp = Mathf.Max(0, temp);
            float scale = Mathf.Max(bar.Max, hp + temp);
            float w = bar.InnerW * (hp / scale), tw = bar.InnerW * (temp / scale);
            RectTransform rt = bar.Fill.rectTransform;
            rt.sizeDelta = new Vector2(w, rt.sizeDelta.y);
            bar.Fill.enabled = w > 0.5f;
            bar.Fill.color = color;
            if (bar.Extra == null) return;
            RectTransform ex = bar.Extra.rectTransform;
            ex.anchoredPosition = new Vector2(rt.anchoredPosition.x + w, ex.anchoredPosition.y);
            ex.sizeDelta = new Vector2(tw, ex.sizeDelta.y);
            bar.Extra.enabled = tw > 0.5f;
            bar.Extra.color = Color.Lerp(color, Color.white, 0.6f);
        }

        internal static void SetBar(Bar bar, int value, Color color)
        {
            if (bar == null || bar.Fill == null) return;
            float w = bar.InnerW * Mathf.Clamp01((float)value / bar.Max);
            RectTransform rt = bar.Fill.rectTransform;
            rt.sizeDelta = new Vector2(w, rt.sizeDelta.y);
            bar.Fill.enabled = w > 0.5f;
            bar.Fill.color = color;
        }
        private static UiButton _btnAim, _btnReload, _btnEnd, _btnLeave, _btnShed;
        private static UiButton _btnCharge;
        private static readonly UiButton[] _btnHand = new UiButton[2];


        private static readonly UiButton[] _btnHandReload = new UiButton[2], _btnHandAmmo = new UiButton[2];

        private static readonly UiButton[] _btnHandMode = new UiButton[2];
        private static readonly UiButton[] _btnHandBolt = new UiButton[2];
        private static RectTransform _hudRoot;


        private static RectTransform _sideRoot;
        private static readonly TextMeshProUGUI[] _handWord = new TextMeshProUGUI[2];
        private static float _handW;

        private static float _barRowY, _barPermX, _barPermRight;
        private static UiButton _btnBreathe;
        private const float BarIconW = 56f;
        internal const float HandGap = 6f, HandRowH = 52f, HandWordW = 58f;

        private static bool _sideNeeds = true;
        private static float HandsTop { get { return SideCol.RowsBottomOf(_sideNeeds) + 8f; } }
        private static float HandsBottom { get { return HandsTop + 2f * HandRowH + HandGap + _handExtra[0] + _handExtra[1]; } }

        private static float ChipsTopB { get { return HandsBottom + 10f; } }

        internal const float HandBtnW = 40f, HandBtnH = 27f, HandBtnStep = 25f, HandModeW = 34f;

        internal static float HandsTopOf(bool needs) { return SideCol.RowsBottomOf(needs) + 8f; }
        internal static float HandsBottomOf(bool needs) { return HandsTopOf(needs) + 2f * HandRowH + HandGap; }

        private static int _ammoMenuHand = -1;
        private static RectTransform _ammoMenuBox;


        private static int _hand = 1;

        private static readonly Dictionary<int, Pos> _shownAt = new Dictionary<int, Pos>();





        private static bool _playing;

        private static bool _tailWait;
        private static float _tailClock;
        private const float TailMax = 1.5f;
        private static readonly List<BattleEvent> _queue = new List<BattleEvent>();
        private static int _queueAt;
        private static float _wait;

        private static readonly List<KeyValuePair<float, Action>> _timed = new List<KeyValuePair<float, Action>>();

        private static readonly HashSet<int> _exclaimed = new HashSet<int>();
        private static readonly HashSet<int> _handled = new HashSet<int>();

        private static readonly HashSet<int> _ringEarly = new HashSet<int>();

        private static readonly HashSet<int> _volleyEarly = new HashSet<int>();

        private const float AlertPause = 0.4f;
        private static readonly Dictionary<int, Pos> _visPos = new Dictionary<int, Pos>();
        private static readonly Dictionary<int, int> _visHp = new Dictionary<int, int>();
        private static readonly Dictionary<int, int> _visAr = new Dictionary<int, int>();
        private static readonly Dictionary<int, int> _visTemp = new Dictionary<int, int>();


        private static readonly Dictionary<int, int> _preHp = new Dictionary<int, int>();
        private static bool _preHpSet;


        private static readonly Dictionary<int, Dir> _preFacing = new Dictionary<int, Dir>();
        private static readonly Dictionary<int, Dir> _visFacing = new Dictionary<int, Dir>();
        private static readonly HashSet<int> _sneakHits = new HashSet<int>();
        private static readonly HashSet<int> _visHidden = new HashSet<int>();
        private static readonly HashSet<int> _visStanding = new HashSet<int>();

        private const float GoneHold = 0.6f;

        internal static int DevGoneFloats;

        internal static bool DevStillDrawn(int id) { return _playing && _visStanding.Contains(id); }

        private static int _beatMoveId = -1, _beatMoveCells, _beatLungeId = -1, _beatShakeId = -1;

        private static int _beatGnawId = -1;




        internal static int DevGnawLastId = -1, DevGnawNoted, DevGnawPlayed;
        private static Pos _beatMoveFrom, _beatLungeAt;


        private static List<Pos> _beatMovePath;


        private static int _peekId = -1;
        private static Vector2 _peekVec;
        private static float _peekClock, _peekBackAt = -1f;
        private const float PeekOut = 0.12f, PeekBack = 0.15f, PeekReach = 0.5f;
        private static RectTransform _fxLayer;

        public static bool IsOpen { get { return _holder != null && _b != null; } }

        public static void Open(Battle battle, Carried carried, string title, Action<int> onSearched, Action onEnded)
        {
            if (!NRD.DirectorHost.Native)
            {
                OpenBase(battle, carried, title, onSearched, onEnded);
                return;
            }
            Battle battleOpenedState = default;
            try
            {
                NRD.BattleOpened.Before(battle, out battleOpenedState);
                OpenBase(battle, carried, title, onSearched, onEnded);
                NRD.BattleOpened.After(_b);
            }
            finally
            {
                NRD.BattleOpened.Restore(battleOpenedState);
            }
        }

        private static void OpenBase(Battle battle, Carried carried, string title, Action<int> onSearched, Action onEnded)
        {
            Close();
            _b = battle;
            UpperRoomOpened(RunSession.RoomNode);
            _carried = carried;
            _title = title;
            _onSearched = onSearched;
            _onEnded = onEnded;
            ClearPending();
            _undoLog = null;
            _btnTip = null;
            _log.Clear();
            ShotReports.Reset();
            if (battle != null && battle.Masked && battle.Units.Count > 1) { string mline = Loc.T("nightrun.rep.log_masked_enter"); _log.Add(mline); ProbeLog.Line("[战斗] " + mline); }
            _noteDown.Clear();
            if (battle != null) foreach (Unit u in battle.Units) if (u.Down) _noteDown.Add(u.Id);
            _eventsShown = 0;
            _endedReported = false;
            ResetApDenied();
            _hint = "";
            _hoverX = _hoverY = -1;
            _targetId = -1;
            _shownAt.Clear();
            _exclaimed.Clear();
            _soundsLogged.Clear();
            StopPlayback();

            int last = _carried != null ? _carried.HandHolding(_carried.LastUsed) : -1;
            int gunHand = -1, armedHand = -1;
            for (int h = 1; h >= 0; h--)
            {
                WeaponSpec w = _b.WeaponInHand(h);
                if (w == null) continue;
                if (w.IsGun && gunHand < 0) gunHand = h;
                else if (armedHand < 0) armedHand = h;
            }
            _hand = last >= 0 && _b.WeaponInHand(last) != null ? last : gunHand >= 0 ? gunHand : armedHand >= 0 ? armedHand : 1;
            _panReset = true;
            _dragging = false;
            _zoomCell = 0f;
            _zoomAnchor = false;
            _zoomAnim = false;

            if (_b.Dummies) _showAllIntents = true;
            Build();

            if (Pannable && _hint == "" && (DevInspect.Running || !ModHelper.GetModDataBool(NightRunMod.Id, PanHintKey, false)))
            {
                _hint = PanHint;
                if (!DevInspect.Running) ModHelper.SetModDataBool(NightRunMod.Id, PanHintKey, true);
            }
            PumpEvents();
            Refresh(true);
            StartIntro();
            if (!_playing && !_b.IsOver && !_introOn) Banner(true);
        }


        internal static void RefreshTools(Battle battle, bool light)
        {
            if (light && ReferenceEquals(_b, battle) && IsOpen) Refresh(false);
            else Reopen();
        }

        public static void Reopen()
        {
            if (_b == null) return;
            Build();
            Refresh(true);
        }

        public static void Close()
        {
            if (!NRD.DirectorHost.Native)
            {
                CloseBase();
                return;
            }
            NRD.BattleClosed.Before();
            CloseBase();
            NRD.BattleClosed.After();
        }

        private static void CloseBase()
        {
            if (_b != null && _carried != null)
            {
                int used = _hand == 0 ? _carried.Left : _carried.Right;
                _carried.LastUsed = used >= 0 ? _carried.Options[used].Item : null;
            }
            IntroDrop();
            DropAllCards();
            ProbeLog.Try("收起箱子窗口", LootWindow.Close);
            BagDock.Hold("target", false);
            DestroyHolder();
            _tints = null;
            _b = null;
        }


        internal static bool InBattle { get { return _b != null && !_b.IsOver && _holder != null; } }

        private static void DestroyHolder()
        {
            try
            {
                if (_holder != null) UnityEngine.Object.Destroy(_holder);

                if (CustomUIManager.Instance != null)
                {
                    if (CustomUIManager.Instance.IsOpen(WindowId)) CustomUIManager.Instance.CloseWindow(WindowId);
                    if (CustomUIManager.Instance.IsOpen(InfoWindowId)) CustomUIManager.Instance.CloseWindow(InfoWindowId);
                }
            }
            catch (Exception e)
            {
                ProbeLog.Line("!! 关战斗画面失败: " + e.GetType().Name + ": " + e.Message);
            }
            _holder = null;
        }
    }
}
