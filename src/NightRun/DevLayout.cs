#if !NR_RELEASE
using System.Collections.Generic;
using NightRun.Rules;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace NightRun
{

    internal class LayoutTicker : MonoBehaviour
    {
        private void Update()
        {
            ProbeLog.Try("布局：每帧", DevLayoutExport.Tick);
            ProbeLog.Try("布局：录像藏小窗", VideoHidePanel);
        }





        internal static bool HidePanelForVideo;

        private static void VideoHidePanel()
        {
            if (Input.GetKeyDown(KeyCode.F8))
            {
                HidePanelForVideo = !HidePanelForVideo;
                ProbeLog.Line("[录像] F8：原版'夜行'小窗" + (HidePanelForVideo ? "藏起" : "露出"));
                ProbeLog.Flush();
                if (!HidePanelForVideo && NightRunMod.PanelWindow != null && NightRunMod.PanelWindow.IsAlive && NightRunMod.PanelWindow.root != null)
                    NightRunMod.PanelWindow.root.SetActive(true);
            }
            if (Input.GetKeyDown(KeyCode.F6))
            {
                DevRegress.VideoFlash = (DevRegress.VideoFlash + 1) % (DevRegress.FlashSeeds.Length + 1);
                ProbeLog.Line("[录像] F6：回归房" + (DevRegress.VideoFlash > 0
                    ? "换成闪光弹双刀的图（第 " + DevRegress.VideoFlash + " 档，种子 " + DevRegress.FlashSeeds[DevRegress.VideoFlash - 1] + "；左手战斗匕首、右手战斗砍刀、地面一颗闪光弹；下次点回归房生效，优先于 F7、F10、F11）"
                    : "关掉闪光弹双刀"));
                ProbeLog.Flush();
            }
            if (Input.GetKeyDown(KeyCode.F7))
            {
                DevRegress.VideoFight = (DevRegress.VideoFight + 1) % (DevRegress.FightSeeds.Length + 1);
                ProbeLog.Line("[录像] F7：回归房" + (DevRegress.VideoFight > 0
                    ? "换成聪明的战斗的图（第 " + DevRegress.VideoFight + " 档，种子 " + DevRegress.FightSeeds[DevRegress.VideoFight - 1] + (DevRegress.VideoFight == 1 ? "，第 2 回合那一下挥空" : "，第 2 回合那一下打中你") + "；右手左轮、辅助格撬棍；下次点回归房生效，优先于 F10、F11）"
                    : "关掉聪明的战斗"));
                ProbeLog.Flush();
            }
            if (Input.GetKeyDown(KeyCode.F9))
            {
                DevRegress.GoodBox = !DevRegress.GoodBox;
                ProbeLog.Line("[录像] F9：回归房的箱子" + (DevRegress.GoodBox ? "放值钱货（下次点回归房生效）" : "放默认内容"));
                ProbeLog.Flush();
            }
            if (Input.GetKeyDown(KeyCode.F10))
            {
                DevRegress.VideoGun = !DevRegress.VideoGun;
                ProbeLog.Line("[录像] F10：回归房" + (DevRegress.VideoGun ? "换成拖枪开枪的图（右手空、地面一把左轮；下次点回归房生效）" : "用默认图和默认装备"));
                ProbeLog.Flush();
            }
            if (Input.GetKeyDown(KeyCode.F11))
            {
                DevRegress.VideoSneak = !DevRegress.VideoSneak;
                ProbeLog.Line("[录像] F11：回归房" + (DevRegress.VideoSneak ? "换成潜行穿过视野的图（一个站岗的小偷、手上和地面都空；下次点回归房生效）" : "用默认图和默认装备"));
                ProbeLog.Flush();
            }
            if (HidePanelForVideo && NightRunMod.PanelShown) NightRunMod.PanelWindow.root.SetActive(false);
        }
    }











    internal static class DevLayoutExport
    {
        public const string RequestFile = "layout_request.txt";
        public const string OutFile = "layout.txt";
        private const float Poll = 0.25f;
        private const int MaxLines = 6000;

        private static GameObject _go;
        private static float _nextPoll;
        private static string _lastSeq;
        private static int _runs;


        public static void Boot()
        {
            if (!NightRunMod.Dev || _go != null) return;
            _go = new GameObject("nightrun_layout");
            Object.DontDestroyOnLoad(_go);
            _go.AddComponent<LayoutTicker>();
            ProbeLog.Line("[布局] 每帧钩子挂上了，等 " + RequestFile);
        }

        public static void Tick()
        {
            float now = Time.unscaledTime;
            if (now < _nextPoll) return;
            _nextPoll = now + Poll;
            string req = null;
            try
            {
                if (ModHelper.ModDataFileExists(NightRunMod.Id, RequestFile)) req = ModHelper.ReadModDataFileText(NightRunMod.Id, RequestFile);
            }
            catch (System.Exception) { return; }
            if (string.IsNullOrEmpty(req)) return;
            string seq = req.Trim();
            int nl = seq.IndexOfAny(new[] { '\r', '\n' });
            if (nl >= 0) seq = seq.Substring(0, nl).Trim();
            long n;
            if (seq == "" || !long.TryParse(seq, out n) || seq == _lastSeq) return;
            if (_lastSeq != null) ProbeLog.DevWatched = true;

            bool done = false;
            ProbeLog.Try("布局", () => { Run(seq); done = true; });
            if (_failSeq != seq) { _failSeq = seq; _failN = 0; }
            if (done || ++_failN >= 8) _lastSeq = seq;
        }

        private static string _failSeq;
        private static int _failN;



        private struct MarkEntry
        {
            public RectTransform Parent;
            public float X, Y, W, H;
            public string Kind, Name, Extra;
        }

        private static readonly List<MarkEntry> _marks = new List<MarkEntry>();
        private static readonly List<RectTransform> _tipLayers = new List<RectTransform>();





        internal static void Mark(RectTransform parent, float x, float y, float w, float h, string kind, string name, string extra)
        {
            if (!NightRunMod.Dev || parent == null) return;
            _marks.Add(new MarkEntry { Parent = parent, X = x, Y = y, W = w, H = h, Kind = kind, Name = name, Extra = extra });
            if (_marks.Count > 400) _marks.RemoveAll(m => m.Parent == null);
        }

        internal static void ClearMarks(string kind)
        {
            if (!NightRunMod.Dev) return;
            _marks.RemoveAll(m => m.Kind == kind || m.Parent == null);
        }





        internal static void MarkWhole(RectTransform rt, string kind, string name, string extra)
        {
            if (!NightRunMod.Dev || rt == null) return;
            Mark(rt, 0f, 0f, -1f, -1f, kind, name, extra);
        }





        private struct FloatRec { public float T; public string Text; public Rect R; public string Hit; public Rect HitR; }
        private static readonly List<FloatRec> _floats = new List<FloatRec>();


        internal static void NoteFloat(TMP_Text t, float riseUi)
        {
            if (!NightRunMod.Dev || t == null) return;
            ProbeLog.Try("布局：记飘字", () =>
            {
                t.ForceMeshUpdate();
                Bounds bd = t.textBounds;
                if (bd.size.x <= 0f || bd.size.y <= 0f) return;
                RectTransform rt = t.rectTransform;
                Rect a = LocalToScreen(rt, bd.min.x, bd.min.y, bd.max.x, bd.max.y);
                Rect b = LocalToScreen(rt, bd.min.x, bd.min.y + riseUi, bd.max.x, bd.max.y + riseUi);
                Rect u = Rect.MinMaxRect(Mathf.Min(a.xMin, b.xMin), Mathf.Min(a.yMin, b.yMin), Mathf.Max(a.xMax, b.xMax), Mathf.Max(a.yMax, b.yMax));
                var rec = new FloatRec { T = Time.realtimeSinceStartup, Text = Short(t.text, 30), R = u, Hit = null };
                foreach (StatusIcon s in Object.FindObjectsOfType<StatusIcon>())
                {
                    if (s == null || !s.isActiveAndEnabled) continue;
                    Rect ir;
                    if (!Visible((RectTransform)s.transform, out ir)) continue;
                    Rect cut = Intersect(u, ir);
                    if (cut.width > 1f && cut.height > 1f) { rec.Hit = s.X + ":" + s.Y + " " + Short(s.Tip, 20); rec.HitR = ir; break; }
                }
                _floats.Add(rec);
                if (_floats.Count > 30) _floats.RemoveAt(0);
            });
        }


        private static Rect LocalToScreen(RectTransform rt, float x0, float y0, float x1, float y1)
        {
            Camera cam = CamOf(rt);
            Vector2 p0 = RectTransformUtility.WorldToScreenPoint(cam, rt.TransformPoint(new Vector3(x0, y0, 0f)));
            Vector2 p1 = RectTransformUtility.WorldToScreenPoint(cam, rt.TransformPoint(new Vector3(x1, y1, 0f)));
            return FromScreen(Mathf.Min(p0.x, p1.x), Mathf.Min(p0.y, p1.y), Mathf.Max(p0.x, p1.x), Mathf.Max(p0.y, p1.y));
        }

        private static void Floats()
        {
            foreach (FloatRec f in _floats)
            {
                string tt = "t=" + f.T.ToString("0.000", System.Globalization.CultureInfo.InvariantCulture);
                AddExact("float", f.Text, f.R, tt + ";hit=" + (f.Hit != null ? "1" : "0"));
                if (f.Hit != null)
                    AddExact("floathit", f.Text, f.R, tt + ";icon=" + f.Hit + ";iconrect=" + Mathf.RoundToInt(f.HitR.x) + "," + Mathf.RoundToInt(f.HitR.y) + "," + Mathf.RoundToInt(f.HitR.width) + "," + Mathf.RoundToInt(f.HitR.height));
            }
        }




        private static void Area()
        {
            Rect a = WindowArea.ScreenArea();
            AddExact("area", "game", new Rect(a.x, Screen.height - (a.y + a.height), a.width, a.height), "screen=" + Screen.width + "x" + Screen.height);
        }





        private static void TextFit()
        {
            int n = 0;
            foreach (TMP_Text t in Object.FindObjectsOfType<TMP_Text>())
            {
                if (n >= 40) break;
                if (t == null || !t.isActiveAndEnabled || string.IsNullOrEmpty(t.text) || t.color.a < 0.05f) continue;
                if (!OursText(t.transform)) continue;
                RectTransform rt = t.rectTransform;
                Rect box = rt.rect;
                if (box.width < 2f || box.height < 2f) continue;
                Rect vis;
                if (!Visible(rt, out vis)) continue;
                Bounds bd = t.textBounds;
                if (bd.size.x <= 0f || bd.size.y <= 0f) continue;
                const float tol = 2f;
                float l = box.xMin - bd.min.x, r = bd.max.x - box.xMax, d = box.yMin - bd.min.y, u = bd.max.y - box.yMax;
                bool trunc = false;
                try { trunc = t.isTextTruncated; } catch (System.Exception) { }
                if (l <= tol && r <= tol && d <= tol && u <= tol && !trunc) continue;
                Rect sr = LocalToScreen(rt, Mathf.Min(bd.min.x, box.xMin), Mathf.Min(bd.min.y, box.yMin), Mathf.Max(bd.max.x, box.xMax), Mathf.Max(bd.max.y, box.yMax));
                Add("textover", Short(t.text, 30), sr, "left=" + F(l) + ",right=" + F(r) + ",down=" + F(d) + ",up=" + F(u) + ",truncated=" + B(trunc)
                    + ",box=" + F(box.width) + "x" + F(box.height) + ",wrap=" + B(t.enableWordWrapping) + ";" + Where(rt));
                n++;
            }
        }

        private static bool OursText(Transform t)
        {
            for (Transform p = t; p != null; p = p.parent)
                if (p.name.StartsWith("nightrun")) return true;
            return false;
        }


        internal static void NoteTipLayer(RectTransform layer)
        {
            if (!NightRunMod.Dev || layer == null || _tipLayers.Contains(layer)) return;
            _tipLayers.RemoveAll(l => l == null);
            _tipLayers.Add(layer);
        }



        private static readonly List<string> _out = new List<string>();
        private static readonly Dictionary<string, int> _names = new Dictionary<string, int>();
        private static readonly Vector3[] _c = new Vector3[4];
        private static bool _truncated;

        private static void Run(string seq)
        {
            var sw = System.Diagnostics.Stopwatch.StartNew();
            _out.Clear();
            _names.Clear();
            _truncated = false;
            _out.Add("#layout|" + seq + "|" + Screen.width + "|" + Screen.height + "|" + Time.realtimeSinceStartup.ToString("0.000") + "|" + Clean(Summary())

                + "|mouse=" + Mathf.RoundToInt(Input.mousePosition.x) + "," + Mathf.RoundToInt(Screen.height - Input.mousePosition.y));

            ProbeLog.Try("布局：窗口", Windows);
            ProbeLog.Try("布局：格子和物品", PixelElements);
            ProbeLog.Try("布局：战斗", BattleBits);
            ProbeLog.Try("布局：登记的矩形", Marks);
            ProbeLog.Try("布局：按钮", Buttons);
            ProbeLog.Try("布局：提示框", Tooltips);
            ProbeLog.Try("布局：拖动", Dragging);
            ProbeLog.Try("布局：光标下", Hits);
            ProbeLog.Try("布局：画面条", Area);
            ProbeLog.Try("布局：字出框", TextFit);
            ProbeLog.Try("布局：飘字", Floats);
            if (_truncated) _out.Add("#truncated|" + MaxLines);

            int count = _out.Count - 1;
            long ms = sw.ElapsedMilliseconds;
            _out.Add("#end|" + seq + "|" + count + "|" + ms);
            ModHelper.WriteModDataFileText(NightRunMod.Id, OutFile, string.Join("\n", _out.ToArray()) + "\n");
            _runs++;
            ProbeLog.Line("[布局] 第 " + _runs + " 次：" + count + " 条，" + ms + " 毫秒（序号 " + seq + "）");
        }


        internal static string DevConsoleRun(string seq)
        {
            Run(seq);
            return string.Join("\n", _out.ToArray());
        }


        internal static bool DevVisible(RectTransform rt, out Rect topLeft) { return Visible(rt, out topLeft); }
        internal static string DevTextUnder(RectTransform rt) { return TextUnder(rt); }
        internal static string DevPath(Transform t, int up) { return PathOf(t, up); }
        internal static string DevKind(Selectable s) { return SelectableKind(s); }
        internal static string DevStrip(string s) { return Strip(s); }
        internal static string DevWhere(RectTransform rt) { return Where(rt); }

        internal static string Summary()
        {
            var p = new List<string>();
            p.Add("place=" + (RunSession.Active ? "夜行" : "店里"));
            p.Add("loc=" + (RunSession.LocationId ?? "-"));
            p.Add("battle=" + B(BattleView.IsOpen));
            p.Add("fighting=" + B(RunSession.Fighting));
            p.Add("route=" + B(RouteView.IsOpen));
            p.Add("board=" + B(TargetBoard.IsOpen));
            p.Add("summary=" + B(SummaryView.IsOpen));
            p.Add("loot=" + B(LootWindow.IsOpen));
            p.Add("gear=" + B(GearWindow.DevWindow != null && GearWindow.DevWindow.IsVisible()));
            p.Add("menu=" + B(BattleView.DevMenuOpen));
            return string.Join(";", p.ToArray());
        }



        private static void Windows()
        {

            string[] ids =
            {
                BattleView.WindowId, BattleView.InfoWindowId, DevJump.WindowId, DevLoadout.WindowId, DevPanel.PanelId,
                RunSession.RouteId, RunSession.SummaryId, TargetBoard.WindowId
            };
            CustomUIManager mgr = CustomUIManager.Instance;
            foreach (CustomUIWindowFrame f in Object.FindObjectsOfType<CustomUIWindowFrame>())
            {
                if (f == null || !f.isActiveAndEnabled) continue;
                string id = null;
                RectTransform rt = f.transform as RectTransform;
                if (mgr != null)
                    foreach (string k in ids)
                    {
                        CustomUIWindow w = mgr.GetWindow(k);
                        if (w == null || w.root == null) continue;
                        if (w.root == f.gameObject || f.transform.IsChildOf(w.root.transform)) { id = k; if (w.Rect != null) rt = w.Rect; break; }
                    }
                string title = f.titleText != null ? Strip(f.titleText.text).Trim() : "";
                string name = id ?? (title != "" ? title : f.gameObject.name);
                Rect r;
                if (rt == null || !Visible(rt, out r)) continue;
                string label = Add("window", name, r, "custom;title=" + title + ";" + Where(rt));

                Rect tb;
                if (f.dragHandle != null && f.dragHandle.transform is RectTransform && f.dragHandle.transform != rt
                    && Visible((RectTransform)f.dragHandle.transform, out tb) && tb.height < r.height - 1f)
                    AddExact("titlebar", label, tb, "dragHandle");
                else if (f.titleText != null && Visible(f.titleText.rectTransform, out tb))
                    AddExact("titlebar", label, new Rect(r.x, tb.y, r.width, tb.height), "titleText");
            }




            var machineIds = new List<string>(ids) { "nightrun_gunpanel" };
            foreach (string wid in machineIds)
            {
                if (_names.ContainsKey("window|" + Clean(wid))) continue;
                GameObject holder = GameObject.Find(wid);
                Transform design = holder != null ? holder.transform.Find("design") : null;
                if (design == null) continue;
                RectTransform bestRt = null;
                Rect bestR = default(Rect);
                float bestArea = 0f;
                foreach (Transform ch in design)
                {
                    RectTransform crt = ch as RectTransform;
                    Rect cr;
                    if (crt == null || !Visible(crt, out cr)) continue;
                    float area = cr.width * cr.height;
                    if (area > bestArea) { bestArea = area; bestRt = crt; bestR = cr; }
                }
                if (bestRt != null) Add("window", wid, bestR, "machine;" + Where(bestRt));
            }




            PixelWindow tip = OverlayHandler.current != null ? OverlayHandler.current.GetTooltipWindow() : null;
            var seen = new HashSet<PixelWindow>();
            foreach (TreeNodeRender t in Object.FindObjectsOfType<TreeNodeRender>())
            {
                if (t == null || !t.isActiveAndEnabled) continue;
                PixelWindow pw = t.element as PixelWindow;
                if (pw == null || pw.handler != t) continue;
                PixelWindowRow(pw, tip, seen);
            }

            EmporiumEntry e = EmporiumEntry.Instance;
            PixelWindowRow(e != null ? e.afterhourWindow : null, tip, seen);
            PixelWindowRow(GearWindow.DevWindow, tip, seen);
            PixelWindowRow(TrashWindow.Window, tip, seen);
            TrashButtonRow();
            PixelWindowRow(LootWindow.Window, tip, seen);
            PixelWindowRow(CaptureWindow.Window, tip, seen);
            PixelWindowRow(OverflowCrate.DevWindow, tip, seen);

            PixelWindow gunWin = null;
            GameItem gun = null;
            try { gun = GunPanel.FindOpen(out gunWin); } catch (System.Exception) { }
            if (gunWin != null)
            {
                _gunWinName = gun != null ? ItemName(gun) : null;
                PixelWindowRow(gunWin, tip, seen);
                _gunWinName = null;
            }
        }





        private static void TrashButtonRow()
        {
            if (!TrashWindow.Shown) return;
            MachineryButton b = TrashWindow.Button;
            PixelElement el = b;
            RectTransform rt = el != null ? el.rectTransform : null;
            if (rt == null) return;
            Rect r = Intersect(LocalToScreenTL(rt, 0f, 0f, el.widthPixels, el.heightPixels), new Rect(0f, 0f, Screen.width, Screen.height));
            if (r.width <= 0f || r.height <= 0f) return;
            AddExact("button", Strip(b.text).Trim(), r, "type=MachineryButton;usable=" + B(!b.isDisabled));
        }

        private static string _gunWinName;
        private static int _winDiagN;


        private static void PixelWindowRow(PixelWindow pw, PixelWindow tip, HashSet<PixelWindow> seen)
        {
            if (pw == null || pw == tip || seen.Contains(pw)) return;
            bool shown = false;
            try { shown = pw.IsVisible(); } catch (System.Exception) { }
            if (!shown) return;
            RectTransform rt = null;
            try { rt = pw.rectTransform; } catch (System.Exception) { }
            if (rt == null || !rt.gameObject.activeInHierarchy || pw.widthPixels <= 0 || pw.heightPixels <= 0)
            {
                if (_gunWinName != null && _winDiagN++ < 6) ProbeLog.Line("[布局·窗口] 改枪窗口没导出：rt " + (rt == null ? "空" : "active=" + rt.gameObject.activeInHierarchy) + "，像素 " + pw.widthPixels + "x" + pw.heightPixels);
                return;
            }
            Rect full = LocalToScreenTL(rt, 0f, 0f, pw.widthPixels, pw.heightPixels);
            Rect r = Intersect(full, new Rect(0f, 0f, Screen.width, Screen.height));
            if (r.width <= 0f || r.height <= 0f)
            {
                if (_gunWinName != null && _winDiagN++ < 6) ProbeLog.Line("[布局·窗口] 改枪窗口量到屏幕外：" + full + "；" + Where(rt));
                return;
            }
            string title = Strip(pw.titleString ?? "").Trim();
            string name = KnownWindow(pw) ?? (title != "" ? title : (_gunWinName ?? "pixelwindow"));
            seen.Add(pw);

            string label = Add("window", name, r, "pixel;title=" + title + ";canMove=" + B(pw.canMove) + ";titleHeight=" + pw.titleHeight
                + ";pixels=" + pw.widthPixels + "x" + pw.heightPixels + ";full=" + Mathf.RoundToInt(full.x) + "," + Mathf.RoundToInt(full.y) + "," + Mathf.RoundToInt(full.width) + "," + Mathf.RoundToInt(full.height)
                + ";" + Where(rt));
            if (pw.hasTitle && pw.titleHeight > 0)
            {
                Rect tb = Intersect(LocalToScreenTL(rt, 0f, 0f, pw.widthPixels, pw.titleHeight), new Rect(0f, 0f, Screen.width, Screen.height));
                AddExact("titlebar", label, tb, "titleHeight=" + pw.titleHeight);
            }
        }


        private static Rect LocalToScreenTL(RectTransform rt, float x, float y, float w, float h)
        {
            return LocalToScreen(rt, x, -y - h, x + w, -y);
        }

        private static string KnownWindow(PixelWindow pw)
        {
            EmporiumEntry e = EmporiumEntry.Instance;
            if (e != null && pw == e.afterhourWindow) return "afterhour";
            if (pw == GearWindow.DevWindow) return "nightrun_gear";
            if (pw == LootWindow.Window) return "nightrun_loot";
            if (pw == CaptureWindow.Window) return "nightrun_capture";
            return null;
        }



        private static int _diagT, _diagItem, _diagItemHandler, _diagItemClipped, _diagSlot, _diagSlotSkip;

        private static void PixelElements()
        {
            _diagT = _diagItem = _diagItemHandler = _diagItemClipped = _diagSlot = _diagSlotSkip = 0;
            try { PixelElementsCore(); AddLaterSlots(); }
            finally
            {

                ProbeLog.Line("[布局] 原版像素节点 " + _diagT + " 个：物品 " + _diagItem + "（handler 对不上 " + _diagItemHandler + "，被裁掉 " + _diagItemClipped + "），格子 " + _diagSlot + "（跳过 " + _diagSlotSkip + "）");

                if (_diagSlotSkip > 0)
                {
                    var sb = new System.Text.StringBuilder("[布局·种类] ");
                    foreach (var kv in _diagTypes) sb.Append(kv.Key).Append(' ').Append(kv.Value).Append('，');
                    sb.Append(" 格子跳过：").Append(string.Join("；", _diagSlotWhy.ToArray()));
                    string s = sb.ToString();
                    if (s != _diagLast && _diagTypesN++ < 40) { _diagLast = s; ProbeLog.Line(s); }
                }
                _diagTypes.Clear(); _diagSlotWhy.Clear();
            }
        }




        private static RectTransform InnerIfEmpty(RectTransform rt, TreeNodeRender inner, PixelElement el)
        {
            if (rt != null && rt.rect.width > 0f && rt.rect.height > 0f) return rt;
            RectTransform ir = inner != null ? inner.transform as RectTransform : null;
            if (ir == null || ir.rect.width <= 0f || ir.rect.height <= 0f) return rt;
            _ownEl[ir] = el;
            return ir;
        }

        private static int _diagTypesN;
        private static string _diagLast;
        private static readonly Dictionary<string, int> _diagTypes = new Dictionary<string, int>();
        private static readonly List<string> _diagSlotWhy = new List<string>();


        private static readonly Dictionary<Transform, PixelElement> _ownEl = new Dictionary<Transform, PixelElement>();

        private struct SlotLater { public GameSlotInventory Slot; public float X, Y; }
        private static readonly List<SlotLater> _slotLater = new List<SlotLater>();
        private static float _pxScale;


        private static void AddLaterSlots()
        {
            foreach (SlotLater s in _slotLater)
            {
                if (_pxScale <= 0f) { _diagSlotSkip++; if (_diagSlotWhy.Count < 9) _diagSlotWhy.Add((s.Slot.identifier ?? "?") + " 没有比例"); continue; }
                Rect r = new Rect(s.X, s.Y, s.Slot.widthPixels * _pxScale, s.Slot.heightPixels * _pxScale);
                Rect cut = Intersect(r, new Rect(0f, 0f, Screen.width, Screen.height));
                if (cut.width <= 0f || cut.height <= 0f) continue;
                GameItem inside = s.Slot.childItem;
                Add("slot", InvName(s.Slot) ?? SubName(s.Slot), cut, "id=" + (s.Slot.identifier ?? "") + ",item=" + (inside != null ? inside.identifier : "-") + ",px");
            }
        }

        private static void PixelElementsCore()
        {
            _ownEl.Clear();
            _slotLater.Clear();
            _pxScale = 0f;
            foreach (TreeNodeRender t in Object.FindObjectsOfType<TreeNodeRender>())
            {
                if (t == null || !t.isActiveAndEnabled) continue;
                _diagT++;
                PixelElement el = t.element;
                if (el == null) continue;
                string tn = el.GetType().Name;
                int tc; _diagTypes.TryGetValue(tn, out tc); _diagTypes[tn] = tc + 1;
                RectTransform rt = t.transform as RectTransform;
                if (rt == null) continue;


                if (el.handler == t)
                {
                    RectTransform own = null;
                    try { own = el.rectTransform; } catch (System.Exception) { }
                    if (own != null && own.rect.width > 0f && own.rect.height > 0f) { rt = own; _ownEl[own] = el; }
                }

                GameItemElement item = el as GameItemElement;
                if (item != null)
                {
                    _diagItem++;
                    if (item.handler != t) { _diagItemHandler++; continue; }
                    Rect r;
                    string clipNote = "";
                    if (!Visible(rt, out r))
                    {


                        _diagItemClipped++; DiagClip(item, rt);
                        Rect fullR; ScreenRect(rt, out fullR);
                        r = Intersect(fullR, new Rect(0f, 0f, Screen.width, Screen.height));
                        if (r.width <= 0f || r.height <= 0f) continue;
                        clipNote = ",noclip";
                    }
                    int w = 0, h = 0;
                    try { if (item.shape != null) { w = item.shape.width; h = item.shape.height; } } catch (System.Exception) { }




                    if (Turned(rt))
                    {
                        r = new Rect(r.x, r.y, r.height, r.width);
                        int tmp = w; w = h; h = tmp;
                    }

                    if (LootWindow.DevIsCovered(item) || CaptureWindow.DevIsCovered(item)) clipNote += ",covered";
                    Add("item", ItemName(item), r, item.identifier + "," + ItemWhere(item) + "," + w + "x" + h + "," + item.unitCount + clipNote);
                    continue;
                }

                GameGridInventory grid = el as GameGridInventory;
                if (grid != null)
                {
                    if (grid.handler != t) continue;
                    rt = InnerIfEmpty(rt, grid.inner, el);
                    Rect full, vis;
                    ScreenRect(rt, out full);
                    if (!Visible(rt, out vis) && Intersect(full, new Rect(0f, 0f, Screen.width, Screen.height)).width <= 0f)
                    {
                        _diagSlotSkip++; if (_diagSlotWhy.Count < 12) _diagSlotWhy.Add("网格 " + (grid.identifier ?? "?") + " 矩形 " + full + " 像素 " + grid.widthPixels + "x" + grid.heightPixels);
                        continue;
                    }
                    int cols = 0, rows = 0;
                    if (grid.inventoryShape != null) { cols = grid.inventoryShape.width; rows = grid.inventoryShape.height; }
                    float cw = cols > 0 ? full.width / cols : 0f, ch = rows > 0 ? full.height / rows : 0f;
                    if (grid.widthPixels > 0 && full.width > 0f) _pxScale = full.width / grid.widthPixels;

                    AddExact("grid", GridName(grid), full, cols + "," + rows + "," + F(cw) + "," + F(ch) + ",id=" + (grid.identifier ?? ""));
                    continue;
                }

                GameGridScrollableInventory sgrid = el as GameGridScrollableInventory;
                if (sgrid != null)
                {
                    if (sgrid.handler != t) continue;
                    Rect r;
                    if (!Visible(rt, out r)) continue;
                    Add("scrollgrid", InvName(sgrid) ?? (sgrid.identifier ?? "scrollgrid"), r, "visibleRows=" + sgrid.GetVisibleHeight() + ",scroll=" + F(sgrid.GetScroll()));
                    continue;
                }

                GameSlotInventory slot = el as GameSlotInventory;
                if (slot != null)
                {
                    _diagSlot++;
                    Rect r;
                    if (slot.handler != t || slot.isHidden) { _diagSlotSkip++; if (_diagSlotWhy.Count < 9) _diagSlotWhy.Add((slot.identifier ?? "?") + (slot.handler != t ? " handler对不上" : " isHidden")); continue; }
                    rt = InnerIfEmpty(rt, slot.inner, el);
                    string slotNote = "";
                    if (!Visible(rt, out r))
                    {
                        Rect fullR; ScreenRect(rt, out fullR);
                        r = Intersect(fullR, new Rect(0f, 0f, Screen.width, Screen.height));
                        if (r.width <= 0f || r.height <= 0f)
                        {


                            if (slot.widthPixels > 0 && slot.heightPixels > 0) { _slotLater.Add(new SlotLater { Slot = slot, X = fullR.x, Y = fullR.y }); continue; }
                            _diagSlotSkip++; if (_diagSlotWhy.Count < 9) _diagSlotWhy.Add((slot.identifier ?? "?") + " 矩形 " + fullR); continue;
                        }
                        slotNote = ",noclip";
                    }
                    GameItem inside = slot.childItem;
                    Add("slot", InvName(slot) ?? SubName(slot), r, "id=" + (slot.identifier ?? "") + ",item=" + (inside != null ? inside.identifier : "-") + slotNote);
                    continue;
                }

                SelectableElement se = el as SelectableElement;
                if (se != null)
                {
                    if (se.handler != t || se.isHidden) continue;
                    Rect r;
                    if (TrashWindow.IsButton(se)) continue;
                    if (!Visible(rt, out r)) continue;
                    MachineryButton mb = se as MachineryButton;
                    string name = mb != null && mb.hasText ? Strip(mb.text).Trim() : "";
                    if (name == "" && mb != null && !string.IsNullOrEmpty(mb.description)) name = Strip(mb.description).Trim();
                    if (name == "") name = TextUnder(rt);
                    if (name == "") name = rt.gameObject.name;
                    Add("button", name, r, "type=" + (mb != null ? "MachineryButton" : "SelectableElement") + ";usable=" + B(!se.isDisabled) + ";" + Where(rt));
                }
            }
        }


        private static void Hits()
        {
            EventSystem es = EventSystem.current;
            if (es == null) return;
            var res = new List<RaycastResult>();
            es.RaycastAll(new PointerEventData(es) { position = Input.mousePosition }, res);
            for (int i = 0; i < res.Count && i < 5; i++)
            {
                GameObject go = res[i].gameObject;
                if (go == null) continue;
                string desc = DescribeHit(go);
                RectTransform rt = go.transform as RectTransform;
                Rect r = new Rect(Screen.width * 0f, 0f, 1f, 1f);
                if (rt != null) { ScreenRect(rt, out r); r = Intersect(r, new Rect(0f, 0f, Screen.width, Screen.height)); }
                if (r.width <= 0f || r.height <= 0f) r = new Rect(Mathf.Round(Input.mousePosition.x), Mathf.Round(Screen.height - Input.mousePosition.y), 1f, 1f);
                AddExact("hit", "#" + (i + 1), r, desc);
            }
        }

        private static string DescribeHit(GameObject go)
        {
            string path = PathOf(go.transform, 2);
            PixelElement found = null;
            for (Transform p = go.transform; p != null && found == null; p = p.parent)
            {
                PixelElement own;
                if (_ownEl.TryGetValue(p, out own) && own != null) found = own;
            }
            TreeNodeRender t = go.GetComponentInParent<TreeNodeRender>();
            if (found == null && t != null) found = t.element;
            if (found != null)
            {
                PixelElement el = found;
                GameItemElement ie = el as GameItemElement;
                if (ie != null) return "item:" + ie.identifier + ":" + ItemName(ie) + ":" + ItemWhere(ie);
                GameSlotInventory sl = el as GameSlotInventory;
                if (sl != null) return "slot:" + (InvName(sl) ?? SubName(sl));
                GameGridInventory gr = el as GameGridInventory;
                if (gr != null) return "grid:" + GridName(gr);
                MachineryButton mb = el as MachineryButton;
                if (mb != null) return "button:" + (mb.hasText ? Strip(mb.text).Trim() : (mb.description != null ? Strip(mb.description).Trim() : "")) + ":" + el.GetType().Name;
                return "pixel:" + el.GetType().Name + ":" + path;
            }
            string label = TextUnder(go.transform as RectTransform ?? go.GetComponentInParent<RectTransform>());
            return "ui:" + (label != "" ? label + ":" : "") + path;
        }

        private static int _diagClipN;

        private static void DiagClip(GameItemElement item, RectTransform rt)
        {
            if (_diagClipN++ >= 6) return;
            Rect full; ScreenRect(rt, out full);
            var sb = new System.Text.StringBuilder("[布局·裁剪] " + item.identifier + " 自己 " + full + " scr=" + Screen.width + "x" + Screen.height + " active=" + rt.gameObject.activeInHierarchy);
            foreach (RectMask2D m in rt.GetComponentsInParent<RectMask2D>())
            {
                Rect mr; ScreenRect(m.rectTransform, out mr);
                sb.Append(" | RM2D " + m.name + " en=" + m.isActiveAndEnabled + " " + mr);
            }
            foreach (Mask m in rt.GetComponentsInParent<Mask>())
            {
                Rect mr; ScreenRect(m.rectTransform, out mr);
                sb.Append(" | Mask " + m.name + " en=" + m.isActiveAndEnabled + " " + mr);
            }
            ProbeLog.Line(sb.ToString());
        }

        internal static string ItemName(GameItem it)
        {
            string s = null;
            try { s = it.GetDisplayName(false); } catch (System.Exception) { }
            if (string.IsNullOrEmpty(s)) s = it.name;
            if (string.IsNullOrEmpty(s)) s = it.identifier;
            return Strip(s ?? "item").Trim();
        }


        internal static string ItemWhere(GameItem it)
        {
            GameInventory inv = it.parentInventory;
            for (int depth = 0; inv != null && depth < 8; depth++)
            {
                string k = InvName(inv);
                if (k != null) return depth == 0 ? k : k + ".in" + (depth > 1 ? depth.ToString() : "");
                GameItem p = inv.GetParentItem();
                if (p == null) return "inv:" + (inv.identifier ?? "?");
                inv = p.parentInventory;
            }
            return inv == null ? "none" : "deep";
        }

        private static string InvName(GameInventory inv)
        {
            if (inv == null) return null;
            EmporiumEntry e = EmporiumEntry.Instance;
            if (e != null)
            {
                if (inv == e.afterhourInventory) return "ground";
                if (inv == e.afterhourPocketSlotInvBackpack) return "backpack";
                if (inv == e.afterhourPocketSlotInvLeft) return "pocket.left";
                if (inv == e.afterhourPocketSlotInvRight) return "pocket.right";

                if (inv == e.invElement) return "inventory";
                if (inv == e.backInvinvElement) return "backInv";
                if (inv == e.showcaseElement) return "showcase";
            }
            if (inv == OverflowCrate.Inner()) return "overflow";
            for (int i = 0; i < GearWindow.DevSlotCount; i++)
                if (inv == GearWindow.DevSlot(i)) return GearSlotName(i);
            if (TrashWindow.Slot != null && inv == TrashWindow.Slot) return "trash";
            if (inv == LootWindow.DevGrid) return "loot";
            if (inv == CaptureWindow.DevGrid) return "capture";
            return null;
        }

        private static string GearSlotName(int i)
        {
            if (i == 0) return "gear.left";
            if (i == 1) return "gear.right";
            if (i >= GearWindow.FirstArmorSlot && i < GearWindow.FirstUtilitySlot) return "gear.armor" + (i - GearWindow.FirstArmorSlot + 1);
            return "gear.util" + (i - GearWindow.FirstUtilitySlot + 1);
        }

        private static string GridName(GameGridInventory g)
        {
            string k = InvName(g);
            if (k != null) return k;
            return SubName(g);
        }


        private static string SubName(GameInventory inv)
        {
            GameItem p = inv.GetParentItem();
            if (p != null) return ItemWhere(p) + ".in:" + p.identifier;
            return string.IsNullOrEmpty(inv.identifier) ? (inv is GameSlotInventory ? "slot" : "grid") : inv.identifier;
        }



        private static void BattleBits()
        {
            Battle b = RunSession.Current;
            if (b == null || !BattleView.IsOpen) return;
            BattleCell[] cells = Object.FindObjectsOfType<BattleCell>();
            if (cells.Length == 0) return;
            var at = new Dictionary<long, BattleCell>();
            BattleCell first = null;
            foreach (BattleCell c in cells)
            {
                if (c == null || !c.isActiveAndEnabled) continue;
                at[Key(c.X, c.Y)] = c;
                if (first == null) first = c;
            }
            if (first == null) return;
            RectTransform frt = (RectTransform)first.transform;
            Rect r0;
            ScreenRect(frt, out r0);
            float cw = r0.width, ch = r0.height;
            float x0 = r0.x - first.X * cw, y0 = r0.y - first.Y * ch;

            Rect view = new Rect(0f, 0f, Screen.width, Screen.height);
            RectMask2D mask = frt.GetComponentInParent<RectMask2D>();
            if (mask != null) { Rect mr; ScreenRect(mask.rectTransform, out mr); view = Intersect(view, mr); }
            int leftCol = cw > 0f ? Mathf.FloorToInt((view.x - x0) / cw) : 0, topRow = ch > 0f ? Mathf.FloorToInt((view.y - y0) / ch) : 0;
            AddExact("battlegrid", RunSession.LocationId ?? "battle", view,
                b.Grid.W + "," + b.Grid.H + "," + F(cw) + "," + F(ch) + "," + leftCol + "," + topRow + "," + F(x0) + "," + F(y0));

            AddExact("battlestate", "battle", view, BattleView.DevStateLine);

            foreach (Unit u in b.Units)
            {
                if (u == null) continue;
                BattleCell c;
                if (!at.TryGetValue(Key(u.Pos.X, u.Pos.Y), out c)) continue;
                Rect r;
                if (!Visible((RectTransform)c.transform, out r)) continue;
                string side = u.IsAlly ? "player" : u.Pest ? "pest" : u.Mood.ToString();
                bool seen = u.IsAlly || (b.Player != null && b.CanSee(b.Player.Pos, u.Pos));
                AddExact("unit", (u.IsAlly ? "player" : (u.Kind ?? "unit")) + "#" + u.Id, r,
                    side + "," + u.Pos.X + ":" + u.Pos.Y + "," + B(seen) + ",hp=" + u.Hp + "/" + u.MaxHp + ",down=" + B(u.Down));
            }
            foreach (Container k in b.Containers)
            {
                if (k == null) continue;
                BattleCell c;
                Rect r;
                if (!at.TryGetValue(Key(k.Pos.X, k.Pos.Y), out c) || !Visible((RectTransform)c.transform, out r)) continue;
                AddExact("box", "box#" + k.Id, r, k.Pos.X + ":" + k.Pos.Y + ",searched=" + B(k.Searched) + ",marked=" + B(k.Marked) + ",emptied=" + B(k.Emptied));
            }
            foreach (Door d in b.Doors)
            {
                if (d == null) continue;
                BattleCell c;
                Rect r;
                if (!at.TryGetValue(Key(d.Pos.X, d.Pos.Y), out c) || !Visible((RectTransform)c.transform, out r)) continue;
                AddExact("door", "door#" + d.Id, r, d.Pos.X + ":" + d.Pos.Y + ",open=" + B(d.Open) + ",locked=" + B(d.Locked));
            }

            foreach (StatusIcon s in Object.FindObjectsOfType<StatusIcon>())
            {
                if (s == null || !s.isActiveAndEnabled) continue;
                Rect r;
                if (!Visible((RectTransform)s.transform, out r)) continue;
                Add("headicon", Short(s.Tip, 20), r, s.X + ":" + s.Y + "," + Short(s.Tip, 40));
            }
        }

        private static long Key(int x, int y) { return ((long)x << 32) ^ (uint)y; }



        private static void Marks()
        {
            foreach (MarkEntry m in _marks)
            {
                if (m.Parent == null || !m.Parent.gameObject.activeInHierarchy) continue;
                if (m.W < 0f)
                {
                    Rect wr;
                    if (Visible(m.Parent, out wr)) Add(m.Kind, m.Name ?? m.Kind, wr, m.Extra ?? "");
                    continue;
                }
                Rect pr = m.Parent.rect;
                Vector3 a = m.Parent.TransformPoint(new Vector3(pr.xMin + m.X, pr.yMax - m.Y, 0f));
                Vector3 b = m.Parent.TransformPoint(new Vector3(pr.xMin + m.X + m.W, pr.yMax - m.Y - m.H, 0f));
                Camera cam = CamOf(m.Parent);
                Vector2 sa = RectTransformUtility.WorldToScreenPoint(cam, a), sb = RectTransformUtility.WorldToScreenPoint(cam, b);
                Rect r = FromScreen(Mathf.Min(sa.x, sb.x), Mathf.Min(sa.y, sb.y), Mathf.Max(sa.x, sb.x), Mathf.Max(sa.y, sb.y));
                r = Clip(m.Parent, r);
                Add(m.Kind, m.Name ?? m.Kind, r, m.Extra ?? "");
            }
        }



        private static void Buttons()
        {
            foreach (Selectable s in Object.FindObjectsOfType<Selectable>())
            {
                if (s == null || !s.IsActive() || !s.IsInteractable()) continue;
                RectTransform rt = s.transform as RectTransform;
                Rect r;
                if (rt == null || !Visible(rt, out r)) continue;
                string name = TextUnder(rt);
                if (name == "") name = s.gameObject.name;
                Add("button", name, r, "type=" + SelectableKind(s) + ";usable=1;" + Where(rt));
            }
            foreach (UiButton u in Object.FindObjectsOfType<UiButton>())
            {
                if (u == null || !u.isActiveAndEnabled) continue;
                RectTransform rt = u.transform as RectTransform;
                Rect r;
                if (rt == null || !Visible(rt, out r)) continue;
                string name = u.Label != null ? Strip(u.Label.text).Trim() : "";
                if (name == "" && !string.IsNullOrEmpty(u.DevName)) name = Strip(u.DevName).Trim();
                if (name == "" && u.Icon != null && u.Icon.sprite != null) name = "icon:" + u.Icon.sprite.name;
                if (name == "") name = PathOf(rt, 2);
                Add("button", name, r, "type=UiButton;usable=" + B(u.Usable) + ";primary=" + B(u.Primary) + ";" + Where(rt));
            }
            foreach (ChipHover c in Object.FindObjectsOfType<ChipHover>())
            {
                if (c == null || !c.isActiveAndEnabled) continue;
                RectTransform rt = c.transform as RectTransform;
                Rect r;
                if (rt == null || !Visible(rt, out r)) continue;
                Add("chip", Strip(c.Name ?? "chip").Trim(), r, Short(c.Tip, 40));
            }

            foreach (MonoBehaviour mb in Object.FindObjectsOfType<MonoBehaviour>())
            {
                if (mb == null || !mb.isActiveAndEnabled) continue;
                if (!(mb is IPointerClickHandler) && !(mb is IPointerDownHandler)) continue;
                if (mb is TreeNodeRender || mb is UiButton || mb is BattleCell || mb is StatusIcon || mb is ChipHover || mb is CardClick
                    || mb is Selectable || mb is UIDragHandler || mb is CustomUIDragForwarder) continue;
                RectTransform rt = mb.transform as RectTransform;
                Rect r;
                if (rt == null || !Visible(rt, out r)) continue;
                string name, kind;
                if (mb is ClickCatcher) { name = "menu_outside"; kind = "ClickCatcher"; }
                else if (mb is SpriteButton) { name = "route_hit"; kind = "SpriteButton"; }
                else { name = TextUnder(rt); if (name == "") name = mb.gameObject.name; kind = "other"; }
                Add("button", name, r, "type=" + kind + ";usable=1;" + Where(rt));
            }


            foreach (Selectable s in Object.FindObjectsOfType<Selectable>())
            {
                if (s == null || !s.IsActive() || s.IsInteractable()) continue;
                RectTransform rt = s.transform as RectTransform;
                Rect r;
                if (rt == null || !Visible(rt, out r)) continue;
                string name = TextUnder(rt);
                if (name == "") name = s.gameObject.name;
                Add("button", name, r, "type=" + SelectableKind(s) + ";usable=0;" + Where(rt));
            }
        }


        private static string SelectableKind(Selectable s)
        {
            if (s is Button) return "Button";
            if (s is Toggle) return "Toggle";
            if (s is Slider) return "Slider";
            if (s is Scrollbar) return "Scrollbar";
            if (s is TMP_Dropdown || s is Dropdown) return "Dropdown";
            if (s is TMP_InputField || s is InputField) return "InputField";
            return "Selectable";
        }



        private static void Tooltips()
        {
            bool orig = false;
            PixelWindow w = OverlayHandler.current != null ? OverlayHandler.current.GetTooltipWindow() : null;
            if (w != null && w.IsVisible() && w.handler != null)
            {
                RectTransform rt = w.handler.rectTransform;
                Rect r = default(Rect);
                bool got = rt != null && Visible(rt, out r);

                if (!got && w.rectTransform != null && w.widthPixels > 0 && w.heightPixels > 0)
                {
                    r = Intersect(LocalToScreenTL(w.rectTransform, 0f, 0f, w.widthPixels, w.heightPixels), new Rect(0f, 0f, Screen.width, Screen.height));
                    got = r.width > 0f && r.height > 0f;
                }
                if (got)
                {

                    string words = AllText(rt != null && rt.GetComponentInChildren<TMP_Text>() != null ? rt : w.rectTransform).Replace("\u2588", "").Trim();
                    AddExact("tooltip", "original", r, Short(words, 40));
                    orig = true;
                }
            }
            if (!orig) _out.Add("tooltip|original|0|0|0|0|closed");

            bool ours = false;
            foreach (RectTransform layer in _tipLayers)
            {
                if (layer == null || !layer.gameObject.activeInHierarchy || layer.childCount < 6) continue;

                Transform last = layer.GetChild(layer.childCount - 1);
                TMP_Text text = last.GetComponent<TMP_Text>();
                Transform boxT = layer.GetChild(layer.childCount - 6);
                if (text == null || boxT.GetComponent<Image>() == null) continue;
                Rect r;
                if (!Visible((RectTransform)boxT, out r)) continue;
                AddExact("tooltip", "nightrun", r, Short(text.text, 40) + ";layer=" + layer.name);
                ours = true;
            }


            if (!ours && !_names.ContainsKey("tooltip|nightrun")) _out.Add("tooltip|nightrun|0|0|0|0|closed");
        }

        private static void Dragging()
        {
            ItemMouseDragHandler d = ItemMouseDragHandler.current;
            if (d == null || !d.IsDraggingItem) return;
            GameItem it = d.GetCurrentItem();
            GameItemElement el = it as GameItemElement;
            if (el == null || el.rectTransform == null) { if (it != null) _out.Add("dragging|" + Clean(ItemName(it)) + "|0|0|0|0|" + Clean(it.identifier) + ",norect"); return; }
            Rect r;
            ScreenRect(el.rectTransform, out r);
            r = Intersect(r, new Rect(0f, 0f, Screen.width, Screen.height));
            AddExact("dragging", ItemName(it), r, it.identifier);
        }





        private static bool Turned(RectTransform rt)
        {
            float baseZ = rt.eulerAngles.z;
            foreach (RectTransform c in rt.GetComponentsInChildren<RectTransform>())
            {
                if (c == rt || !c.gameObject.activeInHierarchy) continue;
                float d = Mathf.Abs(Mathf.DeltaAngle(c.eulerAngles.z, baseZ));
                if (Mathf.Abs(d - 90f) < 1f) return true;
            }
            return false;
        }

        private static void ScreenRect(RectTransform rt, out Rect r)
        {
            rt.GetWorldCorners(_c);
            Camera cam = CamOf(rt);
            float xMin = float.MaxValue, xMax = float.MinValue, yMin = float.MaxValue, yMax = float.MinValue;
            for (int i = 0; i < 4; i++)
            {
                Vector2 p = RectTransformUtility.WorldToScreenPoint(cam, _c[i]);
                xMin = Mathf.Min(xMin, p.x); xMax = Mathf.Max(xMax, p.x);
                yMin = Mathf.Min(yMin, p.y); yMax = Mathf.Max(yMax, p.y);
            }
            r = FromScreen(xMin, yMin, xMax, yMax);
        }


        private static Rect FromScreen(float xMin, float yMin, float xMax, float yMax)
        {
            return new Rect(xMin, Screen.height - yMax, xMax - xMin, yMax - yMin);
        }


        private static Camera CamOf(RectTransform r)
        {
            Canvas c = r.GetComponentInParent<Canvas>();
            if (c == null) return null;
            Canvas root = c.rootCanvas;
            return root.renderMode == RenderMode.ScreenSpaceOverlay ? null : root.worldCamera;
        }


        private static bool Visible(RectTransform rt, out Rect r)
        {
            r = default(Rect);
            if (rt == null || !rt.gameObject.activeInHierarchy) return false;
            Rect full;
            ScreenRect(rt, out full);
            r = Clip(rt, full);
            return r.width > 0f && r.height > 0f;
        }

        private static Rect Clip(RectTransform rt, Rect r)
        {
            foreach (RectMask2D m in rt.GetComponentsInParent<RectMask2D>())
            {
                if (m == null || !m.isActiveAndEnabled || m.transform == rt) continue;
                Rect mr;
                ScreenRect(m.rectTransform, out mr);
                r = Intersect(r, mr);
            }
            foreach (Mask m in rt.GetComponentsInParent<Mask>())
            {
                if (m == null || !m.isActiveAndEnabled || m.transform == rt) continue;
                Rect mr;
                ScreenRect(m.rectTransform, out mr);
                r = Intersect(r, mr);
            }
            return Intersect(r, new Rect(0f, 0f, Screen.width, Screen.height));
        }

        private static Rect Intersect(Rect a, Rect b)
        {
            float x0 = Mathf.Max(a.xMin, b.xMin), y0 = Mathf.Max(a.yMin, b.yMin);
            float x1 = Mathf.Min(a.xMax, b.xMax), y1 = Mathf.Min(a.yMax, b.yMax);
            return x1 > x0 && y1 > y0 ? Rect.MinMaxRect(x0, y0, x1, y1) : new Rect(x0, y0, 0f, 0f);
        }




        private static string Add(string kind, string name, Rect r, string extra)
        {
            name = Clean(string.IsNullOrEmpty(name) ? kind : name);
            string key = kind + "|" + name;
            int n;
            _names.TryGetValue(key, out n);
            n++;
            _names[key] = n;
            string label = n == 1 ? name : name + "#" + n;
            Emit(kind, label, r, extra);
            return label;
        }


        private static void AddExact(string kind, string name, Rect r, string extra)
        {
            Emit(kind, Clean(string.IsNullOrEmpty(name) ? kind : name), r, extra);
        }

        private static void Emit(string kind, string label, Rect r, string extra)
        {
            if (r.width <= 0f || r.height <= 0f) return;
            if (_out.Count >= MaxLines) { _truncated = true; return; }
            _out.Add(kind + "|" + label + "|" + Mathf.RoundToInt(r.x) + "|" + Mathf.RoundToInt(r.y) + "|" + Mathf.RoundToInt(r.width) + "|" + Mathf.RoundToInt(r.height) + "|" + Clean(extra ?? ""));
        }



        private static string B(bool v) { return v ? "1" : "0"; }

        private static string F(float v) { return v.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture); }


        private static string Clean(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            return s.Replace('|', ' ').Replace('\r', ' ').Replace('\n', ' ').Replace('\t', ' ');
        }


        private static string Strip(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            return System.Text.RegularExpressions.Regex.Replace(s, "<[^>]*>", "");
        }

        private static string Short(string s, int max)
        {
            s = Clean(Strip(s ?? "")).Trim();
            return s.Length > max ? s.Substring(0, max) : s;
        }


        private static string TextUnder(RectTransform rt)
        {
            if (rt == null) return "";
            TMP_Text t = rt.GetComponentInChildren<TMP_Text>();
            if (t != null && !string.IsNullOrEmpty(t.text)) return Short(t.text, 40);
            Text u = rt.GetComponentInChildren<Text>();
            if (u != null && !string.IsNullOrEmpty(u.text)) return Short(u.text, 40);
            return "";
        }


        private static string AllText(RectTransform rt)
        {
            var parts = new List<string>();
            foreach (TMP_Text t in rt.GetComponentsInChildren<TMP_Text>()) if (t != null && !string.IsNullOrEmpty(t.text)) parts.Add(t.text);
            foreach (Text t in rt.GetComponentsInChildren<Text>()) if (t != null && !string.IsNullOrEmpty(t.text)) parts.Add(t.text);
            return string.Join(" ", parts.ToArray());
        }


        private static string Where(RectTransform rt)
        {
            Canvas c = rt.GetComponentInParent<Canvas>();
            string canvas = c != null ? c.rootCanvas.name + ":" + c.rootCanvas.sortingOrder + (c != c.rootCanvas ? "/" + c.name + ":" + c.sortingOrder : "") : "-";
            return "canvas=" + canvas + ";path=" + PathOf(rt, 3);
        }

        private static string PathOf(Transform t, int up)
        {
            var names = new List<string>();
            for (int i = 0; t != null && i <= up; i++, t = t.parent) names.Insert(0, t.name);
            return string.Join("/", names.ToArray());
        }
    }
}
#endif
