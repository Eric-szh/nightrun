using System;
using System.Collections.Generic;
using NightRun.Rules;
using UnityEngine;

namespace NightRun
{













    internal static class LootWindow
    {

        public const float RevealLead = 0.30f;

        public const float RevealGap = 0.15f;










        public const float RevealBaseSec = 0.30f, RevealSpanSec = 4.20f, RevealPower = 1.5f, RevealCapValue = 500f, RevealHotExtraSec = 0.50f, RevealMaxSec = 5.0f;


        public static float RevealSeconds(long baseValue, int tier)
        {
            float v = Mathf.Clamp(baseValue, 0f, RevealCapValue) / RevealCapValue;
            float s = RevealBaseSec + RevealSpanSec * Mathf.Pow(v, RevealPower);
            if (tier >= (int)LootTier.Hot) s += RevealHotExtraSec;
            return Mathf.Min(RevealMaxSec, s);
        }


        public const int GridW = 10, GridH = 8;

        public const int CaptureGridW = 8, CaptureGridH = 6;

        private static PixelWindow _window;
        private static GameGridInventory _grid;
        private static int _box = -1;
        private static int _token;
        private static bool _adding, _closing;
        private static readonly List<GameItem> _inBox = new List<GameItem>();
        private static readonly List<GameItem> _pending = new List<GameItem>();
        private static readonly Dictionary<GameItem, LootCover> _covers = new Dictionary<GameItem, LootCover>();
        private static readonly Dictionary<GameItem, float> _dur = new Dictionary<GameItem, float>();
        private static GameItem _active;
        private static float _activeEnd;
        private static bool _unlock;
        private static readonly List<GameItem> _noRoom = new List<GameItem>();
        private static readonly Dictionary<GameItem, int> _tier = new Dictionary<GameItem, int>();

        private static readonly HashSet<GameItem> _filler = new HashSet<GameItem>();




        private static readonly Dictionary<GameItem, int> _chal = new Dictionary<GameItem, int>();
        private static int ChalOf(GameItem it) { int k; return it != null && _chal.TryGetValue(it, out k) ? k : 0; }

        private static readonly Dictionary<GameItem, int> _cond = new Dictionary<GameItem, int>();
        private static int CondOf(GameItem it) { int k; return it != null && _cond.TryGetValue(it, out k) ? k : 0; }

        private static readonly Dictionary<GameItem, int> _pure = new Dictionary<GameItem, int>();
        private static int PureOf(GameItem it) { int k; return it != null && _pure.TryGetValue(it, out k) ? k : 0; }

        private static readonly Dictionary<GameItem, string> _src = new Dictionary<GameItem, string>();
        internal static string Src(GameItem it) { string s; return it != null && _src.TryGetValue(it, out s) ? s : it != null ? it.identifier : null; }
        private static Action<GameItem, int> _onReveal;
        private static Action<GameItem> _onTaken;
        private static Action<int, List<BoxItem>> _onClosed;
        private static Action<GameItem> _onReturned;

        private static readonly List<GameItem> _taken = new List<GameItem>();

        private static readonly HashSet<GameItem> _kept = new HashSet<GameItem>();

        public static bool IsOpen { get { return _window != null; } }


        internal static bool Holds(GameItem item)
        {
            if (_window == null || _grid == null || _grid.childItems == null) return false;
            foreach (GameItem top in _grid.childItems)
                if (top != null && (top == item || top.FindAllChildItems().Contains(item))) return true;
            return false;
        }


        internal static List<GameItem> LeftItems()
        {
            var l = new List<GameItem>();
            foreach (GameItem it in _kept) if (it != null && it.parentInventory == null) l.Add(it);
            if (_window != null && _grid != null && _grid.childItems != null) foreach (GameItem it in _grid.childItems) if (it != null && !l.Contains(it)) l.Add(it);
            foreach (GameItem it in _noRoom) if (it != null && !l.Contains(it)) l.Add(it);
            return l;
        }


        internal static List<GameItem> BoxTops()
        {
            var l = new List<GameItem>();
            if (_window != null) foreach (GameItem it in _inBox) if (it != null && !_foreign.Contains(it)) l.Add(it);
            return l;
        }


        internal static List<GameItem> OwnTops() { return _window != null ? _inBox.FindAll(it => it != null && _foreign.Contains(it)) : new List<GameItem>(); }


        internal static void Unkeep(GameItem item) { _kept.Remove(item); }





