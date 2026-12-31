#if !NR_RELEASE
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using NightRun.Rules;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using EventType = NightRun.Rules.EventType;

namespace NightRun
{





    internal static partial class BattleView
    {

        internal sealed class PlayShow
        {
            public bool Ok, Animated;
            public string Wrong;
            public string Trouble;
            public readonly List<Beat> Beats = new List<Beat>();
            public readonly List<string> Queue = new List<string>();
            public string Lost = "";
            public OutsidePart Outside;
            public bool SameQueue = true;
            public double[] Shot;
            public double PickMs;
            public List<string> EndDiff;
        }


        internal sealed class Beat
        {
            public int At;
            public bool Late;
            public string What;
            public Dictionary<string, List<string>> Shown;
            public List<string> Diff;
            public int ShownAt;
            public Battle Want;
            public string Sum;
        }

        private const float PlayShowStep = 0.02f;

        internal static List<string> DevLogEarly = new List<string>(), DevLogEnd = new List<string>();


        internal static string DevTopLine { get { return _objective != null ? _objective.text : ""; } }


        internal static void DevRefreshMidPlay() { if (_playing) PaintNow(false); }


        internal static PlayShow DevPlayShow(BattleAction a, bool redraw, int midAt = -1, Action mid = null)
        {
            var r = new PlayShow();
            Battle b = _b;
            if (b == null || _playing) { r.Trouble = "没有战斗，或上一段还没播完"; return r; }

            foreach (Floater x in Resources.FindObjectsOfTypeAll<Floater>()) if (x.gameObject.scene.IsValid()) UnityEngine.Object.DestroyImmediate(x.gameObject);
            foreach (Exclaim x in Resources.FindObjectsOfTypeAll<Exclaim>()) if (x.gameObject.scene.IsValid()) UnityEngine.Object.DestroyImmediate(x.gameObject);
            Floater.Live = Exclaim.Live = 0;
            PumpEvents();
            PaintNow(true);
            int first = b.Events.Count;
            Battle start = null;
            string heads = DevHeadsNow();
            bool undo = _btnUndo != null && _btnUndo.Usable;
            r.Shot = ShotCost(b);
            var want = new List<Battle>();
            PlayScreen.DevKeep = (tape, o) =>
            {
                r.Outside |= PlayScreen.DevOutside;
                if (tape.Start == null) return;
                start = ShownTape.Own(tape.Start);
                if (o != null) for (int n = 0; n <= o.Queue.Count; n++)
                {
                    int gc = GC.CollectionCount(0);
                    long t0 = System.Diagnostics.Stopwatch.GetTimestamp();
                    want.Add(ShownTape.Own(o.Frame(tape, n)));
                    double ms = Since(t0);
                    r.PickMs = Math.Max(r.PickMs, ms);
                    if (ms <= 1.0) continue;
                    gc = GC.CollectionCount(0) - gc;
                    t0 = System.Diagnostics.Stopwatch.GetTimestamp();
                    o.Frame(tape, n);
                    ProbeLog.Line("[照相] 过线：第 " + n + " 件 " + ms.ToString("0.000") + " 毫秒，这当中回收内存 " + gc + " 次；同一张再挑一次 " + Since(t0).ToString("0.000"));
                }
            };
            try
            {
                r.Ok = Do(a, "");
                DevLogEarly = new List<string>(_log);
                ShownOrder order = _order;
                r.Animated = _playing;
                List<BattleEvent> queue = new List<BattleEvent>(_queue);
                if (_playing) QueueRows(r, b, first, order, queue);
                Pump(r, queue, redraw, midAt, mid);
                DevLogEnd = new List<string>(_log);
                if (r.Trouble == null && b.Tape != null && b.Tape.Failed != null) r.Trouble = "照相抛错：" + b.Tape.Failed;
                if (PlayScreen.Truth != b) r.Trouble = "播完画面就关了（你倒了，或者房间打完了）";
                if (r.Trouble != null) return r;
                Dictionary<string, List<string>> end = ReadAll();
                PaintNow(true);
                r.EndDiff = Differ(end, ReadAll());
                Judge(r, want, start, undo);
                if (start != null)
                {
                    string then;
                    PlayScreen.DevLook = start;
                    try { then = DevHeadsNow(); } finally { PlayScreen.DevLook = null; }
                    if (then != heads) r.EndDiff.Add("动手前那张的头顶意图、报信人数和真局不一样：" + heads + " → " + then);
                }
            }
            catch (Exception e) { r.Trouble = "抛错：" + e.Message; ProbeLog.Line("[播放] 抛错：" + e); }
            finally
            {
                if (_playing) FinishPlayback();
                PlayScreen.DevKeep = null;
            }
            return r;
        }


