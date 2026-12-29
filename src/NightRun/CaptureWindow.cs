using System;
using System.Collections.Generic;
using UnityEngine;

namespace NightRun
{










    internal static class CaptureWindow
    {

        private sealed class Pieces : WindowPieces
        {
            internal Pieces() : base("[缴获]", "缴获窗口", "一件缴获", "关上时放到地面") { }
            protected override bool Mine(GameItem item) { return _mine.Contains(item); }
            protected override void Adopt(GameItem piece, GameItem from) { _mine.Add(piece); }
            protected override void Disown(GameItem shell) { _mine.Remove(shell); }
            protected override void Showed(GameItem item) { _revealed.Add(item); }
            protected override void Announce(GameItem item) { if (_onReveal != null) _onReveal(item); }
            protected override void Place() { CaptureWindow.Place(); }
            protected override void ForgetMore() { _mine.Clear(); _revealed.Clear(); _onReveal = null; _onClosed = null; }
        }

        private static readonly Pieces P = new Pieces();
        private static readonly HashSet<GameItem> _mine = new HashSet<GameItem>();
        private static readonly HashSet<GameItem> _revealed = new HashSet<GameItem>();
        private static Action<GameItem> _onReveal;
        private static Action<List<GameItem>, HashSet<GameItem>> _onClosed;
        private static bool _skip;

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


        internal static int DevNoRoom { get { return P.NoRoom.Count; } }
        internal static string DevPlacedAt = "";

        internal static string DevGridSize = "";

        internal static bool DevSneakIn(GameItem it)
        {
            if (P.Grid == null || it == null) return false;
            P.Adding = true;
            try { P.Grid.TryAcceptAll(it); }
            finally { P.Adding = false; }
            return it.parentInventory == (GameInventory)P.Grid;
        }






        public static void Open(string title, List<GameItem> items, Action<GameItem> onReveal, Action<GameItem> onTaken, Action<GameItem> onReturned,
            Action<List<GameItem>, HashSet<GameItem>> onClosed, GameItem pinFirst = null)
        {
            Close();
            P.Begin();
            _onReveal = onReveal; P.OnTaken = onTaken; P.OnReturned = onReturned; _onClosed = onClosed;
            DevPlanOrder.Clear();
            _skip = ModSettings.SkipReveal;

            var order = new List<GameItem>();
            foreach (GameItem it in items) if (it != null) { order.Add(it); _mine.Add(it); }

            order.Sort((a, b) => a.GetBaseValue().CompareTo(b.GetBaseValue()));

            if (pinFirst != null && order.Remove(pinFirst)) order.Insert(0, pinFirst);




            var boxes = new List<int[]>();
            foreach (GameItem it in order)
            {
                int[] size = WindowPieces.SizeOf(it);
                if (size != null) boxes.Add(size);
            }
            int gw, gh;
            Rules.GridFit.Fit(boxes, LootWindow.CaptureGridW, LootWindow.CaptureGridH, out gw, out gh);
            if (gw != LootWindow.CaptureGridW || gh != LootWindow.CaptureGridH)
                ProbeLog.Line("[缴获] 平时的格子放不下这一批（" + boxes.Count + " 件），格子撑到 " + gw + "×" + gh);
            DevGridSize = gw + "×" + gh;
            P.MakeGrid(gw, gh);
            P.Show(title, "nightrun_capture", TakeAllNow, Close);

            BagDock.Hold("capture", true);
            P.Replace();

            NightSfx.Original("OPEN_CASE_PLASTIC1", "OPEN_CASE_PLASTIC");
            PlaceAll(order);
            ProbeLog.Line("[缴获] 打开缴获窗口：" + P.Pending.Count + " 件放进格子" + (P.NoRoom.Count > 0 ? "，放不下 " + P.NoRoom.Count + " 件（关上时放到地面）" : "")
                + "；出场顺序 " + string.Join("、", P.Pending.ConvertAll(i => i.identifier + "(" + P.Dur[i].ToString("0.0") + " 秒)").ToArray()));
            P.StartReveal();
        }