        public static int DropKept()
        {
            int n = 0;
            foreach (GameItem it in new List<GameItem>(_kept))
            {
                if (it == null) continue;

                if (it.parentInventory != null) { ProbeLog.Line("!! [箱子] 留着的 " + it.identifier + " 已经在别的库存里，不销毁"); continue; }
                GameItem x = it;
                ProbeLog.Try("销毁箱子里留着的物品", x.Destroy);
                n++;
            }
            _kept.Clear();
            if (n > 0) ProbeLog.Line("[箱子] 销毁关箱子时留着的物品 " + n + " 件");
            return n;
        }





        public static void ForgetKept()
        {
            if (_kept.Count > 0) ProbeLog.Line("[箱子] 读档：忘掉旧场景里关箱子时留着的物品 " + _kept.Count + " 件（不销毁）");
            _kept.Clear();
        }


        internal static List<GameItem> DevItems() { var l = new List<GameItem>(_inBox); l.AddRange(_pending); return l; }







        public static void Focus()
        {
            if (_window == null) return;
            Vector2 before = _window.rectTransform != null ? _window.rectTransform.anchoredPosition : Vector2.zero;
            ProbeLog.Try("箱子窗口提到前面", () => _window.ToFront(true));
            Vector2 after = _window.rectTransform != null ? _window.rectTransform.anchoredPosition : Vector2.zero;
            ProbeLog.Line("[箱子] 箱子 " + _box + " 的窗口已经开着，提到前面（不重开）：位置 " + before + (after == before ? " 没动" : " → " + after));
        }

        internal static PixelWindow DevWindow { get { return _window; } }
        internal static GameGridInventory DevGrid { get { return _grid; } }
        public static int Box { get { return _box; } }


        internal static int DevShown { get { return _inBox.Count; } }
        internal static int DevPending { get { return _pending.Count; } }
        internal static readonly List<string> DevRevealOrder = new List<string>();

        internal static readonly List<string> DevPlanOrder = new List<string>();

        internal static int DevCovered { get { return _covers.Count; } }

        internal static bool DevRevealed { get { return _window != null && _pending.Count == 0 && _covers.Count == 0; } }
#if !NR_RELEASE

        internal static bool DevFastReveal;
#endif

        internal static bool DevTaking { get { return _maybeTaken.Count > 0; } }

        internal static float DevSecondsLeft
        {
            get
            {
                float s = 0f;
                foreach (GameItem it in _pending)
                {
                    if (it == _active) s += Mathf.Max(0f, _activeEnd - Time.unscaledTime);
                    else { float d; _dur.TryGetValue(it, out d); s += d + RevealGap; }
                }
                return s;
            }
        }
        internal static GameItem DevFirstInBox { get { return _inBox.Count > 0 ? _inBox[0] : null; } }

        internal static bool DevIsCovered(GameItem it) { return it != null && _covers.ContainsKey(it); }
        internal static string DevPlacedAt = "";

        internal static string DevTitle = "";





