#if !NR_RELEASE

#pragma warning disable CS0618
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System;
using NightRun.Rules;
using UnityEngine.UI;
using UnityEngine;
using EventType = NightRun.Rules.EventType;

namespace NightRun
{











    internal static partial class DevInspect
    {
        private static int _rnA = -1, _rnB = -1, _rnC = -1, _rnExit = -1, _rnTrip = -1;
        private static int _rnFed, _rnWater, _rnMoves;
        private static string _rnSid = "";

        private static Route RnRoute { get { return RunSession.DevRoute; } }


        internal static bool NetEnterable(Route r, RouteNode n)
        {
            return r.Net ? RouteNet.Path(r, RouteNet.Here(r), n.Id) != null : r.CanEnter(n);
        }





        internal static int PassRests(Route r)
        {
            int passed = 0;
            for (int k = 0; k < 3; k++)
            {
                bool fight = false;
                RouteNode rest = null;
                foreach (RouteNode n in r.Nodes)
                {
                    if (n.Done || !NetEnterable(r, n)) continue;
                    if (n.Kind == RoomKind.Rest) { if (rest == null) rest = n; }
                    else if (n.Layout != null) fight = true;
                }
                if (fight || rest == null) break;
                RunSession.DevEnterNode(rest.Id);
                passed++;
            }
            return passed;
        }


        private static bool RnEnter(int id)
        {
            if (RunSession.DevEnterNode(id)) return true;
            Route r = RnRoute;
            return r != null && r.Nodes[id].Kind == RoomKind.Rest && r.Current == id && RunSession.Current == null;
        }


        private static bool RnLinked(Route r, int a, int b)
        {
            foreach (RouteEdge e in r.Edges)
                if (e.Kind == EdgeKind.Normal && ((e.A == a && e.B == b) || (e.A == b && e.B == a))) return true;
            return false;
        }

        private static bool RnExitRoom(Route r, int id)
        {
            foreach (RouteExit x in r.Exits) if (x.Room == id) return true;
            return false;
        }


        private static int RnInt(object o, string key)
        {
            var d = o as Dictionary<string, object>;
            object v;
            if (d == null || !d.TryGetValue(key, out v) || v == null) return -1;
            if (v is int) return (int)v;
            if (v is double) return (int)Math.Round((double)v);
            return -1;
        }

        private static string RnNeeds()
        {
            Rules.Loadout s = RunSession.DevStateNow;
            return s == null || s.Needs == null ? "（不启用饱食水分）" : "饱食 " + s.Needs.Fed + "、水分 " + s.Needs.Water;
        }

        private static void AddRouteNetSteps()
        {
            _steps.Add(new Step
            {
                Slug = "routenet-go", Name = "鼠患储藏区出发：路网图、抽到的入口、两个撤离点和货类",
                Look = "路线块里一张二维的路网图：核心在中间一带，图边三个入口圈——抽到的那个实心米白、写'入口'、绿色圆点停在上面，另两个暗灰、暗字；"
                     + "两个撤离点是暗灰圈、写'撤离'，下面一行青字写货类（材料、日用品之类）；线上还没有档位牌子（没有熟路）；卡片不压线、不互相压；"
                     + "路线块底下一排只有'放弃并返回'；放不下时能拖，入口和核心都在画面里",
                Stage = () =>
                {
                    _room = "route";
                    _roomOk = false;
                    AmResetSwitches();
                    RunSession.DevAbandonRoom();
                    RunSession.DevCloseCapture();
                    if (RnRoute != null && !RunSession.DevStage("board", 0)) return Fail("摆不出目标板");
                    RunSession.DevDenSeen = true;
                    RunSession.DevSetChallenge(TargetBoard.ById(Sites.RatId), new string[0]);
                    if (!RunSession.DevGo(Sites.RatId)) return Fail("出发不了");
                    Refill();
                    _rnTrip = DataRec.Current != null ? DataRec.Current.No : -1;
                    _rnSid = DataRec.Current != null ? DataRec.Current.SaveId : "";
                    return RnRoute != null && RnRoute.Net || Fail("路线不是路网图");
                },
                Check = () =>
                {
                    Route r = RnRoute;
                    bool cardsOk;
                    string cards = RouteMap.DevCards(0f, out cardsOk);
                    string leave = RunSession.DevLeaveButtons();

                    bool entryOk = r.Entry >= 0 && r.Entry < r.Entries.Count && r.Entries.Count >= 1 && r.Exits.Count == r.MapExitCount + r.Entries.Count - 1
                        && r.Exits.TrueForAll(x => x.Room >= 0 && (x.FromEntry ? x.Goods == null && x.Entry != r.Entry : x.Goods != null));
                    bool pts = RouteMap.DevPoints.Count == r.Entries.Count + r.Exits.Count && RouteMap.DevPoints.FindAll(p => p.Contains("实心")).Count == 1 && RouteMap.DevPoints.FindAll(p => p.Contains("当撤离点")).Count == r.Entries.Count - 1
                        && RouteMap.DevPoints.FindAll(p => p.StartsWith("撤离点") && p.Contains("暗")).Count == r.Exits.Count;
                    bool noExit = RouteNet.ExitHere(r) == -1 && leave == Loc.T("nightrun.run.leave_abandon") + "(亮)";
                    bool ok = entryOk && pts && noExit && RouteMap.DevBands.Count == 0 && cardsOk;
                    return (ok ? "对" : "不对") + "：图 " + r.MapId + "「" + r.MapName + "」，入口 " + r.Entry + "；" + string.Join("；", RouteMap.DevPoints.ToArray())
                        + "；路线栏 " + leave + "；熟路档位 " + RouteMap.DevBands.Count + " 处；" + cards + "；" + RouteMap.DevLine + "；" + RnNeeds();
                }
            });
            AddRouteHitSteps();
            MCheck("routenet-hover", "卡片悬停：抽到的入口旁边那间写这一步的花费（没有熟路）", () =>
            {
                Route r = RnRoute;
                _rnA = -1;
                int e = RouteNet.EntryRef(r.Entry);
                foreach (RouteEdge x in r.Edges) if (x.A == e && x.B >= 0) _rnA = x.B;
                if (_rnA < 0) return "不对：入口没连房间";
                string tip = RouteMap.DevHoverNode(r, _rnA);
                Rules.Loadout s = RunSession.DevStateNow;
                string want = s != null && s.Needs != null ? Loc.T("nightrun.route.move_tip", s.Needs.RoomFed(RunSession.Config), RunSession.Config.WaterPerRoom, 0) : null;
                bool ok = tip != null && tip == want && !RnExitRoom(r, _rnA);
                return (ok ? "对" : "不对") + "：#" + _rnA + " 悬停「" + tip + "」（该是「" + want + "」）；入口旁边那间不是撤离点前那间 " + !RnExitRoom(r, _rnA);
            });
            MCheck("routenet-first", "从入口进第一间（没做完）：只扣进房那笔，记一次移动（没有熟路）", () =>
            {
                Rules.Loadout s = RunSession.DevStateNow;
                int fed = s.Needs.Fed, water = s.Needs.Water, moves = DataRec.Current != null ? DataRec.Current.Moves.Count : -1;
                if (!RnEnter(_rnA)) return "不对：进不了 #" + _rnA;
                int want = s.Needs.RoomFed(RunSession.Config);
                if (s.Stamina >= 0 && s.Stamina < RunSession.Config.StaminaMax) return "不对：体力进房前不满，进房回体力会另扣饱食水分，这一步量不准";
                int df = fed - s.Needs.Fed, dw = water - s.Needs.Water;
                var mv = DataRec.Current != null && DataRec.Current.Moves.Count > 0 ? DataRec.Current.Moves[DataRec.Current.Moves.Count - 1] as Dictionary<string, object> : null;
                int known = RnInt(mv, "known");
                bool ok = df == want && dw == RunSession.Config.WaterPerRoom && DataRec.Current.Moves.Count == moves + 1 && known == 0;
                return (ok ? "对" : "不对") + "：进 #" + _rnA + " 扣饱食 " + df + "（该是 " + want + "）、水分 " + dw + "（该是 " + RunSession.Config.WaterPerRoom + "）；记录里移动 " + moves + " → " + DataRec.Current.Moves.Count + "，熟路 " + known + " 段";
            });
            _steps.Add(new Step
            {
                Slug = "routenet-leave1", Name = "第一间没做完就离开，回到路线图", Shot = false, Pause = 1.5f,
                Stage = () =>
                {
                    Battle b = RunSession.Current;
                    if (b == null) return true;
                    if (b.Player.Pos != b.Entry)
                    {
                        if (b.UnitAt(b.Entry) != null) return Fail("入口上站着人");
                        Teleport(b, b.Entry);
                    }
                    BattleView.DevReset();
                    string why;
                    if (!b.CanApply(BattleAction.Leave(), out why)) return Fail("离开不了：" + why);
                    BattleView.DevDo(BattleAction.Leave());
                    BattleView.DevSettle();
                    _room = "route";
                    return true;
                },
                Check = () => (RouteView.IsOpen && RunSession.Current == null ? "对" : "不对") + "：路线图" + (RouteView.IsOpen ? "开着" : "没开")
            });

            MCheck("routenet-noentry", "进过房以后：站的不是撤离点前那间、撤离点走不到；路线栏'放弃并返回'亮，'撤离'做完一间才亮（普通 0 点随时撤离）", () =>
            {
                Route r = RnRoute;
                RunSession.DevCloseCapture();
                string leave = RunSession.DevLeaveButtons();
                bool exits = true;
                for (int j = 0; j < r.Exits.Count; j++) if (RouteNet.ExitMove(r, j, RunSession.Config).Path != null) exits = false;
                string want = Loc.T("nightrun.run.leave_abandon") + "(亮)、" + Loc.T("nightrun.run.leave_extract") + (RunSession.DevRoomsDone >= 1 ? "(亮)" : "(暗)");
                bool ok = r.Current == _rnA && RouteNet.ExitHere(r) == -1 && leave == want && exits;
                return (ok ? "对" : "不对") + "：站在 #" + r.Current + "，路线栏 " + leave + "，撤离点都走不到 " + exits;
            });
            MCheck("routenet-toll", "三间房记成做完、站在第三间，走回第一间（两段熟路）：扣饱食 100、水分 140，不扣进房那笔", () =>
            {
                Route r = RnRoute;
                RulesConfig c = RunSession.Config;
                int e = RouteNet.EntryRef(r.Entry);
                _rnB = _rnC = -1;

                foreach (RouteNode b in r.Nodes)
                {
                    if (b.Id == _rnA || !RnLinked(r, _rnA, b.Id)) continue;
                    foreach (RouteNode cc in r.Nodes)
                    {
                        if (cc.Id == _rnA || cc.Id == b.Id || !RnLinked(r, b.Id, cc.Id) || RnLinked(r, _rnA, cc.Id) || RnLinked(r, e, cc.Id)) continue;
                        _rnB = b.Id; _rnC = cc.Id; break;
                    }
                    if (_rnC >= 0) break;
                }
                if (_rnC < 0) return "不对：这张图找不到 A—B—C 一条链（#" + _rnA + " 起）";
                RunSession.DevSetHere(_rnA); RunSession.DevSetHere(_rnB); RunSession.DevSetHere(_rnC);
                Refill();
                NetMove mv = RouteNet.Move(r, _rnA, c);
                if (mv.Path == null || mv.Known.Count != 2) return "不对：#" + _rnC + " 走回 #" + _rnA + " 不是两段熟路（" + (mv.Path == null ? "走不通" : string.Join(",", mv.Path.ConvertAll(x => x.ToString()).ToArray())) + "）";
                string tip = RouteMap.DevHoverNode(r, _rnA);
                Rules.Loadout s = RunSession.DevStateNow;
                int fed = s.Needs.Fed, water = s.Needs.Water;
                _rnMoves = DataRec.Current.Moves.Count;
                if (!RnEnter(_rnA)) return "不对：进不了 #" + _rnA;
                _rnFed = fed - s.Needs.Fed; _rnWater = water - s.Needs.Water;
                var last = DataRec.Current.Moves[DataRec.Current.Moves.Count - 1] as Dictionary<string, object>;
                List<object> segs = MiniJson.Arr(last, "segs");

                bool segOk = segs != null && segs.Count == 2 && segs.TrueForAll(o => { var d = o as Dictionary<string, object>; return d != null && d.ContainsKey("p") && d.ContainsKey("band") && d["roll"] is int && Equals(d["stopped"], false); });
                string wantTip = Loc.T("nightrun.route.move_tip", 100, 140, 2);
                bool ok = _rnFed == 100 && _rnWater == 140 && RnInt(last, "known") == 2 && RnInt(last, "toll_food") == 100 && segOk && tip == wantTip;
                return (ok ? "对" : "不对") + "：#" + _rnA + "—#" + _rnB + "—#" + _rnC + "，从 #" + _rnC + " 走回 #" + _rnA + " 扣饱食 " + _rnFed + "、水分 " + _rnWater
                    + "；悬停「" + tip + "」；记录 known " + RnInt(last, "known") + "、toll_food " + RnInt(last, "toll_food") + "、每段截击分数 " + (segOk ? "有（掷了、没截住）" : "不对")
                    + (RunSession.Current != null ? "；进了做完的房间（战斗画面开着）" : "；回到路线图");
            });
            _steps.Add(new Step
            {
                Slug = "routenet-leave2", Name = "从做完的第一间离开，回到路线图", Shot = false, Pause = 1.5f,
                Stage = () =>
                {
                    Battle b = RunSession.Current;
                    if (b == null) return true;
                    if (b.Player.Pos != b.Entry && b.UnitAt(b.Entry) == null) Teleport(b, b.Entry);
                    BattleView.DevReset();
                    string why;
                    if (!b.CanApply(BattleAction.Leave(), out why)) return Fail("离开不了：" + why);
                    BattleView.DevDo(BattleAction.Leave());
                    BattleView.DevSettle();
                    return true;
                },
                Check = () => (RouteView.IsOpen && RunSession.Current == null ? "对" : "不对") + "：路线图" + (RouteView.IsOpen ? "开着" : "没开")
            });
            _steps.Add(new Step
            {
                Slug = "routenet-bands", Name = "全记成做完、核心记成交火过、没消音的枪响 2 次：熟路标截击档位，撤离点亮了",
                Look = "熟路（两头都做完的线、抽到的入口出来那条）上一块块小牌子：离核心远的写暗灰'安静'，挨着核心的线写黄'有动静'；牌子不压站圈和卡片；"
                     + "两个撤离点变成米白圈、'撤离'白字，下面青字货类；没抽到的入口还是暗的；卡片都写'已完成'；路线栏底下一排'撤离'（站在撤离点前那间时才亮）",
                Stage = () =>
                {
                    RunSession.DevCloseCapture();
                    Route r = RnRoute;
                    int keep = r.Current;
                    foreach (RouteNode n in r.Nodes) if (n.Id != keep) RunSession.DevSetHere(n.Id);
                    RunSession.DevSetHere(keep);
                    RouteNode core = r.Core;

                    if (core != null) { core.Fought = true; core.LoudShots = 2; core.AlarmHere = false; core.LeaveAlert = 0; }
                    RunSession.DevSetHere(keep);
                    Refill();
                    return true;
                },
                Check = () =>
                {
                    Route r = RnRoute;

                    bool lit = RouteMap.DevPoints.FindAll(p => p.StartsWith("撤离点") && p.Contains("亮、能点")).Count == r.Exits.Count
                        && RouteMap.DevPoints.FindAll(p => p.StartsWith("撤离点") && p.Contains("不挂货类") && p.Contains("亮、能点")).Count == r.Entries.Count - 1;
                    bool loud = RouteMap.DevBands.Exists(b => b.Contains(Loc.T("nightrun.route.band_stir")));
                    bool quiet = RouteMap.DevBands.Exists(b => b.Contains(Loc.T("nightrun.route.band_quiet")));
                    bool cardsOk;
                    string cards = RouteMap.DevCards(0f, out cardsOk);
                    bool ok = lit && loud && quiet && RouteMap.DevBands.Count > 5 && cardsOk;
                    return (ok ? "对" : "不对") + "：档位 " + RouteMap.DevBands.Count + " 处（" + string.Join("、", RouteMap.DevBands.ToArray()) + "）；" + string.Join("；", RouteMap.DevPoints.ToArray()) + "；" + cards;
                }
            });
            _steps.Add(new Step
            {
                Slug = "routenet-exit", Name = "点一个撤离点：圆点走过去、扣路费、结算", Shot = false, Pause = 3f,
                Stage = () =>
                {
                    Route r = RnRoute;
                    _rnExit = -1;

                    for (int j = 0; j < r.Exits.Count && _rnExit < 0; j++) if (r.Exits[j].FromEntry && r.Exits[j].Room != r.Current) _rnExit = j;
                    for (int j = 0; j < r.Exits.Count && _rnExit < 0; j++) if (r.Exits[j].FromEntry) _rnExit = j;
                    if (_rnExit < 0) return Fail("没有入口当的撤离点（看板 227）");
                    NetMove mv = RouteNet.ExitMove(r, _rnExit, RunSession.Config);
                    if (mv.Path == null) return Fail("撤离点 " + _rnExit + " 走不到");
                    _rnFed = mv.Food;
                    _rnMoves = DataRec.Current.Moves.Count;
                    _note = "撤离点 " + _rnExit + "，路 " + string.Join(",", mv.Path.ConvertAll(x => x.ToString()).ToArray()) + "，路费饱食 " + mv.Food;
                    return RouteMap.DevWalkExit(r, _rnExit) || Fail("点不了撤离点");
                },
                Check = () =>
                {
                    bool stageLine = StateText().Contains("stage=summary");
                    bool ok = !RunSession.Active && RunSession.DevExitUsed == _rnExit && SummaryView.IsOpen && DataRec.Current != null && DataRec.Current.Moves.Count == _rnMoves + 1 && stageLine;
                    return (ok ? "对" : "不对") + "：state 有 stage=summary " + stageLine + "；" + _note + "；这一趟" + (RunSession.Active ? "还在进行" : "结束了") + "，从撤离点 " + RunSession.DevExitUsed + " 撤，结算窗口" + (SummaryView.IsOpen ? "开着" : "没开")
                        + "，记录里移动 " + (DataRec.Current != null ? DataRec.Current.Moves.Count.ToString() : "?") + " 次";
                }
            });
            MCheck("routenet-record", "记录 end.json：format 2；出发写了图、入口、两个撤离点的货类；每次移动；从哪个撤离点撤", () =>
            {
                RunSession.DevDenSeen = null;
                string text = ModHelper.ReadModDataFileText(NightRunMod.Id, DataRec.EndPath(_rnSid, _rnTrip));
                Dictionary<string, object> doc = null;
                try { doc = string.IsNullOrEmpty(text) ? null : MiniJson.Parse(text) as Dictionary<string, object>; } catch (FormatException) { }
                if (doc == null) return "不对：读不到第 " + _rnTrip + " 趟的 end.json";
                Dictionary<string, object> dep = MiniJson.Obj(doc, "departure"), route = MiniJson.Obj(doc, "route");
                List<object> moves = MiniJson.Arr(doc, "moves"), exits = dep != null ? MiniJson.Arr(dep, "exits") : null;
                bool fmt = MiniJson.GetInt(doc, "format", 0) == 2;
                bool depOk = dep != null && MiniJson.GetInt(dep, "entry", -1) >= 0 && exits != null && exits.Count == RnRoute.Exits.Count
                    && exits.TrueForAll(o => { var d = o as Dictionary<string, object>; return (MiniJson.GetInt(d, "entry", -1) >= 0) == (MiniJson.GetStr(d, "goods", null) == null); });
                bool movesOk = moves != null && moves.Count >= 3 && moves.TrueForAll(o => { var d = o as Dictionary<string, object>; return d != null && d.ContainsKey("options") && d.ContainsKey("path") && d.ContainsKey("toll_water"); });
                bool exitOk = route != null && MiniJson.GetInt(route, "exit", -1) == _rnExit && MiniJson.GetStr(doc, "result", "") == "extracted";
                bool ok = fmt && depOk && movesOk && exitOk;
                return (ok ? "对" : "不对") + "：format " + MiniJson.GetInt(doc, "format", 0) + "；出发 map " + (dep != null ? MiniJson.GetStr(dep, "map", "?") : "?") + "、entry " + (dep != null ? MiniJson.GetInt(dep, "entry", -1) : -1)
                    + "、exits " + (exits != null ? exits.Count : 0) + " 个；moves " + (moves != null ? moves.Count : 0) + " 次；route.exit " + (route != null ? MiniJson.GetInt(route, "exit", -1) : -1) + "，result「" + MiniJson.GetStr(doc, "result", "") + "」";
            });
        }
    }
}



namespace NightRun
{






    internal static partial class RouteMap
    {

        private static readonly Dictionary<string, Rect> _devWords = new Dictionary<string, Rect>();

        static partial void DevMarkWords(string key, Rect words) { _devWords[key] = words; }


        internal static bool DevForceGoods;


        internal static Vector2 DevViewSize { get { return new Vector2(_vw, _vh); } }





