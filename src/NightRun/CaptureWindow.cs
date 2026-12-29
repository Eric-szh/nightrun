using System;
using System.Collections.Generic;
using UnityEngine;

namespace NightRun
{














    internal static class CaptureWindow
    {
        private static PixelWindow _window;
        private static GameGridInventory _grid;
        private static int _token;
        private static bool _adding, _closing, _unlock;
        private static readonly HashSet<GameItem> _mine = new HashSet<GameItem>();
        private static readonly List<GameItem> _inBox = new List<GameItem>();
        private static readonly List<GameItem> _pending = new List<GameItem>();
        private static readonly List<GameItem> _noRoom = new List<GameItem>();
        private static readonly List<GameItem> _taken = new List<GameItem>();
        private static readonly List<GameItem> _maybeTaken = new List<GameItem>();
        private static readonly Dictionary<GameItem, LootCover> _covers = new Dictionary<GameItem, LootCover>();
        private static readonly Dictionary<GameItem, float> _dur = new Dictionary<GameItem, float>();
        private static GameItem _active;
        private static float _activeEnd;
        private static Action<GameItem> _onReveal, _onTaken, _onReturned;
        private static Action<List<GameItem>, HashSet<GameItem>> _onClosed;
        private static readonly HashSet<GameItem> _revealed = new HashSet<GameItem>();
        private static bool _skip;
        private static readonly List<GameItem> _shownNow = new List<GameItem>();

        public static bool IsOpen { get { return _window != null; } }


        internal static bool Emptied { get { return _window != null && WindowPieces.NothingLeft(_grid, _noRoom.Count); } }


        internal static bool Holds(GameItem item)
        {
            if (_window == null || _grid == null || _grid.childItems == null) return false;
            foreach (GameItem top in _grid.childItems)
                if (top != null && (top == item || top.FindAllChildItems().Contains(item))) return true;
            return false;
        }


        internal static int DevShown { get { return _inBox.Count; } }
        internal static int DevPending { get { return _pending.Count; } }

        internal static int DevNoRoom { get { return _noRoom.Count; } }
        internal static int DevCovered { get { return _covers.Count; } }
        internal static int DevTakenCount { get { return _taken.Count; } }
        internal static readonly List<string> DevPlanOrder = new List<string>();
        internal static string DevPlacedAt = "";

        internal static string DevGridSize = "";
        internal static PixelWindow Window { get { return _window; } }

        internal static GameGridInventory DevGrid { get { return _window != null ? _grid : null; } }
        internal static bool DevIsCovered(GameItem it) { return it != null && _covers.ContainsKey(it); }


        internal static bool DevSneakIn(GameItem it)
        {
            if (_grid == null || it == null) return false;
            _adding = true;
            try { _grid.TryAcceptAll(it); }
            finally { _adding = false; }
            return it.parentInventory == (GameInventory)_grid;
        }
        internal static List<GameItem> DevItems() { var l = new List<GameItem>(_inBox); l.AddRange(_pending); return l; }

        internal static bool DevRevealed { get { return _window != null && _pending.Count == 0 && _covers.Count == 0; } }

        internal static bool DevTaking { get { return _maybeTaken.Count > 0; } }
        internal static float DevSecondsLeft
        {
            get
            {
                float s = 0f;
                foreach (GameItem it in _pending)
                {
                    if (it == _active) s += Mathf.Max(0f, _activeEnd - Time.unscaledTime);
                    else { float d; _dur.TryGetValue(it, out d); s += d + LootWindow.RevealGap; }
                }
                return s;
            }
        }