        public static void Open(int box, string title, List<BoxItem> contents, Pos boxCell,
            Action<GameItem, int> onReveal, Action<GameItem> onTaken, Action<int, List<BoxItem>> onClosed, Action<GameItem> onReturned = null)
        {
            Close();
            _token++;
            _box = box;
            _onReveal = onReveal; _onTaken = onTaken; _onClosed = onClosed; _onReturned = onReturned;
            _inBox.Clear(); _pending.Clear(); _noRoom.Clear(); _tier.Clear(); _src.Clear(); _taken.Clear(); _filler.Clear(); _chal.Clear(); _cond.Clear(); _pure.Clear(); _foreign.Clear();
            _covers.Clear(); _dur.Clear(); _active = null;
            DevRevealOrder.Clear(); DevPlanOrder.Clear();
            _closing = false; _unlock = false;



            long t0 = Hitch.Now();
            var spawned = new List<KeyValuePair<GameItem, int>>();
            var seen = new HashSet<GameItem>();
            int reused = 0;
            bool skip = ModSettings.SkipReveal;
            foreach (BoxItem e in contents)
            {
                GameItem it = e.Kept as GameItem;
                e.Kept = null;
                if (it != null && (!_kept.Contains(it) || it.parentInventory != null))
                {
                    ProbeLog.Line("!! [箱子] 留着的 " + it.identifier + " 不在留着的清单里或已在别的库存里，照 id 重新生成");
                    it = null;
                }
                if (it != null) { _kept.Remove(it); reused++; }
                else if (e.Foreign) { ProbeLog.Line("!! [箱子] 玩家放进来的 " + e.Id + " 不在了，不重新生成"); continue; }
                else
                {
                    it = GameBridge.SpawnById(e.Id, e.Condition, e.Purity, contents.IndexOf(e) + 1);
                    if (it == null) { ProbeLog.Line("[箱子] " + e.Id + " 生成不了，跳过"); continue; }
                    if (e.Units > 0) it.SetUnitCount(e.Units);
                    ModItems.PreloadBelt(it);
                    if (OnMade != null) OnMade(it);
                }
                LiningArt.ApplyLogged(it, "箱子");
                _tier[it] = e.Tier;
                _src[it] = e.Id;
                if (e.Filler) _filler.Add(it);
                if (e.ChallengeKind > 0) _chal[it] = e.ChallengeKind;
                if (e.Condition > 0) _cond[it] = e.Condition;
                if (e.Purity > 0) _pure[it] = e.Purity;
                if (e.Foreign) { _foreign.Add(it); seen.Add(it); }

                if (e.Seen || skip) seen.Add(it);
                spawned.Add(new KeyValuePair<GameItem, int>(it, e.Tier));
            }


            spawned.Sort((a, b) =>
            {
                int f = _filler.Contains(a.Key).CompareTo(_filler.Contains(b.Key));
                if (f != 0) return f;
                int ca = ChalOf(a.Key), cb = ChalOf(b.Key);
                int ra = ca == 1 ? 0 : ca == 2 ? 2 : 1, rb = cb == 1 ? 0 : cb == 2 ? 2 : 1;
                if (ra != rb) return ra.CompareTo(rb);
                int t = a.Value.CompareTo(b.Value);
                return t != 0 ? t : a.Key.GetBaseValue().CompareTo(b.Key.GetBaseValue());
            });



            var shapes = new List<int[]>();
            var optional = new bool[spawned.Count];
            for (int i = 0; i < spawned.Count; i++)
            {
                GameItem x = spawned[i].Key;
                GridShape s = null;
                try { s = x.modifiedShape ?? x.shape; } catch (Exception) { }
                shapes.Add(s != null ? new[] { s.width, s.height } : new[] { 1, 1 });
                optional[i] = _filler.Contains(x) || ChalOf(x) == 2;
            }
            int gw, gh;
            bool[] drop = GridFit.BoxPlan(shapes, optional, GridW, GridH, out gw, out gh);
            for (int i = spawned.Count - 1; i >= 0; i--)
                if (drop[i]) { DropExtra(spawned[i].Key); spawned.RemoveAt(i); }
            if (gw != GridW || gh != GridH)
                ProbeLog.Line("[箱子] 平时的格子放不下箱子里的真货，格子撑到 " + gw + "×" + gh);
            _grid = new GameGridInventory(gw, gh);


            _grid.mayInventoryAddItemFunc = (item, inv) => _adding || (item != null && (_tier.ContainsKey(item) || !GameBridge.BackpackRefuses(item)));


            _grid.mayInventoryRemoveItemFunc = (item, inv) => _unlock || item == null || !_covers.ContainsKey(item);
            _grid.onSlotRemoveItemEndFunc = (item, inv, marker) => Removed(item);
            _grid.onSlotAddItemEndFunc = (item, inv, marker) =>
            {
                if (_adding || _closing || item == null || _inBox.Contains(item)) return;

                if (!_tier.ContainsKey(item) && FromHere != null && FromHere(item))
                {
                    _tier[item] = 0;
                    _src[item] = item.identifier;
                    _taken.Add(item);
                }
                if (!_tier.ContainsKey(item))
                {

                    _tier[item] = 0;
                    _src[item] = item.identifier;
                    _foreign.Add(item);
                    _inBox.Add(item);
                    _maybeTaken.Remove(item);
                    ProbeLog.Line("[箱子] 放进 " + item.identifier + "（" + item.name + "，不是箱子里原来的）");
                    if (OnForeignPut != null) ProbeLog.Try("放进一件", () => OnForeignPut(item));
                    return;
                }
                _inBox.Add(item);
                _maybeTaken.Remove(item);
                RunSession.LootLanded(item);

                if (_taken.Remove(item))
                {
                    ProbeLog.Line("[箱子] 放回 " + item.identifier + "（" + item.name + "）");
                    if (_onReturned != null) ProbeLog.Try("放回一件", () => _onReturned(item));
                }
            };
            long tSpawned = Hitch.Now();
            DevTitle = title;
            _window = new PixelWindow(true, title, WindowStyle.Machinery);
            MachineryPanel panel = MachineHelper.Panel(Loc.T("nightrun.battle.box_label"), _grid, "nightrun_box", true);
            TakeAll.Attach(_window, panel, TakeAllNow, "nightrun_box_takeall");
            _window.closeCallback = () => ProbeLog.Try("关箱子窗口", Close);
            _window.Validate();
            _window.Show();
            DropWatch.Attach(_window.rectTransform, () => _grid);

            _boxCell = boxCell;
            long tWindow = Hitch.Now();
            BagDock.Hold("loot", true);
            long tBag = Hitch.Now();
            ProbeLog.Try("摆箱子窗口", () => Place(boxCell));



            var shownNow = new List<GameItem>();


            var noStack = new Dictionary<GameItem, Func<GameItem, GameItem, bool>>();
            foreach (GameItem f in _foreign) { noStack[f] = f.mayStackItemFunc; f.mayStackItemFunc = (a, b) => false; }
            _adding = true;
            try
            {
                foreach (KeyValuePair<GameItem, int> kv in spawned)
                    ProbeLog.Try("箱子里放一件", () => PlaceAtOpen(kv.Key, kv.Value, seen.Contains(kv.Key), shownNow));
            }
            finally
            {
                _adding = false;
                foreach (KeyValuePair<GameItem, Func<GameItem, GameItem, bool>> kv in noStack) if (kv.Key != null) kv.Key.mayStackItemFunc = kv.Value;
            }

            List<GameItem> junkFirst = _pending.FindAll(i => _filler.Contains(i));
            if (junkFirst.Count > 0) { _pending.RemoveAll(i => _filler.Contains(i)); _pending.InsertRange(0, junkFirst); }

            PlaySound("OPEN_CASE_PLASTIC1", "OPEN_CASE_PLASTIC");
            ProbeLog.Line("[箱子] 打开箱子 " + box + (skip ? "（模组设置跳过揭晓）" : "") + "：" + (_inBox.Count + _pending.Count) + " 件放进格子（揭晓过的 " + _inBox.Count + " 件直接露出、盖着的 " + _pending.Count + " 件；上次关上时留着、放回同一件的 " + reused + " 件）"
                + (_noRoom.Count > 0 ? "，放不下 " + _noRoom.Count + " 件" : "") + "；出场顺序 "
                + string.Join("、", _pending.ConvertAll(i => i.identifier + "(" + _tier[i] + "，" + _dur[i].ToString("0.0") + " 秒)").ToArray()));


            foreach (GameItem it in shownNow)
            {
                int tier;
                _tier.TryGetValue(it, out tier);
                if (_onReveal != null) { GameItem x = it; ProbeLog.Try("揭晓过的一件", () => _onReveal(x, tier)); }
            }
            StartNext(_token, RevealLead);
            ProbeLog.Line("[箱子] 开箱用时 " + Ms(t0, Hitch.Now()) + " 毫秒（生成物品 " + Ms(t0, tSpawned) + "，建窗口 " + Ms(tSpawned, tWindow)
                + "，开背包 " + Ms(tWindow, tBag) + "，放进格子 " + Ms(tBag, Hitch.Now()) + "）");
        }