        private static string DevHeadsNow()
        {
            var s = new List<string> { "报信 " + (_b.IsOver ? 0 : _b.Reporters().Count) };
            foreach (Unit u in _b.Units)
            {
                if (u.IsAlly) continue;
                HeadLook h = HeadLookOf(u);
                s.Add(u.Id + " " + ActsText(h.Acts) + "/" + h.Tag + "/" + h.Color + "/" + h.Grab + "/" + h.Tip + "/" + h.TraitTip);
            }
            return string.Join("；", s);
        }

        private static double Since(long t0) { return (System.Diagnostics.Stopwatch.GetTimestamp() - t0) * 1000.0 / System.Diagnostics.Stopwatch.Frequency; }


        private static double[] ShotCost(Battle b)
        {
            var ms = new List<double>();
            for (int i = 0; i < 100; i++)
            {
                long t0 = System.Diagnostics.Stopwatch.GetTimestamp();
                new ShownTape().Begin(b);
                ms.Add(Since(t0));
            }
            ms.Sort();
            return new[] { ms.Average(), ms[50], ms[99] };
        }


        private static void Pump(PlayShow r, List<BattleEvent> queue, bool redraw, int midAt, Action mid)
        {
            int guard = 0, seen = -1;
            while (_playing)
            {
                if (++guard > 20000) { r.Trouble = "推了两万步还没播完，停在第 " + _queueAt + " 件"; return; }
                if (_queueAt != seen)
                {
                    seen = _queueAt;
                    if (redraw) DevRefreshMidPlay();
                    r.Beats.Add(Take(queue, false));
                    if (r.Wrong == null) r.Wrong = PickedWrong();
                    if (mid != null && seen >= midAt) { Action act = mid; mid = null; act(); if (!_playing) return; if (redraw) DevRefreshMidPlay(); }
                }

                else if (_wait - PlayShowStep * Speed <= 0f && r.Beats.Count > 0 && !r.Beats[r.Beats.Count - 1].Late)
                {
                    if (redraw) DevRefreshMidPlay();
                    r.Beats.Add(Take(queue, true));
                }
                Step(PlayShowStep);
                DevPaintOwed();
            }
        }


        internal static bool DevClosed(Battle was) { return !_playing && PlayScreen.Truth == null && was.Tape == null; }


        private static string PickedWrong()
        {
            if (PlayScreen.Truth.Tape.Start == null) return null;
            Battle got = PlayScreen.DevPicked;
            if (got == null) return "第 " + _queueAt + " 件：PlayScreen 说没在播";
            int n = PlayScreen.DevAt;
            if (n < _queueAt) return "第 " + _queueAt + " 件：PlayScreen 只算到第 " + n + " 件";
            for (int i = _queueAt; i < n; i++) if (!_handled.Contains(i)) return "第 " + _queueAt + " 件：第 " + (i + 1) + " 件没演也没一起处理，就算演过了";
            Battle want = _order.Frame(PlayScreen.Truth.Tape, n);
            ShownDiff d = ShownDiff.Between(want, got);
            if (d.Came.Count + d.Went.Count > 0) return "第 " + _queueAt + " 件：PlayScreen 挑的那张，人数和该看的不一样";
            var late = PlayScreen.DevWaiting;
            if (late.Count > 0 && _timed.Count == 0) return "第 " + _queueAt + " 件：说好晚一点露的，动效都走完了还没露";

            var outside = new HashSet<string>();
            if (PlayScreen.DevOutside != OutsidePart.None) foreach (ShownDiff.Change c in ShownDiff.Between(got, PlayScreen.Truth).List) outside.Add(Where(c));
            foreach (ShownDiff.Change c in d.List)
            {
                bool ok = OutsideOk(PlayScreen.DevOutside, c) && !outside.Contains(Where(c));
                foreach (KeyValuePair<int, ShowPart> w in late) ok |= LateOk(PlayScreen.Truth.Events[w.Key], w.Value, c, c.Now);
                if (!ok) return "第 " + _queueAt + " 件：PlayScreen 挑的不是该看的那张：" + c;
            }

            foreach (KeyValuePair<int, ShowPart> w in late)
            {
                BattleEvent e = PlayScreen.Truth.Events[w.Key];
                Battle was = PlayScreen.Truth.Tape.At(w.Key - 1);
                foreach (ShownDiff.Change c in ShownDiff.Between(was, got).List)
                    if (LateOk(e, w.Value, c, c.Was)) return "第 " + _queueAt + " 件：" + e.Type + " 说好晚一点露，已经露了：" + c;
            }
            return null;
        }