        public static void Open(string title, List<GameItem> items, Action<GameItem> onReveal, Action<GameItem> onTaken, Action<GameItem> onReturned,
            Action<List<GameItem>, HashSet<GameItem>> onClosed, GameItem pinFirst = null)
        {
            Close();
            _token++;
            _onReveal = onReveal; _onTaken = onTaken; _onReturned = onReturned; _onClosed = onClosed;
            _mine.Clear(); _inBox.Clear(); _pending.Clear(); _noRoom.Clear(); _taken.Clear(); _maybeTaken.Clear();
            _covers.Clear(); _dur.Clear(); _revealed.Clear(); _active = null;
            DevPlanOrder.Clear();
            _closing = false; _unlock = false;
            _skip = ModSettings.SkipReveal;
            _shownNow.Clear();

            var order = new List<GameItem>();
            foreach (GameItem it in items) if (it != null) { order.Add(it); _mine.Add(it); }

            order.Sort((a, b) => a.GetBaseValue().CompareTo(b.GetBaseValue()));

            if (pinFirst != null && order.Remove(pinFirst)) order.Insert(0, pinFirst);




            var boxes = new List<int[]>();
            foreach (GameItem it in order)
            {
                GridShape s = null;
                try { s = it.modifiedShape ?? it.shape; } catch (Exception) { }
                if (s == null) continue;
                boxes.Add(new[] { s.width, s.height });
            }
            int gw, gh;
            Rules.GridFit.Fit(boxes, LootWindow.CaptureGridW, LootWindow.CaptureGridH, out gw, out gh);
            if (gw != LootWindow.CaptureGridW || gh != LootWindow.CaptureGridH)
                ProbeLog.Line("[缴获] 平时的格子放不下这一批（" + boxes.Count + " 件），格子撑到 " + gw + "×" + gh);
            DevGridSize = gw + "×" + gh;
            _grid = new GameGridInventory(gw, gh);
            _grid.mayInventoryAddItemFunc = (item, inv) => _adding || (item != null && _mine.Contains(item));
            _grid.mayInventoryRemoveItemFunc = (item, inv) => _unlock || item == null || !_covers.ContainsKey(item);
            _grid.onSlotRemoveItemEndFunc = (item, inv, marker) => Removed(item);
            _grid.onSlotAddItemEndFunc = (item, inv, marker) =>
            {
                if (_adding || _closing || item == null || !_mine.Contains(item) || _inBox.Contains(item) || _pending.Contains(item)) return;
                _inBox.Add(item);
                RunSession.LootLanded(item);
                if (_taken.Remove(item))
                {
                    ProbeLog.Line("[缴获] 放回 " + item.identifier + "（" + item.name + "）");
                    if (_onReturned != null) ProbeLog.Try("放回一件缴获", () => _onReturned(item));
                }
            };
            _window = new PixelWindow(true, title, WindowStyle.Machinery);
            MachineryPanel panel = MachineHelper.Panel(Rules.Loc.T("nightrun.battle.box_label"), _grid, "nightrun_capture", true);
            TakeAll.Attach(_window, panel, TakeAllNow, "nightrun_capture_takeall");
            _window.closeCallback = () => ProbeLog.Try("关缴获窗口", Close);
            _window.Validate();
            _window.Show();
            DropWatch.Attach(_window.rectTransform, () => _grid);

            BagDock.Hold("capture", true);
            ProbeLog.Try("摆缴获窗口", Place);

            PlaySound("OPEN_CASE_PLASTIC1", "OPEN_CASE_PLASTIC");
            PlaceAll(order);
            ProbeLog.Line("[缴获] 打开缴获窗口：" + _pending.Count + " 件放进格子" + (_noRoom.Count > 0 ? "，放不下 " + _noRoom.Count + " 件（关上时放到地面）" : "")
                + "；出场顺序 " + string.Join("、", _pending.ConvertAll(i => i.identifier + "(" + _dur[i].ToString("0.0") + " 秒)").ToArray()));
            StartNext(_token, LootWindow.RevealLead);
        }


        internal static void Add(List<GameItem> items)
        {
            bool idle = _pending.Count == 0;
            _mine.UnionWith(items);
            PlaceAll(items);
            ProbeLog.Line("[缴获] 开着的窗口加进 " + items.Count + " 件");
            if (idle) StartNext(_token, LootWindow.RevealLead);
        }

        private static void PlaceAll(List<GameItem> items)
        {
            _adding = true;
            try { foreach (GameItem it in items) { GameItem x = it; ProbeLog.Try("缴获窗口放一件", () => PlaceAtOpen(x)); } }
            finally { _adding = false; }

            foreach (GameItem it in new List<GameItem>(_shownNow)) { GameItem x = it; if (_onReveal != null) ProbeLog.Try("跳过揭晓的一件缴获", () => _onReveal(x)); }
            if (_skip) ProbeLog.Line("[缴获] 模组设置跳过揭晓：" + _shownNow.Count + " 件直接露出");
            _shownNow.Clear();
        }