        internal static int DevAuditHits(Transform parent, float vw, float vh, float safeTop, Route route, RulesConfig cfg,
            Func<RouteNode, string> kindName, string label, Dictionary<string, string> bad, HashSet<string> seen, Dictionary<string, string> notes)
        {
            RectTransform temp = Ui.Rect(parent, "nightrun_audit", 0f, 0f, vw, vh);
            int points = 0;
            try
            {
                _devWords.Clear();
                Draw(temp, vw, vh, safeTop, route, cfg, kindName, n => { });
                RectTransform root = _devRoot;

                var rects = new List<KeyValuePair<Rect, SpriteButton>>();
                var corners = new Vector3[4];
                foreach (Graphic g in temp.GetComponentsInChildren<Graphic>(false))
                {
                    if (!g.raycastTarget) continue;
                    g.rectTransform.GetWorldCorners(corners);
                    Vector3 a = root.InverseTransformPoint(corners[1]), b = root.InverseTransformPoint(corners[3]);
                    rects.Add(new KeyValuePair<Rect, SpriteButton>(Rect.MinMaxRect(a.x, -a.y, b.x, -b.y), g.GetComponentInParent<SpriteButton>()));
                }
                foreach (KeyTarget t in _keyTargets)
                {
                    SpriteButton own = null;
                    foreach (KeyValuePair<Rect, SpriteButton> kv in rects) if (kv.Value != null && kv.Value.OnClick == t.Go) { own = kv.Value; break; }
                    seen.Add(t.Key.Substring(0, 1));
                    var at = new List<KeyValuePair<string, Vector2>>();
                    float d = RingR - 3f;
                    at.Add(P("圈心", t.At));
                    at.Add(P("圈左", t.At + new Vector2(-d, 0f)));
                    at.Add(P("圈右", t.At + new Vector2(d, 0f)));
                    at.Add(P("圈上", t.At + new Vector2(0f, -d)));
                    at.Add(P("圈下", t.At + new Vector2(0f, d)));
                    Rect w;
                    bool room = t.Key[0] == 'n';
                    if (room) w = t.Frame;
                    else if (!_devWords.TryGetValue(t.Key, out w)) w = new Rect(t.At.x, t.At.y, 0f, 0f);
                    string wn = room ? "卡片" : "字";
                    at.Add(P(wn + "中", w.center));
                    if (w.width > 8f)
                    {
                        at.Add(P(wn + "左上", new Vector2(w.xMin + 4f, w.yMin + 4f)));
                        at.Add(P(wn + "右上", new Vector2(w.xMax - 4f, w.yMin + 4f)));
                        at.Add(P(wn + "左下", new Vector2(w.xMin + 4f, w.yMax - 4f)));
                        at.Add(P(wn + "右下", new Vector2(w.xMax - 4f, w.yMax - 4f)));
                    }
                    foreach (KeyValuePair<string, Vector2> p in at)
                    {
                        points++;
                        SpriteButton top = null;
                        Rect topRect = new Rect();
                        for (int i = rects.Count - 1; i >= 0; i--) if (rects[i].Key.Contains(p.Value)) { top = rects[i].Value; topRect = rects[i].Key; break; }
                        if (own != null && top == own) continue;
                        string who = "没有接点击的块", detail = "";
                        if (top != null)
                        {
                            who = "塌方点击区";
                            foreach (KeyTarget o in _keyTargets)
                                if (o.Go == top.OnClick)
                                {
                                    who = Kind(o.Key) + "的点击区";
                                    detail = "抢的是" + Kind(o.Key) + o.Key.Substring(1) + "（圈心 " + Mathf.Round(o.At.x) + "," + Mathf.Round(o.At.y) + "、框" + Box(o.Frame) + "）盖过来的一块" + Box(topRect) + "；";
                                    break;
                                }
                        }
                        string key = route.SiteId + "/" + route.MapId + " " + Kind(t.Key) + t.Key.Substring(1) + " 被" + who + "抢走";
                        if (!bad.ContainsKey(key)) bad[key] = detail + label + "，点在" + p.Key + " " + Mathf.Round(p.Value.x) + "," + Mathf.Round(p.Value.y) + "，自己圈心 " + Mathf.Round(t.At.x) + "," + Mathf.Round(t.At.y);
                    }
                }

                foreach (KeyValuePair<int, Rect> card in _devCardOf)
                {
                    foreach (KeyValuePair<string, Rect> w in _devWords)
                    {
                        Rect ink = new Rect(w.Value.x + 3f, w.Value.y + 3f, w.Value.width - 6f, w.Value.height - 6f);
                        if (OverlapArea(card.Value, ink) > 0f) Covered(bad, route, card.Key, Kind(w.Key) + w.Key.Substring(1) + " 的字", label, card.Value, ink);
                    }
                    if (OverlapArea(card.Value, _pickRect) > 0f) Covered(bad, route, card.Key, "“已踩点”那行字", label, card.Value, _pickRect);
                    for (int i = 0; i < _circles.Count; i++)
                    {
                        int at = i;
                        KeyValuePair<Vector2, Vector2> own;
                        if (_devCenters.TryGetValue(card.Key, out own) && (own.Value - _circles[i]).sqrMagnitude < 1f) continue;
                        Rect disc = new Rect(_circles[i].x - RingR + 4f, _circles[i].y - RingR + 4f, 2f * RingR - 8f, 2f * RingR - 8f);
                        if (OverlapArea(card.Value, disc) > 0f) Covered(_marks.Exists(m => (m.C - _circles[at]).sqrMagnitude < 1f) ? bad : notes, route, card.Key, "圈 " + Mathf.Round(_circles[i].x) + "," + Mathf.Round(_circles[i].y), label, card.Value, disc);
                    }
                    foreach (KeyValuePair<int, Rect> other in _devCardOf)
                        if (other.Key > card.Key && OverlapArea(card.Value, other.Value) > 0f) Covered(bad, route, card.Key, "房间" + other.Key + " 的卡片", label, card.Value, other.Value);
                }
            }
            finally { UnityEngine.Object.DestroyImmediate(temp.gameObject); }
            return points;
        }

        private static Action _demoBack;
        private static Route _demoRoute;


        internal static string DevDemo(string what, out bool ok)
        {
            ok = false;
            if (what != "pick" && what != "done" && what != "back") return "routemap demo pick|done|back";
            if (_demoBack != null) { _demoBack(); _demoBack = null; _demoRoute = null; }
            if (what == "back") { ok = true; return "换回这一趟的路线图"; }
            RouteMapDef m = null;
            foreach (RouteMapDef x in Sites.Rat.Maps) if (x.Id == "n2") m = x;
            Route r = Sites.Build(Sites.Rat, m, new Rng(1), 0);
            if (what == "done") { r.SetEntry(0); foreach (RouteNode n in r.Nodes) n.Done = true; r.Current = -1; }
            _demoBack = RunSession.DevShowOther(r, what == "pick");
            _demoRoute = r;
            ok = true;
            return "摆好鼠患图 n2（" + what + "）；坐标用 routemap targets";
        }


        internal static string DevTargetsOnScreen()
        {
            var sb = new System.Text.StringBuilder();
            Canvas sc = _devRoot != null ? _devRoot.GetComponentInParent<Canvas>() : null;
            if (sc == null) return "路线图没开着";
            Camera cam = sc.rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay ? sc.rootCanvas.worldCamera : null;
            sb.Append("screen=").Append(Screen.width).Append('x').Append(Screen.height).AppendLine();
            if (_demoRoute != null) sb.Append("demo_entry=").Append(_demoRoute.Entry).Append(" picking=").Append(RunSession.PickingEntry ? 1 : 0).AppendLine();
            foreach (KeyTarget t in _keyTargets)
            {
                Rect w;
                if (t.Key[0] == 'n') w = t.Frame;
                else if (!_devWords.TryGetValue(t.Key, out w)) w = new Rect(t.At.x, t.At.y, 0f, 0f);
                sb.Append("target|").Append(t.Key).Append("|ring=").Append(Scr(cam, t.At)).Append("|word=").Append(Scr(cam, w.center)).AppendLine();
            }
            return sb.ToString();
        }

        private static string Scr(Camera cam, Vector2 d)
        {
            Vector2 s = RectTransformUtility.WorldToScreenPoint(cam, _devRoot.TransformPoint(new Vector3(d.x, -d.y, 0f)));
            return Mathf.Round(s.x) + "," + Mathf.Round(Screen.height - s.y);
        }

        private static void Covered(Dictionary<string, string> bad, Route route, int room, string what, string label, Rect card, Rect under)
        {
            string key = route.SiteId + "/" + route.MapId + " 房间" + room + " 的卡片压住 " + what;
            if (!bad.ContainsKey(key)) bad[key] = label + "，卡片" + Box(card) + "、被压的" + Box(under);
        }





        internal static string DevLiveHits(out bool ok)
        {
            ok = _keyTargets.Count > 0;
            var sb = new System.Text.StringBuilder();
            Canvas sc = _devRoot != null ? _devRoot.GetComponentInParent<Canvas>() : null;
            if (sc == null) { ok = false; return "路线图没开着"; }
            Camera cam = sc.rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay ? sc.rootCanvas.worldCamera : null;
            int checkedPts = 0, outside = 0;
            foreach (KeyTarget t in _keyTargets)
            {
                Rect w;
                if (t.Key[0] == 'n') w = t.Frame;
                else if (!_devWords.TryGetValue(t.Key, out w)) w = new Rect(t.At.x, t.At.y, 0f, 0f);
                foreach (Vector2 d in new[] { t.At, w.center })
                {
                    Vector2 s = RectTransformUtility.WorldToScreenPoint(cam, _devRoot.TransformPoint(new Vector3(d.x, -d.y, 0f)));

                    if (_view != null && !RectTransformUtility.RectangleContainsScreenPoint(_view, s, cam)) { outside++; continue; }
                    checkedPts++;
                    var hits = new List<UnityEngine.EventSystems.RaycastResult>();
                    UnityEngine.EventSystems.EventSystem.current.RaycastAll(new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current) { position = s }, hits);
                    SpriteButton b = hits.Count > 0 ? hits[0].gameObject.GetComponentInParent<SpriteButton>() : null;
                    bool mine = b != null && b.OnClick == t.Go;
                    if (!mine) { ok = false; sb.Append("；").Append(t.Key).Append(" 屏幕 ").Append(Mathf.Round(s.x)).Append(",").Append(Mathf.Round(Screen.height - s.y)).Append(" 最上层 ").Append(hits.Count > 0 ? hits[0].gameObject.name : "没有"); }
                }
            }
            if (checkedPts == 0) ok = false;
            return "能点的 " + DevKeyTargets + "（查了 " + checkedPts + " 个点，路线块外看不见的 " + outside + " 个）" + (ok ? "，圈和字（卡片）点下去都是自己" : sb.ToString());
        }

        private static KeyValuePair<string, Vector2> P(string n, Vector2 v) { return new KeyValuePair<string, Vector2>(n, v); }

        private static string Box(Rect r) { return "[x " + Mathf.Round(r.xMin) + "–" + Mathf.Round(r.xMax) + " y " + Mathf.Round(r.yMin) + "–" + Mathf.Round(r.yMax) + "]"; }

        private static string Kind(string key) { return key[0] == 'n' ? "房间" : key[0] == 'x' ? "撤离点" : "入口"; }
    }

    internal static partial class DevInspect
    {
        private static Action _rhBack;

        private const float PinnedViewH = 544f, FillViewH = 902f;


        private static void AddRouteHitLive(string slug, string name, string look, bool pick, int entry, int at, SiteDef site = null, string mapId = "n2", ulong seed = 1, bool goods = false)
        {
            SiteDef def = site ?? Sites.Rat;
            _steps.Add(new Step
            {
                Slug = slug, Name = name, Look = look, Pause = 1f,
                Stage = () =>
                {
                    RouteMapDef m = null;
                    foreach (RouteMapDef x in def.Maps) if (x.Id == mapId) m = x;
                    if (m == null) return Fail("没有图 " + def.Id + " " + mapId);
                    Route r = Sites.Build(def, m, new Rng(seed), 0);
                    RouteMap.DevForceGoods = goods;
                    if (goods) foreach (RouteNode n in r.Nodes) n.Goods = n.Goods ?? "材料";
                    if (!pick)
                    {
                        r.SetEntry(entry);
                        foreach (RouteNode n in r.Nodes) n.Done = true;
                        r.Current = at;
                    }
                    _room = "route";
                    _rhBack = RunSession.DevShowOther(r, pick);
                    return true;
                },
                Check = () =>
                {
                    bool ok;
                    string s = RouteMap.DevLiveHits(out ok);
                    return (ok ? "对" : "不对") + "：" + s;
                }
            });
            MCheck(slug + "-back", name + "：换回这一趟的路线图", () =>
            {
                if (_rhBack != null) _rhBack();
                _rhBack = null;
                RouteMap.DevForceGoods = false;
                RouteView.Redraw();
                return "对：换回";
            }, 0.5f);
        }

        private static void AddRouteHitSteps()
        {
            AddRouteHitLive("routehit-pick", "鼠患 n2 踩点挑入口：三个入口的圈和字点得到",
                "三个入口圈和'入口'两字都露着、没被房间卡片盖住；图上方一行'已踩点，请选择入口。'", true, 0, -1);
            AddRouteHitLive("routehit-done", "鼠患 n2 从入口 1 进、全做完、站在中段那间：撤离点、房间点得到",
                "每个撤离点的圈和'撤离'两字都露着（左上那个撤离点下面原来被房间卡片盖住字，现在字挪到别处）；卡片互不相叠", false, 1, 6);
            SiteDef scav = Sites.ById(Sites.ScavId);
            AddRouteHitLive("routehit-scav-done", "拾荒客营地 n1 从入口 0 进、全做完、站在 #6：两张房间卡片不叠",
                "每张房间卡片都完整露着、彼此不叠", false, 0, 6, scav, "n1", 1);
            AddRouteHitLive("routehit-scav-pick", "拾荒客营地 n1 带 X 射线扫描仪踩点挑入口：房间卡片不叠",
                "每张房间卡片都完整露着、彼此不叠", true, 0, -1, scav, "n1", 3, true);
            foreach (SiteDef s in Sites.All)
                for (int i = 0; i < s.Maps.Length; i++) AddRouteHitStep(s, s.Maps[i]);
        }

        private static void AddRouteHitStep(SiteDef site, RouteMapDef m)
        {
            MCheck("routehit-" + site.Id.Replace("nightrun.", "") + "-" + m.Id, site.Id + " 图 " + m.Id + " 各种进度：入口、撤离点、房间点下去接到的都是它自己", () =>
            {
                RouteView.Redraw();
                Vector2 size = RouteMap.DevViewSize;
                float safeTop = RouteView.DevSafeTop;
                Transform parent = RouteView.DevWindow;
                if (parent == null || size.x <= 0f) return "不对：路线图没开着";
                RulesConfig cfg = RunSession.Config;
                var bad = new Dictionary<string, string>();
                var seen = new HashSet<string>();
                var notes = new Dictionary<string, string>();
                int draws = 0, points = 0;

                var heights = new List<float> { size.y, size.y + Mathf.Max(0f, RouteView.DevFillExtra) };
                foreach (float fixedH in new[] { PinnedViewH, FillViewH }) if (!heights.Exists(v => Mathf.Abs(v - fixedH) < 1f)) heights.Add(fixedH);
                bool goods = RouteMap.ShowGoods;
                try
                {
                    for (ulong seed = 1; seed <= 3; seed++)
                    {
                        RouteMap.ShowGoods = seed == 3;
                        foreach (float vh in heights)
                        {
                            Route r = Sites.Build(site, m, new Rng(seed), 0);
                            if (RouteMap.ShowGoods) foreach (RouteNode n in r.Nodes) n.Goods = n.Goods ?? "材料";
                            string head = "种子 " + seed + "、高 " + Mathf.Round(vh) + "，";
                            Action<string> one = state =>
                            {
                                draws++;
                                points += RouteMap.DevAuditHits(parent, size.x, vh, safeTop, r, cfg, RunSession.DevKindName, head + state, bad, seen, notes);
                            };
                            RunSession.DevWithPicking(r, () => one("踩点挑入口"));
                            for (int e = 0; e < r.Entries.Count; e++)
                            {
                                r.SetEntry(e);
                                r.Current = -1;
                                foreach (RouteNode n in r.Nodes) n.Done = false;
                                one("入口 " + e + " 没进过房");
                                foreach (RouteNode n in r.Nodes) n.Done = true;
                                one("入口 " + e + " 全做完、还没进房");
                                for (int k = 0; k < r.Nodes.Count; k++) { r.Current = k; one("入口 " + e + " 全做完、站在 #" + k); }
                            }
                        }
                    }
                }
                finally { RouteMap.ShowGoods = goods; RouteView.Redraw(); }
                var lines = new List<string>();
                foreach (KeyValuePair<string, string> kv in bad) lines.Add(kv.Key + "（" + kv.Value + "）");
                foreach (string l in lines) ProbeLog.Line("[点击区] " + l);
                foreach (KeyValuePair<string, string> kv in notes) ProbeLog.Line("[点击区另记] " + kv.Key + "（" + kv.Value + "）");
                bool ok = bad.Count == 0 && seen.Contains("e") && seen.Contains("x") && seen.Contains("n");
                string head2 = "画 " + draws + " 次、查 " + points + " 个点";
                if (ok) return "对：" + head2 + "，都接到自己";
                return "不对：" + head2 + "，" + bad.Count + " 处被抢：" + string.Join("；", lines.GetRange(0, Math.Min(6, lines.Count)).ToArray());
            });
        }
    }
}

namespace NightRun
{











    internal static partial class DevInspect
    {
        private static int _amA = -1, _amB = -1, _amTrip = -1, _amMoves;
        private static string _amSid = "";

        private static Route AmRoute { get { return RunSession.DevRoute; } }


        private static bool AmSetUp(string siteId)
        {
            _room = "route";
            _roomOk = false;
            AmResetSwitches();
            RunSession.DevAbandonRoom();
            RunSession.DevCloseCapture();
            if (AmRoute != null && !RunSession.DevStage("board", 0)) return Fail("摆不出目标板");
            RunSession.DevDenSeen = true;
            RunSession.DevSetChallenge(TargetBoard.ById(siteId), new string[0]);
            if (!RunSession.DevGo(siteId)) return Fail("出发不了");
            Refill();
            _amTrip = DataRec.Current != null ? DataRec.Current.No : -1;
            _amSid = DataRec.Current != null ? DataRec.Current.SaveId : "";
            Route r = AmRoute;
            if (r == null || !r.Net) return Fail("路线不是路网图");
            int e = RouteNet.EntryRef(r.Entry);
            _amA = _amB = -1;
            foreach (RouteEdge x in r.Edges)
            {
                if (x.Kind != EdgeKind.Normal) continue;
                int a = x.A == e ? x.B : x.B == e ? x.A : -1;
                if (a < 0) continue;
                foreach (RouteEdge y in r.Edges)
                {
                    if (y.Kind != EdgeKind.Normal) continue;
                    int b = y.A == a ? y.B : y.B == a ? y.A : -1;
                    if (b < 0 || b == a) continue;
                    _amA = a; _amB = b; break;
                }
                if (_amB >= 0) break;
            }
            if (_amB < 0) return Fail("找不到入口旁边一间、再挨着它的一间");
            RunSession.DevSetHere(_amA);
            RunSession.DevSetHere(_amB);
            return true;
        }


        internal static void AmResetSwitches()
        {
            RunSession.DevAmbushNext = null;
            RunSession.DevAmbushHold = false;
            RunSession.DevAmbushOff = null;
        }


        private static bool AmWalk(int to, AmbushKind kind)
        {
            RunSession.DevCloseCapture();
            RunSession.DevAmbushOff = false;
            RunSession.DevAmbushHold = true;
            RunSession.DevAmbushNext = kind;
            _amMoves = DataRec.Current != null ? DataRec.Current.Moves.Count : -1;
            return RunSession.DevWalkTo(to) || Fail("点不了 #" + to);
        }


        private static string AmHaltCheck(int a, int b, string want)
        {
            Route r = AmRoute;
            Vector2 mid, at;
            bool halted = RouteMap.DevHalt(r, a, b, out mid);
            bool dot = RouteMap.DevDotAt(out at);
            bool near = dot && Vector2.Distance(at, mid) <= 3f;
            int sa, sb;
            bool seg = RunSession.DevAmbushSeg(out sa, out sb) && sa == a && sb == b;
            var mv = DataRec.Current != null && DataRec.Current.Moves.Count == _amMoves + 1 ? DataRec.Current.Moves[DataRec.Current.Moves.Count - 1] as Dictionary<string, object> : null;
            var amb = mv != null && mv.ContainsKey("ambush") ? mv["ambush"] as Dictionary<string, object> : null;
            bool recOk = amb != null && Equals(amb["forced"], true) && amb["layout"] is string && Equals(mv["stopped_seg"], 0);
            bool ok = halted && near && RouteMap.DevDotRed && seg && RunSession.DevLastNotify == want && recOk && RunSession.Current == null;
            return (ok ? "对" : "不对") + "：截在 #" + a + "—#" + b + "（" + seg + "）；圆点 " + (dot ? Mathf.Round(at.x) + "," + Mathf.Round(at.y) : "没有") + "，那段正中 " + Mathf.Round(mid.x) + "," + Mathf.Round(mid.y)
                + "，停住 " + halted + "，红 " + RouteMap.DevDotRed + "；提示条「" + RunSession.DevLastNotify + "」（该是「" + want + "」）；记录 ambush " + (amb != null ? amb["kind"] + "/" + amb["layout"] : "没有")
                + "；" + RunSession.DevAmbushLast;
        }

        private static bool AmLeave(bool far)
        {
            Battle b = RunSession.Current;
            if (b == null || !RunSession.DevInCorridor) return Fail("不在过道房里");
            Pos to = far ? b.Exit : b.Entry;
            if (b.Player.Pos != to)
            {
                if (b.UnitAt(to) != null) return Fail((far ? "出口" : "入口") + "上站着人");
                Teleport(b, to);
            }
            BattleView.DevReset();
            string why;
            if (!b.CanApply(BattleAction.Leave(), out why)) return Fail("离开不了：" + why);
            BattleView.DevDo(BattleAction.Leave());
            BattleView.DevSettle();
            _room = "route";
            return true;
        }

        private static string AmLastEnd()
        {
            if (DataRec.Current == null) return null;
            for (int i = DataRec.Current.Moves.Count - 1; i >= 0; i--)
            {
                var mv = DataRec.Current.Moves[i] as Dictionary<string, object>;
                var amb = mv != null && mv.ContainsKey("ambush") ? mv["ambush"] as Dictionary<string, object> : null;
                if (amb != null) return amb["end"] as string;
            }
            return null;
        }


        private static bool? AmLastCleared()
        {
            if (DataRec.Current == null) return null;
            for (int i = DataRec.Current.Moves.Count - 1; i >= 0; i--)
            {
                var mv = DataRec.Current.Moves[i] as Dictionary<string, object>;
                var amb = mv != null && mv.ContainsKey("ambush") ? mv["ambush"] as Dictionary<string, object> : null;
                if (amb != null) return amb.ContainsKey("cleared") ? amb["cleared"] as bool? : null;
            }
            return null;
        }

        private static void AddAmbushSteps()
        {
            AmScavSteps();
            AmRatSteps();
        }

