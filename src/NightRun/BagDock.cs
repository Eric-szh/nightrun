using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using NightRun.Rules;

namespace NightRun
{























    internal static class BagDock
    {
        internal enum Mode { Collapsed, Open, Pinned }


        public const string OptionFile = "options.txt";
        private const string CollapseKey = "collapse_bag";


        internal static readonly string[] KnownBagMods =
        {
            "local.container.window.scale",
            "eotn_container_window_resize",
            "probablystolen.bigger_inventory",
            "mytools.storage_side_by_side",
            "afterhour_ground_drag",
            "auto_storage",
            "chiqingsan.SmartInventoryArrange",
            "duoji_sort_loadout",
            "eotn_scavenger_skills",
        };

        private static bool _setting = true;
        private static bool _night;
        private static bool _fallback;
        private static string _fallbackWhy = "";
        private static bool _manualOpen;
        private static bool _sumCollapsed;
        private static bool _sumAuto;
        private static bool _sumDecided;
        private static readonly HashSet<string> _holds = new HashSet<string>();
        private static readonly Dictionary<string, bool> _req = new Dictionary<string, bool>();
        private static bool? _lastReserve;
        private static bool? _lastButton;
        private static int _verifyToken;
        private static string _lastSync = "";

        public static bool Setting { get { return _setting; } }




        public static bool Night
        {
            get
            {
                if (!_night) return false;
                bool outside = false;
                try { outside = ModHelper.IsOutsideStore(); } catch (Exception) { }
                return outside;
            }
        }
        public static bool FellBack { get { return _fallback; } }
        internal static string DevFallbackWhy { get { return _fallbackWhy; } }


        public static Mode Current
        {
            get
            {
                if (!Night || !_setting || _fallback) return Mode.Pinned;
                if (SummaryView.IsOpen) return _sumCollapsed ? Mode.Collapsed : Mode.Pinned;
                return _manualOpen || _holds.Count > 0 ? Mode.Open : Mode.Collapsed;
            }
        }





        public static bool Reserving { get { return Current == Mode.Pinned && !Split; } }


        public static bool ButtonShown { get { return Night && (Current != Mode.Pinned || SummaryButton); } }


        public static bool SummaryButton { get { return Night && _setting && !_fallback && SummaryView.IsOpen; } }


        internal static bool SummaryDecided { get { return _sumDecided; } }


        internal static void SummaryMarkDecided() { _sumDecided = true; }


        internal static bool SummaryAutoCollapse()
        {
            if (!SummaryButton || _sumCollapsed) return false;
            _sumCollapsed = true; _sumAuto = true; _sumDecided = true;
            ProbeLog.Line("[背包] 结算窗口常驻放不下，一开始就收起背包");
            Sync("结算窗口放不下");
            return true;
        }


        internal static void SummaryClosed() { _sumCollapsed = false; _sumAuto = false; _sumDecided = false; }


#if !NR_RELEASE
        internal static bool DevSummaryNoFit;
        internal static bool SummaryNoFit { get { return DevSummaryNoFit; } }
#else
        internal static bool SummaryNoFit { get { return false; } }
#endif


        internal static PixelWindow Bag { get { return EmporiumEntry.Instance != null ? EmporiumEntry.Instance.afterhourWindow : null; } }





        internal static bool HiddenByOthers(PixelWindow bag)
        {
            if (bag == null) return false;
            try
            {
                RectTransform rt = bag.rectTransform;
                if (rt == null) return false;
                return !bag.IsVisible() || !rt.gameObject.activeInHierarchy;
            }
            catch (Exception) { return false; }
        }

        private static PixelWindow _splitBag, _splitPocket;
        private static GameSlotInventory _splitSlot;








