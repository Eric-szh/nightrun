using System;
using System.Collections.Generic;
using NightRun.Rules;

namespace NightRun
{


















    internal static partial class RunSession
    {
        private static readonly RoomStash<GameItem> _groundRooms = new RoomStash<GameItem>();

        private static readonly Dictionary<GameItem, GridShape> _groundSpots = new Dictionary<GameItem, GridShape>();

        private static int _groundRoom = -1;


        internal static int DevGroundLossPct = -1;

        internal static HashSet<GameItem> DevGroundLoseOnly;

        internal static readonly List<string> DevGroundLastLost = new List<string>();
        internal static int DevGroundStashed(int room) { return _groundRooms.Count(room); }
        internal static int DevGroundRoom { get { return _groundRoom; } }

        internal static void DevMarkMachine(GameItem it, string id) { if (it != null) _machines[it] = id; }

        internal static void DevGroundHome()
        {
            ProbeLog.Try("送回没带走的预设物品", () => GameBridge.ReturnStrays(_pulled));
            ProbeLog.Try("送回奇物机器", () => ReturnMachines(false));
            ProbeLog.Try("各房间地面上的", () => DropStashedGround("开发：当作回店"));
            ResetGround();
        }


        internal static bool GroundStashed(GameItem item)
        {
            return item != null && item.parentInventory == null && _groundRooms.Contains(item);
        }


        internal static HashSet<GameItem> GroundStashedAll()
        {
            var set = new HashSet<GameItem>();
            foreach (GameItem t in _groundRooms.All())
            {
                if (!GroundStashed(t)) continue;
                set.Add(t);
                foreach (GameItem c in GameBridge.Kids(t, "房间地面存着的")) if (c != null) set.Add(c);
            }
            return set;
        }


        private static Route _groundRoute;





        private static bool GroundOff { get { return NightRunMod.Dev && DevInspect.Running && DevInspect.CurrentSuite != "ground" && DevInspect.CurrentSuite != "returnbag"; } }


        private static void ResetGround()
        {
            _groundRooms.Clear();
            _groundSpots.Clear();
            _groundRoom = -1;
            _groundRoute = null;
            DevGroundLastLost.Clear();
            ForgetBigLeft();
        }


        private static void UnstashAll()
        {
            EmporiumEntry e = EmporiumEntry.Instance;
            var back = new List<GameItem>();
            foreach (GameItem it in _groundRooms.All())
            {
                if (!GroundStashed(it) || e == null || e.afterhourInventory == null) continue;
                GameItem x = it;
                ProbeLog.Try("放回地面", () => GraphUtils.TryAcceptAll(e.afterhourInventory, x, -1));
                if (x.parentInventory == null && x.unitCount > 0) { ProbeLog.Line("[地面] " + x.identifier + " 放不回地面，销毁"); ForgetAndDestroy(x); continue; }
                back.Add(x);
                back.AddRange(GameBridge.Kids(x, "放回地面"));
            }
            if (back.Count > 0) ProbeLog.Try("放回地面：登记回带着的", () => RegisterFound(back));
            ResetGround();
        }




        private static string SwapGround(RouteNode n)
        {
            if (n == null) return "";

            string big = "";
            ProbeLog.Try("房间里留着的比地面大的缴获", () => big = TakeBigLeft(n));
            string ground = SwapGroundOnly(n);
            if (!GroundOff) ProbeLog.Try("卡特尔地上的小垃圾", () => LayCartelJunk(n));
            return ground == "" ? big : big == "" ? ground : Cat(ground, big);
        }

        private static string SwapGroundOnly(RouteNode n)
        {
            if (GroundOff) return "";

            if (_groundRoute != null && _groundRoute != _route)
            {
                ProbeLog.Line("[地面] 路线换了：各房间存着的放回地面，从头算");
                UnstashAll();
            }
            _groundRoute = _route;
            if (_groundRoom < 0) { _groundRoom = n.Id; ProbeLog.Line("[地面] 第一间房 #" + n.Id + "：出发时地上的东西归这一间"); return ""; }
            if (_groundRoom == n.Id) { ProbeLog.Line("[地面] 再进 #" + n.Id + "：没去过别的房间，地面不换、不掷"); return ""; }
            int from = _groundRoom;
            ProbeLog.Try("预设：拿到身上的不再记着", () => PrunePulled("离开 #" + from));
            StashGround(from);
            _groundRoom = n.Id;
            return RestoreGround(n.Id);
        }