        private static void AmRatSteps()
        {
            MCheck("ambush-setup", "鼠患储藏区出发；入口旁边一间（A）和挨着它的一间（B）记成做完，站在 B", () =>
            {
                if (!AmSetUp(Sites.RatId)) return "不对：" + _why;
                Route r = AmRoute;
                bool ok = r.Current == _amB && r.Nodes[_amA].Done && r.Nodes[_amB].Done && RouteNet.Move(r, _amA, RunSession.Config).Known.Count == 1;
                return (ok ? "对" : "不对") + "：A=#" + _amA + "，B=#" + _amB + "，站在 #" + r.Current + "，B 走回 A 熟路 " + RouteNet.Move(r, _amA, RunSession.Config).Known.Count + " 段";
            });
            _steps.Add(new Step
            {
                Slug = "ambush-halt", Name = "点回 A，开发开关定死在这段熟路截住（鼠群）：圆点停在线正中、变红，红底提示条", Pause = 2.2f,
                Look = "路线图上绿色圆点没走到 A，停在 B—A 那段线的正中，变成红点（闪完一直红）；画面上方弹出原版样式的红底提示条'你在途中遭遇了鼠群！'；"
                     + "右栏记录末尾也有这句；点没压住卡片的字；别的站、线照旧",
                Stage = () => AmWalk(_amA, AmbushKind.Fight),
                Check = () => AmHaltCheck(_amB, _amA, Loc.T("nightrun.run.ambush_rats"))
            });
            _steps.Add(new Step
            {
                Slug = "ambush-room", Name = "黑屏进过道房：窄长一间、左右两头出入口、老鼠（普通 1–3 只）", Pause = 1.8f,
                Look = "战斗画面，标题'鼠患储藏区 · 过道'，顶栏任务'抵达任意一端的出入口'；房间窄长（12 或 13 格宽、5 格高），左右两头各一个门洞（警示线、朝外的箭头）；"
                     + "老鼠在右半边（普通难度 1–3 只，专家、大师 2–4 只）、没有鼠洞；记录第一行'你在途中遭遇了鼠群！'；指入口格写'由此离开即退回原处'",
                Stage = () =>
                {
                    _room = "corridor";
                    return RunSession.DevAmbushGo() || Fail("没有停在线上的截住");
                },
                Check = () =>
                {
                    Battle b = RunSession.Current;
                    if (b == null) return "不对：没进对局";
                    int rats = 0;
                    foreach (Unit u in b.Units) if (!u.IsAlly && u.Pest && !u.Down) rats++;

                    int lo = b.Difficulty == RunDifficulty.Normal ? 1 : 2, hi = lo + 2;
                    bool ok = RunSession.DevInCorridor && b.Corridor && b.HasExit && b.Holes.Count == 0 && rats >= lo && rats <= hi && b.Player.Pos == b.Entry && b.Entry.X == 0 && b.Exit.X == b.Grid.W - 1;
                    return (ok ? "对" : "不对") + "：过道房 " + RunSession.DevInCorridor + "，" + b.Grid.W + "×" + b.Grid.H + "，入口 " + b.Entry + "、出口 " + b.Exit + "，老鼠 " + rats + " 只（难度 " + b.Difficulty + "，该是 " + lo + "–" + hi + "），鼠洞 " + b.Holes.Count + "；" + RunSession.DevAmbushLast;
                }
            });
            _steps.Add(new Step
            {
                Slug = "ambush-pass", Name = "走到右头离开：过去了，停在那段终点（A）", Shot = false, Pause = 1.5f,
                Stage = () => AmLeave(true),
                Check = () =>
                {
                    Route r = AmRoute;
                    Vector2 mid;
                    bool ok = RouteView.IsOpen && RunSession.Current == null && !RunSession.AmbushBusy && r.Current == _amA && !r.AtEntry && !RouteMap.DevHalt(r, _amB, _amA, out mid)
                        && AmLastEnd() == "passed" && AmLastCleared() == true && RunSession.DevAmbushEndKey == "nightrun.run.ambush_passed" && RunSession.DevNote == RunSession.DevAmbushEndNote;
                    return (ok ? "对" : "不对") + "：站在 #" + r.Current + "（该是 A=#" + _amA + "），记录收场 " + AmLastEnd() + "、清零 " + AmLastCleared() + "（该是 True），右栏「" + RunSession.DevNote + "」";
                }
            });
            _steps.Add(new Step
            {
                Slug = "ambush-back-halt", Name = "再点 B，同样截住（停在 A—B 正中）", Shot = false, Pause = 2.2f,
                Stage = () => AmWalk(_amB, AmbushKind.Fight),
                Check = () => AmHaltCheck(_amA, _amB, Loc.T("nightrun.run.ambush_rats"))
            });
            _steps.Add(new Step
            {
                Slug = "ambush-back-room", Name = "黑屏进过道房", Shot = false, Pause = 1.8f,
                Stage = () => RunSession.DevAmbushGo() || Fail("没有停在线上的截住"),
                Check = () => (RunSession.DevInCorridor ? "对" : "不对") + "：过道房 " + RunSession.DevInCorridor + "；" + RunSession.DevAmbushLast
            });
            _steps.Add(new Step
            {
                Slug = "ambush-back", Name = "从左头（进来那头）离开：退回那段起点（A）", Shot = false, Pause = 1.5f,
                Stage = () => AmLeave(false),
                Check = () =>
                {
                    Route r = AmRoute;
                    bool ok = RouteView.IsOpen && RunSession.Current == null && r.Current == _amA && AmLastEnd() == "back" && AmLastCleared() == false
                        && RunSession.DevAmbushEndKey == "nightrun.run.ambush_back" && RunSession.DevNote == RunSession.DevAmbushEndNote;
                    return (ok ? "对" : "不对") + "：站在 #" + r.Current + "（该是 A=#" + _amA + "），记录收场 " + AmLastEnd() + "、清零 " + AmLastCleared() + "（老鼠还站着，该是 False），右栏「" + RunSession.DevNote + "」";
                }
            });
            _steps.Add(new Step
            {
                Slug = "ambush-finish", Name = "开发收尾（不截）", Shot = false, Pause = 3f,
                Stage = () =>
                {
                    RunSession.DevCloseCapture();
                    RunSession.DevAmbushOff = true;
                    RunSession.DevAmbushHold = false;
                    RunSession.DevFinish();
                    AmResetSwitches();
                    RunSession.DevDenSeen = null;
                    return true;
                },
                Check = () => (!RunSession.Active ? "对" : "不对") + "：这一趟" + (RunSession.Active ? "还在进行" : "结束了")
            });
            MCheck("ambush-record", "记录 end.json：两次截击（开打、鼠患过道房、过去 / 退回），过道房两份房间记录（corridor、逐步记录）", () =>
            {
                string text = ModHelper.ReadModDataFileText(NightRunMod.Id, DataRec.EndPath(_amSid, _amTrip));
                Dictionary<string, object> doc = null;
                try { doc = string.IsNullOrEmpty(text) ? null : MiniJson.Parse(text) as Dictionary<string, object>; } catch (FormatException) { }
                if (doc == null) return "不对：读不到第 " + _amTrip + " 趟的 end.json";
                List<object> moves = MiniJson.Arr(doc, "moves"), rooms = MiniJson.Arr(doc, "rooms");
                var ends = new List<string>();
                int segRolls = 0;
                if (moves != null)
                    foreach (object o in moves)
                    {
                        var mv = o as Dictionary<string, object>;
                        Dictionary<string, object> amb = mv != null ? MiniJson.Obj(mv, "ambush") : null;
                        if (amb == null) continue;
                        ends.Add(MiniJson.GetStr(amb, "kind", "?") + "/" + MiniJson.GetStr(amb, "layout", "?") + "/" + MiniJson.GetStr(amb, "end", "?"));
                        List<object> segs = MiniJson.Arr(mv, "segs");
                        if (segs != null) foreach (object s in segs) { var d = s as Dictionary<string, object>; if (d != null && d.ContainsKey("roll") && d["roll"] != null) segRolls++; }
                    }
                int corridors = 0, replays = 0;
                if (rooms != null)
                    foreach (object o in rooms)
                    {
                        var d = o as Dictionary<string, object>;
                        if (d == null || MiniJson.Obj(d, "corridor") == null) continue;
                        corridors++;
                        if (d.ContainsKey("replay") && d["replay"] != null) replays++;
                    }
                bool ok = ends.Count == 2 && ends[0].EndsWith("/passed") && ends[1].EndsWith("/back") && ends.TrueForAll(x => x.StartsWith("Fight/rat-corridor-")) && corridors == 2 && replays == 2 && segRolls >= 2;
                return (ok ? "对" : "不对") + "：截击 " + string.Join("，", ends.ToArray()) + "；掷了的段 " + segRolls + "；过道房房间记录 " + corridors + " 份，有逐步记录 " + replays + " 份";
            });
        }





        private static void AmScavSteps()
        {
            MCheck("ambush-scav-setup", "营地出发；同样摆好 A、B", () =>
            {
                if (!AmSetUp(Sites.ScavId)) return "不对：" + _why;
                return "对：A=#" + _amA + "，B=#" + _amB + "，站在 #" + AmRoute.Current;
            });
            _steps.Add(new Step
            {
                Slug = "ambush-scav-halt", Name = "营地：截住类型定成盘问", Shot = false, Pause = 2.2f,
                Stage = () => AmWalk(_amA, AmbushKind.Question),
                Check = () => AmHaltCheck(_amB, _amA, Loc.T("nightrun.run.ambush_question"))
            });
            _steps.Add(new Step
            {
                Slug = "ambush-scav-room", Name = "营地过道房（盘问）：1–2 个拾荒客，一进门就喝问", Pause = 1.8f,
                Look = "战斗画面'拾荒客营地 · 过道'；左头入口站着你，离你三四格有一两个白边的拾荒客面朝你，头上是喝问的意图（还剩几回合）；记录有'途中有人拦住了你。'和喝问那句",
                Stage = () =>
                {
                    _room = "corridor";
                    return RunSession.DevAmbushGo() || Fail("没有停在线上的截住");
                },
                Check = () =>
                {
                    Battle b = RunSession.Current;
                    if (b == null) return "不对：没进对局";
                    int people = 0, asking = 0, grunts = 0;
                    foreach (Unit u in b.Units)
                    {
                        if (u.IsAlly || u.Down) continue;
                        if (u.Tier < 0) { grunts++; continue; }
                        people++;
                        if (u.Mood == Mood.Challenging) asking++;
                    }
                    bool ok = RunSession.DevInCorridor && people >= 1 && people <= 2 && asking >= 1;
                    return (ok ? "对" : "不对") + "：过道房 " + RunSession.DevInCorridor + "，拾荒客 " + people + " 个（另有莽夫 " + grunts + " 个），正在喝问 " + asking + " 个；" + RunSession.DevAmbushLast;
                }
            });
            _steps.Add(new Step
            {
                Slug = "ambush-scav-back", Name = "营地：从左头退回，回到那段起点（B）", Shot = false, Pause = 1.5f,
                Stage = () => AmLeave(false),
                Check = () =>
                {
                    Route r = AmRoute;
                    bool ok = RouteView.IsOpen && RunSession.Current == null && r.Current == _amB && AmLastEnd() == "back";
                    return (ok ? "对" : "不对") + "：站在 #" + r.Current + "（该是 B=#" + _amB + "），记录收场 " + AmLastEnd();
                }
            });
        }
    }
}

namespace NightRun
{









    internal static partial class DevInspect
    {
        private static int _mmNode = int.MinValue, _mmRats = -1, _mmDowned = -1;
        private static string _mmSlug = "", _mmBoxes = "";

        private static int AmRatsUp(Battle b)
        {
            int n = 0;
            foreach (Unit u in b.Units) if (!u.IsAlly && u.Pest && !u.Down) n++;
            return n;
        }

        private static string AmBoxText(RouteNode n)
        {
            if (n == null || n.Boxes == null) return "无";
            var parts = new List<string>();
            foreach (List<BoxItem> box in n.Boxes) parts.Add(string.Join("、", box.ConvertAll(x => x.Id).ToArray()));
            return n.Boxes.Count + " 箱[" + string.Join("；", parts.ToArray()) + "]";
        }

        private static string AmSlug() { string[] s = RunSession.DevAmbushLast.Split('|'); return s.Length > 1 ? s[1] : ""; }


        private static string AmSameRoomCheck()
        {
            Battle b = RunSession.Current;
            if (b == null || !RunSession.DevInCorridor) return "不对：没进过道房";
            RouteNode n = RunSession.DevCorridorNode;
            int id = n != null ? n.Id : int.MinValue;
            Unit downed = b.Find(_mmDowned);
            bool downedGone = downed == null || downed.Down;
            int searched = 0;
            foreach (Container c in b.Containers) if (c.Searched) searched++;
            int rats = AmRatsUp(b);
            bool ok = id == _mmNode && AmSlug() == _mmSlug && AmBoxText(n) == _mmBoxes && rats == _mmRats - 1 && downedGone && b.Containers.Count > 0 && searched == b.Containers.Count;
            return (ok ? "对" : "不对") + "：节点 #" + id + "（第一次 #" + _mmNode + "），地形 " + AmSlug() + "（第一次 " + _mmSlug + "），箱子 " + AmBoxText(n) + "（第一次 " + _mmBoxes + "），"
                + "站着的老鼠 " + rats + "（该是 " + (_mmRats - 1) + "），打倒的 #" + _mmDowned + (downedGone ? " 不在" : " 又站起来了") + "，箱子搜过 " + searched + "/" + b.Containers.Count;
        }

        private static void AddAmbushMemorySteps()
        {
            MCheck("ammem-setup", "鼠患储藏区出发；A、B 记成做完，站在 B", () =>
            {
                if (!AmSetUp(Sites.RatId)) return "不对：" + _why;
                _mmNode = int.MinValue; _mmRats = -1; _mmDowned = -1; _mmSlug = ""; _mmBoxes = "";
                return "对：A=#" + _amA + "，B=#" + _amB + "，站在 #" + AmRoute.Current;
            });
            _steps.Add(new Step
            {
                Slug = "ammem-halt1", Name = "点 A，在 B—A 截住（鼠群，过道房定成有箱子的第 0 张）", Shot = false, Pause = 2.2f,
                Stage = () => { RunSession.DevCorridorIndex = 0; return AmWalk(_amA, AmbushKind.Fight); },
                Check = () => AmHaltCheck(_amB, _amA, Loc.T("nightrun.run.ambush_rats"))
            });
            _steps.Add(new Step
            {
                Slug = "ammem-room1", Name = "第一次进过道房：记下节点号、地形、箱子", Shot = false, Pause = 1.8f,
                Stage = () => { _room = "corridor"; return RunSession.DevAmbushGo() || Fail("没有停在线上的截住"); },
                Check = () =>
                {
                    Battle b = RunSession.Current;
                    if (b == null || !RunSession.DevInCorridor) return "不对：没进过道房";
                    RouteNode n = RunSession.DevCorridorNode;
                    _mmNode = n != null ? n.Id : int.MinValue;
                    _mmSlug = AmSlug();
                    _mmBoxes = AmBoxText(n);
                    _mmRats = AmRatsUp(b);
                    bool ok = n != null && _mmSlug == "rat-corridor-1" && b.Containers.Count == 1 && n.Boxes != null && n.Boxes.Count == 1 && _mmRats >= 1;
                    return (ok ? "对" : "不对") + "：节点 #" + _mmNode + "，地形 " + _mmSlug + "，箱子 " + _mmBoxes + "，对局里箱子 " + b.Containers.Count + " 个，老鼠 " + _mmRats + " 只";
                }
            });
            _steps.Add(new Step
            {
                Slug = "ammem-back", Name = "打倒一只老鼠、箱子记成搜过，从左头退回 B", Shot = false, Pause = 1.5f,
                Stage = () =>
                {
                    Battle b = RunSession.Current;
                    if (b == null || !RunSession.DevInCorridor) return Fail("不在过道房里");
                    foreach (Unit u in b.Units)
                    {
                        if (u.IsAlly || !u.Pest || u.Down) continue;
                        u.Down = true; u.Body = BodyState.Unconscious; _mmDowned = u.Id;
                        break;
                    }
                    foreach (Container c in b.Containers) c.Searched = true;
                    return AmLeave(false);
                },
                Check = () =>
                {
                    Route r = AmRoute;
                    RouteNode n = null;
                    foreach (CorridorVisit v in r.CorridorVisits.Values) if (v.Node.Id == _mmNode) n = v.Node;
                    bool remembered = n != null && n.Memory != null && n.Memory.GoneUnits.Contains(_mmDowned) && n.Memory.SearchedContainers.Count == 1;
                    bool ok = RunSession.Current == null && r.Current == _amB && AmLastEnd() == "back" && remembered;
                    return (ok ? "对" : "不对") + "：站在 #" + r.Current + "（该是 B=#" + _amB + "），收场 " + AmLastEnd() + "；这一段记着的过道房 " + (n != null ? "#" + n.Id : "没有")
                        + "，记住倒下 " + (n != null && n.Memory != null ? n.Memory.GoneUnits.Count : 0) + " 只、搜过箱子 " + (n != null && n.Memory != null ? n.Memory.SearchedContainers.Count : 0) + " 个";
                }
            });
            _steps.Add(new Step
            {
                Slug = "ammem-halt2", Name = "再点 A，同一段又截住", Shot = false, Pause = 2.2f,
                Stage = () => AmWalk(_amA, AmbushKind.Fight),
                Check = () => AmHaltCheck(_amB, _amA, Loc.T("nightrun.run.ambush_rats"))
            });
            _steps.Add(new Step
            {
                Slug = "ammem-room2", Name = "第二次进：还是那间，倒下的老鼠不在，箱子还是搜过的", Pause = 1.8f,
                Look = "鼠患过道房，和第一次同一张地形；少一只老鼠；箱子是搜过的样子",
                Stage = () => { _room = "corridor"; return RunSession.DevAmbushGo() || Fail("没有停在线上的截住"); },
                Check = AmSameRoomCheck
            });
            _steps.Add(new Step
            {
                Slug = "ammem-pass", Name = "走到右头过去，站在 A", Shot = false, Pause = 1.5f,
                Stage = () => AmLeave(true),
                Check = () =>
                {
                    Route r = AmRoute;
                    bool ok = RunSession.Current == null && r.Current == _amA && AmLastEnd() == "passed";
                    return (ok ? "对" : "不对") + "：站在 #" + r.Current + "（该是 A=#" + _amA + "），收场 " + AmLastEnd();
                }
            });
            _steps.Add(new Step
            {
                Slug = "ammem-halt3", Name = "反着点 B，同一段截住", Shot = false, Pause = 2.2f,
                Stage = () => AmWalk(_amB, AmbushKind.Fight),
                Check = () => AmHaltCheck(_amA, _amB, Loc.T("nightrun.run.ambush_rats"))
            });
            _steps.Add(new Step
            {
                Slug = "ammem-room3", Name = "反着走进的还是那间", Shot = false, Pause = 1.8f,
                Stage = () => { _room = "corridor"; return RunSession.DevAmbushGo() || Fail("没有停在线上的截住"); },
                Check = AmSameRoomCheck
            });
            _steps.Add(new Step
            {
                Slug = "ammem-finish", Name = "开发收尾（不截）", Shot = false, Pause = 3f,
                Stage = () =>
                {
                    RunSession.DevCloseCapture();
                    RunSession.DevAbandonRoom();
                    RunSession.DevAmbushOff = true;
                    RunSession.DevAmbushHold = false;
                    RunSession.DevCorridorIndex = null;
                    RunSession.DevFinish();
                    AmResetSwitches();
                    RunSession.DevDenSeen = null;
                    return true;
                },
                Check = () => (!RunSession.Active ? "对" : "不对") + "：这一趟" + (RunSession.Active ? "还在进行" : "结束了")
            });
        }
    }
}



namespace NightRun
{








    internal static partial class DevInspect
    {

        private static bool GaBoard(string siteId)
        {
            RunSession.DevAbandonRoom();
            RunSession.DevCloseCapture();
            if (!RunSession.DevStage("board", 0)) return Fail("摆不出目标板");
            TargetBoard.DevTonight.Clear();
            foreach (string id in new[] { Sites.RatId, Sites.ScavId, Sites.DenId, Sites.CartelId })
            {
                TargetBoard.DevTonight[id] = TonightKind.None;
                RunSession.DevSetChallenge(TargetBoard.ById(id), new string[0]);
            }
            TargetBoard.ForgetTonight();
            if (!RunSession.DevBoardSite(siteId)) return Fail("目标板上选不了 " + siteId);
            return true;
        }


        private static bool GaEnterBoss()
        {
            RouteNode n = GaBossNode();
            if (n == null) return Fail("路线上没有难关房（RouteNode.Boss）");
            if (!GrEnter(n)) return false;
            Battle b = RunSession.Current;
            if (b == null) return Fail("进了难关房但没有对局");
            return Ready(b);
        }

        private static RouteNode GaBossNode()
        {
            Route r = RunSession.DevRoute;
            return r == null ? null : r.Nodes.FirstOrDefault(n => n.Boss);
        }

        private static string GaGo(string siteId)
        {
            if (!GaBoard(siteId)) return "不对：" + _why;
            if (!RunSession.DevGo(siteId)) return "不对：" + siteId + " 出发不了";
            Refill();
            return null;
        }


        private static string GaState(string siteId)
        {
            LocationCard c = TargetBoard.DevCard(siteId);
            return c == null ? "不在板上" : c.Locked ? "灰" : c.Open ? "开" : "？";
        }


        private static bool GaGoLit(string siteId) { return GaBoard(siteId) && TargetBoard.DevGoUsable; }


        private static string GaClearAndLeave(out bool cleared, out bool logged, out bool left)
        {
            cleared = logged = left = false;
            Battle b = RunSession.Current;
            if (b == null) return "不在房间里";
            string down = DevCmds.DownAll(false);
            cleared = b.BossCleared;
            logged = b.Events.Any(e => e.Type == EventType.BossCleared);
            BattleView.DevDo(BattleAction.Leave());
            BattleView.DevSettle();
            RunSession.DevCloseCapture();
            left = RunSession.Current == null;
            return down + "；BossCleared " + cleared + "，记录有打通那一句 " + logged + "，离开房间 " + left;
        }

