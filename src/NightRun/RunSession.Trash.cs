using System;
using System.Collections.Generic;
using NightRun.Rules;

namespace NightRun
{




    internal static partial class RunSession
    {

        private static readonly List<GameItem> _trashInner = new List<GameItem>();


        private static List<GameItem> TrashTree(GameItem item)
        {
            var all = new List<GameItem> { item };
            ProbeLog.Try("销毁格子：里面的东西", () => { foreach (GameItem c in item.FindAllChildItems()) if (c != null && c != item) all.Add(c); });
            return all;
        }


        internal static void TrashTook(GameItem item)
        {
            if (item == null || !Active || _carried == null) return;
            _trashInner.Clear();
            foreach (GameItem it in TrashTree(item))
                if (TrashLeave(it) && it != item) _trashInner.Add(it);
            TrashCells(item);
        }

        private static bool TrashLeave(GameItem item)
        {
            bool gone = false;
            ProbeLog.Try("销毁格子：从带着的里去掉", () => gone = BookOut(item, BookRules.TrashIn));
            return gone;
        }


        internal static void TrashGaveBack(GameItem item)
        {
            if (item == null || !Active) return;
            var back = new List<GameItem> { item };
            back.AddRange(_trashInner);
            _trashInner.Clear();
            ProbeLog.Try("销毁格子：登记回带着的", () => BookIn(back, BookRules.TrashBack));
            TrashCells(item);
            ProbeLog.Try("销毁格子：战斗画面跟上", BattleView.RefreshAfterMenuClose);
        }


        private static void TrashCells(GameItem item)
        {
            if (!TrashTree(item).Exists(GameBridge.IsCellItem) || _carried == null || _state == null) return;
            ProbeLog.Try("销毁格子：备用电池", () => _carried.Book.Cells(CellRules.Trash));
        }






        internal static List<Dictionary<string, object>> TrashAppraise(GameItem root)
        {
            var told = new List<Dictionary<string, object>>();
            ProbeLog.Try("销毁前读价值", () =>
            {
                List<GameItem> tree = TrashTree(root);
                var worth = new long[tree.Count];
                var own = new long[tree.Count];
                bool alone = root.IsTag("IGNORE_CHILD_VALUE");
                for (int i = 0; i < tree.Count; i++)
                {
                    bool unpriced = i > 0 && (alone || tree[i].IsTag("ITEM_BEHIND_LOCK_TAG"));
                    worth[i] = own[i] = unpriced ? 0L : tree[i].GetCurrentValue(false, true, true, false, 0L);
                }
                List<List<GameItem>> inside = tree.ConvertAll(TrashTree);
                for (int i = 1; i < tree.Count; i++)
                    if (worth[i] != 0L) own[TrashPricedIn(tree, inside, i)] -= worth[i];
                long sum = 0L;
                for (int i = 0; i < tree.Count; i++)
                {
                    if (own[i] < 0L) { ProbeLog.Line("[销毁] !! " + tree[i].identifier + " 自己的价减出 " + own[i] + "，按 0 算"); own[i] = 0L; }
                    sum += own[i];
                    told.Add(new Dictionary<string, object> { { "id", tree[i].identifier }, { "value", own[i] }, { "count", Math.Max(1, tree[i].unitCount) } });
                }
                if (sum != worth[0]) ProbeLog.Line("[销毁] !! " + root.identifier + " 各件的价合计 " + sum + "，提示框是 " + worth[0]);
            });
            return told;
        }


        private static int TrashPricedIn(List<GameItem> tree, List<List<GameItem>> inside, int i)
        {
            int best = 0;
            for (int j = 1; j < tree.Count; j++)
                if (j != i && inside[j].Count < inside[best].Count && inside[j].Contains(tree[i])
                    && !tree[j].IsTag("ITEM_BEHIND_LOCK_TAG") && !tree[j].IsTag("IGNORE_CHILD_VALUE")) best = j;
            return best;
        }


        internal static void TrashForgetDestroyed(GameItem item)
        {
            if (item == null) return;
            ProbeLog.Try("销毁前对箱子里包里的货", () => SettleInside(LootWindow.BoxTops()));
            foreach (GameItem it in TrashTree(item))
            {
                if (it != item && Active && _carried != null) TrashLeave(it);
                _loot.Forget(it);
                _trip.Pulled.Remove(it);
                if (_carried != null) _carried.Forget(it);
            }
            _trashInner.Clear();
        }


        internal static void TrashChanged()
        {
            Drugs.Later(() =>
            {
                if (SummaryView.IsOpen) ShowSummary();
                else if (Active && _route != null && _battle == null && RouteView.IsOpen) ShowRouteSoon();
                else if (BattleView.IsOpen) BattleView.RefreshAfterMenuClose();
            });
        }


        internal static void TrashHint(string text, bool first)
        {
            Toast.Bad(text);
        }
    }
}