        private static void StashGround(int room)
        {
            EmporiumEntry e = EmporiumEntry.Instance;
            if (e == null || e.afterhourInventory == null || e.afterhourInventory.childItems == null) return;
            GameInventory ground = e.afterhourInventory;
            var tops = new List<GameItem>(ground.childItems);
            if (tops.Count == 0) { ProbeLog.Line("[地面] 离开 #" + room + "：地上没东西"); return; }
            Battle b = _battle;
            var kept = new List<GameItem>();
            bool cells = false;
            foreach (GameItem top in tops)
            {
                if (top == null) continue;
                var all = GameBridge.SelfAndKids(top, "地面存进房间");
                foreach (GameItem x in all)
                {
                    if (x == null) continue;
                    if (GameBridge.IsCellItem(x)) cells = true;
                    GameItem y = x;
                    ProbeLog.Try("地面存进房间：从带着的里去掉", () => GameBridge.UnregisterFound(_carried, y,
                        (kind, k) =>
                        {
                            if (_state != null) _state.Items[(int)kind] = Math.Max(0, _state.Items[(int)kind] - k);
                            if (b != null) b.Player.Items[(int)kind] = Math.Max(0, b.Player.Items[(int)kind] - k);
                        },
                        (key, k) =>
                        {
                            if (_state != null) AddAmmo(_state.Ammo, key, -k);
                            if (b != null) AddAmmo(b.Player.Ammo, key, -k);
                        },
                        "留在 #" + room + " 的地面上"));
                }
                GridShape shape = top.modifiedShape;
                GameItem t = top;
                ProbeLog.Try("关上地面物品的内容窗口", () => t.CloseContentWindow(true));
                bool expelled = false;
                ProbeLog.Try("从地面拿出来", () => expelled = ground.Expel(t));
                if (!expelled || t.parentInventory != null)
                {
                    ProbeLog.Line("!! [地面] " + t.identifier + " 拿不出地面，留在地上");
                    ProbeLog.Try("拿不出地面的登记回去", () => RegisterFound(all));
                    continue;
                }
                _groundSpots[t] = shape;
                kept.Add(t);
            }
            _groundRooms.Put(room, kept);
            if (cells && _carried != null && _state != null) ProbeLog.Try("地面存进房间：备用电池", () => GameBridge.RefreshCells(_carried, _state, "地面存进房间"));
            ProbeLog.Line("[地面] 离开 #" + room + "：地上 " + kept.Count + " 件存进这一间（现在一共存着 " + _groundRooms.All().Count + " 件）");
        }


        private static string RestoreGround(int room)
        {
            DevGroundLastLost.Clear();
            List<GameItem> items = _groundRooms.Take(room);
            if (items.Count == 0) { ProbeLog.Line("[地面] 进 #" + room + "：这一间地上没存东西"); return ""; }
            EmporiumEntry e = EmporiumEntry.Instance;
            if (e == null || e.afterhourInventory == null) return "";
            GameInventory ground = e.afterhourInventory;


            var back = new List<GameItem>();
            foreach (GameItem it in items)
            {
                if (it == null) continue;
                GridShape shape;
                _groundSpots.TryGetValue(it, out shape);
                _groundSpots.Remove(it);
                int n = Math.Max(1, it.unitCount);
                if (shape != null) HomeReturn.TryPlaceAt(it, ground, shape, n, "[地面]");
                if (it.parentInventory != ground)
                {
                    GameItem x = it;
                    ProbeLog.Try("放回地面", () => GraphUtils.TryAcceptAll(ground, x, -1));
                }
                if (it.parentInventory == ground) { back.Add(it); continue; }
                if (it.parentInventory == null && it.unitCount <= 0) continue;
                ProbeLog.Line("!! [地面] " + it.identifier + " 放不回地面，照原版销毁");
                ForgetAndDestroy(it);
            }


            var pieces = new List<GameItem>();
            var depth = new Dictionary<GameItem, int>();
            foreach (GameItem top in back)
            {
                pieces.Add(top);
                depth[top] = 0;
                foreach (GameItem c in GameBridge.Kids(top, "回房间掷丢失"))
                {
                    if (c == null || !InContainerGrid(c)) continue;
                    if (!OnlyGridsUp(c, top)) continue;
                    pieces.Add(c);
                    depth[c] = DepthUnder(c, top);
                }
            }
            var exempt = new List<bool>();
            foreach (GameItem p in pieces) exempt.Add(_machines.ContainsKey(p));

            int pct = DevGroundLossPct >= 0 ? DevGroundLossPct : ModSettings.GroundLossPct(Cfg.GroundLossPct);
            DevGroundLossPct = -1;
            bool[] lost = RoomStash<GameItem>.Roll(exempt, pct, _rng);
            if (DevGroundLoseOnly != null)
            {
                for (int i = 0; i < pieces.Count; i++) lost[i] = !exempt[i] && DevGroundLoseOnly.Contains(pieces[i]);
                DevGroundLoseOnly = null;
            }


            var order = new List<int>();
            for (int i = 0; i < pieces.Count; i++) if (lost[i]) order.Add(i);
            order.Sort((a, c) => depth[pieces[c]].CompareTo(depth[pieces[a]]));
            var names = new List<string>();
            var gone = new HashSet<GameItem>();
            foreach (int i in order)
            {
                GameItem p = pieces[i];
                if (gone.Contains(p)) continue;
                names.Add(HomeReturn.NameOf(p));

                foreach (GameItem c in new List<GameItem>(GameBridge.Kids(p, "丢了的箱包里面")))
                {
                    if (c == null || gone.Contains(c) || !InContainerGrid(c) || !OnlyGridsUp(c, p)) continue;
                    if (_machines.ContainsKey(c))
                    {
                        GameItem m = c;
                        ProbeLog.Try("丢了的箱包里的机器挪到地面", () => GraphUtils.TryAcceptAll(ground, m, -1));
                        if (m.parentInventory == ground) continue;
                    }
                    names.Add(HomeReturn.NameOf(c));
                    MarkGone(c, gone);
                }
                MarkGone(p, gone);
                ForgetAndDestroy(p);
            }


            var alive = new List<GameItem>();
            foreach (GameItem top in back)
            {
                if (gone.Contains(top)) continue;
                alive.Add(top);
                foreach (GameItem c in GameBridge.Kids(top, "回房间登记回带着的")) if (c != null && !gone.Contains(c)) alive.Add(c);
            }
            foreach (GameItem it in ground.childItems != null ? new List<GameItem>(ground.childItems) : new List<GameItem>())
                if (it != null && !alive.Contains(it) && !gone.Contains(it)) alive.Add(it);
            ProbeLog.Try("地面放回：登记回带着的", () => RegisterFound(alive));
            if (_carried != null && _state != null) ProbeLog.Try("地面放回：备用电池", () => GameBridge.RefreshCells(_carried, _state, "地面放回"));

            DevGroundLastLost.AddRange(names);
            ProbeLog.Line("[地面] 回到 #" + room + "：放回 " + back.Count + " 件，掷了 " + (pieces.Count - CountTrue(exempt)) + " 件（" + pct + "%"
                + (CountTrue(exempt) > 0 ? "，机器 " + CountTrue(exempt) + " 件不掷" : "") + "），丢了 " + names.Count + " 件" + (names.Count > 0 ? "：" + string.Join("、", names.ToArray()) : ""));
            if (names.Count == 0) return "";
            return Loc.T("nightrun.log.ground_lost", string.Join(Loc.T("nightrun.run.list_sep"), names.ToArray()));
        }