        private static void AddGateSteps()
        {
            _room = "gate";
            string unlockLabel = Loc.T("nightrun.board.row_unlock");
            string scavName = TargetBoard.ById(Sites.ScavId).Name, denName = TargetBoard.ById(Sites.DenId).Name;


            _steps.Add(new Step
            {
                Slug = "gate-all-open", Name = "新档：目标板选着贼窝，三个地点都能选",
                Look = "下层区'鼠患储藏区''拾荒客营地''贼窝'三块站牌都在，没有压暗色；贼窝选中时青框；浮窗情报里没有黄字'解锁'那一行；最下面'出发''挑战'两个按钮都是亮的；字不出框、不叠",
                Stage = () => GaBoard(Sites.DenId),
                Check = () =>
                {
                    string rat = GaState(Sites.RatId), scav = GaState(Sites.ScavId), den = GaState(Sites.DenId);
                    bool denLit = TargetBoard.DevGoUsable;
                    bool noRow = !TargetBoard.DevTexts.Any(t => t.StartsWith("情报 " + unlockLabel + "｜"));
                    bool scavLit = GaGoLit(Sites.ScavId), ratLit = GaGoLit(Sites.RatId);
                    bool ok = rat == "开" && scav == "开" && den == "开" && denLit && scavLit && ratLit && noRow;
                    return (ok ? "对" : "不对") + "：鼠患 " + rat + "，营地 " + scav + "，贼窝 " + den + "（都要开）；三个'出发'亮 " + ratLit + "/" + scavLit + "/" + denLit
                        + "，没有'" + unlockLabel + "'那行 " + noRow;
                }
            });
            MCheck("gate-old-save", "老存档（写了 scav_open、tier1_open、den_seen）：照样三个都能选；改回 0", () =>
            {
                string[] keys = { RunSession.ScavKey, RunSession.Tier1Key, Sites.ScavId + ".alert_day", "nightrun.den_seen" };
                int[] old = keys.Select(k => ModHelper.GetModDataInt(NightRunMod.Id, k, 0)).ToArray();
                foreach (string k in keys) ModHelper.SetModDataInt(NightRunMod.Id, k, 1);
                bool lit = GaGoLit(Sites.DenId) && GaGoLit(Sites.ScavId) && GaGoLit(Sites.RatId);
                for (int i = 0; i < keys.Length; i++) ModHelper.SetModDataInt(NightRunMod.Id, keys[i], old[i]);
                return (lit ? "对" : "不对") + "：键都写成 1 时三个'出发'都亮 " + lit + "（键已改回开跑前的值）";
            });

            _steps.Add(new Step
            {
                Slug = "gate-closed", Name = "四选三：今晚没轮到的地点照样在板上、灰着，选中它'出发'是暗的",
                Look = "上层区一块、下层区四块站牌都在；选中的那块压暗、第二行左边黄字'" + Loc.T("nightrun.board.closed_tag") + "'；浮窗'今晚'一行黄字'" + Loc.T("nightrun.board.tonight_closed")
                    + "'；'出发''挑战'两个按钮暗着；五块站牌不互相压、不压层名、不出图",
                Stage = () =>
                {
                    if (!GaBoard(Sites.RatId)) return false;
                    if (TargetBoard.DevSelectClosed() == null) return Fail("今晚没有灰着的地点");
                    RunSession.DevShowBoard();
                    return true;
                },
                Check = () =>
                {
                    string[] all = { Sites.RatId, Sites.ScavId, Sites.DenId, Sites.CartelId, Sites.UpperId };
                    int onBoard = all.Count(id => TargetBoard.DevCard(id) != null);
                    var closed = all.Where(id => TargetBoard.Closed(TargetBoard.DevCard(id))).ToList();
                    LocationCard sel = TargetBoard.Selected;
                    string selName = sel == null ? "" : sel.Name;
                    bool tag = TargetBoard.DevTexts.Any(t => t.StartsWith("卡片 " + selName + "（选中）（今晚不开放）｜"));
                    bool row = TargetBoard.DevTexts.Contains("情报 " + Loc.T("nightrun.board.row_tonight") + "｜" + Loc.T("nightrun.board.tonight_closed"));
                    bool goDark = !TargetBoard.DevGoUsable;
                    bool tier0 = all.Any(id => Tonight.IsTier0(id) && TargetBoard.CanGo(TargetBoard.DevCard(id)));
                    bool ok = onBoard == 5 && closed.Count == 2 && sel != null && closed.Contains(sel.Id) && tag && row && goDark && tier0;
                    return (ok ? "对" : "不对") + "：板上 " + onBoard + " 个地点（要 5），灰着 " + string.Join("、", closed.Select(Sites.NameOf).ToArray()) + "（要 2 个，含选中的 " + selName + "）"
                        + "；站牌标'今晚不开放' " + tag + "，'今晚'一行写不开放 " + row + "，出发暗 " + goDark + "，能去的里有档 0 " + tier0;
                }
            });
            MCheck("gate-direct-start", "绕过按钮直接走出发函数：营地、贼窝都出得了发", () =>
            {
                bool scav = GaBoard(Sites.ScavId) && (RunSession.DevGo(Sites.ScavId) || RunSession.DevTryStart(Sites.ScavId));
                bool den = GaBoard(Sites.DenId) && (RunSession.DevGo(Sites.DenId) || RunSession.DevTryStart(Sites.DenId));
                return (scav && den ? "对" : "不对") + "：营地出发了 " + scav + "，贼窝出发了 " + den + "（都要 True）";
            });


            _steps.Add(new Step
            {
                Slug = "gate-rat-route", Name = "鼠患储藏区出发：路线图上的难关房卡片",
                Look = "旁支的死胡同里有一张卡片，标题'难关'，危险骷髅比'核心·取货'多一个；卡片不压线、不出图",
                Stage = () =>
                {
                    string err = GaGo(Sites.RatId);
                    if (err != null) return Fail(err);
                    return true;
                },
                Check = () =>
                {
                    RouteNode n = GaBossNode();
                    if (n == null) return "不对：路线上没有难关房";
                    RouteNode core = RunSession.DevRoute.Nodes.FirstOrDefault(x => x.Core);
                    string title = RunSession.DevKindName(n);
                    bool ok = title == Sites.BossLabel && n.Side && core != null && n.Danger == core.Danger + Sites.BossExtraDanger;
                    return (ok ? "对" : "不对") + "：#" + n.Id + " 卡片标题'" + title + "'（要'" + Sites.BossLabel + "'），旁支 " + n.Side
                        + "，危险 " + n.Danger + "（核心 " + (core != null ? core.Danger.ToString() : "没有") + " + " + Sites.BossExtraDanger + "）";
                }
            });
            _steps.Add(new Step
            {
                Slug = "gate-rat-room", Name = "进鼠患难关房（废弃的养鼠间），开局",
                Look = "两只肉鼠比普通老鼠大一圈、毛色深、偏暗红褐（像素和别的老鼠一样大，不是放大的粗像素），脚踩在格子底边上；头顶血条在身子上面、不压身子；三个鼠洞；空笼子、饲料分配器当地形",
                Stage = () => GaEnterBoss(),
                Check = () =>
                {
                    Battle b = RunSession.Current;
                    if (b == null) return "不对：不在房间里";
                    int meat = b.Units.Count(u => u.Def == EnemyDefs.MeatRat), rats = b.Units.Count(u => u.Def == EnemyDefs.Rat);
                    bool art = Art.Get(BattleView.MeatRatKey) != null;
                    bool ok = b.Boss && meat == 2 && rats == 4 && art;
                    return (ok ? "对" : "不对") + "：难关房 " + b.Boss + "，肉鼠 " + meat + " 只（要 2），老鼠 " + rats + " 只（要 4），鼠洞还剩 " + b.Reinforcements
                        + " 只，肉鼠的图 " + BattleView.MeatRatKey + " 载入了 " + art;
                }
            });
            MCheck("gate-rat-clear", "放倒全部（含鼠洞里的），离开房间：打通记一句，不写 scav_open、tier1_open", () =>
            {
                bool cleared, logged, left;
                string how = GaClearAndLeave(out cleared, out logged, out left);
                bool scavKey = RunSession.ScavKeyWritten(), denKey = RunSession.Tier1KeyWritten();
                bool ok = cleared && logged && left && !scavKey && !denKey;
                return (ok ? "对" : "不对") + "：" + how + "；scav_open 写了 " + scavKey + "，tier1_open 写了 " + denKey + "（都要 False）";
            });


            _steps.Add(new Step
            {
                Slug = "gate-scav-route", Name = "拾荒客营地出发：指着难关卡片",
                Look = "难关卡片旁的说明框里有一行'这伙人专对同伴下手……在此交战不会降低声望。'，字不出框、框不出窗",
                Stage = () =>
                {
                    string err = GaGo(Sites.ScavId);
                    if (err != null) return Fail(err);
                    return true;
                },
                Check = () =>
                {
                    RouteNode n = GaBossNode();
                    if (n == null) return "不对：路线上没有难关房";
                    string tip = RouteMap.DevHoverNode(RunSession.DevRoute, n.Id) ?? "";
                    bool ok = tip.Contains(Loc.T("nightrun.route.raiders_why"));
                    return (ok ? "对" : "不对") + "：难关卡片悬停 '" + tip.Replace("\n", " / ") + "'";
                }
            });
            _steps.Add(new Step
            {
                Slug = "gate-scav-room", Name = "拾荒客营地出发，进难关房（对同伴下手的人），开局",
                Look = "五个拾荒客的图，开局朝着门口；四个站在半掩体后；头儿身上有衬垫（指上去看）；不是私人区域（顶栏没有'盗窃'）",
                Stage = () => GaEnterBoss(),
                Check = () =>
                {
                    Battle b = RunSession.Current;
                    if (b == null) return "不对：不在房间里";
                    List<Unit> raiders = b.Units.Where(u => u.Def == EnemyDefs.ScavRaider).ToList();
                    int red = raiders.Count(u => u.Identity == Identity.Target), hostile = raiders.Count(u => u.Mood == Mood.Hostile);

                    int want = 1 + (b.Difficulty == RunDifficulty.Normal ? System.Math.Min(4, b.Cfg.CampNormalRaiders) : 4);
                    bool ok = b.Boss && raiders.Count == want && red == want && hostile == want && !b.Private;
                    return (ok ? "对" : "不对") + "：难关房 " + b.Boss + "，打劫的拾荒者 " + raiders.Count + " 个（要 " + want + "），红色正当目标 " + red + "，开局敌对 " + hostile
                        + "，私人区域 " + b.Private + "（要 False）";
                }
            });
            MCheck("gate-scav-clear", "放倒全部，离开房间：打通记一句，不写 tier1_open", () =>
            {
                bool cleared, logged, left;
                string how = GaClearAndLeave(out cleared, out logged, out left);
                bool denKey = RunSession.Tier1KeyWritten();
                bool ok = cleared && logged && left && !denKey;
                return (ok ? "对" : "不对") + "：" + how + "；tier1_open 写了 " + denKey + "（要 False）";
            });


            _steps.Add(new Step
            {
                Slug = "gate-summary", Name = "结算：结果一块没有'已解锁'那一行",
                Look = "左边'结果'一块里没有绿字'已解锁 …'，别的几行对齐，不出块、不压地点图",
                Stage = () =>
                {
                    RunSession.DevAbandonRoom();
                    RunSession.DevCloseCapture();
                    RunSession.DevFinish();
                    return !RunSession.Active;
                },
                Check = () =>
                {
                    bool row = SummaryView.DevTexts.Contains("已解锁");
                    bool open = TargetBoard.ById(Sites.ScavId).Open && TargetBoard.ById(Sites.DenId).Open;
                    bool ok = !row && open;
                    return (ok ? "对" : "不对") + "：结算窗口有'已解锁' " + row + "（要 False），结算后营地、贼窝都能选 " + open;
                }
            });
        }
    }
}



namespace NightRun
{













    internal static partial class DevInspect
    {
        private static readonly string[] CgSites = { Sites.RatId, Sites.ScavId, Sites.DenId };
        private static readonly Dictionary<string, int> _cgKeys = new Dictionary<string, int>();
        private static readonly Dictionary<string, string> _cgStored = new Dictionary<string, string>();
        private static int _cgIntro;
        private static bool _cgInsWas;
        private static readonly string[] CgFive = { "tough:2", "noinsure", "light" };

        private static int CgKey(string key) { return ModHelper.GetModDataInt(NightRunMod.Id, key, 0); }
        private static void CgSetKey(string key, int v) { ModHelper.SetModDataInt(NightRunMod.Id, key, v); }
        private static string CgCleared(string site) { return RunSession.BossClearedKey(site); }


        private static string CgWindow(out bool lockLine, out bool allGrey, out string total)
        {
            lockLine = ChallengeWindow.DevTexts.Any(t => t == "没打通｜" + Loc.T("nightrun.challenge.locked"));
            Dictionary<string, ChRow> rows = ChRows();
            allGrey = rows.Count == Challenge.All.Length && rows.Values.All(r => r.State == "灰");
            string tot = ChallengeWindow.DevTexts.FirstOrDefault(t => t.StartsWith("合计｜"));
            total = tot != null ? tot.Substring(3) : "（没有）";
            return "红字 " + lockLine + "，" + rows.Count + " 行里灰的 " + rows.Values.Count(r => r.State == "灰") + "，合计 " + total;
        }


        private static string CgBoardRow(string site)
        {
            if (!GaBoard(site)) return "（摆不出目标板：" + _why + "）";
            string head = "情报 " + Loc.T("nightrun.board.row_challenge") + "｜";
            string t = TargetBoard.DevTexts.FirstOrDefault(s => s.StartsWith(head));
            return t != null ? t.Substring(head.Length) : "（没有这一行）";
        }

        private static readonly string[] CapSix = { "tough:3", "fierce:3" };


        private static string CapRun(string site, string[] keys, int cap, bool boss, out string how)
        {
            how = "";
            if (cap >= 0) { CgSetKey(CgCleared(site), 1); CgSetKey(RunSession.ChallengeCapKey(site), cap); }
            if (!ChGo(site, keys, 0)) return "不对：" + _why;
            if (boss) { if (!GaEnterBoss()) return "不对：" + _why; }
            else
            {
                RouteNode n = PzPlainNode();
                if (n == null) return "不对：路线上没有别的有人的房间";
                if (!GrEnter(n)) return "不对：" + _why;
            }
            bool cleared, logged, left;
            how = GaClearAndLeave(out cleared, out logged, out left);
            return left && cleared == boss ? null : "不对：" + how;
        }


        private static void CapCheck(string slug, string name, string site, string[] keys, int cap, bool boss, int want, bool say)
        {
            MCheck(slug, name, () =>
            {
                string how;
                string err = CapRun(site, keys, cap, boss, out how);
                if (err != null) return err;
                int got = CgKey(RunSession.ChallengeCapKey(site));
                string note = RunSession.DevNote ?? "";
                bool said = note.Contains(Loc.T("nightrun.log.challenge_cap_up", want));
                return (got == want && said == say ? "对" : "不对") + "：" + how + "；上限 " + got + "（要 " + want + "），记录那一句 " + said + "（要 " + say + "）：" + note;
            });
        }

        private static void AddCapSteps()
        {
            MCheck("cap-reset", "上限的几步开头：鼠患打通键、头奖键、上限键清零", () =>
            {
                CgSetKey(CgCleared(Sites.RatId), 0);
                CgSetKey(RunSession.PrizeRatKey, 0);
                CgSetKey(RunSession.ChallengeCapKey(Sites.RatId), 0);
                int cap = RunSession.ChallengeCapAt(Sites.RatId);
                return (cap == 0 ? "对" : "不对") + "：没打通时上限 " + cap + "，键 " + CgKey(RunSession.ChallengeCapKey(Sites.RatId));
            });
            CapCheck("cap-first", "第一次打通养鼠间（0 点）：打通键 1、上限 3、记录写一句", Sites.RatId, new string[0], -1, true, 3, true);
            CapCheck("cap-up", "上限 3、勾 3 点打通：上限 6", Sites.RatId, new[] { "tough:3" }, 3, true, 6, true);
            CapCheck("cap-notfull", "上限 6、勾 4 点打通：还是 6", Sites.RatId, new[] { "tough:4" }, 6, true, 6, false);
            CapCheck("cap-noboss", "上限 6、勾 6 点只打普通房：还是 6", Sites.RatId, CapSix, 6, false, 6, false);

            CapCheck("cap-max", "上限 23、勾 23 点打通：夹到全勾满 25", Sites.RatId,
                new[] { "crowded:3", "tough:5", "fierce:5", "noinsure", "armor", "meds:3", "wound", "fast", "first" }, 23, true, 25, true);
            CapCheck("cap-camp", "营地上限 3、勾了 3 点但其中 2 点没勾放风不生效：打通不涨", Sites.ScavId, new[] { "crowded", "tough:2" }, 3, true, 3, false);

            MCheck("cap-old", "老存档：打通键 1 或只有头奖键、上限键 0 → 读到 10、键写成 10", () =>
            {
                string k = RunSession.ChallengeCapKey(Sites.ScavId);
                CgSetKey(CgCleared(Sites.ScavId), 1); CgSetKey(k, 0);
                int a = RunSession.ChallengeCapAt(Sites.ScavId), ak = CgKey(k);
                CgSetKey(CgCleared(Sites.ScavId), 0); CgSetKey(k, 0); CgSetKey(RunSession.PrizeScavKey, 1);
                int p = RunSession.ChallengeCapAt(Sites.ScavId), pk = CgKey(k);
                CgSetKey(RunSession.PrizeScavKey, 0); CgSetKey(k, 0);
                return (a == 10 && ak == 10 && p == 10 && pk == 10 ? "对" : "不对") + "：打通键 → " + a + "（键 " + ak + "）；只有头奖键 → " + p + "（键 " + pk + "）";
            });

            _steps.Add(new Step
            {
                Slug = "cap-over", Name = "越级：上限 3、存着 5 点，窗口黄字、确认能点",
                Look = "挑战窗口：地点名那条右边'上限 3 点'后面一个'?'方钮，不压字、不出界；合计黄字'5 / 上限 3 点（越级）'；奖励件数下面黄字'超出上限的点数只提高难度……上限提升至 6 点'；没有灰掉的'超出上限'行；'确认'亮着",
                Pause = 1f,
                Stage = () =>
                {
                    RunSession.DevAbandonRoom();
                    CgSetKey(CgCleared(Sites.RatId), 1); CgSetKey(RunSession.ChallengeCapKey(Sites.RatId), 3);
                    if (!GaBoard(Sites.RatId)) return false;
                    RunSession.DevSetChallenge(TargetBoard.ById(Sites.RatId), CgFive);
                    return ChOpenWindow(Sites.RatId);
                },
                Check = () =>
                {
                    bool warn = ChallengeWindow.DevTexts.Contains("越级｜" + Loc.T("nightrun.challenge.over_warn", 3, 6));
                    bool total = ChallengeWindow.DevTexts.Contains("合计文｜" + Loc.T("nightrun.challenge.total_over", 5, 3));
                    bool ok = ChallengeWindow.DevTexts.Any(t => t == "按钮 " + Loc.T("nightrun.challenge.ok") + "（主）");
                    bool free = ChRows().Values.All(r => r.State != "灰" || r.Desc.Length > 0) && ChRows()["armor"].State == "没勾" && ChRows()["first"].State == "没勾";
                    bool q = ChallengeWindow.DevTexts.Contains("上限问号");
                    return (warn && total && ok && free && q ? "对" : "不对") + "：黄字 " + warn + "，合计 " + total + "，确认亮 " + ok + "，别的行能勾 " + free + "，问号 " + q;
                }
            });
            _steps.Add(new Step
            {
                Slug = "cap-help-tip", Name = "指着'上限 3 点'出说明框",
                Look = "挑战窗口右上出说明框：第一行'挑战上限'，正文写上限提升 3 点、最高 25 点；框不出窗口、字不出框",
                Pause = 1f,
                Stage = () => ChallengeWindow.DevCapTip() != null,
                Check = () =>
                {
                    string tip = ChallengeWindow.DevCapTip() ?? "";
                    bool ok = tip == Loc.T("nightrun.challenge.cap_title") + "\n" + Loc.T("nightrun.challenge.cap_help", 3, 25);
                    return (ok ? "对" : "不对") + "：" + tip.Replace("\n", " / ");
                }
            });
            _steps.Add(new Step
            {
                Slug = "cap-over-board", Name = "越级：情报'挑战'黄字、悬停写上限和怎么涨、5 点全算数",
                Look = "鼠患浮窗情报'挑战'右边黄字'" + Loc.T("nightrun.board.challenge_over", 5, 3) + "'，不出框、不压别的行",
                Pause = 0.5f,
                Stage = () => { ChallengeWindow.Close(false); bool ok = GaBoard(Sites.RatId); RunSession.DevSetChallenge(TargetBoard.ById(Sites.RatId), CgFive); return ok; },
                Check = () =>
                {
                    RunSession.DevBoardSite(Sites.RatId);
                    bool row = TargetBoard.DevTexts.Contains("情报 " + Loc.T("nightrun.board.row_challenge") + "｜" + Loc.T("nightrun.board.challenge_over", 5, 3));
                    bool tip = TargetBoard.DevTexts.Any(t => t.StartsWith("挑战说明｜") && t.Contains(Loc.TN("nightrun.challenge.cap", 3, 3)) && t.EndsWith(Loc.T("nightrun.challenge.cap_help", 3, 25)));
                    int pts = Challenge.Total(RunSession.ChallengeKeysFor(TargetBoard.ById(Sites.RatId)), Sites.RatId, RunSession.Config);
                    return (row && tip && pts == 5 ? "对" : "不对") + "：黄字行 " + row + "，悬停 " + tip + "，算数 " + pts + " 点";
                }
            });
            MCheck("cap-over-run", "越级出发：5 点全生效（轻装锁手）、补给按 3 点", () =>
            {
                if (!ChGo(Sites.RatId, CgFive, 0)) return "不对：" + _why;
                Route r = RunSession.DevRoute;
                int pts = r != null ? Challenge.Total(r.Challenge, Sites.RatId, RunSession.Config) : -1;
                int basis = Challenge.RewardBasis(r, Sites.RatId, RunSession.Config);
                bool ok = pts == 5 && basis == 3 && RunSession.LightLocked;
                RunSession.DevAbandonRoom();
                return (ok ? "对" : "不对") + "：生效 " + pts + " 点，补给 " + basis + " 点";
            });
            CapCheck("cap-jump", "上限 3、勾 13 点打通：提到 13", Sites.RatId, new[] { "crowded:3", "tough:5", "fierce:5" }, 3, true, 13, true);
        }