        private static string Ms(long from, long to) { return ((to - from) * 1000.0 / System.Diagnostics.Stopwatch.Frequency).ToString("0"); }


        private static void PlaceAtOpen(GameItem it, int tier, bool wasSeen, List<GameItem> shownNow)
        {
            string src = Src(it);
            var before = new HashSet<GameItem>();
            if (_grid.childItems != null) foreach (GameItem c in _grid.childItems) before.Add(c);
            int left = GraphUtils.TryAcceptAll(_grid, it, -1);
            var placed = new List<GameItem>();
            if (it.parentInventory == (GameInventory)_grid) placed.Add(it);

            if (_grid.childItems != null)
                foreach (GameItem c in _grid.childItems)
                    if (c != null && c != it && !before.Contains(c) && !_tier.ContainsKey(c)) { _tier[c] = tier; _src[c] = src; placed.Add(c); }
            if (it.parentInventory != (GameInventory)_grid)
            {
                if (left > 0 && (_filler.Contains(it) || ChalOf(it) == 2))
                {
                    DropExtra(it);
                }
                else if (left > 0)
                {
                    _noRoom.Add(it);
                    ProbeLog.Line("[箱子] " + it.identifier + " 格子放不下（剩 " + left + " 份），留在箱子里");
                }
                else
                {

                    _tier.Remove(it); _src.Remove(it);
                    ProbeLog.Line("[箱子] " + it.identifier + " 叠进了格子里已有的同种物品");
                    ProbeLog.Try("销毁叠进去的空壳", it.Destroy);
                }
            }
            foreach (GameItem p in placed)
            {
                DevPlanOrder.Add(src);
                if (wasSeen)
                {
                    _inBox.Add(p);
                    DevRevealOrder.Add(src);
                    shownNow.Add(p);
                    continue;
                }
                _pending.Add(p);
                _dur[p] = RevealSeconds(p.GetBaseValue(), tier);
                LootCover cover = null;
                ProbeLog.Try("盖上载入中", () => cover = LootCover.Attach(p));
                if (cover != null) _covers[p] = cover;
            }
        }