        internal static PixelWindow SplitPocket
        {
            get
            {
                PixelWindow bag = Bag;
                if (bag == null) return null;
#if !NR_RELEASE
                if (DevSplit != null) return DevSplit.rectTransform != null ? DevSplit : null;
#endif
                EmporiumEntry e = EmporiumEntry.Instance;
                GameSlotInventory slot = e != null ? (e.afterhourPocketSlotInvBackpack ?? e.afterhourPocketSlotInvLeft) : null;
                if (slot == null) return null;
                if (!ReferenceEquals(bag, _splitBag) || !ReferenceEquals(slot, _splitSlot))
                {
                    _splitBag = bag; _splitSlot = slot; _splitPocket = null;
                    try
                    {
                        TreeNodeRender h = slot.handler;
                        PixelWindow w = h != null ? h.FindParentWindow() : null;
                        if (w != null && !ReferenceEquals(w, bag)) _splitPocket = w;
                    }
                    catch (Exception ex) { ProbeLog.Line("[背包] 找口袋所在的窗口出错：" + ex.GetType().Name + ": " + ex.Message); }
                    string splitLine = "[背包] 外出窗口" + (_splitPocket != null ? "被别的 mod 拆开了：口袋、背包槽在另一个窗口（" + _splitPocket.widthPixels + "×" + _splitPocket.heightPixels + "），地面窗口 " + bag.widthPixels + "×" + bag.heightPixels : "没拆开（口袋、背包槽在外出窗口里）");
                    if (LogDedupe.Changed("背包拆没拆开", splitLine)) ProbeLog.Line(splitLine);
                }
                return _splitPocket != null && _splitPocket.rectTransform != null ? _splitPocket : null;
            }
        }


        internal static bool Split { get { return SplitPocket != null; } }





        internal static float SplitRightOf(float top, float bottom)
        {
            float right = 0f;
            foreach (PixelWindow w in new[] { Bag, SplitPocket })
            {
                RectTransform rt = w != null ? w.rectTransform : null;
                if (rt == null || !w.IsVisible() || !rt.gameObject.activeInHierarchy) continue;
                float wt = rt.anchoredPosition.y, wb = wt - w.heightPixels * rt.localScale.y;
                if (wb >= top || wt <= bottom) continue;
                right = Mathf.Max(right, rt.anchoredPosition.x + w.widthPixels * rt.localScale.x);
            }
            return right;
        }


        internal static string DevSplitLine()
        {
            PixelWindow p = SplitPocket, b = Bag;
            if (p == null || b == null) return "没拆开";
            return "拆开：地面窗口 " + WinLine(b) + "；口袋窗口 " + WinLine(p);
        }

        private static string WinLine(PixelWindow w)
        {
            RectTransform rt = w.rectTransform;
            return (w.IsVisible() ? "显示" : "藏着") + " " + (rt != null ? rt.anchoredPosition.ToString() : "?") + " " + w.widthPixels + "×" + w.heightPixels;
        }

#if !NR_RELEASE

        internal static PixelWindow DevSplit;
#endif







        internal static bool PinnedBag(out PixelWindow bag)
        {
            bag = null;
            if (!Reserving) return false;
            PixelWindow b = Bag;
            RectTransform rt = b != null ? b.rectTransform : null;
            if (rt == null || rt.anchoredPosition == Vector2.zero) return false;
            bag = b;
            return true;
        }




        internal static bool ShownBag(out PixelWindow bag)
        {
            bag = null;
            if (Current == Mode.Collapsed) return false;
            PixelWindow b = Bag;
            RectTransform rt = b != null ? b.rectTransform : null;
            if (rt == null || !b.IsVisible() || rt.anchoredPosition == Vector2.zero) return false;
            bag = b;
            return true;
        }





        internal static float FreeH(float fallback)
        {
            if (!Reserving) return CanvasH();
            PixelWindow bag;
            return PinnedBag(out bag) ? -GearWindow.LayoutTop(bag) : fallback;
        }


        internal static float BottomReserve(float fallback)
        {
            return Mathf.Max(0f, CanvasH() - FreeH(fallback));
        }





        internal static float? VisibleTopIn(RectTransform win)
        {
            PixelWindow bag = Bag;
            if (BagDrag.Moved) return null;
            return bag != null && bag.rectTransform != null && bag.rectTransform.gameObject.activeInHierarchy ? WindowArea.TopIn(win, bag.rectTransform) : null;
        }


        internal static float CanvasH()
        {
            RectTransform host = Ui.Host();
            var canvas = host != null ? host.parent as RectTransform : null;
            return canvas != null && canvas.rect.height > 1f ? canvas.rect.height : 539.3f;
        }