        private static string Where(ShownDiff.Change c) { return c.Section + "|" + c.UnitId + "|" + string.Join(".", c.Path); }

        private static readonly string[] BagKeys = { "Items", "UsesLeft", "Ammo", "Cells", "LaserPen", "Fabrics", "FabricPcts", "Keys", "Grenades25By" };


        private static bool OutsideOk(OutsidePart said, ShownDiff.Change c)
        {
            string key = c.Path[0];
            bool armor = (said & OutsidePart.Armor) != 0, bag = (said & OutsidePart.Bag) != 0;
            if (c.Section == "b")
                return (said & OutsidePart.Chase) != 0 && (key == "ChaseWaiting" || key == "ChaseRounds" || key == "RadioId1" || key == "RadioCount")
                    || bag && (key == "HasCrowbar" || key == "HasWire" || key == "HasWireCutter")
                    || armor && (key == "MaskDur1" || key == "_masked");
            if (c.UnitId != PlayScreen.Truth.Player.Id) return false;
            if (key == "Hands") return (said & OutsidePart.Hands) != 0;
            if (Array.IndexOf(BagKeys, key) >= 0) return bag;
            return armor && (key.StartsWith("Kit", StringComparison.Ordinal) || key.StartsWith("Utility", StringComparison.Ordinal) || key == "Armor" || key == "ArmorWeight" || key == "Passives");
        }



        private static bool LateOk(BattleEvent e, ShowPart part, ShownDiff.Change c, object held)
        {
            string key = c.Path[0];
            switch (e.Type)
            {
                case EventType.UnitDown: return part == ShowPart.Down && c.UnitId == e.UnitId && (key == "Down" || key == "Body" || (key == "Surrendered" && true.Equals(held)));
                case EventType.PlayerDown: return part == ShowPart.Down && c.UnitId == PlayScreen.Truth.Player.Id && (key == "Down" || key == "Body" || (key == "Surrendered" && true.Equals(held)));
                case EventType.Escaped: case EventType.CarrierLeft: return part == ShowPart.Gone && c.UnitId == e.UnitId && (key == "Down" || key == "Body" || key == "Escaped");
                case EventType.Thrown: case EventType.EnemyThrown: return part == (ShowPart.Smoke | ShowPart.Stun) && (c.Section == "map" ? key == "Smoke" : key == "StunTurns" || key == "Intent");
                default: return false;
            }
        }

        private static Beat Take(List<BattleEvent> queue, bool late)
        {
            int at = _queueAt;
            string what = at > 0 && at <= queue.Count ? queue[at - 1].Type + "." + queue[at - 1].UnitId : "开头";
            return new Beat { At = at, ShownAt = PlayScreen.DevAt, Late = late, What = what, Shown = ReadAll(), Want = PlayScreen.DevMixed ? ShownTape.Own(PlayScreen.DevPicked) : null };
        }