        private static void DropExtra(GameItem it)
        {
            bool extra = ChalOf(it) == 2;
            _tier.Remove(it); _src.Remove(it); _filler.Remove(it); _chal.Remove(it); _cond.Remove(it); _pure.Remove(it);
            ProbeLog.Line(extra ? "[箱子] 挑战本地多抽的 " + it.identifier + " 格子放不下，不刷" : "[箱子] 多刷的垃圾格子放不下，不刷");
            ProbeLog.Try("销毁放不下的多出的东西", it.Destroy);
        }


        private static void StartNext(int token, float lead)
        {
            _active = null;
            if (token != _token || _window == null) return;
            if (_pending.Count == 0) { ProbeLog.Line("[箱子] 箱子 " + _box + " 全部揭晓（格子里 " + _inBox.Count + " 件）"); return; }
            GameItem it = _pending[0];
            float d;
            if (!_dur.TryGetValue(it, out d)) d = RevealBaseSec;
#if !NR_RELEASE
            if (DevFastReveal) lead = d = 0f;
#endif
            _active = it;
            _activeEnd = Time.unscaledTime + lead + d;
            LootCover cover;
            if (_covers.TryGetValue(it, out cover) && cover != null) cover.Begin(Time.unscaledTime + lead, d);
            ModHelper.Delay(NightRunMod.Id, lead + d, () => ProbeLog.Try("揭晓一件", () => RevealOne(token, it)));
        }