        private static void PlaceAtOpen(GameItem it)
        {
            var before = new HashSet<GameItem>();
            if (_grid.childItems != null) foreach (GameItem c in _grid.childItems) before.Add(c);
            int left = GraphUtils.TryAcceptAll(_grid, it, -1);
            var placed = new List<GameItem>();
            if (it.parentInventory == (GameInventory)_grid) placed.Add(it);

            if (_grid.childItems != null)
                foreach (GameItem c in _grid.childItems)
                    if (c != null && c != it && !before.Contains(c) && !_mine.Contains(c)) { _mine.Add(c); placed.Add(c); }
            if (it.parentInventory != (GameInventory)_grid)
            {
                if (left > 0) { _noRoom.Add(it); ProbeLog.Line("[缴获] " + it.identifier + " 格子放不下（剩 " + left + " 份），关上时放到地面"); }
                else
                {

                    _mine.Remove(it);
                    ProbeLog.Line("[缴获] " + it.identifier + " 叠进了格子里已有的同种物品");
                    ProbeLog.Try("销毁叠进去的空壳", it.Destroy);
                }
            }
            foreach (GameItem p in placed)
            {
                DevPlanOrder.Add(p.identifier);
                if (_skip) { _inBox.Add(p); _revealed.Add(p); _shownNow.Add(p); continue; }
                _pending.Add(p);
                _dur[p] = LootWindow.RevealSeconds(p.GetBaseValue(), 0);
                LootCover cover = null;
                ProbeLog.Try("盖上载入中", () => cover = LootCover.Attach(p));
                if (cover != null) _covers[p] = cover;
            }
        }

        private static void StartNext(int token, float lead)
        {
            _active = null;
            if (token != _token || _window == null) return;
            if (_pending.Count == 0) { ProbeLog.Line("[缴获] 全部揭晓（格子里 " + _inBox.Count + " 件）"); return; }
            GameItem it = _pending[0];
            float d;
            if (!_dur.TryGetValue(it, out d)) d = LootWindow.RevealBaseSec;
#if !NR_RELEASE
            if (LootWindow.DevFastReveal) lead = d = 0f;
#endif
            _active = it;
            _activeEnd = Time.unscaledTime + lead + d;
            LootCover cover;
            if (_covers.TryGetValue(it, out cover) && cover != null) cover.Begin(Time.unscaledTime + lead, d);
            ModHelper.Delay(NightRunMod.Id, lead + d, () => ProbeLog.Try("揭晓一件缴获", () => RevealOne(token, it)));
        }

        private static void RevealOne(int token, GameItem it)
        {
            if (token != _token || _window == null) return;
            if (!_pending.Remove(it)) { if (_active == it) StartNext(token, LootWindow.RevealGap); return; }
            _active = null;
            LootCover cover;
            if (it.parentInventory == (GameInventory)_grid && _covers.TryGetValue(it, out cover) && cover != null)
            {
                _covers.Remove(it);
                ProbeLog.Try("揭晓动效", () => cover.Reveal(false));
            }
            else Uncover(it);
            if (it.parentInventory != (GameInventory)_grid)
            {
                _noRoom.Add(it);
                ProbeLog.Line("!! [缴获] 揭晓时 " + it.identifier + " 已经不在格子里，关上时放到地面");
            }
            else
            {
                _inBox.Add(it);
                _revealed.Add(it);
                PlaySound(it.soundDragEnd, null);
                if (_onReveal != null) _onReveal(it);
            }
            StartNext(token, LootWindow.RevealGap);
        }

        private static void Uncover(GameItem it)
        {
            LootCover cover;
            if (!_covers.TryGetValue(it, out cover)) return;
            _covers.Remove(it);
            if (cover != null) ProbeLog.Try("揭开载入中", cover.Remove);
        }


        internal static bool Shown(GameItem item) { return _window != null && !_adding && !_closing && _inBox.Contains(item); }

        internal static bool Within(GameItem item) { return Shown(item) || (_window != null && !_adding && !_closing && item != null && _inBox.Exists(top => GameBridge.Kids(top, "窗口里的包").Contains(item))); }


        private static void Removed(GameItem item)
        {
            if (_closing || _adding || item == null || !_inBox.Remove(item)) return;
            if (item == WindowPieces.Merging) return;
            _maybeTaken.Add(item);
            ModHelper.Delay(NightRunMod.Id, 0.15f, () => ProbeLog.Try("拿走一件缴获", () => SettleTaken(item)));
        }


        internal static bool Split(GameItem from, GameItem piece)
        {
            if (_window == null || _closing || !_inBox.Contains(from)) return false;
            _mine.Add(piece);
            _revealed.Add(piece);
            _maybeTaken.Add(piece);
            WindowPieces.Wait(from, piece, () => _maybeTaken.Contains(piece), () => SettleTaken(piece));
            return true;
        }

        private static void SettleTaken(GameItem item)
        {
            if (!_maybeTaken.Remove(item) || _inBox.Contains(item)) return;
            if (_grid != null && item.parentInventory == (GameInventory)_grid) { _inBox.Add(item); RunSession.LootLanded(item); return; }
            if (WindowPieces.WentBack(item)) return;
            ProbeLog.Line("[缴获] 拿走 " + item.identifier + "（" + item.name + "）×" + Math.Max(1, item.unitCount));
            _taken.Add(item);
            if (_onTaken != null) _onTaken(item);
        }