        private static void Judge(PlayShow r, List<Battle> frames, Battle start, bool undo)
        {
            var drawn = new Dictionary<int, Dictionary<string, List<string>>>();
            var looks = new Dictionary<int, string>(_lookKey);
            var poses = new Dictionary<int, FigureMemo>(_figureMemo);
            try
            {
                if (r.Beats.Count > 0 && frames.Count > 0)
                {

                    PlayScreen.DevLook = frames[0];
                    DrawBarButtons();
                    SetBtn(_btnUndo, Loc.T("nightrun.battle.btn_undo"), undo, false);
                }
                foreach (Beat beat in r.Beats)
                {
                    Dictionary<string, List<string>> want;
                    if (beat.Want != null)
                    {
                        Paint(beat.Want, start, looks, poses);
                        want = ReadAll();
                    }
                    else if (!drawn.TryGetValue(beat.ShownAt, out want))
                    {
                        Paint(frames[beat.ShownAt], start, looks, poses);
                        drawn[beat.ShownAt] = want = ReadAll();
                    }
                    beat.Diff = Differ(beat.Shown, want);
                    beat.Sum = string.Join(" ", beat.Shown.OrderBy(k => k.Key, StringComparer.Ordinal).Select(k => k.Key + ":" + Hash(k.Value)));
                }
            }
            finally
            {
                PlayScreen.DevLook = PlayScreen.DevStart = null;
                StopPlayback();
                _lookKey.Clear(); foreach (KeyValuePair<int, string> k in looks) _lookKey[k.Key] = k.Value;
                _figureMemo.Clear(); foreach (KeyValuePair<int, FigureMemo> k in poses) _figureMemo[k.Key] = k.Value;
                PaintNow(true);
            }
        }


        private static void Paint(Battle f, Battle start, Dictionary<int, string> looks, Dictionary<int, FigureMemo> poses)
        {
            PlayScreen.DevLook = f;
            PlayScreen.DevStart = start;
            _playing = true;
            _reactGunHand = _dualHand = -1;

            _lookKey.Clear(); _figureMemo.Clear();
            foreach (KeyValuePair<int, string> k in looks) _lookKey[k.Key] = k.Value;
            foreach (KeyValuePair<int, FigureMemo> k in poses) _figureMemo[k.Key] = k.Value;
            _lightOk = false;
            PaintNow(true);
        }




        private static Dictionary<string, List<string>> ReadAll()
        {
            var d = new Dictionary<string, List<string>>();
            Grid g = _b.Grid;

            foreach (FigureActor a in _hudRoot.GetComponentsInChildren<FigureActor>()) a.DevStill();
            foreach (HpFx f in _hudRoot.GetComponentsInChildren<HpFx>()) SetW(f.Ghost, 0f);
            var tint = new List<string>();
            for (int y = 0; y < g.H; y++)
                for (int x = 0; x < g.W; x++)
                    if (_tints[x, y] != null) tint.Add(x + "," + y + " " + ColorUtility.ToHtmlStringRGBA(_tints[x, y].color));
            d["底色"] = tint;
            var floor = new List<string>();
            var lying = new List<string>();
            var skip = new HashSet<Transform>();
            foreach (RectTransform u in _uObj.Values.Concat(_uOver.Values)) if (u != null) skip.Add(u);
            for (int i = 0; i < _objS.Count; i++)
            {
                string at = i % g.W + "," + i / g.W + " ";
                Leaves(_objS[i], at, floor, skip); Leaves(_topS[i], at, floor, skip);
                Leaves(_objD[i], at, lying, skip); Leaves(_topD[i], at, lying, skip);
            }
            d["地物"] = floor;
            d["地上"] = lying;
            var body = new List<string>();
            var over = new List<string>();
            UnitLeaves(_uObj, body);
            UnitLeaves(_uOver, over);
            d["棋子"] = body;
            d["头顶"] = over;
            d["状态"] = Layer(_statusLayer, null);
            d["范围"] = Layer(_rangeLayer, null);
            d["瞄准"] = Layer(_aimLayer, null);
            d["警觉条"] = Layer(_alertRoot, null);
            var log = new HashSet<Transform>();
            if (_logText != null) log.Add(_logText.transform);
            if (_alertRoot != null) log.Add(_alertRoot);
            foreach (RectTransform map in new[] { _view, _pan, _panFree }) if (map != null) log.Add(map);
            d["右栏底栏"] = Layer(_hudRoot, log);
            d["提示"] = new List<string> { _sayShown, _objective != null ? _objective.text : "", _round != null ? _round.text : "" };
            return d;
        }

        private static List<string> Layer(RectTransform root, HashSet<Transform> skip)
        {
            var list = new List<string>();
            if (root != null) Leaves(root, "", list, skip);
            return list;
        }

        private static void UnitLeaves(Dictionary<int, RectTransform> map, List<string> into)
        {
            foreach (KeyValuePair<int, RectTransform> kv in map.OrderBy(k => k.Key))
                if (kv.Value != null && kv.Value.gameObject.activeSelf) Leaves(kv.Value, "u" + kv.Key + " ", into, null);
        }