        internal static void Begin()
        {
            _night = true;
            _fallback = false;
            _fallbackWhy = "";
            _manualOpen = false;
            SummaryClosed();
            _holds.Clear();
            _req.Clear();
            _lastReserve = null; _lastButton = null;
            ProbeLog.Line("[背包] 到达：夜行时收起背包 " + (_setting ? "开" : "关"));
        }





        internal static void RestoreForLeave()
        {
            PixelWindow bag = Bag;
            if (bag != null && !bag.IsVisible()) { ShowBag(bag); ProbeLog.Line("[背包] 离开地点：外出窗口收着，先照原版的路打开"); }
            ProbeLog.Try("装备窗口跟着背包", () => GearWindow.Dock(true));
            End();
        }


        internal static void End()
        {
            ProbeLog.Try("外出窗口改回不能拖", BagDrag.End);
            _night = false;
            _manualOpen = false;
            SummaryClosed();
            _holds.Clear();
            _req.Clear();
            _lastReserve = null; _lastButton = null;
            _verifyToken++;
        }







        internal static void Sync(string why)
        {
            if (!Night) return;
            Mode m = Current;
            bool want = m != Mode.Collapsed;
            PixelWindow bag = Bag;
            bool opened = false;
            if (bag != null)
            {
                bool shown = bag.IsVisible();
                PixelWindow pocket = SplitPocket;
                if (want && !shown) { ShowBag(bag); opened = true; }
                else if (!want && shown) { ProbeLog.Try("收起外出窗口", () => bag.Hide()); }


                else if (!want && pocket != null) { ProbeLog.Try("收起外出窗口（拆开的）", () => bag.Hide()); }

                if (pocket != null && !want && pocket.IsVisible()) ProbeLog.Try("收起口袋窗口（拆开的）", () => pocket.Hide());
            }
            ProbeLog.Try("装备窗口跟着背包", () => GearWindow.Dock(want));
            ProbeLog.Try("销毁窗口跟着背包", () => TrashWindow.Sync(want));
            string line = m + "（" + why + "）";
            if (line != _lastSync) { ProbeLog.Line("[背包] " + line + "：外出窗口" + (want ? "显示" : "收起") + (opened ? "，刚打开" : "") + (Split ? "（拆开的，界面不让位）" : "")); _lastSync = line; }
            bool reserve = Reserving;
            if (_lastReserve != reserve)
            {
                bool first = !_lastReserve.HasValue;
                _lastReserve = reserve;
                if (!first) RelayoutSoon(reserve ? "改成常驻" : "改成不常驻");
            }

            else if (_lastButton.HasValue && _lastButton != ButtonShown) RelayoutSoon(ButtonShown ? "背包按钮加上" : "背包按钮拿掉");
            _lastButton = ButtonShown;

            ProbeLog.Try("目标板跟着背包挪", () => { TargetBoard.Follow(); ChallengeWindow.Follow(); LookWindow.Follow(); });
            ProbeLog.Try("背包关闭按钮", () => BagCloseButton.Refresh(why));
            if (opened && !_fallback) { int t = ++_verifyToken; ModHelper.Delay(NightRunMod.Id, 0.5f, () => ProbeLog.Try("看背包打开没有", () => Verify(t))); }
        }

        private static void ShowBag(PixelWindow bag)
        {
            ProbeLog.Try("打开外出窗口", () =>
            {
                bag.Show();

                PixelWindow pocket = SplitPocket;
                if (pocket != null && !pocket.IsVisible()) pocket.Show();
                if (EmporiumEntry.Instance != null) EmporiumEntry.Instance.Validate(true);
                BagDrag.Apply(bag);
            });
        }