        private static void RevealOne(int token, GameItem it)
        {
            if (token != _token || _window == null) return;

            if (!_pending.Remove(it)) { if (_active == it) StartNext(token, RevealGap); return; }
            _active = null;
            int rank;
            _tier.TryGetValue(it, out rank);
            LootCover cover;
            if (it.parentInventory == (GameInventory)_grid && _covers.TryGetValue(it, out cover) && cover != null)
            {
                _covers.Remove(it);
                ProbeLog.Try("揭晓动效", () => cover.Reveal(rank >= (int)LootTier.Hot));
            }
            else Uncover(it);
            if (it.parentInventory != (GameInventory)_grid)
            {
                _noRoom.Add(it);
                ProbeLog.Line("!! [箱子] 揭晓时 " + it.identifier + " 已经不在格子里，留在箱子里");
            }
            else
            {
                _inBox.Add(it);
                DevRevealOrder.Add(Src(it));
                int tier;
                _tier.TryGetValue(it, out tier);
                if (tier >= (int)LootTier.Jackpot) NightSfx.Mine("头彩", "fx_loot_jackpot");
                else if (tier >= (int)LootTier.Hot) NightSfx.Mine("抢手货", "fx_loot_hot");
                PlaySound(it.soundDragEnd, null);
                if (_onReveal != null) _onReveal(it, tier);
            }
            StartNext(token, RevealGap);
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

        internal static bool Foreign(GameItem item) { return _foreign.Contains(item); }

        internal static bool Kept(GameItem item) { return item != null && _kept.Contains(item); }


        private static void Removed(GameItem item)
        {
            if (_closing || _adding || item == null || !_inBox.Remove(item)) return;
            if (item == WindowPieces.Merging)
            {
                ProbeLog.Line("[箱子] " + item.identifier + " 并进箱子里的另一叠，不算拿走");
                _foreign.Remove(item);
                return;
            }

            _maybeTaken.Add(item);
            ModHelper.Delay(NightRunMod.Id, 0.15f, () => ProbeLog.Try("拿走一件", () => SettleTaken(item)));
        }

        private static readonly List<GameItem> _maybeTaken = new List<GameItem>();


        internal static bool Split(GameItem from, GameItem piece)
        {
            if (_window == null || _closing || !_inBox.Contains(from) || _foreign.Contains(from)) return false;
            _tier[piece] = _tier[from];
            _src[piece] = Src(from);
            _maybeTaken.Add(piece);
            WindowPieces.Wait(from, piece, () => _maybeTaken.Contains(piece), () => SettleTaken(piece));
            return true;
        }


        internal static void TakeAllNow()
        {
            if (_window == null) return;
            int ground;
            int left = TakeAll.Move(_inBox, _grid, "[箱子]", out ground);
            foreach (GameItem it in new List<GameItem>(_maybeTaken)) SettleTaken(it);
            RunSession.TakeAllReport(ground, left);
        }





        internal static int DevTakeAll()
        {
            if (_window == null) return 0;
            int n = 0;
            EmporiumEntry e = EmporiumEntry.Instance;
            if (e == null || e.afterhourInventory == null) return 0;
            foreach (GameItem it in new List<GameItem>(_pending))
            {

                Uncover(it);
                _unlock = true;
                int miss;
                try { miss = GraphUtils.TryAcceptAll(e.afterhourInventory, it, -1); }
                finally { _unlock = false; }
                if (miss > 0 || it.parentInventory == null || it.parentInventory == (GameInventory)_grid)
                {
                    LootCover again = null;
                    if (it.parentInventory == (GameInventory)_grid) ProbeLog.Try("盖回载入中", () => again = LootCover.Attach(it));
                    if (again != null) _covers[it] = again;
                    continue;
                }
                _pending.Remove(it);
                DevRevealOrder.Add(Src(it));
                if (_onReveal != null) { int tier; _tier.TryGetValue(it, out tier); _onReveal(it, tier); }
                ProbeLog.Line("[箱子] 拿走 " + it.identifier + "（" + it.name + "，没等揭晓）");
                _taken.Add(it);
                if (_onTaken != null) _onTaken(it);
                n++;
            }
            foreach (GameItem it in new List<GameItem>(_inBox))
            {
                ModHelper.MoveItemToAfterhours(it);
                if (it.parentInventory != (GameInventory)_grid) n++;
            }
            foreach (GameItem it in new List<GameItem>(_maybeTaken)) SettleTaken(it);
            return n;
        }





        internal static GameItem DevDragFirstOut(out string where)
        {
            where = "";
            if (_window == null || _inBox.Count == 0) return null;
            EmporiumEntry e = EmporiumEntry.Instance;
            if (e == null) return null;
            GameItem it = _inBox[0];
            GameItem pack = e.afterhourPocketSlotInvBackpack != null ? e.afterhourPocketSlotInvBackpack.childItem : null;
            if (pack != null && GraphUtils.TryAcceptAll(pack, it, -1) <= 0 && it.parentInventory != (GameInventory)_grid) where = "背包";
            foreach (GameSlotInventory pocket in new[] { e.afterhourPocketSlotInvLeft, e.afterhourPocketSlotInvRight })
                if (where == "" && pocket != null && pocket.childItem == null) { pocket.TryAcceptAll(it); if (pocket.childItem == it) where = "口袋"; }
            if (where == "" && e.afterhourInventory != null && GraphUtils.TryAcceptAll(e.afterhourInventory, it, -1) <= 0 && it.parentInventory != (GameInventory)_grid) where = "地面";
            foreach (GameItem m in new List<GameItem>(_maybeTaken)) SettleTaken(m);
            return where == "" ? null : it;
        }


        private static void SettleTaken(GameItem item)
        {
            if (!_maybeTaken.Remove(item) || _inBox.Contains(item)) return;
            if (_grid != null && item.parentInventory == (GameInventory)_grid) { _inBox.Add(item); RunSession.LootLanded(item); return; }
            if (WindowPieces.WentBack(item)) return;
            if (_foreign.Remove(item))
            {

                _tier.Remove(item); _src.Remove(item);
                ProbeLog.Line("[箱子] 拿回 " + item.identifier + "（" + item.name + "，自己放进来的）");
                if (OnForeignTaken != null) ProbeLog.Try("拿回一件", () => OnForeignTaken(item));
                return;
            }
            ProbeLog.Line("[箱子] 拿走 " + item.identifier + "（" + item.name + "）×" + Math.Max(1, item.unitCount));
            _taken.Add(item);
            if (_onTaken != null) _onTaken(item);
        }




        internal static void SettleNow(GameItem item)
        {
            if (_window == null || _closing || item == null || !_maybeTaken.Contains(item)) return;
            if (item.unitCount <= 0 || item.parentInventory == null || item.parentInventory == (GameInventory)_grid) return;
            SettleTaken(item);
        }




        internal static void AsMine(GameItem item)
        {
            if (item == null) return;
            _taken.Remove(item);
            _tier.Remove(item); _src.Remove(item);
        }


        internal static GameItem DevReturnLast()
        {
            if (_window == null || _grid == null || _taken.Count == 0) return null;
            GameItem it = _taken[_taken.Count - 1];
            GraphUtils.TryAcceptAll(_grid, it, -1);
            return it.parentInventory == (GameInventory)_grid ? it : null;
        }


        internal static int DevTakenCount { get { return _taken.Count; } }





        private static Pos _boxCell;


        internal static void Replace()
        {
            if (_window == null) return;
            ProbeLog.Try("重摆箱子窗口", () => Place(_boxCell));
        }


        public static void Forget()
        {
            _token++;
            _window = null; _grid = null; _box = -1;
            _adding = false; _closing = false; _unlock = false; _active = null;
            _maybeTaken.Clear(); _covers.Clear(); _dur.Clear(); _kept.Clear();
            _inBox.Clear(); _pending.Clear(); _noRoom.Clear(); _tier.Clear(); _src.Clear(); _taken.Clear(); _filler.Clear(); _chal.Clear(); _cond.Clear(); _pure.Clear(); _foreign.Clear();
            _onReveal = null; _onTaken = null; _onClosed = null; _onReturned = null;
        }


        private static readonly HashSet<GameItem> _foreign = new HashSet<GameItem>();

        internal static Action<GameItem> OnForeignPut, OnForeignTaken;

        internal static Action<GameItem> OnMade;

        internal static Func<GameItem, bool> FromHere;

        public static void Close()
        {
            if (_window == null) return;
            BagDock.Hold("loot", false);
            foreach (GameItem it in new List<GameItem>(_maybeTaken)) SettleTaken(it);
            _closing = true;
            _unlock = true;
            _token++;
            var left = new List<BoxItem>();
            var all = new List<GameItem>();
            all.AddRange(_inBox); all.AddRange(_pending); all.AddRange(_noRoom);
            var shown = new HashSet<GameItem>(_inBox);
            var once = new HashSet<GameItem>();
            GameGridInventory grid = _grid;
            foreach (GameItem it in all)
            {
                if (it == null || !once.Add(it)) continue;
                int tier;
                _tier.TryGetValue(it, out tier);

                Uncover(it);
                GameItem x = it;
                if (grid != null && it.parentInventory == (GameInventory)grid) ProbeLog.Try("从箱子格子里拿出来", () => grid.Expel(x));
                bool keep = it.parentInventory == null;
                if (!keep) ProbeLog.Line("!! [箱子] " + it.identifier + " 关上时拿不出格子，照旧销毁、下次按 id 重新生成");

                left.Add(new BoxItem { Id = Src(it), Units = Math.Max(1, it.unitCount), Tier = tier, Seen = shown.Contains(it), Kept = keep ? it : null, Filler = _filler.Contains(it), ChallengeKind = ChalOf(it), Foreign = _foreign.Contains(it), Condition = CondOf(it), Purity = PureOf(it) });
                if (keep) _kept.Add(it);
                else ProbeLog.Try("收回箱子里的物品", x.Destroy);
            }
            _covers.Clear(); _dur.Clear(); _active = null;
            _unlock = false;
            PixelWindow w = _window;
            int box = _box;
            Action<int, List<BoxItem>> done = _onClosed;
            _window = null; _grid = null; _box = -1;
            _inBox.Clear(); _pending.Clear(); _noRoom.Clear(); _tier.Clear(); _src.Clear(); _taken.Clear(); _filler.Clear(); _chal.Clear(); _cond.Clear(); _pure.Clear(); _foreign.Clear();
            _onReveal = null; _onTaken = null; _onClosed = null; _onReturned = null;

            w.closeCallback = null;
            ProbeLog.Try("藏箱子窗口", () => w.Hide());
            ModHelper.Delay(NightRunMod.Id, 0.5f, () => ProbeLog.Try("销毁箱子窗口", w.Destroy));
            _closing = false;
            ProbeLog.Line("[箱子] 关上箱子 " + box + "：剩 " + left.Count + " 件");
            WinReport.Closed("箱子窗口");
            if (done != null) done(box, left);
        }





        private static void Place(Pos boxCell)
        {
            if (_window == null) return;
            RectTransform w = _window.rectTransform, parent = w != null ? w.parent as RectTransform : null;
            if (parent == null) return;
            float cw = parent.rect.width, ch = parent.rect.height, ww = _window.widthPixels, wh = _window.heightPixels;


            float ax, ay, aw, ah;
            if (!WindowArea.Of(w, out ax, out ay, out aw, out ah)) { ax = 0f; ay = 0f; aw = cw; ah = ch; }

            float floor = ay - ah;

            float? bagTop = BagDock.VisibleTopIn(w);
            if (bagTop.HasValue && bagTop.Value < ay && bagTop.Value > floor) floor = bagTop.Value;



            float barScreenY;
            Canvas fc = parent.GetComponentInParent<Canvas>();
            Camera fcam = fc != null && fc.rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay ? fc.rootCanvas.worldCamera : null;
            Vector2 barLocal;
            if (BattleView.BarTopScreenY(out barScreenY)
                && RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, new Vector2(Screen.width / 2f, barScreenY), fcam, out barLocal))
            {
                float barTop = barLocal.y - parent.rect.yMax;
                if (barTop > floor && barTop < ay) floor = barTop;
            }
            else floor += aw * 84f / 1920f;
            Rect r;
            float bx0 = 0, bx1 = 0, by0 = 0, by1 = 0;
            bool haveBox = BattleView.CellsScreenRect(boxCell, 4, out r);
            if (haveBox)
            {
                Canvas sc = parent.GetComponentInParent<Canvas>();
                Camera cam = sc != null && sc.rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay ? sc.rootCanvas.worldCamera : null;
                Vector2 a, b;
                RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, new Vector2(r.xMin, r.yMin), cam, out a);
                RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, new Vector2(r.xMax, r.yMax), cam, out b);
                bx0 = a.x - parent.rect.xMin; bx1 = b.x - parent.rect.xMin;
                by0 = a.y - parent.rect.yMax; by1 = b.y - parent.rect.yMax;
            }
            float topMost = ay, lowMost = floor + wh;
            if (lowMost > topMost) lowMost = topMost;
            float minX = ax, maxX = Mathf.Max(ax, ax + aw - ww);
            var tries = new List<Vector2>();
            float midY = Mathf.Clamp((by0 + by1) / 2f + wh / 2f, lowMost, topMost);
            float midX = Mathf.Clamp((bx0 + bx1) / 2f - ww / 2f, minX, maxX);
            if (haveBox)
            {
                tries.Add(new Vector2(bx1 + 4f, midY));
                tries.Add(new Vector2(bx0 - 4f - ww, midY));
                tries.Add(new Vector2(midX, by1 + 4f + wh));
                tries.Add(new Vector2(midX, by0 - 4f));
            }
            tries.Add(new Vector2(ax + 4f, ay - 4f));
            Vector2 pick = tries[tries.Count - 1];
            foreach (Vector2 t in tries)
            {
                float x = Mathf.Clamp(t.x, minX, maxX), y = Mathf.Clamp(t.y, lowMost, topMost);
                bool overlap = haveBox && x < bx1 && x + ww > bx0 && y > by0 && y - wh < by1;
                if (!overlap) { pick = new Vector2(x, y); break; }
            }
            w.anchoredPosition = pick;
            DevPlacedAt = "窗口 " + pick + " 大小 " + ww + "x" + wh + "；箱子周围 4 格 x " + bx0.ToString("0") + "–" + bx1.ToString("0") + " y " + by0.ToString("0") + "–" + by1.ToString("0") + "；画布 " + cw.ToString("0") + "x" + ch.ToString("0") + "；画面条 (" + ax.ToString("0.#") + ", " + ay.ToString("0.#") + ") " + aw.ToString("0.#") + "x" + ah.ToString("0.#");
            ProbeLog.Line("[箱子] " + DevPlacedAt);
            WinReport.Note("箱子窗口", _window, "箱子 " + _box);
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