        private static void AddChalGateSteps()
        {
            _room = "chalgate";
            string locked = Loc.T("nightrun.board.challenge_locked");

            MCheck("cg-setup", "记下开跑前的键和勾选；三个打通键、两个头奖键清零（当作新存档）", () =>
            {
                _cgKeys.Clear(); _cgStored.Clear();
                foreach (string s in CgSites) { _cgKeys[CgCleared(s)] = CgKey(CgCleared(s)); _cgStored[s] = ChStored(s); }
                _cgKeys[RunSession.PrizeRatKey] = CgKey(RunSession.PrizeRatKey);
                _cgKeys[RunSession.PrizeScavKey] = CgKey(RunSession.PrizeScavKey);
                _cgKeys[RunSession.PrizeDenKey] = CgKey(RunSession.PrizeDenKey);
                foreach (string s in CgSites) _cgKeys[RunSession.ChallengeCapKey(s)] = CgKey(RunSession.ChallengeCapKey(s));
                _cgIntro = ModHelper.GetModDataInt(NightRunMod.Id, RunSession.ChallengeIntroKey, 0);
                foreach (string k in _cgKeys.Keys.ToList()) CgSetKey(k, 0);

                _cgInsWas = Aftermath.InsuranceUnlocked();
                if (!_cgInsWas && !BdDo(0, "开通保险", "set insurance on")) return "不对：开通不了保险：" + _why;
                bool none = CgSites.All(s => !RunSession.BossClearedAt(s));
                return (none ? "对" : "不对") + "：开跑前 " + string.Join("，", _cgKeys.Select(kv => kv.Key + "=" + kv.Value).ToArray()) + "；清零后三个地点都没打通 " + none;
            });


            _steps.Add(new Step
            {
                Slug = "cg-window-locked", Name = "新存档：鼠患挑战窗口每一行全灰、地点名下面红字、合计 0 点",
                Look = "挑战窗口：'鼠患储藏区'那条下面一行红字'" + Loc.T("nightrun.challenge.locked") + "'，居中、不压住下面的条件；每一行勾选框灰框、字压暗；合计'0 点'、奖励'无'；窗口不比目标板高、按钮不出框",
                Pause = 1f,
                Stage = () =>
                {
                    RunSession.DevSetChallenge(TargetBoard.ById(Sites.RatId), CgFive);
                    return ChOpenWindow(Sites.RatId);
                },
                Check = () =>
                {
                    bool lockLine, allGrey; string total;
                    string how = CgWindow(out lockLine, out allGrey, out total);
                    bool tog = ChallengeWindow.DevToggle("tough") || ChallengeWindow.DevToggle("crowded");
                    bool zero = total == "0";
                    return (lockLine && allGrey && zero && !tog ? "对" : "不对") + "：" + how + "；点得动 " + tog;
                }
            });
            foreach (string site in new[] { Sites.ScavId, Sites.DenId })
            {
                string s = site;
                MCheck("cg-window-locked-" + (s == Sites.ScavId ? "scav" : "den"), (s == Sites.ScavId ? "营地" : "贼窝") + "：窗口同样全灰、红字、0 点", () =>
                {
                    if (!ChOpenWindow(s)) return "不对：" + _why;
                    bool lockLine, allGrey; string total;
                    string how = CgWindow(out lockLine, out allGrey, out total);
                    ChallengeWindow.Close(false);
                    return (lockLine && allGrey ? "对" : "不对") + "：" + how;
                });
            }
            MCheck("cg-confirm-keeps", "鼠患窗口里点'确认'：存着的 5 点勾选不变", () =>
            {
                if (!ChOpenWindow(Sites.RatId)) return "不对：" + _why;
                ChallengeWindow.DevConfirm();
                string st = ChStored(Sites.RatId);
                bool same = st == Challenge.Encode(CgFive);
                return (same ? "对" : "不对") + "：存着 '" + st + "'（要 '" + Challenge.Encode(CgFive) + "'）";
            });
            _steps.Add(new Step
            {
                Slug = "cg-board-locked", Name = "新存档：目标板情报'挑战'写'未开放'",
                Look = "鼠患浮窗情报第七行'挑战'右边灰字'" + locked + "'，不是黄字、不出框",
                Pause = 0.5f,
                Stage = () => { bool ok = GaBoard(Sites.RatId); RunSession.DevSetChallenge(TargetBoard.ById(Sites.RatId), CgFive); return ok; },
                Check = () =>
                {
                    string v = CgBoardRow(Sites.RatId);
                    RunSession.DevSetChallenge(TargetBoard.ById(Sites.RatId), CgFive);
                    string sv = CgBoardRow(Sites.ScavId);
                    RunSession.DevSetChallenge(TargetBoard.ById(Sites.RatId), CgFive);
                    RunSession.DevBoardSite(Sites.RatId);
                    return (v == locked && sv == locked ? "对" : "不对") + "：鼠患 '" + v + "'，营地 '" + sv + "'（要 '" + locked + "'）";
                }
            });


            MCheck("cg-locked-insure", "鼠患存着'不投保'但没打通：算数的挑战是空表，投保照常能投", () =>
            {
                if (!GaBoard(Sites.RatId)) return "不对：" + _why;
                RunSession.DevSetChallenge(TargetBoard.ById(Sites.RatId), CgFive);
                RunSession.DevBoardSite(Sites.RatId);
                List<string> eff = RunSession.ChallengeKeysFor(TargetBoard.ById(Sites.RatId));
                string why;
                bool insured = RunSession.DevInsured(true, out why);
                string undo;
                RunSession.DevInsured(false, out undo);
                return (eff.Count == 0 && insured ? "对" : "不对") + "：算数的 '" + Challenge.Encode(eff) + "'，投保 " + insured + (why != null && why != "" ? "（" + why + "）" : "");
            });
            MCheck("cg-locked-run", "没打通出发：这一趟挑战是空的（不多抽、不换表）、两只手不锁", () =>
            {
                if (!ChGo(Sites.RatId, CgFive, 0)) return "不对：" + _why;
                Route r = RunSession.DevRoute;
                bool empty = r != null && r.Challenge.Count == 0;
                bool hands = RunSession.LightLocked;
                return (empty && !hands ? "对" : "不对") + "：这一趟挑战 '" + (r != null ? Challenge.Encode(r.Challenge) : "没有路线") + "'，手锁着 " + hands + "；存着 '" + ChStored(Sites.RatId) + "'";
            });


            MCheck("cg-clear-rat", "这一趟打通养鼠间、回路线图：nightrun.boss_cleared_rat 写 1；这一趟挑战仍是空的", () =>
            {
                if (!GaEnterBoss()) return "不对：" + _why;
                bool cleared, logged, left;
                string how = GaClearAndLeave(out cleared, out logged, out left);
                int key = CgKey(CgCleared(Sites.RatId));
                Route r = RunSession.DevRoute;
                bool still = r != null && r.Challenge.Count == 0;
                return (cleared && left && key == 1 && still ? "对" : "不对") + "：" + how + "；键 = " + key + "，这一趟挑战 '" + (r != null ? Challenge.Encode(r.Challenge) : "没有路线") + "'";
            });


            _steps.Add(new Step
            {
                Slug = "cg-window-open", Name = "打通后：鼠患窗口没有红字、存着的 5 点回来；'不投保'拦投保",
                Look = "鼠患挑战窗口：没有红字，条件从地点名下面直接排起；皮糙肉厚 2 级、不投保、轻装勾着；合计'5 点'、奖励写每箱多约几件",
                Pause = 1f,
                Stage = () => { CgSetKey(RunSession.ChallengeCapKey(Sites.RatId), 6); return ChOpenWindow(Sites.RatId); },
                Check = () =>
                {
                    bool lockLine, allGrey; string total;
                    string how = CgWindow(out lockLine, out allGrey, out total);
                    ChallengeWindow.Close(false);
                    RunSession.DevBoardSite(Sites.RatId);
                    List<string> eff = RunSession.ChallengeKeysFor(TargetBoard.ById(Sites.RatId));
                    string why;
                    bool insured = RunSession.DevInsured(true, out why);
                    if (insured) { string u; RunSession.DevInsured(false, out u); }
                    bool five = Challenge.Total(eff, Sites.RatId, RunSession.Config) == 5;
                    return (!lockLine && !allGrey && five && !insured ? "对" : "不对") + "：" + how + "；算数的 '" + Challenge.Encode(eff) + "'，投保 " + insured;
                }
            });
            MCheck("cg-open-run", "打通后勾皮糙肉厚 2 级出发：这一趟挑战算 2 点", () =>
            {
                if (!ChGo(Sites.RatId, new[] { "tough:2" }, 0)) return "不对：" + _why;
                Route r = RunSession.DevRoute;
                int pts = r != null ? Challenge.Total(r.Challenge, Sites.RatId, RunSession.Config) : -1;
                RunSession.DevAbandonRoom();
                return (pts == 2 ? "对" : "不对") + "：这一趟挑战 '" + (r != null ? Challenge.Encode(r.Challenge) : "没有路线") + "'，" + pts + " 点（勾的皮糙肉厚 2 级，要 2）";
            });
            MCheck("cg-scav-still", "营地没打通：窗口照旧全灰", () =>
            {
                if (!ChOpenWindow(Sites.ScavId)) return "不对：" + _why;
                bool lockLine, allGrey; string total;
                string how = CgWindow(out lockLine, out allGrey, out total);
                ChallengeWindow.Close(false);
                return (lockLine && allGrey ? "对" : "不对") + "：" + how;
            });


            MCheck("cg-old-save", "老存档：营地只有 nightrun.prize_scav = 1、没有新键 → 营地能勾", () =>
            {
                CgSetKey(RunSession.PrizeScavKey, 1);
                bool at = RunSession.BossClearedAt(Sites.ScavId);
                if (!ChOpenWindow(Sites.ScavId)) return "不对：" + _why;
                bool lockLine, allGrey; string total;
                string how = CgWindow(out lockLine, out allGrey, out total);
                bool tog = ChallengeWindow.DevToggle("crowded");
                ChallengeWindow.Close(false);
                CgSetKey(RunSession.PrizeScavKey, 0);
                return (at && !lockLine && tog ? "对" : "不对") + "：算打通过 " + at + "；" + how + "；人满为患点得动 " + tog;
            });


            MCheck("cg-key-toggle", "鼠患键清掉：窗口又灰、勾选还记着、算数的空；写回：勾选原样回来", () =>
            {
                if (!GaBoard(Sites.RatId)) return "不对：" + _why;
                RunSession.DevSetChallenge(TargetBoard.ById(Sites.RatId), CgFive);
                CgSetKey(CgCleared(Sites.RatId), 0);
                CgSetKey(RunSession.PrizeRatKey, 0);
                if (!ChOpenWindow(Sites.RatId)) return "不对：" + _why;
                bool lockLine, allGrey; string total;
                string how = CgWindow(out lockLine, out allGrey, out total);
                ChallengeWindow.Close(false);
                bool emptyNow = RunSession.ChallengeKeysFor(TargetBoard.ById(Sites.RatId)).Count == 0;
                string stored = ChStored(Sites.RatId);
                CgSetKey(CgCleared(Sites.RatId), 1);
                List<string> back = RunSession.ChallengeKeysFor(TargetBoard.ById(Sites.RatId));
                bool ok = lockLine && allGrey && emptyNow && stored == Challenge.Encode(CgFive) && Challenge.Encode(back) == Challenge.Encode(CgFive);
                return (ok ? "对" : "不对") + "：清掉时 " + how + "，算数的空 " + emptyNow + "，存着 '" + stored + "'；写回后算数的 '" + Challenge.Encode(back) + "'";
            });

            MCheck("cg-den", "贼窝（难关房「转移赃物」，看板 188）：没打通时窗口全灰；打通贼窝难关房、回路线图后 nightrun.boss_cleared_den 写 1，窗口能勾", () =>
            {
                bool before = RunSession.BossClearedAt(Sites.DenId);
                if (!ChOpenWindow(Sites.DenId)) return "不对：" + _why;
                bool lock0, grey0; string total0;
                string how0 = CgWindow(out lock0, out grey0, out total0);
                ChallengeWindow.Close(false);
                string err = GaGo(Sites.DenId);
                if (err != null) return err;
                if (!GaEnterBoss()) return "不对：" + _why;
                bool cleared, logged, left;
                string how = GaClearAndLeave(out cleared, out logged, out left);
                int key = CgKey(CgCleared(Sites.DenId));
                bool after = RunSession.BossClearedAt(Sites.DenId);
                if (!ChOpenWindow(Sites.DenId)) return "不对：" + _why;
                bool lock1, grey1; string total1;
                string how1 = CgWindow(out lock1, out grey1, out total1);
                bool tog = ChallengeWindow.DevToggle("crowded");
                ChallengeWindow.Close(false);
                bool ok = !before && lock0 && grey0 && cleared && left && key == 1 && after && !lock1 && tog;
                return (ok ? "对" : "不对") + "：打通前算打通过 " + before + "，窗口 " + how0 + "；" + how + "；键 = " + key + "，打通后算打通过 " + after + "，窗口 " + how1 + "，人满为患点得动 " + tog;
            });


            AddCapSteps();

            MCheck("cg-down-after", "鼠患上限 6、勾 6 点打通（上限 9）、再进别的房间倒下：打通键照样是 1、上限还是 9", () =>
            {
                CgSetKey(CgCleared(Sites.RatId), 1);
                CgSetKey(RunSession.ChallengeCapKey(Sites.RatId), 6);
                if (!ChGo(Sites.RatId, CapSix, 0)) return "不对：" + _why;
                if (!GaEnterBoss()) return "不对：" + _why;
                bool cleared, logged, left;
                string how = GaClearAndLeave(out cleared, out logged, out left);
                int keyClear = CgKey(CgCleared(Sites.RatId));
                RouteNode n = PzPlainNode();
                if (n == null) return "不对：路线上没有别的有人的房间";
                if (!GrEnter(n)) return "不对：" + _why;
                RunSession.DevDown();
                BattleView.DevSettle();
                int key = CgKey(CgCleared(Sites.RatId));
                int cap = CgKey(RunSession.ChallengeCapKey(Sites.RatId));
                return (cleared && keyClear == 1 && key == 1 && cap == 9 ? "对" : "不对") + "：" + how + "；打通回路线图后键 = " + keyClear + "，倒下后 = " + key + "，上限 " + cap + "（要 9），结算开着 " + SummaryView.IsOpen;
            });

            MCheck("cg-cleanup", "收尾：键、三个地点的勾选、第一次提示、保险改回开跑前", () =>
            {
                ChallengeWindow.Close(false);
                foreach (KeyValuePair<string, int> kv in _cgKeys) CgSetKey(kv.Key, kv.Value);
                foreach (KeyValuePair<string, string> kv in _cgStored) TargetBoard.WriteChallenge(TargetBoard.ById(kv.Key), Challenge.Parse(kv.Value));
                ModHelper.SetModDataInt(NightRunMod.Id, RunSession.ChallengeIntroKey, _cgIntro);
                if (!_cgInsWas && Aftermath.InsuranceUnlocked()) BdDo(0, "关回保险", "set insurance off");
                bool same = _cgKeys.All(kv => CgKey(kv.Key) == kv.Value) && _cgStored.All(kv => ChStored(kv.Key) == kv.Value) && Aftermath.InsuranceUnlocked() == _cgInsWas;
                return (same ? "对" : "不对") + "：恢复了，保险开通 " + Aftermath.InsuranceUnlocked() + "（开跑前 " + _cgInsWas + "）";
            });
        }
    }
}


namespace NightRun
{
    internal static partial class BattleView
    {

        internal static string DevObjectiveText { get { return _objective != null ? _objective.text : ""; } }
    }

    internal static partial class RunSession
    {

        internal static string DevKindName(RouteNode n) { return KindName(n); }
    }














    internal static partial class DevInspect
    {
        private static readonly string[] ChGated = Challenge.NeedLookoutInCamp;
        private static readonly string[] ChOpen = { "crowded", "fast", "first" };

        private static string _chErr;
        private static string _chNote = "";
        private static readonly Dictionary<string, string> _chStored = new Dictionary<string, string>();
        private static readonly Dictionary<string, int[]> _chAlert = new Dictionary<string, int[]>();
        private static int _chIntro;
        private static int _chTradeId = -1;
        private static int _chUnitId = -1;
        private static int _chRoundWas, _chApWas;
        private static string _chHow = "";




        private static string ChTail(string key)
        {
            string s = Loc.T(key, "\u0001");
            int i = s.IndexOf('\u0001');
            return i >= 0 ? s.Substring(i + 1) : s;
        }

        private sealed class ChRow { public string Key, Desc, State; }

        private static Dictionary<string, ChRow> ChRows()
        {
            var d = new Dictionary<string, ChRow>();
            foreach (string t in ChallengeWindow.DevTexts)
            {
                if (!t.StartsWith("条件 ")) continue;
                string[] p = t.Substring(3).Split('｜');
                if (p.Length < 5) continue;
                d[p[0]] = new ChRow { Key = p[0], Desc = p[2], State = p[p.Length - 1] };
            }
            return d;
        }

        private static string ChStored(string site) { return Challenge.Encode(TargetBoard.ReadChallenge(TargetBoard.ById(site))); }

        private static void ChSetAlert(string site, int n)
        {
            int day = StoreStation.Instance != null ? StoreStation.Instance.dayCounter : 0;
            ModHelper.SetModDataInt(NightRunMod.Id, site + ".alert", n);
            ModHelper.SetModDataInt(NightRunMod.Id, site + ".alert_day", day);
        }


        private static bool ChGo(string site, string[] keys, int alert)
        {
            RunSession.DevAbandonRoom();
            RunSession.DevCloseCapture();
            ChallengeWindow.Close(false);
            if (!RunSession.DevStage("board", 0)) return Fail("摆不出目标板");
            TargetBoard.DevTonight.Clear();
            TargetBoard.DevTonight[site] = TonightKind.None;
            LocationCard card = TargetBoard.ById(site);
            RunSession.DevSetChallenge(card, keys);
            ChSetAlert(site, alert);
            if (!RunSession.DevGo(site)) return Fail("出发不了（" + site + "）");
            Refill();
            return true;
        }

        private static bool ChOpenWindow(string site)
        {
            RunSession.DevAbandonRoom();
            ChallengeWindow.Close(false);
            if (!RunSession.DevStage("board", 0)) return Fail("摆不出目标板");
            if (!RunSession.DevBoardSelect(site)) return Fail("选不了地点 " + site);
            RunSession.OpenChallenge(TargetBoard.ById(site));
            if (ChallengeWindow.IntroOpen) ChallengeWindow.DevConfirm();
            if (!ChallengeWindow.IsOpen || ChallengeWindow.IntroOpen) return Fail("挑战窗口没开成");
            return true;
        }


        private static void ChShot(string slug, string name, string look, Func<string> prep, Func<string> verify, int logTail = 0)
        {
            _steps.Add(new Step
            {
                Slug = slug, Name = name, Look = look, LogTail = logTail,
                Stage = () =>
                {
                    _chErr = "摆的时候出错（看日志）";
                    ProbeLog.Try("challenge：" + name, () => _chErr = prep());
                    return true;
                },
                Check = () =>
                {
                    if (_chErr != null) return "不对：摆不出来：" + (_chErr == "" ? _why : _chErr);
                    string r = null;
                    ProbeLog.Try("challenge 核对：" + name, () => r = verify());
                    return r ?? "不对：核对时出错（看日志）";
                }
            });
        }

        private static string ChWhy(string fallback) { return _why != "" ? _why : fallback; }

        private static int ChEvents(Battle b, int unitId) { return b.Events.Count(e => e.Type == EventType.EnemyFirst && (unitId < 0 || e.UnitId == unitId)); }

        private static IEnumerable<RouteNode> ChRooms(Route r) { return Tonight.Order(r).Where(n => n.Layout != null && n.Kind != RoomKind.Rest); }



