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


        private sealed class Pieces : WindowPieces
        {
            internal Pieces() : base("[箱子]", "箱子窗口", "一件", "留在箱子里") { }
            protected override bool Mine(GameItem item) { return _tier.ContainsKey(item); }
            protected override void Adopt(GameItem piece, GameItem from) { _tier[piece] = _tier[from]; _src[piece] = Src(from); }
            protected override void Disown(GameItem shell) { _tier.Remove(shell); _src.Remove(shell); }
            protected override int TierOf(GameItem item) { int t; _tier.TryGetValue(item, out t); return t; }
            protected override string NameOf(GameItem item) { return Src(item); }

            protected override bool Accepts(GameItem item) { return Mine(item) || !GameBridge.BackpackRefuses(item); }
            protected override bool Arrived(GameItem item)
            {
                if (Mine(item)) return true;

                bool back = FromHere != null && FromHere(item);
                _tier[item] = 0;
                _src[item] = item.identifier;
                if (back) { Taken.Add(item); return true; }

                _foreign.Add(item);
                Landed(item);
                ProbeLog.Line("[箱子] 放进 " + item.identifier + "（" + item.name + "，不是箱子里原来的）");
                if (OnForeignPut != null) ProbeLog.Try("放进一件", () => OnForeignPut(item));
                return false;
            }
            protected override bool Drop(GameItem item)
            {
                if (!_filler.Contains(item) && ChalOf(item) != 2) return false;
                DropExtra(item);
                return true;
            }
            protected override void Showed(GameItem item) { DevRevealOrder.Add(Src(item)); }
            protected override void Chime(GameItem item)
            {
                int tier = TierOf(item);
                if (tier >= (int)LootTier.Jackpot) NightSfx.Mine("头彩", "fx_loot_jackpot");
                else if (tier >= (int)LootTier.Hot) NightSfx.Mine("抢手货", "fx_loot_hot");
            }
            protected override void Announce(GameItem item) { if (_onReveal != null) _onReveal(item, TierOf(item)); }
            protected override void MergedInside(GameItem item)
            {
                ProbeLog.Line("[箱子] " + item.identifier + " 并进箱子里的另一叠，不算拿走");
                _foreign.Remove(item);
            }

            protected override bool TookOwn(GameItem item)
            {
                if (!_foreign.Remove(item)) return false;
                Disown(item);
                ProbeLog.Line("[箱子] 拿回 " + item.identifier + "（" + item.name + "，自己放进来的）");
                if (OnForeignTaken != null) ProbeLog.Try("拿回一件", () => OnForeignTaken(item));
                return true;
            }
            protected override void Place() { LootWindow.Place(_boxCell); }
            protected override void ForgetMore()
            {
                _box = -1;
                _tier.Clear(); _src.Clear(); _filler.Clear(); _chal.Clear(); _cond.Clear(); _pure.Clear(); _foreign.Clear();
                _onReveal = null; _onClosed = null;
            }
        }

        private static readonly Pieces P = new Pieces();
        private static int _box = -1;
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
        private static Action<int, List<BoxItem>> _onClosed;

        private static readonly HashSet<GameItem> _kept = new HashSet<GameItem>();

        public static bool IsOpen { get { return P.IsOpen; } }
        internal static bool Emptied { get { return P.Emptied; } }
        internal static bool Holds(GameItem item) { return P.Holds(item); }
        internal static bool Shown(GameItem item) { return P.Shown(item); }
        internal static bool Within(GameItem item) { return P.Within(item); }
        internal static void SettleNow(GameItem item) { P.SettleNow(item); }
        internal static void TakeAllNow() { P.TakeAllNow(); }
        internal static void Replace() { P.Replace(); }
        internal static PixelWindow Window { get { return P.Window; } }
        internal static GameGridInventory DevGrid { get { return P.Grid; } }
        internal static int DevShown { get { return P.InBox.Count; } }
        internal static int DevPending { get { return P.Pending.Count; } }
        internal static int DevCovered { get { return P.Covers.Count; } }
        internal static int DevTakenCount { get { return P.Taken.Count; } }
        internal static bool DevIsCovered(GameItem it) { return it != null && P.Covers.ContainsKey(it); }
        internal static bool DevRevealed { get { return P.AllRevealed; } }
        internal static bool DevTaking { get { return P.Taking; } }
        internal static float DevSecondsLeft { get { return P.SecondsLeft; } }
        internal static List<GameItem> DevItems() { return P.Items(); }
        internal static GameItem DevDragFirstOut(out string where) { return P.DragFirstOut(out where); }
        internal static readonly List<string> DevPlanOrder = P.PlanOrder;


        internal static List<GameItem> LeftItems()
        {
            var l = new List<GameItem>();
            foreach (GameItem it in _kept) if (it != null && it.parentInventory == null) l.Add(it);
            if (P.Window != null && P.Grid != null && P.Grid.childItems != null) foreach (GameItem it in P.Grid.childItems) if (it != null && !l.Contains(it)) l.Add(it);
            foreach (GameItem it in P.NoRoom) if (it != null && !l.Contains(it)) l.Add(it);
            return l;
        }


        internal static List<GameItem> BoxTops()
        {
            var l = new List<GameItem>();
            if (P.Window != null) foreach (GameItem it in P.InBox) if (it != null && !_foreign.Contains(it)) l.Add(it);
            return l;
        }


        internal static List<GameItem> OwnTops() { return P.Window != null ? P.InBox.FindAll(it => it != null && _foreign.Contains(it)) : new List<GameItem>(); }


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







        public static void Focus()
        {
            if (P.Window == null) return;
            Vector2 before = P.Window.rectTransform != null ? P.Window.rectTransform.anchoredPosition : Vector2.zero;
            ProbeLog.Try("箱子窗口提到前面", () => P.Window.ToFront(true));
            Vector2 after = P.Window.rectTransform != null ? P.Window.rectTransform.anchoredPosition : Vector2.zero;
            ProbeLog.Line("[箱子] 箱子 " + _box + " 的窗口已经开着，提到前面（不重开）：位置 " + before + (after == before ? " 没动" : " → " + after));
        }
        public static int Box { get { return _box; } }


        internal static readonly List<string> DevRevealOrder = new List<string>();