        private static void Leaves(Transform t, string at, List<string> into, HashSet<Transform> skip)
        {
            for (int i = 0; i < t.childCount; i++)
            {
                Transform c = t.GetChild(i);
                if (!c.gameObject.activeSelf || (skip != null && skip.Contains(c)) || c.GetComponent<FadeFx>() != null || c.GetComponent<GhostFade>() != null || c.GetComponent<BannerFx>() != null) continue;
                if (c.name == ShotMarkName) continue;
                var rt = c as RectTransform;
                Image img = c.GetComponent<Image>();
                TextMeshProUGUI tx = c.GetComponent<TextMeshProUGUI>();
                if ((img != null && img.enabled && img.color.a > 0f) || (tx != null && tx.color.a > 0f))
                {
                    var sb = new StringBuilder(at);
                    if (rt != null) sb.Append(Mathf.RoundToInt(rt.anchoredPosition.x)).Append(',').Append(Mathf.RoundToInt(rt.anchoredPosition.y))
                                      .Append(' ').Append(Mathf.RoundToInt(rt.sizeDelta.x)).Append('x').Append(Mathf.RoundToInt(rt.sizeDelta.y));
                    if (rt != null && rt.localScale.x < 0f) sb.Append(" 翻");
                    if (img != null) sb.Append(' ').Append(img.sprite != null ? img.sprite.name : "-").Append(' ').Append(ColorUtility.ToHtmlStringRGBA(img.color));
                    if (tx != null) sb.Append(" “").Append((tx.text ?? "").Replace('\n', '／').Replace('\r', ' ')).Append("” ").Append(ColorUtility.ToHtmlStringRGBA(tx.color));
                    into.Add(sb.ToString());
                }
                if (c.childCount > 0) Leaves(c, at, into, skip);
            }
        }


        private static List<string> Differ(Dictionary<string, List<string>> shown, Dictionary<string, List<string>> want)
        {
            var list = new List<string>();
            foreach (string key in shown.Keys)
            {
                var left = new List<string>(want[key]);
                foreach (string s in shown[key]) if (!left.Remove(s)) list.Add(key + "|多|" + s);
                foreach (string s in left) list.Add(key + "|少|" + s);
            }
            return list;
        }

        private static string Hash(List<string> rows)
        {
            ulong h = 14695981039346656037UL;
            foreach (string s in rows) { foreach (char c in s) h = (h ^ c) * 1099511628211UL; h = (h ^ '\n') * 1099511628211UL; }
            return ((uint)(h ^ (h >> 32))).ToString("x8");
        }




        private static void QueueRows(PlayShow r, Battle b, int first, ShownOrder order, List<BattleEvent> ui)
        {
            r.Queue.Add("人|" + b.Player.Id + "|" + string.Join(",", b.Units.Where(u => u.IsAlly).Select(u => u.Id.ToString())) + "|" + string.Join(",", b.Units.Where(Battle.IsGrunt).Select(u => u.Id.ToString()))
                + "|" + string.Join(",", b.Units.Select(u => u.Id.ToString())));
            for (int i = first; i < b.Events.Count; i++)
            {
                BattleEvent e = b.Events[i];
                r.Queue.Add("事|" + e.Type + "|" + e.UnitId + "|" + e.TargetId + "|" + e.Amount);
            }

            var free = new List<int>();
            for (int i = first; i < b.Events.Count; i++) free.Add(i);
            var ids = new List<int>();
            foreach (BattleEvent e in ui)
            {
                int k = free.FindIndex(i => Same(b.Events[i], e));
                if (k < 0) { r.Trouble = "界面的队里有一件真局里没有的：" + e.Type; return; }
                ids.Add(free[k] - first);
                free.RemoveAt(k);
            }
            r.Lost = string.Join(",", free.Select(i => (i - first).ToString()));
            r.Queue.Add("序|" + string.Join(",", ids.Select(i => i.ToString())));
            r.Queue.Add("丢|" + r.Lost);
            r.SameQueue = ids.SequenceEqual(order.Queue.Select(i => i - first));
        }

        private static bool Same(BattleEvent a, BattleEvent b)
        {
            return a.Type == b.Type && a.UnitId == b.UnitId && a.TargetId == b.TargetId && a.Amount == b.Amount && a.From == b.From && a.To == b.To && a.Roll == b.Roll && a.Chance == b.Chance;
        }
    }
}
#endif
