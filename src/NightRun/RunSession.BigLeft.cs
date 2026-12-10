using System.Collections.Generic;
using NightRun.Rules;

namespace NightRun
{











    internal static partial class RunSession
    {
        private static readonly RoomStash<GameItem> _bigLeft = new RoomStash<GameItem>();
        private static readonly Dictionary<GameItem, GunDrop> _bigDrops = new Dictionary<GameItem, GunDrop>();

        private static readonly List<GameItem> _bigHere = new List<GameItem>();

        private static int _bigEntering = -1;


        internal static int DevBigLossPct = -1;

        internal static bool DevBigForceRoll;
        internal static int DevNodeId { get { return _node != null ? _node.Id : -1; } }
        internal static int DevBigLeftCount(int room) { return _bigLeft.Count(room); }
        internal static int DevBigHereCount { get { return _bigHere.Count; } }
        internal static readonly List<string> DevBigLastLost = new List<string>();


        private static bool LeaveBig(GameItem it, bool isGun, GunDrop d)
        {
            GameInventory inv = it.parentInventory;
            if (inv != null) ProbeLog.Try("比地面大的缴获拿出缴获窗口", () => inv.Expel(it));
            if (it.parentInventory != null) { ProbeLog.Line("!! [缴获] " + it.identifier + " 拿不出缴获窗口，销毁"); return false; }
            int room = _node != null ? _node.Id : -1;
            if (isGun) _bigDrops[it] = d;
            if (room >= 0 && room == _bigEntering)
            {
                _bigHere.Add(it);
                ProbeLog.Line("[缴获] " + it.identifier + "（" + it.name + "）比地面大，留在这一间 #" + room + "，离开时放进缴获窗口");
            }
            else
            {
                _bigLeft.Put(room, new[] { it });
                ProbeLog.Line("[缴获] " + it.identifier + "（" + it.name + "）比地面大，留在 #" + room + "（那间现在留着 " + _bigLeft.Count(room) + " 件）");
            }
            return true;
        }





        private static string TakeBigLeft(RouteNode n)
        {
            DevBigLastLost.Clear();
            bool roll = _node == null || _node.Id != n.Id || DevBigForceRoll;
            DevBigForceRoll = false;
            _bigEntering = n.Id;
            List<GameItem> items = _bigLeft.Take(n.Id);
            if (items.Count == 0) return "";
            int pct = DevBigLossPct >= 0 ? DevBigLossPct : ModSettings.GroundLossPct(Cfg.GroundLossPct);
            DevBigLossPct = -1;
            var exempt = new List<bool>();
            foreach (GameItem it in items) exempt.Add(!roll);
            bool[] lost = RoomStash<GameItem>.Roll(exempt, pct, _rng);
            var names = new List<string>();
            for (int i = 0; i < items.Count; i++)
            {
                GameItem it = items[i];
                if (it == null) continue;
                if (lost[i])
                {
                    names.Add(HomeReturn.NameOf(it));
                    _bigDrops.Remove(it);
                    ProbeLog.Try("销毁丢了的比地面大的缴获", () => it.Destroy());
                    continue;
                }
                _bigHere.Add(it);
            }
            DevBigLastLost.AddRange(names);
            ProbeLog.Line("[缴获] 进 #" + n.Id + "：留着的比地面大的 " + items.Count + " 件" + (roll ? "，掷了（" + pct + "%）" : "，没离开过，不掷")
                + "，丢了 " + names.Count + " 件" + (names.Count > 0 ? "：" + string.Join("、", names.ToArray()) : "") + "；离开时放进缴获窗口 " + _bigHere.Count + " 件");
            if (names.Count == 0) return "";
            return Loc.T("nightrun.log.ground_lost", string.Join(Loc.T("nightrun.run.list_sep"), names.ToArray()));
        }


        private static void AddBigHere(List<GameItem> items)
        {
            _bigEntering = -1;
            foreach (GameItem it in _bigHere)
            {
                if (it == null) continue;
                items.Add(it);
                GunDrop d;
                if (_bigDrops.TryGetValue(it, out d)) { _captureGuns[it] = d; _bigDrops.Remove(it); }
                ProbeLog.Line("[缴获] 留在这一间的 " + it.identifier + "（" + it.name + "）放进缴获窗口");
            }
            _bigHere.Clear();
        }


        private static int DropBigLeft()
        {
            int n = 0;
            var all = new List<GameItem>(_bigLeft.All());
            all.AddRange(_bigHere);
            foreach (GameItem it in all)
            {
                if (it == null || it.parentInventory != null) continue;
                GameItem x = it;
                ProbeLog.Try("销毁房间里留着的比地面大的缴获", () => x.Destroy());
                n++;
            }
            if (n > 0) ProbeLog.Line("[缴获] 房间里留着的比地面大的 " + n + " 件照地面上的东西丢掉");
            ForgetBigLeft();
            return n;
        }


        private static void ForgetBigLeft()
        {
            _bigLeft.Clear();
            _bigDrops.Clear();
            _bigHere.Clear();
            _bigEntering = -1;
            DevBigLastLost.Clear();
        }
    }
}