        private static void Verify(int token)
        {
            if (token != _verifyToken || !Night || _fallback || Current == Mode.Collapsed) return;
            PixelWindow bag = Bag;
            if (bag == null) return;
            string bad = null;
            if (!bag.IsVisible() || bag.rectTransform == null || !bag.rectTransform.gameObject.activeInHierarchy) bad = "打开约半秒后外出窗口还不是显示状态";
            else
            {
                string box;
                bool outside = OutOfCanvas(bag, out box);


                if (outside && Split) { ProbeLog.Line("[背包] 打开约半秒后核对：外出窗口是别的 mod 拆开的地面窗口，伸出画布不退回（" + box + "）"); return; }
                if (outside) bad = "打开约半秒后外出窗口跑出画布（左上角 " + bag.rectTransform.anchoredPosition + "，" + bag.widthPixels + "×" + bag.heightPixels + "，缩放 " + bag.rectTransform.localScale.x.ToString("0.###") + "；" + box + "）";
                else if (LogDedupe.Changed("背包半秒核对", box)) ProbeLog.Line("[背包] 打开约半秒后核对：外出窗口在画布里（" + box + "）");
            }
            if (bad != null) Fallback(bad);
        }







        internal static bool DevOutOfCanvas(PixelWindow bag, out string box) { return OutOfCanvas(bag, out box); }

        private static bool OutOfCanvas(PixelWindow bag, out string box)
        {
            RectTransform rt = bag.rectTransform;
            Canvas c = rt.GetComponentInParent<Canvas>();
            Canvas root = c != null ? c.rootCanvas : null;
            Camera cam = root != null && root.renderMode != RenderMode.ScreenSpaceOverlay ? root.worldCamera : null;
            Vector2 tl = RectTransformUtility.WorldToScreenPoint(cam, rt.TransformPoint(Vector3.zero));
            Vector2 br = RectTransformUtility.WorldToScreenPoint(cam, rt.TransformPoint(new Vector3(bag.widthPixels, -bag.heightPixels, 0f)));
            float minX = Mathf.Min(tl.x, br.x), maxX = Mathf.Max(tl.x, br.x), minY = Mathf.Min(tl.y, br.y), maxY = Mathf.Max(tl.y, br.y);

            float cx0 = 0f, cy0 = 0f, cx1 = Screen.width, cy1 = Screen.height;
            string what = "整块屏幕";
            RectTransform crt = root != null ? root.transform as RectTransform : null;
            if (crt != null && crt.rect.width > 1f && crt.rect.height > 1f)
            {
                var cc = new Vector3[4];
                crt.GetWorldCorners(cc);
                Vector2 a = RectTransformUtility.WorldToScreenPoint(cam, cc[0]), b = RectTransformUtility.WorldToScreenPoint(cam, cc[2]);
                cx0 = Mathf.Min(a.x, b.x); cx1 = Mathf.Max(a.x, b.x); cy0 = Mathf.Min(a.y, b.y); cy1 = Mathf.Max(a.y, b.y);
                what = root.name;
            }
            box = "窗口在屏幕 x " + Mathf.Round(minX) + "–" + Mathf.Round(maxX) + "、y " + Mathf.Round(minY) + "–" + Mathf.Round(maxY)
                + "，" + what + " x " + Mathf.Round(cx0) + "–" + Mathf.Round(cx1) + "、y " + Mathf.Round(cy0) + "–" + Mathf.Round(cy1) + "（屏幕像素，左下原点）";
            const float m = 4f;
            return minX < cx0 - m || maxX > cx1 + m || minY < cy0 - m || maxY > cy1 + m;
        }




        internal static void Fallback(string why)
        {
            if (_fallback) return;
            _fallback = true;
            _fallbackWhy = why;
            _manualOpen = false;
            var mods = new List<string>();
            foreach (string id in KnownBagMods)
            {
                bool on = false;
                try { on = ModHelper.IsModRunning(id); } catch (Exception) { }
                if (on) mods.Add(id);
            }
            ProbeLog.Line("[背包] 退回常驻（这一晚不再收起）：" + why + "；在跑的背包类 mod：" + (mods.Count > 0 ? string.Join("、", mods.ToArray()) : "没有"));
            Sync("退回常驻");
            ProbeLog.Flush();
        }




