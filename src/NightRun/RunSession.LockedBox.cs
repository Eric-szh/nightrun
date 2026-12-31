using System.Collections.Generic;
using NightRun.Rules;

namespace NightRun
{

    internal static partial class RunSession
    {

        private static LockedBox LockedNow { get { return _battle != null && _rooms.Now != null && _lootBox / 100 == _rooms.Now.Id ? _battle.LockedBoxOf(_lootBox % 100 - 1) : null; } }


        private static int LockOpened(int container, int layer)
        {
            RouteNode n = NowNode;
            LockedBox x = _battle.LockedBoxOf(container);
            LockedBoxKind k = _battle.KindOf(x);
            LockWindow.Close();
            if (_battle.StillLocked(x)) Toast.Info(Loc.T("nightrun.lockbox.tip_inner"));
            if (LootWindow.IsOpen) LootWindow.Close();
            if (n.Boxes == null) n.Boxes = new List<List<BoxItem>>();
            while (n.Boxes.Count <= container) n.Boxes.Add(new List<BoxItem>());
            List<BoxItem> goods = Loots.LockedLayer(n, container, k.Layers[layer], layer);
            LockOpen how = x.How(layer);
            List<BoxItem> gone = Loots.Ruin(n, container, layer, goods, how == LockOpen.Wrong ? k.WrongRuin : how == LockOpen.Pry ? k.PryRuin : 0);
            ProbeLog.Line("[上锁箱子] " + k.Id + " 第 " + layer + " 层开了（" + how + "）：" + string.Join("、", goods.ConvertAll(i => i.Id).ToArray())
                + (gone.Count > 0 ? "；毁了 " + string.Join("、", gone.ConvertAll(i => i.Id).ToArray()) : ""));
            n.Boxes[container].AddRange(goods);
            if (n.Boxes[container].Count > 0) { OpenBox(container); return gone.Count; }
            RecMark("箱子搬空");
            _battle.SetEmptied(container, true);
            RecFlush();
            return gone.Count;
        }


        private static void AddLocked(int container, List<BoxItem> left)
        {
            LockedBox x = _battle.LockedBoxOf(container);
            LockedBoxKind k = x != null ? _battle.KindOf(x) : null;
            if (k == null) return;
            for (int i = x.Layer; i < k.Layers.Length; i++) left.AddRange(Loots.LockedLayer(NowNode, container, k.Layers[i], i));
        }


        internal static void CountLockTools()
        {
            if (!_battle.ToolsDiffer(HasCarried)) return;
            RecMark("工具");
            _battle.CountTools(HasCarried);
            RecFlush();
            PlayScreen.Outside(OutsidePart.Bag);
        }


        private static void TellTook(GameItem item)
        {
            if (LockedNow == null) return;
            RecMark("拿走上锁箱子里的");
            _battle.Took(_lootBox % 100 - 1, LootWindow.Src(item) ?? item.identifier);
            RecFlush();
        }
    }
}