        private static void AddChallengeSteps()
        {
            _room = "challenge";
            KeepAfterLeave = false;
            string scav = Sites.ScavId;

            MCheck("ch-setup", "记下原来存着的挑战勾选、戒备、第一次提示有没有弹过（收尾恢复）", () =>
            {
                foreach (string s in new[] { Sites.RatId, Sites.ScavId, Sites.DenId })
                {
                    _chStored[s] = ChStored(s);
                    _chAlert[s] = new[] { ModHelper.GetModDataInt(NightRunMod.Id, s + ".alert", 0), ModHelper.GetModDataInt(NightRunMod.Id, s + ".alert_day", 0) };
                }
                _chIntro = ModHelper.GetModDataInt(NightRunMod.Id, RunSession.ChallengeIntroKey, 0);
                return "对：记下了；营地存着 '" + _chStored[scav] + "'，戒备 " + _chAlert[scav][0] + "，提示弹过 " + _chIntro;
            });


            ChShot("ch-win-empty", "营地挑战窗口，什么都没勾（先清掉存的）", "打架类 9 行灰（全副武装、皮糙肉厚、下手更狠、缺医少药、披甲、旧伤未愈、火力升级、不投保、轻装），说明带“需先选择有人放风”；人满为患、脚快、敌人先手、有人放风是亮的",
                () =>
                {
                    _chNote = "";
                    RunSession.DevSetChallenge(TargetBoard.ById(scav), new List<string>());
                    if (!ChOpenWindow(scav)) return ChWhy("");
                    var sb = new StringBuilder();
                    foreach (string k in ChGated) sb.Append(k).Append('=').Append(ChallengeWindow.DevToggle(k)).Append(' ');
                    sb.Append("tough+1=").Append(ChallengeWindow.DevStep("tough", 1)).Append(" meds+1=").Append(ChallengeWindow.DevStep("meds", 1));
                    _chNote = sb.ToString();
                    return null;
                },
                () =>
                {
                    var rows = ChRows();
                    var bad = new List<string>();
                    string need = ChTail("nightrun.challenge.need_lookout"), camp = Loc.T("nightrun.challenge.lookout_desc_camp");
                    foreach (string k in ChGated)
                    {
                        ChRow r;
                        if (!rows.TryGetValue(k, out r)) { bad.Add(k + " 没有这一行"); continue; }
                        if (r.State != "灰") bad.Add(k + " 应灰，是 " + r.State);
                        if (!r.Desc.Contains(need)) bad.Add(k + " 说明里没有“需先选择”：" + r.Desc);
                    }
                    foreach (string k in ChOpen.Concat(new[] { "lookout" }))
                    {
                        ChRow r;
                        if (!rows.TryGetValue(k, out r)) { bad.Add(k + " 没有这一行"); continue; }
                        if (r.State == "灰") bad.Add(k + " 应能点，是灰的");
                    }
                    ChRow lk;
                    if (rows.TryGetValue("lookout", out lk) && !lk.Desc.Contains(camp)) bad.Add("有人放风的说明不是营地那句：" + lk.Desc);

                    if (_chNote.Contains("True")) bad.Add("点得动了：" + _chNote);
                    if (ChStored(scav) != "") bad.Add("存着的不是空的：" + ChStored(scav));
                    return (bad.Count == 0 ? "对" : "不对") + "：" + ChGated.Length + " 行都灰、点不动（" + _chNote.Trim() + "）；" + (bad.Count > 0 ? "错：" + string.Join("；", bad.ToArray()) : "放风说明 '" + camp + "'");
                });


            ChShot("ch-win-lookout-tough", "营地挑战窗口，勾上有人放风和皮糙肉厚", "9 行都能点了（不再灰）；有人放风那行说明是“居民区的人开局即有所提防，广场照常”；皮糙肉厚勾着、合计和奖励跟着变",
                () =>
                {
                    if (!ChallengeWindow.IsOpen && !ChOpenWindow(scav)) return ChWhy("");
                    bool a = ChallengeWindow.DevToggle("lookout"), b = ChallengeWindow.DevToggle("tough");
                    _chNote = "勾放风 " + a + "，勾皮糙肉厚 " + b;
                    return a && b ? null : "点不动：" + _chNote;
                },
                () =>
                {
                    var rows = ChRows();
                    var bad = new List<string>();
                    string need = ChTail("nightrun.challenge.need_lookout"), camp = Loc.T("nightrun.challenge.lookout_desc_camp");
                    foreach (string k in ChGated)
                    {
                        ChRow r;
                        if (!rows.TryGetValue(k, out r)) { bad.Add(k + " 没有这一行"); continue; }
                        if (r.State == "灰") bad.Add(k + " 还是灰的：" + r.Desc);
                        if (r.Desc.Contains(need)) bad.Add(k + " 说明还带“需先选择”");
                    }
                    ChRow t, lk;
                    if (!rows.TryGetValue("tough", out t) || t.State != "勾着") bad.Add("皮糙肉厚没勾着：" + (t != null ? t.State : "没有这行"));
                    if (!rows.TryGetValue("lookout", out lk) || lk.State != "勾着" || !lk.Desc.Contains(camp)) bad.Add("有人放风那行不对：" + (lk != null ? lk.State + " " + lk.Desc : "没有这行"));
                    return (bad.Count == 0 ? "对" : "不对") + "：" + _chNote + "；放风说明 '" + (lk != null ? lk.Desc : "(无)") + "'" + (bad.Count > 0 ? "；错：" + string.Join("；", bad.ToArray()) : "");
                });

            MCheck("ch-lookout-off", "确认后再开窗口取消有人放风：算数的勾里没有 tough，存着的还留着", () =>
            {
                LocationCard card = TargetBoard.ById(scav);
                if (!ChallengeWindow.DevConfirm()) return "不对：窗口已经关了，确认不了";
                string stored1 = ChStored(scav);
                string eff1 = Challenge.Encode(RunSession.ChallengeKeysFor(card));
                if (!ChOpenWindow(scav)) return "不对：再开不了窗口：" + _why;
                bool off = ChallengeWindow.DevToggle("lookout");
                ChRow t;
                bool toughGrey = ChRows().TryGetValue("tough", out t) && t.State == "灰";
                ChallengeWindow.DevConfirm();
                string stored2 = ChStored(scav);
                List<string> eff2 = RunSession.ChallengeKeysFor(card);
                bool ok = Challenge.Has(Challenge.Parse(stored1), "tough") && Challenge.Has(Challenge.Parse(stored1), "lookout") && Challenge.Has(Challenge.Parse(eff1), "tough")
                    && off && toughGrey && !Challenge.Has(eff2, "tough") && !Challenge.Has(eff2, "lookout") && Challenge.Has(Challenge.Parse(stored2), "tough") && !Challenge.Has(Challenge.Parse(stored2), "lookout");
                return (ok ? "对" : "不对") + "：第一次确认后存着 '" + stored1 + "'、算数 '" + eff1 + "'；取消放风（点成 " + off + "）后皮糙肉厚那行灰 " + toughGrey + "，存着 '" + stored2 + "'、算数 '" + Challenge.Encode(eff2) + "'（预期存着留 tough、算数里没有）";
            });


            ChShot("ch-route-lookout", "营地勾有人放风出发，看路线图（原来的交易房）", "原来交易房那张卡片写成“潜行”、画成潜行的靴子（不是交易的对向箭头）；别的房不变",
                () =>
                {
                    _chTradeId = -1;
                    for (int i = 0; i < 20; i++)
                    {
                        if (!ChGo(scav, new[] { "lookout" }, 0)) return ChWhy("");
                        Route r = RunSession.DevRoute;
                        List<RouteNode> trades = r.Nodes.Where(n => n.Kind == RoomKind.Trade && n.Layout != null).ToList();
                        if (trades.Count == 0) continue;
                        RouteNode pick = trades.FirstOrDefault(n => r.CanEnter(n)) ?? trades[0];
                        _chTradeId = pick.Id;
                        _chNote = "图 " + r.MapId + "，第 " + (i + 1) + " 次出发才抽到有交易房的图";
                        if (r.CanEnter(pick)) break;
                    }
                    return _chTradeId >= 0 ? null : "出发 20 次都没抽到有交易房的营地图";
                },
                () =>
                {
                    Route r = RunSession.DevRoute;
                    var bad = new List<string>();
                    var shown = new List<string>();
                    string sneak = Loc.T("nightrun.run.kind_sneak"), trade = Loc.T("nightrun.run.kind_trade");
                    if (!Challenge.Has(r.Challenge, "lookout") || !r.ChallengeWary) bad.Add("路线上没有记到有人放风");
                    foreach (RouteNode n in r.Nodes)
                    {
                        string txt = RunSession.DevKindName(n);
                        if (n.Kind == RoomKind.Trade)
                        {
                            shown.Add("#" + n.Id + " " + txt);
                            if (!n.NoTrade || n.ShownKind != RoomKind.Sneak) bad.Add("#" + n.Id + " 交易房没标成不交易 / 潜行");
                            if (!txt.Contains(sneak) || txt.Contains(trade)) bad.Add("#" + n.Id + " 卡片写的是 '" + txt + "'，应写“" + sneak + "”");
                        }
                        else if (n.NoTrade) bad.Add("#" + n.Id + " 不是交易房却标了不交易");
                    }
                    if (shown.Count == 0) bad.Add("没有交易房");
                    return (bad.Count == 0 ? "对" : "不对") + "：" + _chNote + "；原交易房卡片 " + string.Join("、", shown.ToArray()) + (bad.Count > 0 ? "；错：" + string.Join("；", bad.ToArray()) : "");
                });

            ChShot("ch-room-lookout-trade", "进那间交易房（勾了有人放风）", "头顶没有交易图标、人都朝着你（敌对）；顶上任务行是“抵达对面的出口”；战斗记录有“有人放风：此处的人已有防备。”",
                () =>
                {
                    Route r = RunSession.DevRoute;
                    RouteNode n = r != null && _chTradeId >= 0 ? r.Nodes[_chTradeId] : null;
                    if (n == null) return "上一步没找到交易房";
                    Refill();
                    bool entered = r.CanEnter(n) ? RunSession.DevEnterNode(n.Id) : RunSession.DevEnterAny(n.Id);
                    if (!entered) return "进不了 #" + n.Id;
                    BattleView.DevSettle();
                    return null;
                },
                () =>
                {
                    Battle b = RunSession.Current;
                    if (b == null) return "不对：没有战斗";
                    var bad = new List<string>();
                    var us = b.Units.Where(u => !u.IsAlly && !u.Pest && !u.Down).ToList();

                    int notHostile = us.Count(u => u.Mood != Mood.Hostile), gift = us.Count(u => b.AcceptsGift(u) && u.Intent.Kind != IntentKind.Truce), parley = us.Count(u => u.Attitude == Attitude.Parley);
                    if (us.Count == 0) bad.Add("房里没人");
                    if (notHostile > 0) bad.Add(notHostile + " 人不是敌对");
                    if (gift > 0) bad.Add(gift + " 人还收吃喝");
                    if (parley > 0) bad.Add(parley + " 人还是等着谈的态度");
                    if (b.Barter) bad.Add("还开着换吃喝");
                    string task = BattleView.DevObjectiveText, want = Loc.T("nightrun.battle.obj_sneak"), wary = Loc.T("nightrun.log.lookout_wary");
                    if (b.Objective != RoomObjective.Sneak || !task.Contains(want)) bad.Add("任务行是 '" + task + "'（" + b.Objective + "），应含“" + want + "”");
                    if (!BattleView.DevLogHas(wary)) bad.Add("记录里没有“" + wary + "”");
                    if (!b.HasExit || b.ObjectiveDone) bad.Add("出口 " + b.HasExit + "，任务已完成 " + b.ObjectiveDone);
                    return (bad.Count == 0 ? "对" : "不对") + "：#" + _chTradeId + " 里 " + us.Count + " 人，都敌对、不收吃喝；任务行 '" + task + "'；记录 " + string.Join(" / ", BattleView.DevLogTail(3).ToArray()) + (bad.Count > 0 ? "；错：" + string.Join("；", bad.ToArray()) : "");
                }, 3);

            MCheck("ch-walk-exit", "走 Battle.Apply 的移动走到出口：任务完成、能离开、回路线图后能接着往下进房", () =>
            {
                Battle b = RunSession.Current;
                Route r = RunSession.DevRoute;
                if (b == null || r == null || !b.HasExit) return "不对：不在交易房里或没有出口";

                int[] fromExit = b.Grid.Flood(b.Exit, p => { Unit o = b.UnitAt(p); return o != null && !o.IsAlly; }, 9999, null);
                int moves = 0;
                string stuck = "";
                for (int i = 0; i < 60 && !b.IsOver && !(b.Player.Pos == b.Exit); i++)
                {
                    b.DevSetPlayerHp(b.Player.MaxHp);
                    b.Player.AP = RunSession.Config.ActionPoints;
                    Pos best = b.Player.Pos;
                    int bd = fromExit[b.Grid.Index(best)];
                    foreach (Pos c in b.ReachableCells(b.MoveCellsOf(b.Player)))
                    {
                        int d = fromExit[b.Grid.Index(c)];
                        if (d >= 0 && (bd < 0 || d < bd)) { bd = d; best = c; }
                    }
                    if (best == b.Player.Pos) { stuck = "在 (" + best.X + "," + best.Y + ") 走不动了"; break; }
                    if (!BattleView.DevDo(BattleAction.Move(best))) { stuck = "走不了 (" + best.X + "," + best.Y + ")：" + BattleView.DevFailWhy(BattleAction.Move(best)); break; }
                    BattleView.DevSettle();
                    moves++;
                }
                bool atExit = b.Player.Pos == b.Exit;
                string why = "";
                bool done = b.ObjectiveDone, canLeave = atExit && b.CanApply(BattleAction.Leave(), out why);
                if (!atExit || !canLeave) return "不对：走了 " + moves + " 次，到出口 " + atExit + "，任务完成 " + done + "，能离开 " + canLeave + "（" + why + "）" + stuck + "，over=" + b.IsOver;
                RouteNode n = r.Nodes[_chTradeId];
                b.Player.AP = RunSession.Config.ActionPoints;
                BattleView.DevDo(BattleAction.Leave());
                BattleView.DevSettle();
                RunSession.DevCloseCapture();
                bool back = RunSession.Current == null;
                List<RouteNode> next = r.Choices();
                string nextTxt = string.Join("、", next.Select(x => "#" + x.Id).ToArray());
                bool again = false;
                if (back && next.Count > 0)
                {
                    again = RunSession.DevEnterNode(next[0].Id);
                    RunSession.DevAbandonRoom();
                }
                bool ok = done && back && n.Done && next.Count > 0 && !next.Contains(n) && again;
                return (ok ? "对" : "不对") + "：走了 " + moves + " 次到出口，任务完成 " + done + "，离开后回到路线图 " + back + "，这间房算做完 " + n.Done + "，能进的 " + nextTxt + "，接着进 #" + (next.Count > 0 ? next[0].Id.ToString() : "-") + " 进得去 " + again;
            });


            MCheck("ch-first-enter", "营地只勾敌人先手出发，进一间有人、开局没人敌对的房", () =>
            {
                if (!ChGo(scav, new[] { "first" }, 0)) return "不对：" + _why;
                Route r = RunSession.DevRoute;
                if (!r.ChallengeEnemyFirst) return "不对：路线上没有记到敌人先手";
                _chUnitId = -1;
                foreach (RouteNode n in ChRooms(r))
                {
                    Refill();
                    if (!RunSession.DevEnterAny(n.Id)) continue;
                    BattleView.DevSettle();
                    Battle b = RunSession.Current;
                    var us = b.Units.Where(u => !u.IsAlly && !u.Pest && !u.Down).ToList();
                    if (us.Count == 0 || us.Any(u => u.Mood == Mood.Hostile)) { RunSession.DevAbandonRoom(); continue; }
                    Unit pick = us.FirstOrDefault(u => u.Mood == Mood.Unaware) ?? us[0];
                    _chUnitId = pick.Id;
                    bool ok = b.EnemyFirst && b.Round == 1 && ChEvents(b, -1) == 0 && !BattleView.DevLogHas(ChTail("nightrun.log.enemy_first"));
                    _chRoundWas = b.Round;
                    return (ok ? "对" : "不对") + "：图 " + r.MapId + " #" + n.Id + "，" + us.Count + " 人（" + string.Join("、", us.Select(u => u.Id + ":" + u.Mood).ToArray()) + "），EnemyFirst " + b.EnemyFirst + "，第 " + b.Round + " 回合，抢先行动记录 " + ChEvents(b, -1) + " 条（预期 0），记录里有那句 " + BattleView.DevLogHas(ChTail("nightrun.log.enemy_first"));
                }
                return "不对：整条路线没有“有人、开局没人敌对”的房";
            });

            MCheck("ch-first-trigger", "走进敌人的视野（走不进就 DevSetHostile 再动一下），动画自然放完", () => ChTrigger(false), 5f);

            MCheck("ch-first-ui", "动画放完后：界面没卡住（没在播、能结束回合）、仍是你的回合、回合数没变", () => ChFirstUi());

            ChShot("ch-first-after", "营地先手：动画放完后的画面", "战斗记录里有“××抢先行动。”；还是第 1 回合；结束回合按钮亮着；他的行动已经画完（不卡在半路）",
                () => null,
                () =>
                {
                    Battle b = RunSession.Current;
                    if (b == null) return "不对：没有战斗";
                    bool log = BattleView.DevLogHas(ChTail("nightrun.log.enemy_first"));
                    int n = ChEvents(b, _chUnitId);
                    bool ok = log && n == 1 && b.Round == _chRoundWas && !b.IsOver;
                    return (ok ? "对" : "不对") + "：记录里有那句 " + log + "，他的抢先行动 " + n + " 条，第 " + b.Round + " 回合；" + BattleView.DevStateLine;
                }, 4);

            MCheck("ch-first-endturn", "结束一个回合：进第 2 回合，同一个人没有第二条抢先行动", () =>
            {
                Battle b = RunSession.Current;
                if (b == null) return "不对：没有战斗";
                int before = ChEvents(b, _chUnitId);
                string why;
                bool can = b.CanApply(BattleAction.EndTurn(), out why);
                bool did = BattleView.DevDo(BattleAction.EndTurn());
                BattleView.DevSettle();
                int after = ChEvents(b, _chUnitId);
                bool ok = can && did && b.Round == _chRoundWas + 1 && before == 1 && after == 1;
                return (ok ? "对" : "不对") + "：能结束 " + can + "，结束了 " + did + "，现在第 " + b.Round + " 回合（预期 " + (_chRoundWas + 1) + "），这个人的抢先行动 " + before + " → " + after + "（预期 1 → 1），全房共 " + ChEvents(b, -1) + " 条";
            });


            MCheck("ch-first-gun-enter", "贼窝只勾敌人先手出发，进一间有没发现你的拿枪小偷的房", () =>
            {
                if (!ChGo(Sites.DenId, new[] { "first" }, 0)) return "不对：" + _why;
                Route r = RunSession.DevRoute;
                _chUnitId = -1;
                foreach (RouteNode n in ChRooms(r))
                {
                    Refill();

                    Rules.Loadout s = RunSession.DevStateNow;
                    if (s != null) s.Items[(int)ItemKind.SmellingSalts] = 3;
                    if (!RunSession.DevEnterAny(n.Id)) continue;
                    BattleView.DevSettle();
                    Battle b = RunSession.Current;
                    var us = b.Units.Where(u => !u.IsAlly && !u.Pest && !u.Down).ToList();
                    Unit gun = us.FirstOrDefault(u => u.Gun != null && u.Mood == Mood.Unaware);
                    if (gun == null || us.Any(u => u.Mood == Mood.Hostile)) { RunSession.DevAbandonRoom(); continue; }
                    _chUnitId = gun.Id;
                    _chRoundWas = b.Round;
                    bool ok = b.Round == 1 && ChEvents(b, -1) == 0;
                    return (ok ? "对" : "不对") + "：图 " + r.MapId + " #" + n.Id + "，小偷 #" + gun.Id + " 拿枪、没发现你，第 " + b.Round + " 回合，抢先行动 " + ChEvents(b, -1) + " 条（预期 0）";
                }
                return "不对：整条贼窝路线没有“拿枪、没发现你、房里没人敌对”的房";
            });

            MCheck("ch-first-gun-trigger", "走进他的视野（走不进就 DevSetHostile 再动一下），他当场开枪，动画自然放完", () => ChTrigger(true), 5f);

            MCheck("ch-first-gun-ui", "开枪动画自然放完后：界面没卡住、能结束回合、仍是第 1 回合", () => ChFirstUi());

            ChShot("ch-first-gun-after","贼窝先手：拿枪小偷当场开枪，动画放完后的画面", "记录里有“××抢先行动。”、跟着他开枪（命中或打空）；还是第 1 回合；界面没卡住、结束回合能点",
                () => null,
                () =>
                {
                    Battle b = RunSession.Current;
                    if (b == null) return "不对：没有战斗";
                    int idx = b.Events.FindIndex(e => e.Type == EventType.EnemyFirst && e.UnitId == _chUnitId);

                    bool shot = idx >= 0 && b.Events.Skip(idx).Any(e => e.UnitId == _chUnitId && (e.Type == EventType.EnemyShotHit || e.Type == EventType.EnemyShotMiss || e.Type == EventType.EnemyJammed));
                    bool log = BattleView.DevLogHas(ChTail("nightrun.log.enemy_first"));
                    bool ok = idx >= 0 && shot && log && b.Round == _chRoundWas && BattleView.DevStateLine.Contains("playing=0");
                    return (ok ? "对" : "不对") + "：抢先行动 " + (idx >= 0 ? "有" : "没有") + "，之后开枪 " + shot + "，记录里有那句 " + log + "，第 " + b.Round + " 回合；" + BattleView.DevStateLine + "；" + _chHow;
                }, 5);



            MCheck("ch-first-ko-enter", "贼窝勾敌人先手、戒备拉满，带 1 点生命、没有嗅盐进有敌对拿枪的人的房：进门那一刻被先手打倒", ChKoEnter, BattleView.EndGrace + 2f);

            MCheck("ch-first-ko-end", "等兜底时间过后：这间房按倒下结算了（战斗画面关了、不在房间里），兜底记了一次", () =>
            {
                BattleView.DevEndWatchExpected = false;
                KeepAfterLeave = true;
                if (_chKoFired < 0) return "不对：上一步没摆出进门就倒下的场面";
                bool closed = RunSession.Current == null && !BattleView.IsOpen;
                int fired = BattleView.DevEndWatchFired - _chKoFired;
                bool logged = ProbeLog.DevTail(400, "这间房结束：PlayerDown").Count > 0;
                bool ok = closed && fired == 1 && logged;
                return (ok ? "对" : "不对") + "：还在房间里 " + (RunSession.Current != null) + "，战斗画面开着 " + BattleView.IsOpen + "，兜底补报 " + fired + " 次（预期 1），日志里有“这间房结束：PlayerDown” " + logged
                    + (RunSession.Current != null ? "；" + BattleView.DevStateLine : "");
            });

            DrHome("ch-first-ko-home");
            DrGoOut("ch-first-ko-out");
            MCheck("ch-first-ko-back", "回店再出门后：到了夜行地点的目标板（后面几步照常摆）", () =>
            {
                KeepAfterLeave = false;
                bool ok = RunSession.Active && RunSession.Current == null;
                return (ok ? "对" : "不对") + "：在夜行地点 " + RunSession.Active + "，在房间里 " + (RunSession.Current != null);
            });


            MCheck("ch-first-rat", "鼠患储藏区勾敌人先手出发，进有老鼠的房：开局老鼠多动一次、第 1 回合、饱食和不勾时一样", () =>
            {
                bool? was = RunSession.DevDenSeen;
                RunSession.DevDenSeen = false;
                string first, plain;
                try { first = ChRatRun(new[] { "first" }); plain = ChRatRun(new string[0]); }
                finally { RunSession.DevDenSeen = was; }
                return (first.StartsWith("对") && plain.StartsWith("对") ? "对" : "不对") + "：先手 → " + first + "；对照（不勾）→ " + plain;
            });


            MCheck("ch-supply-alert", "营地勾有人放风 + 皮糙肉厚 + 下手更狠（挑战版表）：箱子里有补给；戒备 3 档不出废金属、垃圾（陪的除外）、陪的垃圾在真货后面、均价比 0 档低", ChSupply);

            MCheck("ch-cleanup", "收尾：恢复存着的挑战勾选、戒备、第一次提示；回目标板", () =>
            {
                ChallengeWindow.Close(false);
                RunSession.DevAbandonRoom();
                if (!RunSession.DevStage("board", 0)) return "不对：摆不回目标板";
                TargetBoard.DevTonight.Clear();
                foreach (KeyValuePair<string, string> kv in _chStored) RunSession.DevSetChallenge(TargetBoard.ById(kv.Key), Challenge.Parse(kv.Value));
                foreach (KeyValuePair<string, int[]> kv in _chAlert)
                {
                    ModHelper.SetModDataInt(NightRunMod.Id, kv.Key + ".alert", kv.Value[0]);
                    ModHelper.SetModDataInt(NightRunMod.Id, kv.Key + ".alert_day", kv.Value[1]);
                }
                ModHelper.SetModDataInt(NightRunMod.Id, RunSession.ChallengeIntroKey, _chIntro);
                bool same = _chStored.All(kv => ChStored(kv.Key) == kv.Value);
                return (same ? "对" : "不对") + "：恢复了；营地存着 '" + ChStored(scav) + "'";
            });
        }








        private static int _chKoFired = -1;





        private static string ChKoEnter()
        {
            _chKoFired = -1;
            BattleView.DevEndWatchExpected = true;
            var tried = new List<string>();


            string got = null;
            for (int trip = 0; trip < 5 && got == null; trip++) got = ChKoTry(Sites.ScavId, new[] { "first", "lookout" }, 0, tried);
            if (got == null) got = ChKoTry(Sites.DenId, new[] { "first" }, 3, tried);
            return got ?? "不对：营地、贼窝都没有进门就被先手打倒的房：" + string.Join("、", tried.ToArray());
        }

        private static string ChKoTry(string site, string[] keys, int alert, List<string> tried)
        {
            if (!ChGo(site, keys, alert)) { tried.Add(site + " 出发不了（" + _why + "）"); return null; }
            Route r = RunSession.DevRoute;
            foreach (RouteNode n in ChRooms(r))
            {
                Rules.Loadout s = RunSession.DevStateNow;
                if (s == null) return "不对：没有出门状态";
                s.Hp = 1;
                s.Items[(int)ItemKind.SmellingSalts] = 0;
                int fired = BattleView.DevEndWatchFired;
                if (!RunSession.DevEnterAny(n.Id)) continue;
                Battle b = RunSession.Current;
                int hostile = b.Units.Count(u => !u.IsAlly && !u.Down && u.Mood == Mood.Hostile);
                int rushes = ChEvents(b, -1);
                if (b.Outcome == Outcome.PlayerDown && b.Round == 1)
                {
                    _chKoFired = fired;
                    bool rushed = b.Events.Any(e => e.Type == EventType.EnemyFirst);
                    return (rushed ? "对" : "不对") + "：" + site + " #" + n.Id + " 进门第 1 回合就倒下（敌对 " + hostile + " 人，抢先行动 " + rushes + " 条，嗅盐 " + b.Player.Items[(int)ItemKind.SmellingSalts]
                        + "）；之前试过 " + tried.Count + " 间（" + string.Join("、", tried.ToArray()) + "）；" + BattleView.DevStateLine;
                }
                tried.Add(site + " #" + n.Id + " 敌对 " + hostile + " 抢先 " + rushes + " 生命 " + b.Player.Hp);
                RunSession.DevAbandonRoom();
            }
            return null;
        }

        private static string ChTrigger(bool wantShot)
        {
            Battle b = RunSession.Current;
            if (b == null) return "不对：没有战斗";
            Unit u = b.Find(_chUnitId);
            if (u == null) return "不对：找不到 #" + _chUnitId;
            _chRoundWas = b.Round;
            b.DevSetPlayerHp(b.Player.MaxHp);
            b.Player.AP = RunSession.Config.ActionPoints;
            _chApWas = b.Player.AP;
            var how = new StringBuilder();
            List<Pos> sees = b.VisionOf(u);
            Pos to = new Pos(-1, -1);
            List<Pos> reach = b.ReachableCells(b.MoveCellsOf(b.Player));

            int bestD = int.MaxValue;
            foreach (Pos c in reach)
            {
                if (!sees.Contains(c)) continue;
                int d = Math.Abs(c.X - u.Pos.X) + Math.Abs(c.Y - u.Pos.Y);
                if (d < bestD) { bestD = d; to = c; }
            }
            int events0 = ChEvents(b, u.Id);
            if (to.X >= 0)
            {
                bool moved = BattleView.DevDo(BattleAction.Move(to));
                how.Append("走进他的视野 (" + to.X + "," + to.Y + ") 走成 " + moved);
            }
            else how.Append("这一步走不进他的视野");
            if (u.Mood != Mood.Hostile)
            {
                string r = b.DevSetHostile(u);
                how.Append("；没被发现，DevSetHostile " + (r ?? "改成了"));
                b.Player.AP = RunSession.Config.ActionPoints;
                reach = b.ReachableCells(b.MoveCellsOf(b.Player));
                Pos step = reach.Count > 0 ? reach[0] : b.Player.Pos;
                foreach (Pos c in reach) if (sees.Contains(c)) { step = c; break; }

                if (wantShot)
                    for (int i = 0; i < b.Grid.Count; i++)
                    {
                        Pos p = b.Grid.At(i);
                        int d = b.Grid.Distance(p, step);
                        if (d < 3 || d > 5 || !b.CanSee(p, step) || !b.CanSee(p, b.Player.Pos) || b.DevPlaceUnit(u, p) != null) continue;
                        how.Append("；把他摆到 (" + p.X + "," + p.Y + ")");
                        break;
                    }
                if (reach.Count > 0) how.Append("，再走一步 " + BattleView.DevDo(BattleAction.Move(step)));
                else how.Append("，没有能走的格子");
            }
            _chHow = how.ToString();
            return "已做：" + _chHow + "；他现在 " + u.Mood + "，抢先行动 " + events0 + " → " + ChEvents(b, u.Id) + " 条，第 " + b.Round + " 回合";
        }


        private static string ChFirstUi()
        {
            Battle b = RunSession.Current;
            if (b == null) return "不对：没有战斗";
            string state = BattleView.DevStateLine, why;
            bool idle = state.Contains("playing=0");
            bool can = b.CanApply(BattleAction.EndTurn(), out why);
            int n = ChEvents(b, _chUnitId);
            bool ok = idle && can && !b.IsOver && b.Round == _chRoundWas && n == 1;
            return (ok ? "对" : "不对") + "：等了 5 秒后没在播 " + idle + "，能结束回合 " + can + "（" + why + "），第 " + b.Round + " 回合（预期 " + _chRoundWas + "），他的抢先行动 " + n + " 条（预期 1），你的行动点 " + b.Player.AP + "/" + RunSession.Config.ActionPoints + "；" + state;
        }


        private static string ChRatRun(string[] keys)
        {
            bool first = keys.Length > 0;
            if (!ChGo(Sites.RatId, keys, 0)) return "不对：" + _why;
            Route r = RunSession.DevRoute;
            foreach (RouteNode n in ChRooms(r))
            {
                Refill();
                Rules.Loadout s = RunSession.DevStateNow;
                int fedBefore = s != null && s.Needs != null ? s.Needs.Fed : -1;
                if (!RunSession.DevEnterAny(n.Id)) continue;
                BattleView.DevSettle();
                Battle b = RunSession.Current;
                var us = b.Units.Where(u => !u.IsAlly && !u.Down).ToList();
                if (!us.Any(u => u.Pest)) { RunSession.DevAbandonRoom(); continue; }
                int fedAfter = b.Player.Needs != null ? b.Player.Needs.Fed : -1;
                int hostile = us.Count(u => u.Mood == Mood.Hostile);
                var bad = new List<string>();
                if (b.Round != 1) bad.Add("第 " + b.Round + " 回合");
                if (fedAfter != fedBefore) bad.Add("饱食 " + fedBefore + " → " + fedAfter);
                if (first)
                {
                    if (hostile == 0) bad.Add("开局没有敌对的老鼠，这间房验不到");
                    foreach (Unit u in us) { int c = ChEvents(b, u.Id); if (c != (u.Mood == Mood.Hostile ? 1 : 0)) bad.Add("#" + u.Id + "(" + u.Mood + ") 抢先行动 " + c + " 条"); }
                    if (!BattleView.DevLogHas(ChTail("nightrun.log.enemy_first"))) bad.Add("记录里没有“抢先行动”");
                }
                else if (ChEvents(b, -1) != 0) bad.Add("没勾先手却有抢先行动记录");
                bool ok = bad.Count == 0;
                string line = (ok ? "对" : "不对") + "：#" + n.Id + " 里 " + us.Count + " 只/人，敌对 " + hostile + "，抢先行动 " + ChEvents(b, -1) + " 条，第 " + b.Round + " 回合，饱食 " + fedBefore + " → " + fedAfter + (ok ? "" : "；错：" + string.Join("；", bad.ToArray()));
                RunSession.DevAbandonRoom();
                return line;
            }
            return "不对：整条路线没有有老鼠的房";
        }



