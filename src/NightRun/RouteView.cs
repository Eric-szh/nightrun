using System;
using System.Collections.Generic;
using NightRun.Rules;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NightRun
{

    internal sealed class RouteBtn
    {
        public string Label;
        public Action OnClick;
        public string Tip;
        public bool Usable = true;
        public bool Primary;
        public string Icon;
        public float IconW;
        public WeaponSpec Gun;
        internal int Part;

        public string Key { get { return Label + "~" + Tip + "~" + Usable + "~" + Primary + "~" + Icon + "~" + IconW + (Gun != null ? "~" + System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(Gun) + "~" + Gun.Mode : ""); } }
    }


    internal sealed class RouteLine
    {
        public string Text;
        public Color Color = Ui.Ink;
        public float Size = 15f;
        public List<RouteBtn> Buttons;
        public Action OnClick;
        public string Name;
        public int Id;
        public string Key { get { return Name + "~" + Text + "~" + Color + "~" + Size + "~" + Id + (Buttons != null ? string.Join("^", Buttons.ConvertAll(b => b.Key).ToArray()) : ""); } }
        public static RouteLine Of(string text, Color color, float size = 15f) { return new RouteLine { Text = text, Color = color, Size = size }; }
        public static RouteLine Row(params RouteBtn[] buttons) { return new RouteLine { Buttons = new List<RouteBtn>(buttons) }; }

        public static RouteLine Pair(string name, string value, Color color) { return new RouteLine { Name = name, Text = value, Color = color }; }
    }






    internal sealed class RouteHand
    {
        public string Name;
        public string Line1, Line2;
        public string BlockText;
        public HeldItem Held;
        public bool Blocked;
        public string Tip;
        public Action OnRight;
        public RouteBtn Reload, Ammo;
        public RouteBtn Mode;
        public string LeftKey { get { return Name + "~" + Line1 + "~" + Line2; } }
        public string SideKey { get { return BlockText + "~" + Blocked + "~" + Tip + "~" + (OnRight != null) + "~" + (Reload != null ? Reload.Key : "") + "~" + (Ammo != null ? Ammo.Key : "") + "~" + (Mode != null ? Mode.Key : ""); } }
    }


    internal sealed class RouteAmmoMenu
    {
        public string Title;
        public int Hand;
        public List<BattleView.AmmoMenuRow> Rows = new List<BattleView.AmmoMenuRow>();
        public List<string> RowTips = new List<string>();
        public Action OnClose;
    }


    internal sealed class RouteCare
    {
        public int Count;
        public string Key;

        public Func<RectTransform, float, float, float, int, int, Func<RectTransform>, float, float, float> Draw;
    }


    internal sealed class RouteSpec
    {
        public string Place, Insured;
        public bool InsuredOn;
        public int Hp, MaxHp;
        public Sprite Picture;
        public int Done;

        public Action<RectTransform, float, float, float> DrawMap;
        public string PanelTitle;
        public RouteAmmoMenu AmmoMenu;
        public List<RouteLine> Lines = new List<RouteLine>();
        public RulesConfig Cfg;
        public Needs Needs;
        public int Pain;
        public int Stamina;
        public int StaminaCap;
        public List<StatusEntry> Statuses;
        public RouteHand[] Hands = new RouteHand[2];
        public RouteCare Care;
        public string Hint;
        public List<RouteLine> LogLines = new List<RouteLine>();
        public string Note;
    }
















    internal static class RouteView
    {

        internal const float LeftX = 24f, LeftRight = SideCol.SlabLeft - SideCol.Gap;
        private const float WinW = LeftRight - LeftX;
        private const float LeftW = WinW;
        private const float PicW = 592f, PicH = 336f, Pad = Ui.WinPad;
        private const float StatX = Pad, StatW = PicW + 24f, RouteX = StatX + StatW + Pad, RouteW = WinW - RouteX - Pad;

        private const float NotifyBottom = 112f;
        private const float InfoW = SideCol.W, InfoH = SideCol.H;
        private const float HandH = 52f;

        private const float PicMinH = 200f;

        private const float PicCareMinH = 96f;
        private static int _carePage;
        private static string _devCare = "";

        internal static string DevCare { get { return _devCare; } }



        private const int PStatus = 0, PRoute = 1, PMap = 2, PSide = 3;
        private static readonly RectTransform[] _part = new RectTransform[4];
        private static readonly string[] _partKey = new string[4];
        private static string _frameKey;
        private static int _drawing;
        private static RulesConfig _cfg;

        private static GameObject _holder;
        private static Action _rebuild;
        private static float _builtH;
        private static int _token;
        private static readonly List<string> _history = new List<string>();
        private static readonly List<ChipHover> _chips = new List<ChipHover>();
        private static RectTransform _leftTip, _sideTip;
        private static string _devLayout = "";
        private static string _devLeft = "";
        private static RectTransform _devSide;

        public static bool IsOpen { get { return _holder != null; } }

        private static int _redrawFrame = -1;
        private static bool _redrawPending;







        public static void RedrawNextFrame(string log, Func<bool> can, Action draw)
        {

            if (!can() || (_redrawPending && Time.frameCount - _redrawFrame <= 1)) return;
            _redrawPending = true;
            _redrawFrame = Time.frameCount;

            ModHelper.Delay(NightRunMod.Id, 0.001f, () => ProbeLog.Try(log, () => { _redrawPending = false; if (can()) draw(); }));
        }


        public static void ResetLog() { _history.Clear(); _historyChanges++; }
        private static int _historyChanges;

        public static void Close()
        {
            _token++;
            if (_holder != null)
            {
                try { UnityEngine.Object.Destroy(_holder); }
                catch (Exception e) { ProbeLog.Line("!! 关路线图窗口出错: " + e.GetType().Name + ": " + e.Message); }
                ProbeLog.Line("[窗口] 关了 " + RunSession.RouteId);
            }
            _holder = null;
            _chips.Clear();
            RouteMap.Forget();
        }


        internal static int DevShows;


        internal static readonly int[] DevBuilt = new int[4];

        internal static void DevForget() { _frameKey = null; RouteMap.Forget(); }


        public static void Show(RouteSpec spec, Action rebuild)
        {
            _rebuild = rebuild;
            DevShows++;
            if (!string.IsNullOrEmpty(spec.Note) && (_history.Count == 0 || _history[_history.Count - 1] != spec.Note))
            {
                _history.Add(spec.Note);
                _historyChanges++;
                while (_history.Count > 100) _history.RemoveAt(0);
            }
            bool was = _holder != null;
            RectTransform host = Ui.Host();


            BagDock.Sync("路线图");
            float h = ContentH(host != null ? host.localScale.y : 0f);
            _builtH = h;
            _builtReserving = BagDock.Reserving;
            _builtBtnWanted = BagDock.ButtonShown;
            float winH = h + 16f;

            string frame = spec.Place + "|" + winH + "|" + Loc.T("nightrun.route.status");
            if (!was || frame != _frameKey || spec.Cfg != _cfg || _holder.transform.parent != host)
            {
                if (was) UnityEngine.Object.Destroy(_holder);
                _holder = null;
                _chips.Clear();
                _devButtons.Clear();
                for (int i = 0; i < 4; i++) { _part[i] = null; _partKey[i] = null; }
                _leftTip = null;
                RectTransform drt = Ui.Layer("nightrun_route", out _holder);
                if (drt == null) { ProbeLog.Line("!! 路线图窗口没拿到可画的层"); return; }

                _devLeftSlab = Ui.Window(drt, "route_map", LeftX, SideCol.SlabTop, WinW, winH, spec.Place);
                _devSide = BattleView.Slab(drt, "route_info", InfoW, InfoH, SideCol.Center);
                _frameKey = frame;
                _cfg = spec.Cfg;
            }
            else _holder.transform.SetAsFirstSibling();
            RectTransform left = _devLeftSlab, side = _devSide;
            _devHint = spec.Hint;
            bool redid = Redo(PStatus, left, "status", WinW, winH, StatusKey(spec), root => BuildStatus(root, spec, winH), "路线图状态块");
            redid |= Redo(PRoute, left, "route", WinW, winH, RouteKey(spec), root => BuildRoute(root, spec, winH), "路线图路线块");
            ProbeLog.Try("画路线图", () => redid |= PlaceMap(left, spec, winH));
            if (redid || _leftTip == null)
            {
                if (_leftTip != null) Drop(_leftTip);
                _leftTip = Ui.Rect(left, "left_tip", 0f, 0f, WinW, winH);
            }

            if (_bar != null && _bar.Alive) _bar.Root.SetAsLastSibling();
            _leftTip.SetAsLastSibling();
            PlaceBar();
            _overflow = _statusBottom > _secBottom || _routeBottom > _secBottom;
            if (_overflow) ProbeLog.Line("!! 路线图窗口内容高 " + Mathf.Max(_statusBottom, _routeBottom) + "，超过分区底 " + _secBottom + "（会压到装备窗口）");
            Redo(PSide, side, "side", InfoW, InfoH, SideKey(spec), root => BuildSide(root, spec), "路线图右栏");
            _devLayout = "左边窗口 x " + LeftX + "–" + LeftRight + "、y " + SideCol.SlabTop + "–" + (SideCol.SlabTop + winH) + "；右栏 x 1572–1908、y " + SideCol.SlabTop + "–" + SideCol.SlabBottom + "（设计单位）";
            if (!was) ProbeLog.Line("[窗口] 开了 " + RunSession.RouteId + "（" + spec.Place + "），" + _devLayout);
            int token = ++_token;
            ModHelper.Delay(NightRunMod.Id, 0.5f, () => Watch(token));
        }


        private static bool Redo(int part, RectTransform win, string name, float w, float h, string key, Action<RectTransform> build, string log)
        {
            if (key != null && _part[part] != null && _partKey[part] == key) return false;
            int at = _part[part] != null ? _part[part].GetSiblingIndex() : -1;
            if (_part[part] != null) Drop(_part[part]);
            _devButtons.RemoveAll(kv => kv.Key.Part == part);
            RectTransform root = Ui.Rect(win, name, 0f, 0f, w, h);
            if (at >= 0) root.SetSiblingIndex(at);
            if (part == PRoute) DropBar();
            _part[part] = root;
            _partKey[part] = null;
            _drawing = part;
            DevBuilt[part]++;

            ProbeLog.Try(log, () => { build(root); _partKey[part] = key; });
            return true;
        }

        private static BagLift _bar;

        private static void DropBar()
        {
            if (_bar != null && _bar.Alive) Drop(_bar.Root);
            _bar = null;
        }


        internal static void PlaceBar()
        {
            if (_holder != null && _bar != null) _bar.Place();
        }


        internal static bool BarTopScreenY(out float screenY)
        {
            screenY = 0f;
            if (_holder == null || _bar == null || !_bar.Alive) return false;
            screenY = _bar.TopScreenY();
            return true;
        }


        private static void Drop(RectTransform rt)
        {
            rt.SetParent(null, false);
            UnityEngine.Object.Destroy(rt.gameObject);
        }

        private static string StatusKey(RouteSpec s)
        {
            return (s.Picture != null ? s.Picture.GetInstanceID() : 0) + "|" + s.Hp + "|" + s.MaxHp + "|" + (s.Hands[0] != null ? s.Hands[0].LeftKey : "") + "|" + (s.Hands[1] != null ? s.Hands[1].LeftKey : "")
                + "|" + s.InsuredOn + "|" + s.Done + "|" + s.Hint + "|" + (s.Care != null ? s.Care.Key + "|" + _carePage : "");
        }


        private static string RouteKey(RouteSpec s)
        {
            return string.IsNullOrEmpty(s.PanelTitle) ? BagDock.ButtonShown + "|" + KeyBinds.Name(KeyBinds.Bag) + "|" + string.Join("|", s.Lines.ConvertAll(l => l != null ? l.Key : "").ToArray()) : null;
        }


        private static string SideKey(RouteSpec s)
        {
            if (s.AmmoMenu != null) return null;
            Needs n = s.Needs;
            var k = new System.Text.StringBuilder();
            k.Append(s.InsuredOn).Append('|').Append(s.Insured).Append('|').Append(s.Pain).Append('|').Append(s.Stamina).Append('|').Append(s.StaminaCap).Append('|').Append(n != null ? n.Fed + "~" + n.Water : "");
            foreach (RouteHand h in s.Hands) k.Append('|').Append(h != null ? h.SideKey : "");
            foreach (StatusEntry e in s.Statuses) k.Append('|').Append(e.Name).Append('~').Append(e.Tone).Append('~').Append(e.Tip);
            foreach (RouteLine l in s.LogLines) k.Append('|').Append(l != null ? l.Key : "");
            ProbeLog.Try("本趟声望", () => k.Append('|').Append(RepBlock.Sig(RunSession.RepNow(null))));
            return k.Append('|').Append(_historyChanges).Append('|').Append(s.Note).ToString();
        }


        private static bool PlaceMap(RectTransform win, RouteSpec spec, float winH)
        {
            RectTransform old = _part[PMap];
            if (!string.IsNullOrEmpty(spec.PanelTitle))
            {
                if (old != null) { Drop(old); _part[PMap] = null; RouteMap.Forget(); }
                return false;
            }
            float mapTop = Ui.WinTop + Ui.SecHeadH, mapH = _secBottom - MapBand - mapTop;
            _devSafeTop = Mathf.Max(0f, NotifyBottom - mapTop);
            _devMap = "路线图 " + RouteW + "×" + Mathf.Round(mapH) + "（设计单位），提示条那一带到图内 y " + _devSafeTop;
            RectTransform map = Ui.Rect(win, "routemap", RouteX, mapTop, RouteW, mapH);
            if (old != null) map.SetSiblingIndex(old.GetSiblingIndex() + 1);
            _drawing = PMap;
            ProbeLog.Try("画路线图", () => spec.DrawMap(map, RouteW, mapH, _devSafeTop));
            if (map.parent == null) { _part[PMap] = RouteMap.View; return false; }
            if (old != null) Drop(old);
            _part[PMap] = map;
            DevBuilt[PMap]++;
            return true;
        }

        private static bool _builtBagBtn, _builtReserving, _builtBtnWanted;


        internal static float DevBuiltH { get { return _builtH; } }

        internal static RectTransform DevLeftSlab { get { return _devLeftSlab; } }

        internal static bool DevBagButton { get { return _builtBagBtn; } }


        internal static void Redraw()
        {
            if (_holder != null && _rebuild != null) ProbeLog.Try("重画路线图", _rebuild);
        }


        internal static void RelayoutIfChanged()
        {
            if (_holder == null || _rebuild == null) return;
            RectTransform host = Ui.Host();
            float h = ContentH(host != null ? host.localScale.y : 0f);

            if (Mathf.Abs(h - _builtH) <= 0.5f && _builtReserving == BagDock.Reserving && _builtBtnWanted == BagDock.ButtonShown) return;
            ProbeLog.Line("[窗口] 路线图底板高 " + _builtH + " → " + h + "（背包" + (BagDock.Reserving ? "常驻" : "收起") + "），重画");
            ProbeLog.Try("重画路线图", _rebuild);
        }


        private static void Watch(int token)
        {
            if (token != _token || _holder == null) return;
            RectTransform host = Ui.Host();
            float h = ContentH(host != null ? host.localScale.y : 0f);
            if (Mathf.Abs(h - _builtH) > 0.5f && _rebuild != null)
            {
                ProbeLog.Line("[窗口] 路线图底板高 " + _builtH + " → " + h + "（背包窗口挪了），重画");
                ProbeLog.Try("重画路线图", _rebuild);
                return;
            }
            if (RunSession.ResyncRouteCells()) return;
            ModHelper.Delay(NightRunMod.Id, 0.5f, () => Watch(token));
        }


        internal const float FillContentH = SideCol.SlabBottom - SideCol.SlabTop - 16f;





        private static float ContentH(float scale)
        {
            if (!BagDock.Reserving) return FillContentH;

            float freeH = BagDock.FreeH(344f);
            if (scale <= 0f) scale = 0.4994f;
            float area = Mathf.Floor(Mathf.Clamp(freeH / scale - 6f - 16f - 130f - SideCol.SlabTop, 400f, 570f));
            return area + 130f;
        }



        private const float MapBand = 60f;
        private static float _statusBottom, _routeBottom, _secBottom;
        private static int _rows;

        private static void BuildStatus(RectTransform win, RouteSpec spec, float winH)
        {



            float top = Ui.WinTop, secH = winH - top - Pad;
            _secBottom = top + secH;


            float x0 = StatX + 12f, rowW = PicW;
            float y = top + Ui.SecHeadH + 8f;



            float rowsH = 3f * (Ui.RowH + Ui.RowGap);
            for (int i = 0; i < 2; i++)
                if (spec.Hands[i] != null) rowsH += (!string.IsNullOrEmpty(spec.Hands[i].Line2) ? HandH : Ui.RowH) + Ui.RowGap;
            if (!string.IsNullOrEmpty(spec.Hint)) rowsH += 2f + Ui.NoteH(spec.Hint, rowW - 8f, 14f);
            float secBottom0 = top + secH;
            float picH = Mathf.Clamp(Mathf.Floor((secBottom0 - 4f - rowsH - 8f - y) / 2f) * 2f, PicMinH, PicH);

            int careCount = spec.Care != null ? spec.Care.Count : 0, perPage = careCount;
            float statusH = secH;
            _devCare = "";
            if (careCount > 0)
            {
                const float rowStep = Ui.RowH + Ui.RowGap, careHead = Ui.SecHeadH + 8f, careNote = 24f, pagerH = 34f;
                float room = secBottom0 - 4f - y - rowsH - 4f - Pad - careHead - careNote;
                float all = careCount * rowStep;
                picH = Mathf.Min(PicH, Mathf.Floor((room - all - 8f) / 2f) * 2f);
                if (picH < PicCareMinH)
                {
                    picH = PicCareMinH;
                    perPage = Mathf.FloorToInt((room - picH - 8f - (all > room - picH - 8f ? pagerH : 0f)) / rowStep);
                    if (perPage < Mathf.Min(2, careCount))
                    {
                        picH = 0f;
                        perPage = Mathf.FloorToInt((room - (all > room ? pagerH : 0f)) / rowStep);
                    }
                    perPage = Mathf.Clamp(perPage, 1, careCount);
                }
                statusH = y - top + (picH > 0f ? picH + 8f : 0f) + rowsH + 4f;
            }
            _devPicH = picH;
            Ui.Section(win, StatX, top, StatW, statusH, Loc.T("nightrun.route.status"));
            if (spec.Picture != null && picH > 0f)
            {
                if (picH >= PicH - 0.5f)
                {
                    Image pic = Ui.Box(win, x0, y, PicW, PicH, Color.white);
                    pic.sprite = spec.Picture;
                }
                else Ui.CropPicture(win, spec.Picture, x0, y, PicW, picH, PicH);
                Ui.Frame(win, x0, y, PicW, picH, 2f, Ui.CardEdge);
            }
            if (picH > 0f) y += picH + 8f;
            int row = 0;

            Ui.RowBg(win, x0, y, rowW, row);
            Ui.Text(win, x0 + 12f, y, 80f, Ui.RowH, Ui.RowSize, TextAlignmentOptions.Left, Ui.White, Loc.T("nightrun.route.hp")).enableWordWrapping = false;

            const float barW = 10 * 15f - 2f, numW = 76f;
            BattleView.Bar hp = BattleView.StatBar(win, x0 + rowW - 12f - numW - 8f - barW, barW, spec.MaxHp, false, y + 5f);
            BattleView.SetBar(hp, spec.Hp, spec.Hp <= 30 ? MachineryStyle.PROGRESS_FILL_DANGER : spec.Hp <= 60 ? MachineryStyle.PROGRESS_FILL_WARNING : MachineryStyle.PROGRESS_FILL);
            Ui.Text(win, x0 + rowW - 12f - numW, y, numW, Ui.RowH, Ui.RowSize, TextAlignmentOptions.Right, Ui.White, spec.Hp + "/" + spec.MaxHp).enableWordWrapping = false;
            y += Ui.RowH + Ui.RowGap; row++;

            for (int i = 0; i < 2; i++)
            {
                RouteHand rh = spec.Hands[i];
                if (rh == null) continue;
                bool two = !string.IsNullOrEmpty(rh.Line2);
                float rowH = two ? HandH : Ui.RowH;
                Ui.RowBg(win, x0, y, rowW, row, rowH);
                float vx = x0 + 70f, vw = rowW - 70f - 12f;
                Ui.Text(win, x0 + 12f, y, 60f, Ui.RowH, Ui.RowSize, TextAlignmentOptions.Left, Ui.White, rh.Name ?? "").enableWordWrapping = false;
                TextMeshProUGUI l1 = Ui.Text(win, vx, two ? y + 2f : y, vw, two ? 26f : Ui.RowH, Ui.RowSize, TextAlignmentOptions.Right, Ui.White, rh.Line1);
                l1.enableWordWrapping = false;
                l1.enableAutoSizing = true; l1.fontSizeMin = 12f; l1.fontSizeMax = Ui.RowSize;
                if (!string.IsNullOrEmpty(rh.Line2))
                {
                    TextMeshProUGUI l2 = Ui.Text(win, vx - 40f, y + 27f, vw + 40f, 22f, 14f, TextAlignmentOptions.Right, Ui.Dim, rh.Line2);
                    l2.enableWordWrapping = false;
                    l2.enableAutoSizing = true; l2.fontSizeMin = 11f; l2.fontSizeMax = 14f;
                }
                y += rowH + Ui.RowGap; row++;
            }
            y = Ui.Row(win, x0, y, rowW, row++, Loc.T("nightrun.route.insured_row"), spec.InsuredOn ? Loc.T("nightrun.route.insured_yes") : Loc.T("nightrun.route.insured_no"), spec.InsuredOn ? Ui.Good : Ui.Dim);
            y = Ui.Row(win, x0, y, rowW, row++, Loc.T("nightrun.route.done_row"), Loc.T("nightrun.route.done_value", spec.Done));
            if (!string.IsNullOrEmpty(spec.Hint)) y = Ui.Note(win, x0 + 4f, y + 2f, rowW - 8f, spec.Hint, Ui.Warn);
            float statusBottom = y;
            if (careCount > 0)
            {
                float careTop = top + statusH + Pad, careBottom = top + secH;
                float cy = Ui.Section(win, StatX, careTop, StatW, careBottom - careTop, Loc.T("nightrun.run.care_title"));
                int pages = (careCount + perPage - 1) / perPage;
                _carePage = Mathf.Clamp(_carePage, 0, pages - 1);
                int from = _carePage * perPage;
                cy = spec.Care.Draw(win, x0, cy, rowW, from, perPage, () => _leftTip, LeftW, winH);
                if (pages > 1)
                {
                    string label = Loc.T("nightrun.route.care_page", _carePage + 1, pages);
                    float bw = Mathf.Max(96f, Ui.TextW(label, 14f) + 24f);
                    var pager = new RouteBtn { Label = label, OnClick = () => { _carePage = (_carePage + 1) % pages; Redraw(); } };
                    float by = Mathf.Max(cy + 2f, careBottom - 34f);
                    Button(win, x0 + rowW - bw, by, bw, 28f, pager, () => _leftTip, LeftW, winH);
                    cy = by + 30f;
                }
                statusBottom = Mathf.Max(statusBottom, cy);
                _devCare = "枪械保养块 y " + Mathf.Round(careTop) + "–" + Mathf.Round(careBottom) + "（内容到 y " + Mathf.Round(cy) + "），状态行到 y " + Mathf.Round(top + statusH)
                    + "，" + careCount + " 把、一页 " + perPage + " 把、第 " + (_carePage + 1) + "/" + pages + " 页，地点图高 " + picH;
            }

            _statusBottom = statusBottom;
            _rows = row;
            _devStatus = "状态块 x " + StatX + "–" + (StatX + StatW) + "（地点图 " + PicW + "×" + _devPicH + (_devPicH < PicH ? "，裁过，全图 " + PicH : "") + "，内容到 y " + Mathf.Round(statusBottom) + "）";
        }


        private static void BuildRoute(RectTransform win, RouteSpec spec, float winH)
        {
            float top = Ui.WinTop, secH = winH - top - Pad, y;
            int row = _rows;
            bool panel = !string.IsNullOrEmpty(spec.PanelTitle);
            _devMap = "";
            float body = Ui.Section(win, RouteX, top, RouteW, secH, panel ? spec.PanelTitle : Loc.T("nightrun.route.route"));
            float secBottom = top + secH;
            float rx = RouteX + 12f, rw = RouteW - 24f;
            y = body;
            if (!panel)
            {



                RectTransform slab = (RectTransform)win.parent;
                _bar = new BagLift(slab, RouteX, secBottom - MapBand, RouteW, MapBand, top + Ui.SecHeadH, "[路线]", "底下那一排");
                win = _bar.Root;
                Ui.Box(win, RouteX + 12f, secBottom - MapBand + 4f, RouteW - 24f, 2f, Ui.SecHead);
                y = secBottom - MapBand + 14f;
                foreach (RouteLine line in spec.Lines)
                    if (line != null && line.Buttons != null && line.Buttons.Count > 0) ButtonRow(win, line, RouteX, RouteW, y, true, winH);

                _builtBagBtn = BagDock.ButtonShown;
                if (_builtBagBtn)
                {
                    string bagLabel = Loc.T("nightrun.battle.btn_bag");
                    var rb = new RouteBtn { Label = bagLabel, Tip = Loc.T("nightrun.battle.bag_tip", KeyBinds.Name(KeyBinds.Bag)), OnClick = () => KeyBinds.Dispatch(KeyBinds.Bag, "按钮") };
                    Button(win, rx, y, Mathf.Max(96f, Ui.TextW(bagLabel, 15f) + 32f), 34f, rb, () => _leftTip, LeftW, winH);
                }
            }
            else
            {
                _builtBagBtn = false;
                foreach (RouteLine line in spec.Lines)
                {
                    if (line == null) continue;
                    if (line.Buttons != null && line.Buttons.Count > 0) { y = ButtonRow(win, line, rx, rw, y + 4f, false, winH); continue; }
                    if (string.IsNullOrEmpty(line.Text)) continue;
                    if (line.Name != null)
                    {
                        float rowY = y;
                        y = Ui.Row(win, rx, y, rw, row++, line.Name, line.Text, line.Color);
                        if (line.OnClick != null)
                        {

                            Action act = line.OnClick;
                            Image hit = Ui.Box(win, rx, rowY, rw, Ui.RowH, new Color(0f, 0f, 0f, 0f), true);
                            string rowName = line.Name;
                            hit.gameObject.AddComponent<ClickCatcher>().OnClick = () => ProbeLog.Line("[点] 路线图整行 " + rowName + "：" + line.Text);
                            hit.gameObject.GetComponent<ClickCatcher>().OnClick += () => ModHelper.Delay(NightRunMod.Id, 0.02f, () => { ProbeLog.Try("路线图整行点击", act); ProbeLog.Flush(); });
                        }
                        continue;
                    }
                    y = Ui.Note(win, rx + 4f, y + 2f, rw - 8f, line.Text, line.Color, line.Size) + 4f;
                }
            }
            _devLeft = "路线块 x " + RouteX + "–" + (RouteX + RouteW)
                + "（内容到 y " + Mathf.Round(y) + "）；窗口高 " + winH + "，分区底 " + secBottom;
            _routeBottom = y;
        }
        private static string _devStatus = "";

        private static float _devSafeTop;

        internal static float DevSafeTop { get { return _devSafeTop; } }
        internal static Transform DevWindow { get { return _holder != null ? _devLeftSlab : null; } }
        internal static float DevFillExtra { get { return FillContentH - _builtH; } }
        private static float _devPicH = PicH;

        public static float DevPicH { get { return _devPicH; } }
        private static string _devMap = "";





        private static float ButtonRow(RectTransform win, RouteLine line, float x, float w, float y, bool centered, float winH)
        {
            const float bh = 34f, gap = 8f;
            var widths = new List<float>();
            float total = 0f;
            foreach (RouteBtn rb in line.Buttons) { float bw = Mathf.Max(centered ? 200f : 96f, Ui.TextW(rb.Label, 15f) + 32f); widths.Add(bw); total += bw + gap; }
            total -= gap;
            float bx = centered ? Mathf.Round(x + (w - total) / 2f) : x;

            if (centered && !string.IsNullOrEmpty(line.Text))
            {
                float over = bx + total + gap + 6f + Mathf.Ceil(Ui.TextW(line.Text, 14f)) + 4f - (x + w - 4f);
                float left = x + 12f + (BagDock.ButtonShown ? Mathf.Max(96f, Ui.TextW(Loc.T("nightrun.battle.btn_bag"), 15f) + 32f) + gap : 0f);
                if (over > 0f) bx = Mathf.Round(Mathf.Min(bx, Mathf.Max(left, bx - over)));
            }
            for (int i = 0; i < line.Buttons.Count; i++)
            {
                if (!centered && bx > x && bx + widths[i] > x + w) { bx = x; y += bh + 6f; }
                Button(win, bx, y, widths[i], bh, line.Buttons[i], () => _leftTip, LeftW, winH);
                bx += widths[i] + gap;
            }
            if (!string.IsNullOrEmpty(line.Text))
            {
                TextMeshProUGUI cap = Ui.Text(win, bx + 6f, y, x + w - bx - 10f, bh, 14f, TextAlignmentOptions.Left, line.Color, line.Text);
                cap.enableWordWrapping = Ui.TextW(line.Text, 14f) > x + w - bx - 10f;
            }
            return y + bh + 8f;
        }






        private static UiButton Button(RectTransform parent, float x, float y, float w, float h, RouteBtn rb, Func<RectTransform> tipLayer, float boundsW, float boundsH, Rect? tipAt = null)
        {
            BagLift bar = _bar != null && parent == _bar.Root ? _bar : null;
            Func<Rect> ta = () =>
            {
                Rect r = tipAt ?? new Rect(x, y, w, h);
                if (bar != null) r.y -= bar.Lift;
                return r;
            };
            Action act = rb.OnClick;
            Action click = () =>
            {
                if (act == null) return;
                ProbeLog.Line("[点] 路线图按钮 " + rb.Label + (rb.Usable ? "" : "（灰的）"));
                ModHelper.Delay(NightRunMod.Id, 0.02f, () => { ProbeLog.Try("路线图按钮 " + rb.Label, act); ProbeLog.Flush(); });
            };

            UiButton b = rb.Icon != null ? BattleView.MakeHandIconButton(parent, x, y, rb.Icon, rb.IconW, rb.Label, click)
                                         : Ui.Button(parent, x, y, w, h, rb.Label, 15f, click);
            b.Usable = rb.Usable;
            b.Primary = rb.Primary;
            string tip = rb.Tip;
            if (!string.IsNullOrEmpty(tip))
                b.OnHover = on =>
                {
                    if (BattleView.RealInputBlocked) return;
                    RectTransform l = tipLayer();
                    if (on) { Rect r = ta(); TipBox.Show(l, tip, r.x, r.y, r.width, r.height, boundsW, boundsH); }
                    else TipBox.Clear(l);
                };
            b.Apply();
            rb.Part = _drawing;
            _devButtons.Add(new KeyValuePair<RouteBtn, Action>(rb, () => { Rect r = ta(); TipBox.Show(tipLayer(), tip, r.x, r.y, r.width, r.height, boundsW, boundsH); }));
            return b;
        }

        private static readonly List<KeyValuePair<RouteBtn, Action>> _devButtons = new List<KeyValuePair<RouteBtn, Action>>();



        private static void BuildSide(RectTransform side, RouteSpec spec)
        {
            Ui.Box(side, 0f, 0f, InfoW, SideCol.HeadH, Ui.PanelLight);
            TextMeshProUGUI head = Ui.Text(side, 10f, 4f, InfoW - 20f, 30f, 16f, TextAlignmentOptions.Left, Ui.Ink,
                Loc.T("nightrun.route.side_head", spec.Place, (spec.InsuredOn ? "<color=#5CB870>" : "<color=#9E948C>") + spec.Insured + "</color>"));
            head.enableWordWrapping = false;

            BattleView.Bar[] bars;
            TextMeshProUGUI[] nums;
            SideCol.Rows(side, InfoW, spec.Needs != null, spec.Cfg, out bars, out nums);
            SideCol.SetRows(bars, nums, spec.Needs, spec.Pain, spec.Stamina, spec.Cfg, spec.StaminaCap);
            DevStamina = nums.Length > 3 && nums[3] != null ? nums[3].text : "（没有体力条）";


            bool needs = spec.Needs != null;
            _devBlock[0] = _devBlock[1] = null;
            _ammoBtn[0] = _ammoBtn[1] = _devReloadBtn[0] = _devReloadBtn[1] = null;
            _devMenu = null;
            BuildHands(side, spec, BattleView.HandsTopOf(needs));


            float ct = BattleView.HandsBottomOf(needs) + 10f;
            RectTransform chipRoot = Ui.Rect(side, "chips", SideCol.Pad, ct, InfoW - 2f * SideCol.Pad, 200f);
            _sideTip = Ui.Rect(side, "side_tip_tmp", 0f, 0f, InfoW, InfoH);
            float chH = StatusChips.Draw(chipRoot, InfoW - 2f * SideCol.Pad, spec.Statuses ?? new List<StatusEntry>(), _sideTip, SideCol.Pad, ct, InfoW, InfoH, _chips);


            float lt = ct + (chH > 0f ? chH + 8f : 0f);

            RepTrip rep = null;
            ProbeLog.Try("本趟声望", () => rep = RunSession.RepNow(null));
            float rh = RepBlock.Draw(side, 0f, lt, InfoW, rep);
            if (rh > 0f) lt += rh + 8f;
            Ui.Box(side, 0f, lt, InfoW, InfoH - lt, Ui.Panel);
            Ui.Text(side, 10f, lt + 4f, InfoW - 20f, 24f, 15f, TextAlignmentOptions.Left, Ui.Cyan, Loc.T("nightrun.route.log"));
            float body = lt + 30f;
            foreach (RouteLine ll in spec.LogLines)
            {
                if (ll == null || string.IsNullOrEmpty(ll.Text)) continue;
                TextMeshProUGUI t = Ui.Text(side, 10f, body, InfoW - 20f, 40f, 14f, TextAlignmentOptions.TopLeft, ll.Color, ll.Text);
                body += Mathf.Ceil(t.GetPreferredValues(ll.Text, InfoW - 20f, 0f).y) + 4f;
            }
            if (spec.LogLines.Count > 0) body += 4f;

            bool lastBright = _history.Count > 0 && _history[_history.Count - 1] == spec.Note;
            TextMeshProUGUI logText = Ui.Text(side, 10f, body, InfoW - 20f, Mathf.Max(20f, InfoH - body - 6f), 15f, TextAlignmentOptions.BottomLeft, Ui.Ink);
            logText.text = SideCol.FitLog(logText, _history, lastBright);
            _devSideHands = "手块 y " + BattleView.HandsTopOf(needs) + "–" + BattleView.HandsBottomOf(needs) + "，状态小块从 " + ct + "（高 " + Mathf.Round(chH) + "），记录标题 y " + Mathf.Round(lt)
                + "，记录里从 y " + Mathf.Round(body) + " 起到栏底 " + InfoH + "（正文留 " + Mathf.Round(InfoH - body - 6f) + "，画 "
                + (string.IsNullOrEmpty(logText.text) ? 0 : logText.text.Split('\n').Length) + " 条、留着 " + _history.Count + " 条）";
            if (spec.AmmoMenu != null) BuildAmmoMenu(side, spec.AmmoMenu, BattleView.HandsBottomOf(needs) + 6f);
            _sideTip.SetAsLastSibling();
            _devChipNames = new List<string>();
            foreach (ChipHover c in _chips) _devChipNames.Add(c.Name);
        }


        private static readonly UiButton[] _devBlock = new UiButton[2];
        private static readonly TextMeshProUGUI[] _devWord = new TextMeshProUGUI[2];
        private static RectTransform _devMenu;

        private static void BuildHands(RectTransform side, RouteSpec spec, float top)
        {
            _devSideIcons = 0;
            _devHandsBottom = top + 2f * BattleView.HandRowH + BattleView.HandGap;
            for (int h = 0; h < 2; h++)
            {
                RouteHand rh = spec.Hands[h];
                if (rh == null) continue;
                float y = top + h * (BattleView.HandRowH + BattleView.HandGap);
                TextMeshProUGUI word;

                UiButton block = BattleView.MakeHandBlock(side, y, h, null, out word);
                bool gun = rh.Reload != null && rh.Ammo != null;
                block.Set(rh.BlockText ?? "", !rh.Blocked, false);
                word.color = block.Label.color;
                HeldItem held = rh.Held;
                block.Ponder = () => PonderHold.HandTags(held);

                BattleView.LayoutHandBlock(block, gun || rh.Mode != null, InfoW, gun && rh.Mode != null ? 1 : 0);
                if (rh.OnRight != null)
                {
                    Action right = rh.OnRight;
                    block.OnRightClick = () => ModHelper.Delay(NightRunMod.Id, 0.02f, () => { ProbeLog.Try("路线图右键点手", right); ProbeLog.Flush(); });
                }
                string tip = rh.Tip;
                if (!string.IsNullOrEmpty(tip))
                    block.OnHover = on =>
                    {
                        if (BattleView.RealInputBlocked) return;
                        if (on) TipBox.Show(_sideTip, tip, 0f, top, InfoW, 2f * BattleView.HandRowH + BattleView.HandGap, InfoW, InfoH);
                        else TipBox.Clear(_sideTip);
                    };
                _devBlock[h] = block;
                _devWord[h] = word;
            }

            for (int h = 0; h < 2; h++)
            {
                RouteHand rh = spec.Hands[h];
                if (rh == null) continue;
                bool small = rh.Reload != null && rh.Ammo != null;
                if (!small && rh.Mode == null) continue;
                float y = top + h * (BattleView.HandRowH + BattleView.HandGap), hx = HandBlock.IconX(InfoW);
                Rect hands = new Rect(0f, top, InfoW, 2f * BattleView.HandRowH + BattleView.HandGap);
                if (small)
                {
                _devReloadBtn[h] = Button(side, hx, y, BattleView.HandBtnW, BattleView.HandBtnH, rh.Reload, () => _sideTip, InfoW, InfoH, hands);
                _ammoBtn[h] = Button(side, hx, y + BattleView.HandBtnStep, BattleView.HandBtnW, BattleView.HandBtnH, rh.Ammo, () => _sideTip, InfoW, InfoH, hands);
                _ammoBtn[h].Set(null, rh.Ammo.Usable, spec.AmmoMenu != null && spec.AmmoMenu.Hand == h);
                _devSideIcons += 2;
                }
                if (rh.Mode != null)
                {

                    RouteBtn mrb = rh.Mode;
                    Action mact = mrb.OnClick;
                    UiButton mb = BattleView.MakeModeButton(side, HandBlock.ModeX(InfoW, small), y, () => { if (mact != null) ModHelper.Delay(NightRunMod.Id, 0.02f, () => { ProbeLog.Try("路线图模式按钮", mact); ProbeLog.Flush(); }); });
                    BattleView.ShowMode(mb, mrb.Gun, mrb.Usable);
                    _devModeBtn[h] = mb;
                    string mtip = mrb.Tip;
                    mb.OnHover = on =>
                    {
                        if (BattleView.RealInputBlocked) return;
                        if (on) TipBox.Show(_sideTip, mtip, 0f, top, InfoW, 2f * BattleView.HandRowH + BattleView.HandGap, InfoW, InfoH);
                        else TipBox.Clear(_sideTip);
                    };
                }
            }
        }

        private static readonly UiButton[] _ammoBtn = new UiButton[2], _devReloadBtn = new UiButton[2], _devModeBtn = new UiButton[2];


        public static string DevHandMode(int h) { return _holder == null || _devModeBtn[h] == null ? "无" : _devModeBtn[h].Label.text.Replace("\n", ""); }


        private static void BuildAmmoMenu(RectTransform side, RouteAmmoMenu m, float top)
        {
            RectTransform box;
            ClickCatcher catcher;
            for (int i = 0; i < m.Rows.Count; i++)
            {
                string why = i < m.RowTips.Count ? m.RowTips[i] : null;
                if (string.IsNullOrEmpty(why)) continue;
                BattleView.AmmoMenuRow row = m.Rows[i];
                row.OnHover = on =>
                {
                    if (BattleView.RealInputBlocked) return;
                    if (on && row.Rect != null && _devMenu != null)
                    {
                        Vector2 b = _devMenu.anchoredPosition, r = row.Rect.anchoredPosition;
                        TipBox.Show(_sideTip, why, b.x + r.x, -(b.y + r.y), row.Rect.sizeDelta.x, row.Rect.sizeDelta.y, InfoW, InfoH);
                    }
                    else TipBox.Clear(_sideTip);
                };
            }
            BattleView.BuildAmmoMenu(side, top, m.Title, m.Rows, m.OnClose, out catcher, out box);
            _devMenu = box;

            int hand = m.Hand;
            catcher.SkipPassThrough = go => hand >= 0 && hand < 2 && _ammoBtn[hand] != null && go.GetComponent<UiButton>() == _ammoBtn[hand];
        }

        private static List<string> _devChipNames = new List<string>();

        public static string DevStamina = "";




        public static string DevChipNames { get { return _holder == null ? "（没开）" : _devChipNames.Count == 0 ? "（无）" : string.Join("　", _devChipNames.ToArray()); } }


        public static string DevChipHover(int i)
        {
            if (i < 0 || i >= _chips.Count || _chips[i] == null) return null;
            _chips[i].Show();
            return _chips[i].Tip;
        }


        public static string DevButtonHover(string labelOrIcon)
        {
            foreach (KeyValuePair<RouteBtn, Action> kv in _devButtons)
                if ((kv.Key.Label == labelOrIcon || (kv.Key.Icon != null && kv.Key.Icon.StartsWith(labelOrIcon))) && !string.IsNullOrEmpty(kv.Key.Tip)) { kv.Value(); return kv.Key.Tip; }
            return null;
        }


        public static string DevHandBlockText(int h)
        {
            if (_holder == null || _devBlock[h] == null) return "";
            string word = _devWord[h] != null ? _devWord[h].text + "　" : "";
            return System.Text.RegularExpressions.Regex.Replace(word + _devBlock[h].Label.text, "<[^>]+>", "").Replace("\n", " / ");
        }


        public static string DevHandBlockButtons(int h)
        {
            if (_holder == null || _devReloadBtn[h] == null || _ammoBtn[h] == null) return "无";
            UiButton r = _devReloadBtn[h], a = _ammoBtn[h];
            bool jam = r.Icon != null && r.Icon.sprite != null && r.Icon.sprite == Art.Get(HandBlock.ReloadIcon(true));
            return "换弹 " + (r.Usable ? "亮" : "暗") + (jam ? " 带!" : "") + "，换子弹 " + (a.Usable ? "亮" : "暗") + (a.Primary ? " 开着" : "");
        }


        public static int DevLeftIconButtons
        {
            get
            {
                int n = 0;
                foreach (KeyValuePair<RouteBtn, Action> kv in _devButtons) if (kv.Key.Icon != null) n++;
                return n - _devSideIcons;
            }
        }
        private static int _devSideIcons;


        public static string DevAmmoMenuBox(out bool ok)
        {
            ok = false;
            if (_holder == null || _devMenu == null) return "";
            Vector2 p = _devMenu.anchoredPosition, s = _devMenu.sizeDelta;
            ok = -p.y >= _devHandsBottom && p.x >= 0f && p.x + s.x <= InfoW && -p.y + s.y <= InfoH;
            return "x " + Mathf.Round(p.x) + "–" + Mathf.Round(p.x + s.x) + "，y " + Mathf.Round(-p.y) + "–" + Mathf.Round(-p.y + s.y) + "（右栏 " + InfoW + "×" + InfoH + "，两只手底 " + _devHandsBottom + "）";
        }
        private static float _devHandsBottom;


        public static string DevSideHands { get { return _devSideHands; } }
        private static string _devSideHands = "";


        public static string DevSideVsPanel(out bool clear)
        {
            clear = false;
            return _holder == null || _devSide == null ? "（没开）" : BattleView.DevSideVsPanel(_devSide, out clear);
        }


        public static string DevLayout { get { return _devLayout + "；" + DevLeft; } }
        private static string DevLeft { get { return _devStatus + "；" + _devLeft + (_devCare != "" ? "；" + _devCare : ""); } }

        private static RectTransform _devLeftSlab;
        private static string _devHint;

        public static string DevWide(out bool ok)
        {
            bool gapOk;
            string gap = BattleView.DevGapToSide(_devLeftSlab, _devSide != null ? (RectTransform)_devSide.parent : null, out gapOk);
            ok = gapOk && string.IsNullOrEmpty(_devHint);
            return "左边底板外框 x " + LeftX + "–" + LeftRight + "（设计单位，原来到 1380）；" + gap + "；左栏黄字说明" + (string.IsNullOrEmpty(_devHint) ? "没有" : "'" + _devHint + "'");
        }





        public static string DevRouteWin(out bool ok)
        {
            ok = false;
            if (_holder == null) return "（没开）";
            bool cardsOk = true;
            string cards = "";
            if (_devMap != "") cards = "；" + _devMap + "；" + RouteMap.DevCards(_devSafeTop, out cardsOk);
            ok = cardsOk && !_overflow;
            return DevLeft + (_overflow ? "（内容超出分区底）" : "") + cards;
        }

        private static bool _overflow;

        internal static bool DevOverflow { get { return _overflow; } }



        public static int DevLogHeads(string note) { return _history.FindAll(x => note.StartsWith(x, StringComparison.Ordinal)).Count; }
        public static string DevLog { get { return _history.Count == 0 ? "（空）" : _history.Count + " 条，最后：" + _history[_history.Count - 1]; } }
    }
}