        internal static void SettleNow(GameItem item)
        {
            if (_window == null || _closing || item == null || !_maybeTaken.Contains(item)) return;
            if (item.unitCount <= 0 || item.parentInventory == null || item.parentInventory == (GameInventory)_grid) return;
            SettleTaken(item);
        }


        internal static void TakeAllNow()
        {
            if (_window == null) return;
            int ground;
            int left = TakeAll.Move(_inBox, _grid, "[缴获]", out ground);
            foreach (GameItem it in new List<GameItem>(_maybeTaken)) SettleTaken(it);
            RunSession.TakeAllReport(ground, left);
        }





        internal static GameItem DevDragFirstOut(out string where)
        {
            where = "";
            if (_window == null || _inBox.Count == 0) return null;
            EmporiumEntry e = EmporiumEntry.Instance;
            if (e == null) return null;
            GameItem it = _inBox[0];
            BodySpot spot = GameBridge.PutOnBody(it, left => left <= 0 && it.parentInventory != (GameInventory)_grid);
            if (spot != BodySpot.None) where = GameBridge.BodyName(spot);
            if (where == "" && e.afterhourInventory != null && GraphUtils.TryAcceptAll(e.afterhourInventory, it, -1) <= 0 && it.parentInventory != (GameInventory)_grid) where = "地面";
            foreach (GameItem m in new List<GameItem>(_maybeTaken)) SettleTaken(m);
            return where == "" ? null : it;
        }


        internal static bool DevMayRemoveCovered()
        {
            if (_window == null || _pending.Count == 0) return false;
            GameItem it = _pending[_pending.Count - 1];
            bool may = true;
            ProbeLog.Try("问盖着的能不能拿", () => may = it.MayRemove());
            return may;
        }






        internal static void Replace()
        {
            if (_window == null) return;
            ProbeLog.Try("重摆缴获窗口", Place);
        }


        public static void Forget()
        {
            _token++;
            _window = null; _grid = null;
            _adding = false; _closing = false; _unlock = false; _active = null;
            _maybeTaken.Clear(); _covers.Clear(); _dur.Clear();
            _mine.Clear(); _inBox.Clear(); _pending.Clear(); _noRoom.Clear(); _taken.Clear(); _revealed.Clear();
            _onReveal = null; _onTaken = null; _onReturned = null; _onClosed = null;
        }

        public static void Close() { CloseWith(null); }


        public static void CloseWith(Action<List<GameItem>, HashSet<GameItem>> instead)
        {
            if (_window == null) return;
            BagDock.Hold("capture", false);
            foreach (GameItem it in new List<GameItem>(_maybeTaken)) SettleTaken(it);
            _closing = true;
            _token++;
            var left = new List<GameItem>();
            var all = new List<GameItem>();
            all.AddRange(_inBox); all.AddRange(_pending); all.AddRange(_noRoom);


            if (_grid != null && _grid.childItems != null)
                foreach (GameItem c in new List<GameItem>(_grid.childItems))
                    if (c != null && !all.Contains(c)) { all.Add(c); ProbeLog.Line("[缴获] 格子里有没登记的 " + c.identifier + "（别处放进来的），关上时一起放到地面"); }
            foreach (GameItem it in all)
            {
                if (it == null || left.Contains(it)) continue;
                Uncover(it);
                left.Add(it);
            }
            var revealed = new HashSet<GameItem>(_revealed);
            Action<List<GameItem>, HashSet<GameItem>> done = instead ?? _onClosed;
            ProbeLog.Line("[缴获] 关上缴获窗口：没拿的 " + left.Count + " 件（揭晓过的 " + revealed.Count + " 件里还剩 " + left.FindAll(revealed.Contains).Count + " 件），放到地面");

            _unlock = true;
            try { if (done != null) ProbeLog.Try("没拿的缴获放到地面", () => done(left, revealed)); }
            finally { _unlock = false; }
            _covers.Clear(); _dur.Clear(); _active = null;
            PixelWindow w = _window;
            _window = null; _grid = null;
            _mine.Clear(); _inBox.Clear(); _pending.Clear(); _noRoom.Clear(); _taken.Clear(); _revealed.Clear();
            _onReveal = null; _onTaken = null; _onReturned = null; _onClosed = null;

            w.closeCallback = null;
            ProbeLog.Try("藏缴获窗口", () => w.Hide());
            ModHelper.Delay(NightRunMod.Id, 0.5f, () => ProbeLog.Try("销毁缴获窗口", w.Destroy));
            _closing = false;
        }