        private sealed class ChBonus
        {
            public int Trips, Items, Supplies, Oddities, Junk, Scrap, JunkMixed, NoPrice;
            public long Sum;
            public double Mean { get { return Items > 0 ? (double)Sum / Items : 0; } }
        }


        private static ChBonus ChCollect(int alert, int trips, int wantItems)
        {
            var res = new ChBonus();
            RulesConfig c = RunSession.Config;
            for (int t = 0; t < trips; t++)
            {
                if (!ChGo(Sites.ScavId, new[] { "lookout", "tough", "fierce" }, alert)) { ProbeLog.Line("[挑战补给] 出发失败：" + _why); break; }
                Route r = RunSession.DevRoute;
                res.Trips++;
                int pts = Challenge.Total(r.Challenge, Sites.ScavId, c);
                var line = new StringBuilder("[挑战补给] 戒备 " + alert + " 档第 " + (t + 1) + " 趟 图 " + r.MapId + " 点数 " + pts + "：");
                foreach (RouteNode n in r.Nodes)
                {
                    if (n.Boxes == null) continue;
                    for (int i = 0; i < n.Boxes.Count; i++)
                    {
                        bool sawFiller = false;
                        foreach (BoxItem bi in n.Boxes[i])
                        {
                            if (bi.Filler) { res.Junk++; sawFiller = true; continue; }


                            if (bi.Id == GearCase.Id || bi.Id == MenluItem.Id) { line.Append("#" + n.Id + "." + i + " " + bi.Id + "(另塞的，不算)；"); continue; }
                            if (sawFiller) res.JunkMixed++;
                            if (bi.Id == SiteLoot.ScrapId || bi.Id == SiteLoot.JunkId) { res.Scrap++; line.Append("#" + n.Id + "." + i + " " + bi.Id + "(不是陪的)；"); }
                            if (Challenge.IsOddity(bi.Id)) res.Oddities++;
                            bool sup = Challenge.Supplies.Any(sp => sp.Id == bi.Id);
                            if (sup) res.Supplies++;
                            int p = SiteLoot.Price(bi.Id);
                            res.Items++;
                            if (p < 0) { res.NoPrice++; line.Append("#" + n.Id + "." + i + " " + bi.Id + "(无价)；"); continue; }
                            res.Sum += p;
                            line.Append("#" + n.Id + "." + i + " " + bi.Id + "(" + p + (sup ? " 补给" : "") + ")；");
                        }
                    }
                }
                ProbeLog.Line(line.ToString());
                if (t >= 3 && res.Items >= wantItems) break;
            }
            return res;
        }

        private static string ChSupply()
        {
            ChBonus a0 = ChCollect(0, 8, 40);
            ChBonus a3 = ChCollect(3, 8, 40);
            var bad = new List<string>();
            if (a0.Items < 10 || a3.Items < 10) bad.Add("样本太少（0 档 " + a0.Items + " 件，3 档 " + a3.Items + " 件），看不出");
            if (a0.Supplies == 0) bad.Add("0 档一件挑战补给都没有（挑战版表没接上）");
            if (a3.Scrap > 0 || a0.Scrap > 0) bad.Add("真货里有废金属、垃圾（0 档 " + a0.Scrap + "，3 档 " + a3.Scrap + "），营地没有垃圾档，戒备不该换成它们");
            if (a3.JunkMixed > 0) bad.Add("3 档有 " + a3.JunkMixed + " 件真货排在陪的垃圾后面");
            if (a3.NoPrice > 0 || a0.NoPrice > 0) bad.Add("有东西查不到原版价");
            if (a3.Junk == 0) bad.Add("3 档一件陪的垃圾都没有");
            if (a0.Items >= 10 && a3.Items >= 10 && !(a3.Mean < a0.Mean)) bad.Add("3 档均价 " + a3.Mean.ToString("F1") + " 不比 0 档 " + a0.Mean.ToString("F1") + " 低");
            return (bad.Count == 0 ? "对" : "不对") + "："
                + "0 档 " + a0.Trips + " 趟 " + a0.Items + " 件真货（均价 " + a0.Mean.ToString("F1") + "，补给 " + a0.Supplies + "，奇物 " + a0.Oddities + "，陪的垃圾 " + a0.Junk + "）；"
                + "3 档 " + a3.Trips + " 趟 " + a3.Items + " 件真货（均价 " + a3.Mean.ToString("F1") + "，补给 " + a3.Supplies + "，真货里的废铁 " + a3.Scrap + "，陪的垃圾 " + a3.Junk + "）；清单见日志 [挑战补给]"
                + (bad.Count > 0 ? "；错：" + string.Join("；", bad.ToArray()) : "");
        }
    }
}



namespace NightRun
{










    internal static partial class DevInspect
    {
        private static readonly Dictionary<string, int> _dfKeys = new Dictionary<string, int>();
        private static readonly Dictionary<string, string> _dfStored = new Dictionary<string, string>();
        private static Unit _dfU;

        private static readonly string[] DfSites = { Sites.RatId, Sites.ScavId, Sites.DenId };

        private static string DfRowState(string key) { ChRow r; return ChRows().TryGetValue(key, out r) ? r.State : "（没有这一行）"; }

        private static string DfTotal()
        {
            string t = ChallengeWindow.DevTexts.FirstOrDefault(s => s.StartsWith("合计｜"));
            return t != null ? t.Substring(3) : "（没有）";
        }


        private static string DfExpertWindow() { return DfExpertWindow(true); }




        private static string DfPageState(int page)
        {
            bool now = ChallengeWindow.DevPageNow == page && ChallengeWindow.DevTexts.Contains("页｜" + page + "/2");
            bool label = ChallengeWindow.DevTexts.Contains("页码｜" + Loc.T("nightrun.challenge.page", page, 2));
            var hidden = ChallengeWindow.DevTexts.Where(t => t.StartsWith("不在这一页｜")).Select(t => t.Substring(6)).ToList();
            int want = page == 1 ? 5 : 10;
            bool rows = hidden.Count == want && hidden.All(k => ChRows().ContainsKey(k));
            bool p2 = page != 2 || hidden.Contains(Challenge.Expert) && hidden.Contains(Challenge.Master);
            return (now && label && rows && p2 ? "翻页对" : "翻页不对") + "：第 " + ChallengeWindow.DevPageNow + " 页，页码字对 " + label + "，不在这一页的 " + hidden.Count + " 行（要 " + want + "）："
                + string.Join("、", hidden.ToArray());
        }

        private static string _dfPremium;
        private static int _dfFull;

        private static bool DfFeeRow(int fee)
        {
            return TargetBoard.DevTexts.Contains("行 " + Loc.T("nightrun.run.ins_fee") + "｜" + Loc.T("nightrun.run.credits", fee));
        }


        private static string DfPremium(RulesConfig c)
        {
            if (!GaBoard(Sites.DenId)) return "不对：" + _why;
            LocationCard den = TargetBoard.ById(Sites.DenId);
            RunSession.DevSetChallenge(den, new string[0]);
            RunSession.DevBoardSite(Sites.DenId);
            if (!(BdDo(0, "现金", "set cash 5000") && BdDo(0, "开通保险", "set insurance on"))) return "不对：" + _why;
            int cash = PlayerStore.Instance.GetCash();
            string why;
            if (!RunSession.DevInsured(true, out why)) return "不对：投保不成：" + why;
            _dfFull = Aftermath.Fee(c);
            RunSession.DevSetChallenge(den, new[] { Challenge.Expert });
            int paid = cash - PlayerStore.Instance.GetCash(), want = Economy.DifficultyFee(_dfFull, RunDifficulty.Expert, c);
            bool hint = TargetBoard.DevTexts.Contains("小字 " + Loc.T("nightrun.challenge.unbalanced"));
            bool row = DfFeeRow(want);
            bool ok = _dfFull > 1 && paid == 0 && hint && row;
            return (ok ? "对" : "不对") + "：原价 " + _dfFull + "，勾专家后保费行写 " + want + "：" + row + "，勾选时扣了 " + paid + "（要 0），提示 " + hint;
        }

        private static string DfExpertWindow(bool wantTip)
        {
            int want = Challenge.Total(new[] { Challenge.Expert }, Sites.ScavId, RunSession.Config);
            string[] locked = { Challenge.Tough, Challenge.Fierce, Challenge.Firepower, Challenge.Lookout };
            bool lockOk = locked.All(k => DfRowState(k) == "锁着");
            bool on = DfRowState(Challenge.Expert) == "勾着";
            bool master = DfRowState(Challenge.Master) == "灰";
            bool total = DfTotal() == want.ToString();
            string tip = ChallengeWindow.DevDifficultyTip(Challenge.Expert) ?? "";
            bool tipOk = wantTip ? tip.Contains(Loc.T("nightrun.challenge.boss_hp", 70)) && tip.Contains(Loc.T("nightrun.challenge.unbalanced")) : tip == "";
            bool ok = lockOk && on && master && total && tipOk;
            return (ok ? "对" : "不对") + "：锁着的 " + string.Join("、", locked.Select(k => k + " " + DfRowState(k)).ToArray()) + "；专家 " + DfRowState(Challenge.Expert)
                + "，大师 " + DfRowState(Challenge.Master) + "；合计 " + DfTotal() + "（要 " + want + "）；说明框 '" + tip.Replace("\n", " / ") + "'";
        }


        private static string DfOneRoom(string site, string[] keys)
        {
            if (!ChGo(site, keys, 0)) return "不对：" + _why;

            Route r = RunSession.DevRoute;

            System.Func<RouteNode, bool> plain = x => x.Layout != null && x.Kind != RoomKind.Rest && !x.Boss && !r.Exits.Any(e => e.Room == x.Id);
            RouteNode n = r == null ? null : r.Nodes.FirstOrDefault(x => plain(x) && x.Kind == RoomKind.Clear) ?? r.Nodes.FirstOrDefault(plain) ?? PzPlainNode();
            if (n == null) return "不对：路线上没有有人的普通房";
            if (!GrEnter(n)) return "不对：" + _why;
            bool cleared, logged, left;
            string how = GaClearAndLeave(out cleared, out logged, out left);
            return left ? null : "不对：" + how;
        }


        internal static LayoutEntry DisarmRoomEntry { get { return DisarmRoom; } }
        private static readonly LayoutEntry DisarmRoom = new LayoutEntry
        {
            Site = LayoutCatalog.DenSite, Name = "夺械 · 小偷贴着你", Slug = "df-disarm-room", Kind = RoomKind.Clear, Danger = 1,
            Layout = new RoomLayout(0,
                "##########",
                "#........#",
                "#..tP....#",
                "#........#",
                "##########")
        };

        private static Unit _dfThief;
        private static GameItem _dfPipe;

        private static string DfLeaveWant(bool lit)
        {
            return Loc.T("nightrun.run.leave_abandon") + "(亮)、" + Loc.T("nightrun.run.leave_extract") + (lit ? "(亮)" : "(暗)");
        }


        private static readonly Dictionary<string, int> _dfExpertWas = new Dictionary<string, int>();





        private static bool DfExpertRoute(string site)
        {
            Route r = RunSession.DevRoute;
            if (r == null) return Fail("没有路线，改不了难度");
            r.Difficulty = RunDifficulty.Expert;
            string k = RunSession.BossClearedKey(site, RunDifficulty.Expert);
            if (k != null && !_dfExpertWas.ContainsKey(site)) _dfExpertWas[site] = CgKey(k);
            return true;
        }


        private static bool DfExpertBattle(Battle b)
        {
            if (b == null) return Fail("不在房间里");
            b.Difficulty = RunDifficulty.Expert;
            return true;
        }


        private static string DfRestoreExpertKeys()
        {
            var said = new List<string>();
            foreach (KeyValuePair<string, int> kv in _dfExpertWas)
            {
                string k = RunSession.BossClearedKey(kv.Key, RunDifficulty.Expert);
                said.Add(k + " " + CgKey(k) + " → " + kv.Value);
                CgSetKey(k, kv.Value);
            }
            _dfExpertWas.Clear();
            return said.Count == 0 ? "没有要改回的键" : string.Join("、", said.ToArray());
        }


        private static void DfHomeAndBack(string tag)
        {
            DrHome(tag + "-home");
            DrGoOut(tag + "-out");
            MCheck(tag + "-back", "回店再出门后：到了夜行地点的目标板（后面几步照常摆）", () =>
            {
                KeepAfterLeave = false;
                bool ok = RunSession.Active && RunSession.Current == null;
                return (ok ? "对" : "不对") + "：在夜行地点 " + RunSession.Active + "，在房间里 " + (RunSession.Current != null);
            });
        }

        private static void AddDifficultySteps()
        {
            _room = "difficulty";
            RulesConfig c = RunSession.Config;

            MCheck("df-setup", "记下开跑前的键和勾选；第一次勾难度的提示、以专家/大师攻克过的键清零", () =>
            {
                _dfKeys.Clear(); _dfStored.Clear();
                _dfKeys[ChallengeWindow.DifficultyIntroKey] = CgKey(ChallengeWindow.DifficultyIntroKey);
                foreach (string s in DfSites)
                {
                    _dfStored[s] = ChStored(s);
                    foreach (RunDifficulty d in new[] { RunDifficulty.Expert, RunDifficulty.Master })
                    {
                        string k = RunSession.BossClearedKey(s, d);
                        _dfKeys[k] = CgKey(k);
                        CgSetKey(k, 0);
                    }
                }
                CgSetKey(ChallengeWindow.DifficultyIntroKey, 0);
                return "对：记下 " + _dfKeys.Count + " 个键、" + _dfStored.Count + " 个地点的勾选";
            });

            _steps.Add(new Step
            {
                Slug = "df-intro", Name = "营地挑战窗口，第一次点'专家意图'：先弹提示",
                Look = "盖在挑战窗口位置上的小窗口，标题'提示'，正文'" + Loc.T("nightrun.challenge.difficulty_intro") + "'，下面一个'确认'；字不出框",
                Pause = 0.5f,
                Stage = () =>
                {
                    if (!GaBoard(Sites.ScavId)) return false;
                    if (!ChOpenWindow(Sites.ScavId)) return false;
                    if (!ChallengeWindow.DevToggle(Challenge.Expert)) return Fail("专家意图那一行点不了");
                    return true;
                },
                Check = () =>
                {
                    bool open = ChallengeWindow.DifficultyIntroOpen;
                    bool body = ChallengeWindow.DevTexts.Contains("正文 " + Loc.T("nightrun.challenge.difficulty_intro"));
                    return (open && body ? "对" : "不对") + "：难度提示开着 " + open + "，正文对 " + body;
                }
            });

            _steps.Add(new Step
            {
                Slug = "df-window", Name = "点'确认'：挑战窗口第 1 页勾着专家意图，指着专家那一行",
                Look = "挑战窗口第 1 页：地点名那一条右边'上限 N 点'；最上面一行左'专家意图'勾着、右'大师意图'灰（说明里写需先以专家意图攻克）；下面一条分隔线；"
                     + "条件左右两列各四行（行高和以前一样）：有人放风、皮糙肉厚、下手更狠名字后面写'（专家意图）'、勾选框灰着勾上、'-'灰；条件区底下一排'<'（暗）、'"
                     + Loc.T("nightrun.challenge.page", 1, 2) + "'、'>'；专家那一行下面的说明框写行说明和'"
                     + Loc.T("nightrun.challenge.boss_hp", 70) + "'，再下一行'" + Loc.T("nightrun.challenge.unbalanced") + "'；合计黄字、奖励、确认、取消照旧；行字不出格、不压点数和'-''+'；窗口高度和以前一样（不压背包窗口）",
                Pause = 1f,
                Stage = () =>
                {
                    if (!ChallengeWindow.DifficultyIntroOpen) return Fail("难度提示没开着");
                    ChallengeWindow.DevConfirm();
                    if (!ChallengeWindow.IsOpen || ChallengeWindow.IntroOpen) return Fail("点了确认没回到挑战窗口");
                    ChallengeWindow.DevDifficultyTip(Challenge.Expert);
                    return true;
                },
                Check = () =>
                {
                    bool seen = CgKey(ChallengeWindow.DifficultyIntroKey) == 1;
                    return DfExpertWindow() + "；提示记下 " + seen + "；" + DfPageState(1);
                }
            });

            _steps.Add(new Step
            {
                Slug = "df-window-p2", Name = "同一个窗口翻到第 2 页",
                Look = "挑战窗口第 2 页：没有难度一行和分隔线，剩下的五条从上往下左右两列（左三右二）；火力升级名字后面写'（专家意图）'、勾选框灰着勾上；底下'<'、'"
                     + Loc.T("nightrun.challenge.page", 2, 2) + "'、'>'（暗）；合计、奖励、确认、取消和第 1 页一样；行字不出格",
                Pause = 1f,
                Stage = () => ChallengeWindow.DevPage(2) == 2 || Fail("翻不到第 2 页"),
                Check = () =>
                {

                    return DfExpertWindow(false) + "；" + DfPageState(2);
                }
            });

            MCheck("df-untick", "取消专家：锁着的回到勾之前（没勾的取消，勾之前比包高的留着）；大师没以专家攻克过点不动", () =>
            {
                ChallengeWindow.DevPage(1);
                bool masterRefused = !ChallengeWindow.DevToggle(Challenge.Master);
                bool off = ChallengeWindow.DevToggle(Challenge.Expert);

                string[] bundle = { Challenge.Tough, Challenge.Fierce, Challenge.Firepower, Challenge.Lookout };
                bool back = bundle.All(k => ChallengeWindow.DevLevel(k) == 0) && DfTotal() == "0";
                string backWhy = string.Join("、", bundle.Select(k => k + " " + ChallengeWindow.DevLevel(k) + " 级").ToArray()) + "，合计 " + DfTotal();

                ChallengeWindow.DevToggle(Challenge.Lookout);
                ChallengeWindow.DevToggle(Challenge.Tough); ChallengeWindow.DevStep(Challenge.Tough, 1); ChallengeWindow.DevStep(Challenge.Tough, 1);
                bool put = ChallengeWindow.DevToggle(Challenge.Expert);
                bool noDown = !ChallengeWindow.DevStep(Challenge.Fierce, -1);
                bool up = ChallengeWindow.DevStep(Challenge.Fierce, 1);
                bool off2 = ChallengeWindow.DevToggle(Challenge.Expert);
                string tough = ChRows().ContainsKey(Challenge.Tough) ? ChallengeWindow.DevTexts.First(t => t.StartsWith("条件 " + Challenge.Tough + "｜")) : "";
                bool kept = DfRowState(Challenge.Lookout) == "勾着" && tough.Contains(Loc.T("nightrun.challenge.level", 3)) && DfRowState(Challenge.Fierce) == "勾着"
                    && DfRowState(Challenge.Firepower) == "没勾";
                ChallengeWindow.DevCancel();
                bool ok = masterRefused && off && back && put && noDown && up && off2 && kept;
                return (ok ? "对" : "不对") + "：大师点不动 " + masterRefused + "；取消专家 " + off + "、回到没勾 " + back + "（" + backWhy + "）；再勾 " + put + "，下手更狠减不下 " + noDown + "、能加 " + up
                    + "；取消后放风 " + DfRowState(Challenge.Lookout) + "、皮糙肉厚 '" + tough + "'、下手更狠（自己加过）" + DfRowState(Challenge.Fierce) + "、火力升级 " + DfRowState(Challenge.Firepower);
            });

            MCheck("df-master", "以专家攻克过营地（键写 1）：大师那一行勾得上，包换成大师的（两级，不带敌人先手），专家取消", () =>
            {
                CgSetKey(RunSession.BossClearedKey(Sites.ScavId, RunDifficulty.Expert), 1);
                if (!GaBoard(Sites.ScavId) || !ChOpenWindow(Sites.ScavId)) return "不对：" + _why;
                bool e = ChallengeWindow.DevToggle(Challenge.Expert);
                bool m = ChallengeWindow.DevToggle(Challenge.Master);
                string tough = ChallengeWindow.DevTexts.FirstOrDefault(t => t.StartsWith("条件 " + Challenge.Tough + "｜")) ?? "";
                int want = Challenge.Total(new[] { Challenge.Master }, Sites.ScavId, c);
                bool ok = e && m && DfRowState(Challenge.Expert) == "没勾" && DfRowState(Challenge.Master) == "勾着" && DfRowState(Challenge.First) == "没勾"
                    && tough.Contains(Loc.T("nightrun.challenge.level", 2)) && want == 12 && DfTotal() == want.ToString();
                ChallengeWindow.DevCancel();
                CgSetKey(RunSession.BossClearedKey(Sites.ScavId, RunDifficulty.Expert), 0);
                return (ok ? "对" : "不对") + "：专家 " + DfRowState(Challenge.Expert) + "，大师 " + DfRowState(Challenge.Master) + "，敌人先手 " + DfRowState(Challenge.First)
                    + "，皮糙肉厚 '" + tough + "'，合计 " + DfTotal() + "（要 " + want + "）";
            });


            foreach (string siteId in new[] { Sites.RatId, Sites.ScavId, Sites.DenId, Sites.CartelId })
                for (int p = 1; p <= 2; p++)
                {
                    string site = siteId;
                    int page = p;
                    _steps.Add(new Step
                    {
                        Slug = "df-fit-" + site.Replace("nightrun.", "") + "-p" + page, Name = site + " 挑战窗口第 " + page + " 页：说明不伸出自己那一格",
                        Look = "每行说明不压'-'、'+'、点数、右边那一列和窗口边框；这个地点不能选的分级条件没有'-''N 级''+'",
                        Pause = 0.5f,
                        Stage = () => (page > 1 || GaBoard(site) && ChOpenWindow(site)) && (ChallengeWindow.DevPage(page) == page || Fail("翻不到第 " + page + " 页")),
                        Check = () =>
                        {
                            string[] bad = ChallengeWindow.DevTexts.Where(t => t.StartsWith("说明出格｜")).ToArray();
                            return (bad.Length == 0 ? "对" : "不对") + "：" + (bad.Length == 0 ? "没有出格的说明" : string.Join("、", bad));
                        }
                    });
                }

            MCheck("df-fit-close", "关掉挑战窗口", () => { ChallengeWindow.Close(false); return "对：关了"; });

            MCheck("df-board", "目标板情报'挑战'：勾着专家写'N 点（专家）'，指上去第一行写'专家意图'", () =>
            {
                if (!GaBoard(Sites.DenId)) return "不对：" + _why;
                RunSession.DevSetChallenge(TargetBoard.ById(Sites.DenId), new[] { Challenge.Expert });
                RunSession.DevBoardSite(Sites.DenId);
                int pts = Challenge.Total(new[] { Challenge.Expert }, Sites.DenId, c);
                string head = "情报 " + Loc.T("nightrun.board.row_challenge") + "｜";
                string row = TargetBoard.DevTexts.FirstOrDefault(s => s.StartsWith(head)) ?? "";
                string tip = TargetBoard.DevTexts.FirstOrDefault(s => s.StartsWith("挑战说明｜")) ?? "";
                bool ok = row == head + Loc.TN("nightrun.board.challenge_difficulty", pts, pts, Loc.T("nightrun.board.difficulty_expert"))
                    && tip.StartsWith("挑战说明｜" + Loc.T("nightrun.challenge.expert_name") + " / ");
                RunSession.DevSetChallenge(TargetBoard.ById(Sites.DenId), new string[0]);
                return (ok ? "对" : "不对") + "：'" + row + "'；'" + tip + "'";
            });

            _steps.Add(new Step
            {
                Slug = "df-premium", Name = "投保后勾专家：保费行写成七折的数（不扣钱）、右栏写还没平衡；取消再变回原价（看板 312、716）",
                Look = "目标板右边保险一块：'已投保'、保费是七折的数，下面黄字'" + Loc.T("nightrun.challenge.unbalanced") + "'换行不出框；窗口不压背包窗口",
                Pause = 1f,
                Stage = () =>
                {
                    _dfPremium = DfPremium(c);
                    return true;
                },
                Check = () => _dfPremium
            });

            MCheck("df-premium-undo", "取消专家：保费补回原价、提示撤掉；退保、关掉开通的保险", () =>
            {
                int cashWas = PlayerStore.Instance.GetCash();
                RunSession.DevSetChallenge(TargetBoard.ById(Sites.DenId), new string[0]);
                int back = cashWas - PlayerStore.Instance.GetCash();
                bool gone = !TargetBoard.DevTexts.Contains("小字 " + Loc.T("nightrun.challenge.unbalanced"));
                bool row = DfFeeRow(_dfFull);
                string why;
                RunSession.DevInsured(false, out why);
                bool off = BdDo(0, "关保险", "set insurance off");
                bool ok = back == 0 && gone && row && off;
                return (ok ? "对" : "不对") + "：取消专家时钱变了 " + back + "（要 0），提示撤掉 " + gone + "，保费行是原价 " + _dfFull + " " + row;
            });


            MCheck("ins-depart", "投保先勾选再往身上塞东西：勾选不扣钱，出发按最终带的算；钱不够被拦；不外出后要重新勾", () =>
            {
                if (!GnReset()) return "不对：" + _why;
                if (!(BdDo(0, "现金", "set cash 5000") && BdDo(0, "开通保险", "set insurance on"))) return "不对：" + _why;
                RunSession.DevSetChallenge(TargetBoard.ById(Sites.ScavId), new string[0]);
                RunSession.DevBoardSite(Sites.ScavId);
                string why;
                int cash0 = PlayerStore.Instance.GetCash();
                if (!RunSession.DevInsured(true, out why)) return "不对：投保不成：" + why;
                bool tickFree = PlayerStore.Instance.GetCash() == cash0;
                int fee0 = Aftermath.Fee(c);
                GameItem extra = GnSpawn("heavy_handmade_pistol", "ins-extra");
                if (extra == null) return "不对：生成不出东西";
                int fee1 = Aftermath.Fee(c);
                bool grew = fee1 > fee0;

                BdDo(0, "现金", "set cash 1");
                bool blocked = !RunSession.DevGo(Sites.ScavId);
                bool kept = RunSession.DevInsuredNow;
                bool noted = RunSession.DevChallengeNote != "";
                bool still = PlayerStore.Instance.GetCash() == 1;

                BdDo(0, "现金", "set cash 5000");
                TargetBoard.DevTonight[Sites.ScavId] = TonightKind.None;
                bool went = RunSession.DevGo(Sites.ScavId);
                int paid = 5000 - PlayerStore.Instance.GetCash();
                bool ok = tickFree && grew && blocked && kept && noted && still && went && paid == fee1;
                return (ok ? "对" : "不对") + "：勾选扣钱 " + !tickFree + "；估价 " + fee0 + " → " + fee1 + "；没钱出发被拦 " + blocked + "，勾选留着 " + kept + "，红字 " + noted + "，钱没动 " + still
                    + "；有钱出发 " + went + "，扣了 " + paid + "（要 " + fee1 + "）";
            });
            MCheck("ins-cancel", "取消投保：勾选清掉、钱不变", () =>
            {
                if (!GnReset()) return "不对：" + _why;
                BdDo(0, "现金", "set cash 5000");
                string why;
                RunSession.DevInsured(true, out why);
                int cash0 = PlayerStore.Instance.GetCash();
                bool before = RunSession.DevInsuredNow;
                RunSession.DevInsured(false, out why);
                bool after = RunSession.DevInsuredNow;
                return (before && !after && PlayerStore.Instance.GetCash() == cash0 ? "对" : "不对") + "：勾上 " + before + "，取消后 " + after + "，钱 " + cash0 + " → " + PlayerStore.Instance.GetCash();
            });

            _steps.Add(new Step
            {
                Slug = "df-card",Name = "专家难度贼窝一间房：一个敌人亮专家新卡，指着头顶图标出小卡",
                Look = "房间里一个敌人头上亮着一张卡的图标（新卡的图标可能先用现有的拼），旁边横的小卡写这张卡的名字和数；不出框、不压别的",
                Pause = 1f,
                Stage = () =>
                {
                    _dfU = null;
                    _roomOk = false;
                    if (!ChGo(Sites.DenId, new[] { Challenge.Expert }, 0)) return false;
                    RouteNode n = PzPlainNode();
                    if (n == null) return Fail("路线上没有有人的普通房");
                    if (!GrEnter(n)) return false;
                    _roomOk = true;
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    foreach (Unit u in b.Units)
                    {
                        if (u.IsAlly || u.Down) continue;
                        bool butt;
                        DeckDef def = b.DeckDefOf(b.DeckFor(u, out butt));
                        CardDef nw = def != null && def.Cards != null ? def.Cards.FirstOrDefault(x => (int)x.Kind >= (int)CardKind.RatFlank) : null;
                        if (nw == null) continue;
                        ForceCard(b, u, nw.Kind);
                        _dfU = u;
                        break;
                    }
                    if (_dfU == null) return Fail("这间房里没有人的牌堆里有专家新卡");
                    BattleView.DevReset();
                    if (!BattleView.DevIconEnter(_dfU)) return Fail(Nm(_dfU) + "头顶没有图标");
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null || _dfU == null) return "不对：房间没了";
                    bool expert = b.Difficulty == RunDifficulty.Expert;
                    bool nw = (int)_dfU.Intent.Card >= (int)CardKind.RatFlank;
                    string tip = BattleView.DevStatusTip ?? "";
                    bool ok = expert && nw && tip.Length > 0;
                    return (ok ? "对" : "不对") + "：难度 " + b.Difficulty + "，" + Nm(_dfU) + " 亮 " + _dfU.Intent.Card + "（" + CardTables.IdOf(_dfU.Intent.Card) + "）；小卡 '" + tip.Replace("\n", " / ") + "'";
                }
            });

