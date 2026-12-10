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
                if (TrashUnregister(it) && it != item) _trashInner.Add(it);
            TrashCells(item);
        }

        private static bool TrashUnregister(GameItem item)
        {
            Battle b = _battle;
            bool gone = false;
            ProbeLog.Try("销毁格子：从带着的里去掉", () => gone = GameBridge.UnregisterFound(_carried, item,
                (kind, n) =>
                {
                    if (_state != null) _state.Items[(int)kind] = Math.Max(0, _state.Items[(int)kind] - n);
                    if (b != null) b.Player.Items[(int)kind] = Math.Max(0, b.Player.Items[(int)kind] - n);
                },
                (key, n) =>
                {
                    if (_state != null) AddAmmo(_state.Ammo, key, -n);
                    if (b != null) AddAmmo(b.Player.Ammo, key, -n);
                },
                "放进销毁格子"));
            return gone;
        }


        internal static void TrashGaveBack(GameItem item)
        {
            if (item == null || !Active) return;
            var back = new List<GameItem> { item };
            back.AddRange(_trashInner);
            _trashInner.Clear();
            ProbeLog.Try("销毁格子：登记回带着的", () => RegisterFound(back));
            TrashCells(item);
            ProbeLog.Try("销毁格子：战斗画面跟上", BattleView.RefreshAfterMenuClose);
        }


        private static void TrashCells(GameItem item)
        {
            if (!TrashTree(item).Exists(GameBridge.IsCellItem) || _carried == null || _state == null) return;
            ProbeLog.Try("销毁格子：备用电池", () => { GameBridge.RefreshCells(_carried, _state, "销毁格子动了电池"); SyncCellsToBattle(); });
        }


        internal static void TrashForgetDestroyed(GameItem item)
        {
            if (item == null) return;
            foreach (GameItem it in TrashTree(item))
            {
                if (it != item && Active && _carried != null) TrashUnregister(it);
                _loot.Remove(it);
                _pulled.Remove(it);
                if (_carried != null) _carried.Forget(it);
            }
            _trashInner.Clear();
        }


        internal static void TrashChanged()
        {
            Drugs.Later(() =>
            {
                if (SummaryView.IsOpen) ShowSummary(_summaryDown, _summaryLoot);
                else if (Active && _route != null && _battle == null && RouteView.IsOpen) ShowRoute();
                else if (BattleView.IsOpen) BattleView.RefreshAfterMenuClose();
            });
        }


        internal static void TrashHint(string text, bool first)
        {
            Toast.Bad(text);
        }
    }
}