        internal static bool Toggle(out string what)
        {
            if (!Night) { what = "不在夜行地点里"; return false; }
            if (SummaryButton)
            {

                bool wasCollapsed = _sumCollapsed;
                _sumCollapsed = !_sumCollapsed; _sumAuto = false; _sumDecided = true;
                Sync("按了背包");
                what = wasCollapsed ? "结算窗口：打开（常驻）" : "结算窗口：收起";
                return true;
            }
            Mode m = Current;
            if (m == Mode.Pinned) { what = "背包常驻（" + (_fallback ? "退回了：" + _fallbackWhy : !_setting ? "设置关着" : "这个画面常驻") + "），不响应"; return false; }

            if (m == Mode.Open && StoreShelf.IsOpen) { what = "库存窗口开着，背包收不起来"; return false; }
            if (m == Mode.Open)
            {
                _manualOpen = false; _holds.Clear();


                if (LootWindow.Emptied) ProbeLog.Try("收起箱子窗口", LootWindow.Close);
                if (CaptureWindow.Emptied && RunSession.RoomCapture.GateAfter < 0) ProbeLog.Try("关缴获窗口", CaptureWindow.Close);
            }
            else _manualOpen = true;
            Sync("按了背包");
            what = m == Mode.Open ? "收起" : "打开";
            return true;
        }


        internal static bool KeyLive { get { return ButtonShown && !KeyBindHelper.SuppressHotkeys && !BattleView.RealInputBlocked; } }





        internal static void Hold(string reason, bool on)
        {
            bool was;
            if (_req.TryGetValue(reason, out was) && was == on) return;
            _req[reason] = on;
            if (!Night) return;
            if (on) _holds.Add(reason); else _holds.Remove(reason);
            Sync((on ? "自动打开：" : "自动打开的理由收了：") + reason);
        }





        internal static void ClearManual(string why)
        {
            if (!_manualOpen) return;
            _manualOpen = false;
            ProbeLog.Line("[背包] " + why + "：目标板上按开的背包收回");
        }



        private static void RelayoutSoon(string why)
        {
            ModHelper.Delay(NightRunMod.Id, 0.02f, () => { ProbeLog.Try("背包：重排画面", () => Relayout(why)); ProbeLog.Flush(); });
        }


        internal static void Relayout(string why)
        {

            string relay = "[背包] 重排画面（" + why + "）：底下空 " + Mathf.Round(BottomReserve(0f)) + "（画布单位）";
            if (LogDedupe.Changed("背包重排", relay)) ProbeLog.Line(relay);
            if (BattleView.IsOpen) BattleView.RelayoutIfChanged();
            if (RouteView.IsOpen) RouteView.RelayoutIfChanged();
            if (SummaryView.IsOpen) SummaryView.RelayoutIfChanged();
            if (TargetBoard.IsOpen) TargetBoard.Follow();
            if (LootWindow.IsOpen) LootWindow.Replace();
            if (CaptureWindow.IsOpen) CaptureWindow.Replace();
        }




        internal static void Load()
        {
            _setting = true;
            try
            {
                if (!ModHelper.ModDataFileExists(NightRunMod.Id, OptionFile)) { ProbeLog.Line("[背包] 没有 " + OptionFile + "，夜行时收起背包用默认（开）"); return; }
                string text = ModHelper.ReadModDataFileText(NightRunMod.Id, OptionFile) ?? "";
                foreach (string raw in text.Replace("\r", "").Split('\n'))
                {
                    string line = raw.Trim();
                    if (line.Length == 0 || line.StartsWith("#", StringComparison.Ordinal)) continue;
                    int eq = line.IndexOf('=');
                    if (eq <= 0 || line.Substring(0, eq).Trim() != CollapseKey) continue;
                    string v = line.Substring(eq + 1).Trim();
                    int sp = v.IndexOfAny(new[] { ' ', '\t', '#' });
                    if (sp >= 0) v = v.Substring(0, sp);
                    _setting = v != "0";
                }
                ProbeLog.Line("[背包] 读了 " + OptionFile + "：夜行时收起背包 " + (_setting ? "开" : "关"));
            }
            catch (Exception e)
            {
                ProbeLog.Line("[背包] 读 " + OptionFile + " 失败，用默认（开）: " + e.GetType().Name + ": " + e.Message);
            }
        }