            MCheck("df-disarm", "大师难度：小偷贴着你亮夺械，左手拿着铅管；结束回合：铅管从装备窗口左手格里没了、记在他身上，规则里左手也空了", () =>
            {
                _roomOk = false; _dfThief = null; _dfPipe = null;
                RunSession.DevReturnDisarmed();
                if (!RunSession.DevJump(DisarmRoom, false)) return "不对：进不去 " + DisarmRoom.Slug;
                BattleView.DevSettle();
                _roomOk = true;
                Battle b = Cur();
                if (b == null || !Ready(b)) return "不对：" + _why;
                b.Difficulty = RunDifficulty.Master;
                string why;
                if (!RunSession.DevHoldMelee("pipe_weapon", 0, out why)) return "不对：左手拿不上铅管：" + why;
                _dfPipe = GearWindow.ItemIn(0);
                _dfThief = At(b, 3, 2);
                if (_dfThief == null) return "不对：(3,2) 上没有小偷，布局变了";
                ForceCard(b, _dfThief, CardKind.ThiefDisarm);
                if (_dfThief.Intent.Card != CardKind.ThiefDisarm) return "不对：小偷没亮夺械（" + _dfThief.Intent.Card + "）";
                int hand = b.DisarmHand();
                BattleView.DevDo(BattleAction.EndTurn());
                BattleView.DevSettle();
                bool rulesEmpty = b.Player.Hands[0] == null && _dfThief.Grabbed != null;
                bool slotEmpty = GearWindow.ItemIn(0) == null;
                GameItem held = RunSession.DevDisarmedItem(_dfThief.Id);
                bool same = held != null && held == _dfPipe;
                bool log = BattleView.DevLogHas(ChTail("nightrun.card.log_disarm"));
                bool ok = hand == 0 && rulesEmpty && slotEmpty && same && log;
                string res = (ok ? "对" : "不对") + "：夺的是 " + (hand == 0 ? "左手" : hand == 1 ? "右手" : "没有") + "；规则里左手空了、他身上有 " + rulesEmpty
                    + "；装备窗口左手格空了 " + slotEmpty + "；记在他身上的是那根铅管 " + same + "（" + (held != null ? held.identifier : "没有") + "）；记录有那一句 " + log;

                RunSession.DevReturnDisarmed();
                RunSession.DevAbandonRoom();
                _roomOk = false;
                return res;
            });


            MCheck("df-first-room", "普通难度 0 点，进一间不做完就回路线图：'撤离'暗、灰字'完成任意一个房间后，可随时撤离。'", () =>
            {
                if (!ChGo(Sites.RatId, new string[0], 0)) return "不对：" + _why;
                Route r = RunSession.DevRoute;
                System.Func<RouteNode, bool> plain = x => x.Layout != null && x.Kind != RoomKind.Rest && !x.Boss && !r.Exits.Any(e => e.Room == x.Id);
                RouteNode n = r == null ? null : r.Nodes.FirstOrDefault(plain) ?? PzPlainNode();
                if (n == null) return "不对：路线上没有有人的普通房";
                if (!GrEnter(n)) return "不对：" + _why;
                RunSession.DevAbandonRoom();
                string leave = RunSession.DevLeaveButtons(), text = RunSession.DevLeaveText();
                bool ok = RunSession.DevRoomsDone == 0 && leave == DfLeaveWant(false) && text == Loc.T("nightrun.run.anytime_after_room_line");
                return (ok ? "对" : "不对") + "：做完 " + RunSession.DevRoomsDone + " 间；路线栏 " + leave + "，灰字 '" + text + "'";
            });


            MCheck("df-abandon-confirm", "点'放弃并返回'：弹原版确认框'确定要放弃并返回吗？……'，点'取消'这一趟还在", () =>
            {
                if (!RunSession.DevPressLeaveButton(Loc.T("nightrun.run.leave_abandon"))) return "不对：路线栏没有亮着的'放弃并返回'（" + RunSession.DevLeaveButtons() + "）";
                string body = ConfirmBody();
                bool opened = body == Loc.T("nightrun.run.abandon_confirm");
                GenericConfirmationUIManager g = GenericConfirmationUIManager.Instance;
                if (ConfirmOpen()) g.CancelButtonPressed();
                bool stay = RunSession.Active && !ConfirmOpen();
                return (opened && stay ? "对" : "不对") + "：确认框正文 '" + body.Replace("\n", "⏎") + "'，取消后这一趟还在 " + RunSession.Active + "、框关了 " + !ConfirmOpen();
            });
            MCheck("df-abandon-confirm-go", "再点'放弃并返回'，确认框点'返回'：这一趟结束", () =>
            {
                KeepAfterLeave = true;
                if (!RunSession.DevPressLeaveButton(Loc.T("nightrun.run.leave_abandon"))) return "不对：路线栏没有亮着的'放弃并返回'";
                bool opened = ConfirmOpen();
                if (opened) GenericConfirmationUIManager.Instance.ConfirmButtonPressed();
                return (opened && !RunSession.Active ? "对" : "不对") + "：弹了确认框 " + opened + "，这一趟结束 " + !RunSession.Active;
            });
            DfHomeAndBack("df-abandon-confirm");

            _steps.Add(new Step
            {
                Slug = "df-anytime",Name = "普通难度 0 点，鼠患做完一间、回到路线图（不是撤离点前那间）：'撤离'亮着",
                Look = "路线图窗口底下一排'放弃并返回''撤离'两个按钮都亮（撤离是主按钮），右边灰字'" + Loc.T("nightrun.run.leave_anytime_line") + "'；两个撤离点照旧暗着",
                Pause = 1f,
                Stage = () =>
                {
                    string err = DfOneRoom(Sites.RatId, new string[0]);
                    return err == null || Fail(err);
                },
                Check = () =>
                {
                    Route r = RunSession.DevRoute;
                    string leave = RunSession.DevLeaveButtons(), text = RunSession.DevLeaveText();
                    bool notExit = r != null && RouteNet.ExitHere(r) == -1;
                    bool ok = notExit && RunSession.DevRoomsDone >= 1 && leave == DfLeaveWant(true) && text == Loc.T("nightrun.run.leave_anytime_line");
                    return (ok ? "对" : "不对") + "：站的不是撤离点前那间 " + notExit + "，做完 " + RunSession.DevRoomsDone + " 间；路线栏 " + leave + "，灰字 '" + text + "'";
                }
            });

            MCheck("df-anytime-go", "点亮着的'撤离'：先弹确认框'确定要撤离吗？……'，点'撤离'后这一趟结算（撤出来，不是从撤离点）", () =>
            {
                KeepAfterLeave = true;

                if (!RunSession.DevPressLeaveButton(Loc.T("nightrun.run.leave_extract"))) return "不对：路线栏没有亮着的'撤离'（" + RunSession.DevLeaveButtons() + "）";
                string body = ConfirmBody();
                bool opened = body == Loc.T("nightrun.run.extract_confirm");
                if (ConfirmOpen()) GenericConfirmationUIManager.Instance.ConfirmButtonPressed();
                bool went = !RunSession.Active;
                return (opened && went && RunSession.DevExitUsed == -1 ? "对" : "不对") + "：确认框正文 '" + body.Replace("\n", "⏎") + "'；撤了 " + went + "，撤离点 " + RunSession.DevExitUsed;
            });

            DfHomeAndBack("df-anytime");

            MCheck("df-seven", "普通难度 7 点（皮糙肉厚 5、下手更狠 2）做完一间：'撤离'暗着、灰字'挑战达到 7 点……'；'放弃并返回'亮", () =>
            {
                string err = DfOneRoom(Sites.RatId, new[] { "tough:5", "fierce:2" });
                if (err != null) return err;
                Route r = RunSession.DevRoute;
                int pts = Challenge.Total(r.Challenge, r.SiteId, c);
                string leave = RunSession.DevLeaveButtons(), text = RunSession.DevLeaveText();
                bool atExit = RouteNet.ExitHere(r) >= 0;
                bool ok = pts == c.ChallengeExtractFromPoints && (atExit || leave == DfLeaveWant(false) && text == Loc.T("nightrun.run.go_exit_points_line", c.ChallengeExtractFromPoints));
                return (ok ? "对" : "不对") + "：这一趟 " + pts + " 点" + (atExit ? "（正好站在撤离点前那间，不算）" : "") + "；路线栏 " + leave + "，灰字 '" + text + "'";
            });

            MCheck("df-abandon", "进过房间后点'放弃并返回'：这一趟结束、搜到的货清空、没算倒下", () =>
            {
                KeepAfterLeave = true;
                int loot = RunSession.DevLootCount;
                bool went = RunSession.DevAbandonRun();

                string want = Loc.T("nightrun.run.sum_found") + "…" + (loot > 0 ? Loc.T("nightrun.run.sum_found_lost", loot) : Loc.T("nightrun.run.sum_none"));
                bool row = ("｜" + SummaryView.DevTexts + "｜").Contains("｜" + want + "｜");
                bool ok = went && RunSession.DevLootCount == 0 && row;
                return (ok ? "对" : "不对") + "：走了 " + went + "，原来搜到 " + loot + " 件，现在 " + RunSession.DevLootCount + " 件；结算窗口有'" + want + "' " + row + "（" + SummaryView.DevTexts + "）";
            });
            DfHomeAndBack("df-abandon");

            MCheck("df-expert-exit", "专家难度鼠患做完一间：'撤离'只在撤离点前那间亮，别处暗、灰字照旧", () =>
            {
                string err = DfOneRoom(Sites.RatId, new[] { Challenge.Expert });
                if (err != null) return err;
                Route r = RunSession.DevRoute;
                string leave = RunSession.DevLeaveButtons(), text = RunSession.DevLeaveText();
                bool atExit = RouteNet.ExitHere(r) >= 0;
                bool ok = r.Difficulty == RunDifficulty.Expert && (atExit ? leave == DfLeaveWant(true) : leave == DfLeaveWant(false) && text == Loc.T("nightrun.run.go_exit_line"));
                return (ok ? "对" : "不对") + "：难度 " + r.Difficulty + "，站在撤离点前 " + atExit + "；路线栏 " + leave + "，灰字 '" + text + "'";
            });


            _steps.Add(new Step
            {
                Slug = "df-expert-shot", Name = "专家难度的路线图底下一排（截图）",
                Look = "'放弃并返回'、暗着的'撤离'右边灰字整句在路线块框里，不压按钮和'背包'",
                Pause = 1f,
                Stage = () => true,
            });

            MCheck("df-cleared", "专家难度打通养鼠间：写 nightrun.boss_cleared_expert_rat、不写 master；路线图记录接'已以专家意图攻克。'", () =>
            {
                if (!ChGo(Sites.RatId, new[] { Challenge.Expert }, 0)) return "不对：" + _why;
                if (!GaEnterBoss()) return "不对：" + _why;
                bool cleared, logged, left;
                string how = GaClearAndLeave(out cleared, out logged, out left);
                int ek = CgKey(RunSession.BossClearedKey(Sites.RatId, RunDifficulty.Expert)), mk = CgKey(RunSession.BossClearedKey(Sites.RatId, RunDifficulty.Master));
                string note = RunSession.DevNote ?? "";
                bool said = note.Contains(Loc.T("nightrun.log.boss_cleared_expert"));
                int heads = RouteView.DevLogHeads(note);
                bool ok = cleared && left && ek == 1 && mk == 0 && said && heads == 1;
                return (ok ? "对" : "不对") + "：" + how + "；expert 键 " + ek + "、master 键 " + mk + "；完成提示在记录里 " + heads + " 条（要 1）；记录 '" + note + "'";
            });

            MCheck("df-restore", "改回开跑前的键、勾选", () =>
            {
                RunSession.DevAbandonRoom();
                RunSession.DevCloseCapture();
                ChallengeWindow.Close(false);
                foreach (KeyValuePair<string, int> kv in _dfKeys) CgSetKey(kv.Key, kv.Value);
                foreach (KeyValuePair<string, string> kv in _dfStored) RunSession.DevSetChallenge(TargetBoard.ById(kv.Key), Challenge.Parse(kv.Value));
                return "对：改回 " + _dfKeys.Count + " 个键、" + _dfStored.Count + " 个地点的勾选";
            });
        }
    }
}


namespace NightRun
{
    internal static partial class RunSession
    {

        internal static int DevRestSupClearGround()
        {
            List<GameItem> items = GameBridge.DevGroundItems();
            DevKeepAp(() => { foreach (GameItem it in items) DevDestroy(it); });
            DevAfter();
            return items.Count;
        }
    }








    internal static partial class DevInspect
    {
        private static int _rsRoom = -1;

        private static int RsGroundCount()
        {
            EmporiumEntry e = EmporiumEntry.Instance;
            return e != null && e.afterhourInventory != null && e.afterhourInventory.childItems != null ? e.afterhourInventory.childItems.Count : -1;
        }

        private static string RsNeeds()
        {
            Rules.Loadout st = RunSession.DevStateNow;
            return st == null || st.Needs == null ? "（不启用饱食水分）" : "饱食 " + st.Needs.Fed + "、水分 " + st.Needs.Water;
        }

        private static bool RsSetNeeds(int fed, int water)
        {
            Rules.Loadout st = RunSession.DevStateNow;
            if (st == null || st.Needs == null) return false;
            st.Needs.Fed = fed;
            st.Needs.Water = water;
            return true;
        }

        private static void AddRestSupSteps()
        {
            _room = "restsup";
            KeepAfterLeave = false;

            _steps.Add(new Step
            {
                Slug = "rs-enter", Name = "第一次进休整房：饱食水分补满，'补给'窗口里一条绷带",
                Look = "路线图上开着标题'补给'的窗口，里面一条绷带；路线栏写'饱食和水分已补满。'",
                Stage = () =>
                {
                    _roomOk = false;
                    _rsRoom = -1;
                    RunSession.DevDenSeen = true;
                    if (!GoWith(Sites.ScavId, TonightKind.None)) return false;
                    _room = "route";
                    ProbeLog.Line("[restsup] 出门带的测试装备堆满地面，先收走 " + RunSession.DevRestSupClearGround() + " 件，补给才放得下");
                    RouteNode rest = RunSession.DevRoute.Nodes.FirstOrDefault(n => n.Kind == RoomKind.Rest);
                    if (rest == null) return Fail("这张图没有休整房");
                    _rsRoom = rest.Id;

                    Route r = RunSession.DevRoute;
                    foreach (RouteNode n in r.Nodes) if (n != rest) n.Done = true;
                    foreach (RouteEdge e in r.Edges) if (e.Kind == EdgeKind.Rubble) e.Cleared = true;
                    if (!RsSetNeeds(500, 400)) return Fail("这一趟没启用饱食水分");
                    RunSession.DevEnterNode(rest.Id);
                    return r.Current == rest.Id || Fail("走不到休整房 #" + rest.Id + "，抽到入口 " + r.Entry);
                },
                Check = () =>
                {
                    List<string> ids = RunSession.DevCaptureItems.Where(x => x != null).Select(x => x.identifier).ToList();
                    int bandage = ids.Count(x => RestSupplies.Bandages.Contains(x));
                    bool open = CaptureWindow.IsOpen;
                    Rules.Loadout st = RunSession.DevStateNow;
                    bool full = st != null && st.Needs != null && st.Needs.Fed == new RulesConfig().FedMax && st.Needs.Water == new RulesConfig().WaterMax;
                    bool ok = open && ids.Count == 1 && bandage == 1 && full && RunSession.DevRoute.Nodes[_rsRoom].Done;
                    return (ok ? "对" : "不对") + "：窗口" + (open ? "开着" : "没开") + "，里面 " + string.Join("、", ids.ToArray()) + "，" + RsNeeds();
                }
            });

            _steps.Add(new Step
            {
                Slug = "rs-close", Name = "关上补给窗口：没拿的放到地面", Shot = false,
                Stage = () => { RunSession.DevCloseCapture(); return true; },
                Check = () =>
                {
                    bool ok = !CaptureWindow.IsOpen && RunSession.DevCaptureGrounded == 1 && RunSession.DevCaptureLost == 0;
                    return (ok ? "对" : "不对") + "：放到地面 " + RunSession.DevCaptureGrounded + " 件，销毁 " + RunSession.DevCaptureLost + " 件";
                }
            });

            int before = 0;
            _steps.Add(new Step
            {
                Slug = "rs-again", Name = "再进做完了的休整房：不再给补给、不补满", Shot = false,
                Stage = () =>
                {
                    if (_rsRoom < 0) return Fail("上一步没进成休整房");
                    before = RsGroundCount();
                    if (!RsSetNeeds(500, 400)) return Fail("这一趟没启用饱食水分");
                    RunSession.DevEnterNode(_rsRoom);
                    return true;
                },
                Check = () =>
                {
                    int after = RsGroundCount();
                    Rules.Loadout st = RunSession.DevStateNow;
                    bool notFull = st != null && st.Needs != null && st.Needs.Fed <= 500 && st.Needs.Water <= 400;
                    bool ok = !CaptureWindow.IsOpen && after == before && before >= 1 && notFull;
                    RunSession.DevDenSeen = null;
                    return (ok ? "对" : "不对") + "：窗口" + (CaptureWindow.IsOpen ? "开着" : "没开") + "，地上 " + before + " → " + after + " 件，" + RsNeeds();
                }
            });
        }
    }
}
#endif