        private static int CountTrue(List<bool> l) { int n = 0; foreach (bool b in l) if (b) n++; return n; }

        private static void MarkGone(GameItem p, HashSet<GameItem> gone)
        {
            gone.Add(p);
            foreach (GameItem c in GameBridge.Kids(p, "记已丢")) if (c != null) gone.Add(c);
        }


        private static bool InContainerGrid(GameItem c)
        {
            GameInventory inv = c.parentInventory;
            return inv is GameGridInventory && inv.GetParentItem() != null;
        }


        private static bool OnlyGridsUp(GameItem c, GameItem top)
        {
            GameItem x = c;
            for (int guard = 0; x != null && x != top && guard < 32; guard++)
            {
                if (!InContainerGrid(x)) return false;
                x = x.parentInventory.GetParentItem();
            }
            return x == top;
        }

        private static int DepthUnder(GameItem c, GameItem top)
        {
            int d = 0;
            GameItem x = c;
            for (int guard = 0; x != null && x != top && guard < 32; guard++)
            {
                d++;
                x = x.parentInventory != null ? x.parentInventory.GetParentItem() : null;
            }
            return d;
        }


        private static void ForgetAndDestroy(GameItem it)
        {
            if (it == null) return;
            var all = GameBridge.SelfAndKids(it, "销毁丢了的");
            foreach (GameItem x in all) if (x != null) { TrashForgetDestroyed(x); _machines.Remove(x); }
            string id = it.identifier;
            ProbeLog.Try("销毁丢了的 " + id, () => { it.CloseContentWindow(true); it.Destroy(); });
        }





        private static int DropStashedGround(string why)
        {
            int n = 0;
            foreach (GameItem it in _groundRooms.All())
            {
                if (!GroundStashed(it)) continue;
                string id = it.identifier;
                ProbeLog.Try("销毁房间地面上的 " + id, () => it.Destroy());
                n++;
            }
            if (n > 0 || _groundRooms.All().Count > 0) ProbeLog.Line("[地面] " + why + "：各房间地上存着的 " + n + " 件照原版丢掉");
            _groundRooms.Clear();
            _groundSpots.Clear();
            ProbeLog.Try("房间里留着的比地面大的缴获", () => DropBigLeft());
            return n;
        }


        private static void ForgetStashedLoot(GameItem it)
        {
            if (it != null) _groundRooms.Remove(it);
        }
    }
}