        internal static void SetSetting(bool on)
        {
            if (_setting == on) return;
            _setting = on;
            ProbeLog.Try("背包：写设置", () => ModHelper.WriteModDataFileText(NightRunMod.Id, OptionFile,
                "# 深空当铺：长夜 / Probably Stolen: The Long Night - options\n" + CollapseKey + "=" + (on ? "1" : "0") + "\n"));
            ProbeLog.Line("[背包] 夜行时收起背包 改成 " + (on ? "开" : "关"));
            if (!on) _manualOpen = false;
            Sync("设置改了");
            ProbeLog.Try("模组设置跟着改", ModSettings.SyncKeepBag);
            ProbeLog.Flush();
        }



        private static GameObject _ticker;


        internal static void Boot()
        {
            if (_ticker != null) return;
            _ticker = new GameObject("nightrun_bag_dock");
            UnityEngine.Object.DontDestroyOnLoad(_ticker);
            _ticker.AddComponent<BagDockTicker>();
        }


        internal static void Tick()
        {
            ProbeLog.Try("外出窗口能拖", BagDrag.Tick);
            ProbeLog.Try("销毁窗口跟着背包窗口", TrashWindow.Tick);
            ProbeLog.Try("装备窗口盖在地面窗口上面", GearWindow.KeepAboveBag);
            ProbeLog.Try("拖东西到装备竖条上", GearFold.Tick);
            BagCloseButton.Tick();
            ProbeLog.Try("路线图底下那一排让开临时打开的背包", RouteView.PlaceBar);
            ProbeLog.Try("别的 mod 折叠了地面窗口", FoldedByOthers);
            if (!Night || KeyBindHelper.SuppressHotkeys || BattleView.RealInputBlocked) return;
            if (KeyBinds.Down(KeyBinds.Bag)) { KeyBinds.Dispatch(KeyBinds.Bag, "按键"); return; }



            if (Input.GetKeyDown(KeyCode.Escape) && Counter.IsOpen) { Counter.Esc(); return; }
            if (Input.GetKeyDown(KeyCode.Escape) && !BattleView.IsOpen && (RouteView.IsOpen || TargetBoard.IsOpen))
            {
                if (UseMenu.IsOpen) { UseMenu.Close(); BattleView.MarkEscAte(); }
                else EscCollapse("Esc");
            }
        }






        private static void FoldedByOthers()
        {
            if (!_manualOpen || _holds.Count > 0 || !Night || Current != Mode.Open) return;
            PixelWindow bag = Bag;
            if (bag == null || !HiddenByOthers(bag) || !Split) return;
            _manualOpen = false;
            ProbeLog.Line("[背包] 别的 mod 折叠了拆开的地面窗口：当作收起背包");
            Sync("别的 mod 折叠了地面窗口");
            ProbeLog.Flush();
        }





        internal static bool EscCollapse(string how)
        {
            if (!Night || Current != Mode.Open || StoreShelf.IsOpen) return false;
            BattleView.MarkEscAte();
            KeyBinds.Dispatch(KeyBinds.Bag, how);
            return true;
        }




        internal static string DevState()
        {
            PixelWindow bag = Bag;
            RectTransform rt = bag != null ? bag.rectTransform : null;
            var sb = new StringBuilder();
            sb.Append("bag.mode=").Append(Current).Append(" setting=").Append(_setting ? "1" : "0").Append(" night=").Append(Night ? "1" : "0")
              .Append(" fallback=").Append(_fallback ? "1" : "0").Append(" manual=").Append(_manualOpen ? "1" : "0")
              .Append(" holds=").Append(_holds.Count > 0 ? string.Join(",", new List<string>(_holds).ToArray()) : "-")
              .Append(" button=").Append(ButtonShown ? "1" : "0").Append('\n');
            sb.Append("bag.summary=").Append(!SummaryView.IsOpen ? "没开" : _sumCollapsed ? "收起" + (_sumAuto ? "（因为常驻放不下）" : "（玩家点的）") : "常驻")
              .Append(" button=").Append(SummaryButton ? "1" : "0").Append(" nofit_dev=").Append(SummaryNoFit ? "1" : "0").Append('\n');
            sb.Append("bag.window=").Append(bag == null ? "没有" : (bag.IsVisible() ? "显示" : "收起") + " pos=" + (rt != null ? rt.anchoredPosition.ToString() : "?") + " size=" + bag.widthPixels + "x" + bag.heightPixels
                + " scale=" + (rt != null ? rt.localScale.x.ToString("0.###") : "?")).Append(" gear=").Append(GearWindow.DevShown ? "显示" : "收起").Append('\n');
            sb.Append("bag.reserve=").Append(BottomReserve(0f).ToString("0.#")).Append(" freeH=").Append(FreeH(0f).ToString("0.#")).Append(" canvasH=").Append(CanvasH().ToString("0.#")).Append("（画布单位）\n");
            if (_fallback) sb.Append("bag.fallback_why=").Append(_fallbackWhy).Append('\n');
            sb.Append("bag.split=").Append(DevSplitLine()).Append('\n');
            sb.Append("bag.close_button=").Append(BagCloseButton.Shown ? "1 " + BagCloseButton.DevWhere : "0").Append('\n');
            sb.Append(TrashWindow.DevState()).Append('\n');
            sb.Append("bag.areas=").Append(DevAreas()).Append('\n');
            return sb.ToString();
        }