        internal static void Add(List<GameItem> items)
        {
            bool idle = P.Pending.Count == 0;
            _mine.UnionWith(items);
            PlaceAll(items);
            ProbeLog.Line("[缴获] 开着的窗口加进 " + items.Count + " 件");
            if (idle) P.StartReveal();
        }

        private static void PlaceAll(List<GameItem> items)
        {
            P.Adding = true;
            try { foreach (GameItem it in items) { GameItem x = it; ProbeLog.Try("缴获窗口放一件", () => P.PlaceAtOpen(x, _skip)); } }
            finally { P.Adding = false; }
            int shown = P.AnnounceShown();
            if (_skip) ProbeLog.Line("[缴获] 模组设置跳过揭晓：" + shown + " 件直接露出");
        }


        internal static bool Split(GameItem from, GameItem piece)
        {
            if (!P.Split(from, piece)) return false;
            _revealed.Add(piece);
            return true;
        }


        internal static bool DevMayRemoveCovered()
        {
            if (P.Window == null || P.Pending.Count == 0) return false;
            GameItem it = P.Pending[P.Pending.Count - 1];
            bool may = true;
            ProbeLog.Try("问盖着的能不能拿", () => may = it.MayRemove());
            return may;
        }


        public static void Forget() { P.Begin(); }





        public static void Close() { CloseWith(null); }


        public static void CloseWith(Action<List<GameItem>, HashSet<GameItem>> instead)
        {
            if (P.Window == null) return;
            BagDock.Hold("capture", false);
            P.StartClose();
            var left = new List<GameItem>();
            List<GameItem> all = P.Items();
            all.AddRange(P.NoRoom);


            if (P.Grid != null && P.Grid.childItems != null)
                foreach (GameItem c in new List<GameItem>(P.Grid.childItems))
                    if (c != null && !all.Contains(c)) { all.Add(c); ProbeLog.Line("[缴获] 格子里有没登记的 " + c.identifier + "（别处放进来的），关上时一起放到地面"); }
            foreach (GameItem it in all)
            {
                if (it == null || left.Contains(it)) continue;
                P.Uncover(it);
                left.Add(it);
            }
            var revealed = new HashSet<GameItem>(_revealed);
            Action<List<GameItem>, HashSet<GameItem>> done = instead ?? _onClosed;
            ProbeLog.Line("[缴获] 关上缴获窗口：没拿的 " + left.Count + " 件（揭晓过的 " + revealed.Count + " 件里还剩 " + left.FindAll(revealed.Contains).Count + " 件），放到地面");

            P.Unlock = true;
            try { if (done != null) ProbeLog.Try("没拿的缴获放到地面", () => done(left, revealed)); }
            finally { P.Unlock = false; }
            P.EndClose();
        }






        internal static List<GameItem> Abort()
        {
            var back = new List<GameItem>();
            BagDock.Hold("capture", false);
            P.StartClose();
            P.Unlock = true;
            try
            {
                foreach (GameItem it in new List<GameItem>(_mine))
                {
                    if (it == null || P.Taken.Contains(it)) continue;
                    P.TakeOut(it);
                    back.Add(it);
                }
            }
            finally { P.Unlock = false; }
            P.EndClose();
            ProbeLog.Line("[缴获] 缴获窗口建不出来，收回 " + back.Count + " 件交给调用方放到地面");
            return back;
        }








        private static void Place()
        {
            RectTransform w = P.Window.rectTransform, parent = w != null ? w.parent as RectTransform : null;
            if (parent == null) return;
            float cw = parent.rect.width, ch = parent.rect.height, ww = P.Window.widthPixels, wh = P.Window.heightPixels;


            float ax, ay, aw, ah;
            if (!WindowArea.Of(w, out ax, out ay, out aw, out ah)) { ax = 0f; ay = 0f; aw = cw; ah = ch; }
            float k = aw / 1920f;

            float floor = BagLift.FloorFor(w, ay, ah, out _);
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
    }
}