#if !NR_RELEASE

        internal static bool DevFastReveal;
#endif
        internal static string DevPlacedAt = "";

        internal static string DevTitle = "";





        public static void Open(int box, string title, List<BoxItem> contents, Pos boxCell,
            Action<GameItem, int> onReveal, Action<GameItem> onTaken, Action<int, List<BoxItem>> onClosed, Action<GameItem> onReturned = null)
        {
            Close();
            P.Begin();
            _box = box; _boxCell = boxCell;
            _onReveal = onReveal; P.OnTaken = onTaken; _onClosed = onClosed; P.OnReturned = onReturned;
            DevRevealOrder.Clear(); DevPlanOrder.Clear();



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
                shapes.Add(WindowPieces.SizeOf(x) ?? new[] { 1, 1 });
                optional[i] = _filler.Contains(x) || ChalOf(x) == 2;
            }
            int gw, gh;
            bool[] drop = GridFit.BoxPlan(shapes, optional, GridW, GridH, out gw, out gh);
            for (int i = spawned.Count - 1; i >= 0; i--)
                if (drop[i]) { DropExtra(spawned[i].Key); spawned.RemoveAt(i); }
            if (gw != GridW || gh != GridH)
                ProbeLog.Line("[箱子] 平时的格子放不下箱子里的真货，格子撑到 " + gw + "×" + gh);
            P.MakeGrid(gw, gh);
            long tSpawned = Hitch.Now();
            DevTitle = title;
            P.Show(title, "nightrun_box", TakeAllNow, Close);

            long tWindow = Hitch.Now();
            BagDock.Hold("loot", true);
            long tBag = Hitch.Now();
            P.Replace();





            var noStack = new Dictionary<GameItem, Func<GameItem, GameItem, bool>>();
            foreach (GameItem f in _foreign) { noStack[f] = f.mayStackItemFunc; f.mayStackItemFunc = (a, b) => false; }
            P.Adding = true;
            try
            {
                foreach (KeyValuePair<GameItem, int> kv in spawned)
                    ProbeLog.Try("箱子里放一件", () => P.PlaceAtOpen(kv.Key, seen.Contains(kv.Key)));
            }
            finally
            {
                P.Adding = false;
                foreach (KeyValuePair<GameItem, Func<GameItem, GameItem, bool>> kv in noStack) if (kv.Key != null) kv.Key.mayStackItemFunc = kv.Value;
            }

            List<GameItem> junkFirst = P.Pending.FindAll(i => _filler.Contains(i));
            if (junkFirst.Count > 0) { P.Pending.RemoveAll(i => _filler.Contains(i)); P.Pending.InsertRange(0, junkFirst); }

            NightSfx.Original("OPEN_CASE_PLASTIC1", "OPEN_CASE_PLASTIC");
            ProbeLog.Line("[箱子] 打开箱子 " + box + (skip ? "（模组设置跳过揭晓）" : "") + "：" + (P.InBox.Count + P.Pending.Count) + " 件放进格子（揭晓过的 " + P.InBox.Count + " 件直接露出、盖着的 " + P.Pending.Count + " 件；上次关上时留着、放回同一件的 " + reused + " 件）"
                + (P.NoRoom.Count > 0 ? "，放不下 " + P.NoRoom.Count + " 件" : "") + "；出场顺序 "
                + string.Join("、", P.Pending.ConvertAll(i => i.identifier + "(" + _tier[i] + "，" + P.Dur[i].ToString("0.0") + " 秒)").ToArray()));


            P.AnnounceShown();
            P.StartReveal();
            ProbeLog.Line("[箱子] 开箱用时 " + Ms(t0, Hitch.Now()) + " 毫秒（生成物品 " + Ms(t0, tSpawned) + "，建窗口 " + Ms(tSpawned, tWindow)
                + "，开背包 " + Ms(tWindow, tBag) + "，放进格子 " + Ms(tBag, Hitch.Now()) + "）");
        }

        private static string Ms(long from, long to) { return ((to - from) * 1000.0 / System.Diagnostics.Stopwatch.Frequency).ToString("0"); }


        private static void DropExtra(GameItem it)
        {
            bool extra = ChalOf(it) == 2;
            _tier.Remove(it); _src.Remove(it); _filler.Remove(it); _chal.Remove(it); _cond.Remove(it); _pure.Remove(it);
            ProbeLog.Line(extra ? "[箱子] 挑战本地多抽的 " + it.identifier + " 格子放不下，不刷" : "[箱子] 多刷的垃圾格子放不下，不刷");
            ProbeLog.Try("销毁放不下的多出的东西", it.Destroy);
        }


        internal static bool Foreign(GameItem item) { return _foreign.Contains(item); }

        internal static bool Kept(GameItem item) { return item != null && _kept.Contains(item); }


        internal static bool Split(GameItem from, GameItem piece) { return !_foreign.Contains(from) && P.Split(from, piece); }





        internal static int DevTakeAll()
        {
            if (P.Window == null) return 0;
            int n = 0;
            EmporiumEntry e = EmporiumEntry.Instance;
            if (e == null || e.afterhourInventory == null) return 0;
            foreach (GameItem it in new List<GameItem>(P.Pending))
            {

                P.Uncover(it);
                P.Unlock = true;
                int miss;
                try { miss = GraphUtils.TryAcceptAll(e.afterhourInventory, it, -1); }
                finally { P.Unlock = false; }
                if (miss > 0 || it.parentInventory == null || it.parentInventory == (GameInventory)P.Grid)
                {
                    if (it.parentInventory == (GameInventory)P.Grid) P.Cover(it);
                    continue;
                }
                P.Pending.Remove(it);
                DevRevealOrder.Add(Src(it));
                if (_onReveal != null) { int tier; _tier.TryGetValue(it, out tier); _onReveal(it, tier); }
                ProbeLog.Line("[箱子] 拿走 " + it.identifier + "（" + it.name + "，没等揭晓）");
                P.Taken.Add(it);
                if (P.OnTaken != null) P.OnTaken(it);
                n++;
            }
            foreach (GameItem it in new List<GameItem>(P.InBox))
            {
                ModHelper.MoveItemToAfterhours(it);
                if (it.parentInventory != (GameInventory)P.Grid) n++;
            }
            P.SettleAll();
            return n;
        }




        internal static void AsMine(GameItem item)
        {
            if (item == null) return;
            P.Taken.Remove(item);
            _tier.Remove(item); _src.Remove(item);
        }


        internal static GameItem DevReturnLast()
        {
            if (P.Window == null || P.Grid == null || P.Taken.Count == 0) return null;
            GameItem it = P.Taken[P.Taken.Count - 1];
            GraphUtils.TryAcceptAll(P.Grid, it, -1);
            return it.parentInventory == (GameInventory)P.Grid ? it : null;
        }

        private static Pos _boxCell;


        public static void Forget() { P.Begin(); _kept.Clear(); }


        private static readonly HashSet<GameItem> _foreign = new HashSet<GameItem>();

        internal static Action<GameItem> OnForeignPut, OnForeignTaken;

        internal static Action<GameItem> OnMade;

        internal static Func<GameItem, bool> FromHere;





        public static void Close()
        {
            if (P.Window == null) return;
            BagDock.Hold("loot", false);
            P.StartClose();
            P.Unlock = true;
            var left = new List<BoxItem>();
            List<GameItem> all = P.Items();
            all.AddRange(P.NoRoom);
            var shown = new HashSet<GameItem>(P.InBox);
            var once = new HashSet<GameItem>();
            foreach (GameItem it in all)
            {
                if (it == null || !once.Add(it)) continue;
                int tier;
                _tier.TryGetValue(it, out tier);

                P.TakeOut(it);
                bool keep = it.parentInventory == null;
                if (!keep) ProbeLog.Line("!! [箱子] " + it.identifier + " 关上时拿不出格子，照旧销毁、下次按 id 重新生成");

                left.Add(new BoxItem { Id = Src(it), Units = Math.Max(1, it.unitCount), Tier = tier, Seen = shown.Contains(it), Kept = keep ? it : null, Filler = _filler.Contains(it), ChallengeKind = ChalOf(it), Foreign = _foreign.Contains(it), Condition = CondOf(it), Purity = PureOf(it) });
                if (keep) _kept.Add(it);
                else ProbeLog.Try("收回箱子里的物品", it.Destroy);
            }
            P.Unlock = false;
            int box = _box;
            Action<int, List<BoxItem>> done = _onClosed;
            P.EndClose();
            ProbeLog.Line("[箱子] 关上箱子 " + box + "：剩 " + left.Count + " 件");
            WinReport.Closed("箱子窗口");
            if (done != null) done(box, left);
        }





        private static void Place(Pos boxCell)
        {
            RectTransform w = P.Window.rectTransform, parent = w != null ? w.parent as RectTransform : null;
            if (parent == null) return;
            float cw = parent.rect.width, ch = parent.rect.height, ww = P.Window.widthPixels, wh = P.Window.heightPixels;


            float ax, ay, aw, ah;
            if (!WindowArea.Of(w, out ax, out ay, out aw, out ah)) { ax = 0f; ay = 0f; aw = cw; ah = ch; }


            bool barOpen;
            float floor = BagLift.FloorFor(w, ay, ah, out barOpen);
            if (!barOpen) floor += aw * 84f / 1920f;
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
            WinReport.Note("箱子窗口", P.Window, "箱子 " + _box);
        }
    }
}