        internal static string DevAreas()
        {
            var parts = new List<string>();
            if (BattleView.IsOpen) parts.Add("战斗地图区域 " + BattleView.DevAreaLine);
            if (RouteView.IsOpen) parts.Add("路线图左窗高 " + RouteView.DevBuiltH);
            if (SummaryView.IsOpen) parts.Add("结算窗口 " + SummaryView.DevBuiltTop);
            if (TargetBoard.IsOpen) parts.Add("目标板（" + (Current == Mode.Pinned ? "背包常驻" : Current == Mode.Open ? "背包临时打开" : "背包收起") + "，" + TargetBoard.DevScaleLine + "）");
            return parts.Count > 0 ? string.Join("；", parts.ToArray()) : "（没开我们的画面）";
        }


        internal static string DevOverlap(out bool clear)
        {
            clear = true;
            PixelWindow bag = Bag;
            RectTransform left = BattleView.IsOpen ? BattleView.DevMapSlab : RouteView.IsOpen ? RouteView.DevLeftSlab : null;
            float bottom = -1f;
            if (left != null)
            {
                var c = new Vector3[4];
                left.GetWorldCorners(c);
                Canvas sc = left.GetComponentInParent<Canvas>();
                Camera cam = sc != null && sc.rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay ? sc.rootCanvas.worldCamera : null;
                bottom = Screen.height - RectTransformUtility.WorldToScreenPoint(cam, c[0]).y;
            }
            if (bag == null || bag.rectTransform == null || !bag.IsVisible()) return "左边那块底边 " + Mathf.Round(bottom) + "（屏幕像素）；背包窗口收着";
            var bc = new Vector3[4];
            bag.rectTransform.GetWorldCorners(bc);
            Canvas bs = bag.rectTransform.GetComponentInParent<Canvas>();
            Camera bcam = bs != null && bs.rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay ? bs.rootCanvas.worldCamera : null;
            float top = Screen.height - RectTransformUtility.WorldToScreenPoint(bcam, bc[1]).y;
            clear = bottom <= top + 1f;
            return "左边那块底边 " + Mathf.Round(bottom) + "、背包窗口顶边 " + Mathf.Round(top) + "（屏幕像素，左上原点）" + (clear ? "，不叠" : "，叠了 " + Mathf.Round(bottom - top));
        }
    }


    internal sealed class BagDockTicker : MonoBehaviour
    {
        private bool _failed;

        private void Update()
        {
            ProbeLog.Try("帧率记录", () => FrameStats.Tick(Time.unscaledDeltaTime));
            if (_failed) return;
            long perf = PerfMeter.Now();
            try { BagDock.Tick(); }
            catch (Exception e) { _failed = true; ProbeLog.Line("!! 背包快捷键出错，停用：" + e.Message); }
            PerfMeter.Add("背包键和外出窗口", perf);
        }


        private void LateUpdate()
        {
            long perf = PerfMeter.Now();
            ProbeLog.Try("收暂停菜单", BattleView.UndoEscapeMenuIfAte);
            PerfMeter.Add("背包键：收暂停菜单", perf);
        }
    }
}