        internal static List<GameItem> Abort()
        {
            var back = new List<GameItem>();
            BagDock.Hold("capture", false);
            _closing = true;
            _token++;
            GameGridInventory grid = _grid;
            _unlock = true;
            try
            {
                foreach (GameItem it in new List<GameItem>(_mine))
                {
                    if (it == null || _taken.Contains(it)) continue;
                    Uncover(it);
                    GameItem x = it;
                    if (grid != null && it.parentInventory == (GameInventory)grid) ProbeLog.Try("缴获从格子里拿出来", () => grid.Expel(x));
                    back.Add(it);
                }
            }
            finally { _unlock = false; }
            _covers.Clear(); _dur.Clear(); _active = null;
            PixelWindow w = _window;
            _window = null; _grid = null;
            _mine.Clear(); _inBox.Clear(); _pending.Clear(); _noRoom.Clear(); _taken.Clear(); _maybeTaken.Clear(); _revealed.Clear();
            _onReveal = null; _onTaken = null; _onReturned = null; _onClosed = null;
            if (w != null)
            {
                w.closeCallback = null;
                ProbeLog.Try("藏建了一半的缴获窗口", () => w.Hide());
                ModHelper.Delay(NightRunMod.Id, 0.5f, () => ProbeLog.Try("销毁建了一半的缴获窗口", w.Destroy));
            }
            _closing = false;
            ProbeLog.Line("[缴获] 缴获窗口建不出来，收回 " + back.Count + " 件交给调用方放到地面");
            return back;
        }








        private static void Place()
        {
            if (_window == null) return;
            RectTransform w = _window.rectTransform, parent = w != null ? w.parent as RectTransform : null;
            if (parent == null) return;
            float cw = parent.rect.width, ch = parent.rect.height, ww = _window.widthPixels, wh = _window.heightPixels;


            float ax, ay, aw, ah;
            if (!WindowArea.Of(w, out ax, out ay, out aw, out ah)) { ax = 0f; ay = 0f; aw = cw; ah = ch; }
            float k = aw / 1920f;
            float floor = ay - ah;

            float? bagTop = BagDock.VisibleTopIn(w);
            if (bagTop.HasValue && bagTop.Value < ay && bagTop.Value > floor) floor = bagTop.Value;
            float x = Mathf.Clamp(ax + 340f * k - ww / 2f, ax, Mathf.Max(ax, ax + aw - ww));
            float y = ay - 108f * k;
            string how = "地点图上（没拿到当前房间）";
            RectTransform hereRoot = RouteMap.HereRoot;
            Vector2? here = hereRoot != null && hereRoot.gameObject.activeInHierarchy ? WindowArea.PointIn(w, hereRoot, RouteMap.HereAt) : null;
            if (here.HasValue)
            {
                const float gap = 16f;
                x = Mathf.Clamp(here.Value.x - gap * k - ww, ax, Mathf.Max(ax, ax + aw - ww));
                y = here.Value.y + wh / 2f;
                how = "当前房间左边，站圈和卡片左沿在 " + here.Value;

                Vector2? entry = WindowArea.PointIn(w, hereRoot, RouteMap.EntryAt);
                if (entry.HasValue)
                {
                    float r = RouteMap.EntryR * k;
                    bool overX = x < entry.Value.x + r && x + ww > entry.Value.x - r;
                    bool overY = y - wh < entry.Value.y + r && y > entry.Value.y - r;
                    if (overX && overY) { y = entry.Value.y - r; how += "；躲开入口圈，挪到它下面"; }
                }
            }
            if (y - wh < floor) y = floor + wh;
            if (y > ay) y = ay;
            w.anchoredPosition = new Vector2(x, y);
            DevPlacedAt = how + "；窗口 " + w.anchoredPosition + " 大小 " + ww + "x" + wh + "；画布 " + cw.ToString("0") + "x" + ch.ToString("0") + "；画面条 (" + ax.ToString("0.#") + ", " + ay.ToString("0.#") + ") " + aw.ToString("0.#") + "x" + ah.ToString("0.#") + "；背包窗口顶边 " + floor.ToString("0");
            ProbeLog.Line("[缴获] " + DevPlacedAt);
        }

        private static void PlaySound(string id, string fallback)
        {
            AudioManager am = AudioManager.Instance;
            if (am == null) return;
            if (!string.IsNullOrEmpty(id) && am.CanPlay(id)) { am.Play(id); return; }
            if (!string.IsNullOrEmpty(fallback) && am.CanPlay(fallback)) am.Play(fallback);
        }
    }
}
